namespace TvClock.Models;

public sealed class CalendarEvent
{
    public string CalendarKey { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Location { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public bool AllDay { get; set; }

    public bool OccursOn(DateOnly day)
    {
        var dayStart = day.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        return Start < dayEnd && (End > dayStart || (End == Start && Start >= dayStart));
    }
}
