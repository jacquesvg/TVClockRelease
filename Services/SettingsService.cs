using System.Text.Json;
using TvClock.Models;

namespace TvClock.Services;

public sealed class SettingsService
{
    private const string Key = "app_settings";
    private readonly object gate = new();

    public SettingsService()
    {
        Current = Load();
    }

    public AppSettings Current { get; private set; }

    public event Action? Changed;

    public void Update(Action<AppSettings> change)
    {
        lock (gate)
        {
            change(Current);
            Current.RefreshMinutes = Math.Clamp(Current.RefreshMinutes, 1, 240);
            Preferences.Default.Set(Key, JsonSerializer.Serialize(Current));
        }
        Changed?.Invoke();
    }

    public bool IsVisible(string calendarKey) => !Current.HiddenCalendars.Contains(calendarKey);

    public string ColorFor(CalendarInfo calendar) =>
        Current.ColorOverrides.TryGetValue(calendar.Key, out var color) ? color : calendar.Color;

    private static AppSettings Load()
    {
        try
        {
            var json = Preferences.Default.Get(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch (JsonException)
        {
        }
        return new AppSettings();
    }
}
