namespace TvClock.Models;

public sealed class LinkedAccount
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Email { get; set; } = "";
    public bool NeedsRelink { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset? LastSync { get; set; }
}
