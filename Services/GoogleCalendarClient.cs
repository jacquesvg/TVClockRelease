using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using TvClock.Models;

namespace TvClock.Services;

public sealed class GoogleCalendarClient(HttpClient http, GoogleAuthService auth)
{
    private const string BaseUrl = "https://www.googleapis.com/calendar/v3";

    public async Task<List<CalendarInfo>> GetCalendarsAsync(LinkedAccount account, CancellationToken ct)
    {
        var result = new List<CalendarInfo>();
        string? pageToken = null;
        do
        {
            var url = $"{BaseUrl}/users/me/calendarList?maxResults=250"
                      + (pageToken is null ? "" : $"&pageToken={Uri.EscapeDataString(pageToken)}");
            var page = await GetAsync<CalendarListResponse>(account, url, ct);
            foreach (var item in page.Items ?? [])
            {
                result.Add(new CalendarInfo
                {
                    AccountId = account.Id,
                    AccountEmail = account.Email,
                    Id = item.Id,
                    Name = item.SummaryOverride ?? item.Summary ?? item.Id,
                    Color = item.BackgroundColor ?? "#4285f4",
                });
            }
            pageToken = page.NextPageToken;
        }
        while (pageToken is not null);
        return result;
    }

    public async Task<List<CalendarEvent>> GetEventsAsync(LinkedAccount account, CalendarInfo calendar, DateTime from, DateTime to, CancellationToken ct)
    {
        var result = new List<CalendarEvent>();
        string? pageToken = null;
        var timeMin = Uri.EscapeDataString(new DateTimeOffset(from).ToString("o", CultureInfo.InvariantCulture));
        var timeMax = Uri.EscapeDataString(new DateTimeOffset(to).ToString("o", CultureInfo.InvariantCulture));
        do
        {
            var url = $"{BaseUrl}/calendars/{Uri.EscapeDataString(calendar.Id)}/events"
                      + $"?timeMin={timeMin}&timeMax={timeMax}&singleEvents=true&orderBy=startTime&maxResults=2500"
                      + "&fields=nextPageToken,items(status,summary,location,start,end)"
                      + (pageToken is null ? "" : $"&pageToken={Uri.EscapeDataString(pageToken)}");
            var page = await GetAsync<EventsResponse>(account, url, ct);
            foreach (var item in page.Items ?? [])
            {
                if (item.Status == "cancelled" || item.Start is null || item.End is null)
                {
                    continue;
                }
                var allDay = item.Start.Date is not null;
                result.Add(new CalendarEvent
                {
                    CalendarKey = calendar.Key,
                    Title = string.IsNullOrWhiteSpace(item.Summary) ? "(busy)" : item.Summary,
                    Location = string.IsNullOrWhiteSpace(item.Location) ? null : item.Location.Trim(),
                    AllDay = allDay,
                    Start = ToLocal(item.Start),
                    End = ToLocal(item.End),
                });
            }
            pageToken = page.NextPageToken;
        }
        while (pageToken is not null);
        return result;
    }

    private static DateTime ToLocal(EventDateTime value)
    {
        if (value.DateTime is { } dto)
        {
            return dto.ToLocalTime().DateTime;
        }
        return DateTime.ParseExact(value.Date!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private async Task<T> GetAsync<T>(LinkedAccount account, string url, CancellationToken ct) where T : new()
    {
        var token = await auth.GetAccessTokenAsync(account.Id);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            auth.Forget(account.Id);
        }
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Calendar API {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(ct)}");
        }
        return await response.Content.ReadFromJsonAsync<T>(ct) ?? new T();
    }

    private sealed class CalendarListResponse
    {
        [JsonPropertyName("items")] public List<CalendarListItem>? Items { get; set; }
        [JsonPropertyName("nextPageToken")] public string? NextPageToken { get; set; }
    }

    private sealed class CalendarListItem
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("summary")] public string? Summary { get; set; }
        [JsonPropertyName("summaryOverride")] public string? SummaryOverride { get; set; }
        [JsonPropertyName("backgroundColor")] public string? BackgroundColor { get; set; }
    }

    private sealed class EventsResponse
    {
        [JsonPropertyName("items")] public List<EventItem>? Items { get; set; }
        [JsonPropertyName("nextPageToken")] public string? NextPageToken { get; set; }
    }

    private sealed class EventItem
    {
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("summary")] public string? Summary { get; set; }
        [JsonPropertyName("location")] public string? Location { get; set; }
        [JsonPropertyName("start")] public EventDateTime? Start { get; set; }
        [JsonPropertyName("end")] public EventDateTime? End { get; set; }
    }

    private sealed class EventDateTime
    {
        [JsonPropertyName("date")] public string? Date { get; set; }
        [JsonPropertyName("dateTime")] public DateTimeOffset? DateTime { get; set; }
    }
}
