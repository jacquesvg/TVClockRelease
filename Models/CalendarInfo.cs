namespace TvClock.Models;

public sealed class CalendarInfo
{
    public string AccountId { get; set; } = "";
    public string AccountEmail { get; set; } = "";
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Color { get; set; } = "#4285f4";

    public string Key => $"{AccountId}|{Id}";
}
