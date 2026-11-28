namespace TvClock.Services;

/// <summary>Lets the Blazor UI intercept the Android remote Back button.</summary>
public static class BackNavigation
{
    public static Func<bool, bool>? Handler { get; set; }

    public static bool TryHandle(bool keyUp) => Handler?.Invoke(keyUp) ?? false;
}
