using System.Text.Json;
using TvClock.Models;

namespace TvClock.Services;

public sealed class CalendarSnapshot
{
    public DateTimeOffset? LastSync { get; set; }
    public List<CalendarInfo> Calendars { get; set; } = [];
    public List<CalendarEvent> Events { get; set; } = [];
}

public sealed class EventCache
{
    private readonly string path = Path.Combine(FileSystem.AppDataDirectory, "calendar-cache.json");

    public async Task<CalendarSnapshot> LoadAsync()
    {
        try
        {
            if (File.Exists(path))
            {
                await using var stream = File.OpenRead(path);
                return await JsonSerializer.DeserializeAsync<CalendarSnapshot>(stream) ?? new CalendarSnapshot();
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
        }
        return new CalendarSnapshot();
    }

    public async Task SaveAsync(CalendarSnapshot snapshot)
    {
        var temp = path + ".tmp";
        await using (var stream = File.Create(temp))
        {
            await JsonSerializer.SerializeAsync(stream, snapshot);
        }
        File.Move(temp, path, overwrite: true);
    }
}
