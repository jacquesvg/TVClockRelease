namespace TvClock.Models;

public enum CalendarViewMode
{
    Day,
    Week,
    Month
}

public enum ColorTheme
{
    Midnight,
    Light,
    Forest
}

public sealed class AppSettings
{
    public ColorTheme Theme { get; set; } = ColorTheme.Midnight;
    public int RefreshMinutes { get; set; } = 5;
    public CalendarViewMode DefaultView { get; set; } = CalendarViewMode.Week;
    public bool LaunchOnBoot { get; set; }
    public HashSet<string> HiddenCalendars { get; set; } = [];
    public Dictionary<string, string> ColorOverrides { get; set; } = [];
}
