using Microsoft.Extensions.Logging;
using TvClock.Models;

namespace TvClock.Services;

public sealed class SyncService(
    TokenStore tokenStore,
    GoogleCalendarClient calendarClient,
    EventCache cache,
    SettingsService settings,
    ILogger<SyncService> logger)
{
    private readonly SemaphoreSlim wake = new(0, 1);
    private readonly SemaphoreSlim syncLock = new(1, 1);
    private CancellationTokenSource? cts;

    public CalendarSnapshot Snapshot { get; private set; } = new();
    public bool IsSyncing { get; private set; }

    public event Action? Changed;

    public void Start()
    {
        if (cts is not null)
        {
            return;
        }
        cts = new CancellationTokenSource();
        settings.Changed += () => Changed?.Invoke();
        _ = RunAsync(cts.Token);
    }

    public void RequestSync()
    {
        if (wake.CurrentCount == 0)
        {
            try { wake.Release(); } catch (SemaphoreFullException) { }
        }
    }

    public IEnumerable<CalendarInfo> VisibleCalendars =>
        Snapshot.Calendars.Where(c => settings.IsVisible(c.Key));

    public IReadOnlyList<CalendarEvent> EventsFor(DateOnly day)
    {
        var visible = VisibleCalendars.Select(c => c.Key).ToHashSet();
        return Snapshot.Events
            .Where(e => visible.Contains(e.CalendarKey) && e.OccursOn(day))
            .OrderBy(e => !e.AllDay).ThenBy(e => e.Start).ThenBy(e => e.Title)
            .ToList();
    }

    public string ColorFor(string calendarKey)
    {
        var calendar = Snapshot.Calendars.FirstOrDefault(c => c.Key == calendarKey);
        return calendar is null ? "#4285f4" : settings.ColorFor(calendar);
    }

    private async Task RunAsync(CancellationToken ct)
    {
        Snapshot = await cache.LoadAsync();
        Changed?.Invoke();

        while (!ct.IsCancellationRequested)
        {
            await SyncOnceAsync(ct);
            var delay = TimeSpan.FromMinutes(settings.Current.RefreshMinutes);
            try
            {
                await wake.WaitAsync(delay, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task SyncOnceAsync(CancellationToken ct)
    {
        await syncLock.WaitAsync(ct);
        IsSyncing = true;
        Changed?.Invoke();
        try
        {
            var today = DateTime.Today;
            var from = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
            var to = from.AddMonths(3);

            var accounts = tokenStore.GetAccounts();
#if DEBUG
            if (accounts.Count == 0)
            {
                Snapshot = SampleData.Create();
                return;
            }
#endif
            var accountIds = accounts.Select(a => a.Id).ToHashSet();
            var previous = Snapshot;
            var calendars = new List<CalendarInfo>();
            var events = new List<CalendarEvent>();

            foreach (var account in accounts)
            {
                try
                {
                    var accountCalendars = await calendarClient.GetCalendarsAsync(account, ct);
                    var accountEvents = new List<CalendarEvent>();
                    foreach (var calendar in accountCalendars)
                    {
                        accountEvents.AddRange(await calendarClient.GetEventsAsync(account, calendar, from, to, ct));
                    }
                    calendars.AddRange(accountCalendars);
                    events.AddRange(accountEvents);
                    await tokenStore.UpdateAccountAsync(account.Id, a =>
                    {
                        a.NeedsRelink = false;
                        a.LastError = null;
                        a.LastSync = DateTimeOffset.Now;
                    });
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Sync failed for {Email}", account.Email);
                    var keys = previous.Calendars.Where(c => c.AccountId == account.Id).ToList();
                    var keySet = keys.Select(c => c.Key).ToHashSet();
                    calendars.AddRange(keys);
                    events.AddRange(previous.Events.Where(e => keySet.Contains(e.CalendarKey)));
                    await tokenStore.UpdateAccountAsync(account.Id, a =>
                    {
                        a.NeedsRelink = ex is AccountRevokedException;
                        a.LastError = ex.Message;
                    });
                }
            }

            Snapshot = new CalendarSnapshot
            {
                LastSync = DateTimeOffset.Now,
                Calendars = calendars.Where(c => accountIds.Contains(c.AccountId)).ToList(),
                Events = events,
            };
            await cache.SaveAsync(Snapshot);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Sync failed");
        }
        finally
        {
            IsSyncing = false;
            syncLock.Release();
            Changed?.Invoke();
        }
    }
}
