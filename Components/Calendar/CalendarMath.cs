namespace TvClock.Components.Calendar;

public static class CalendarMath
{
    public static DateOnly StartOfWeek(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    public static string FormatTime(DateTime value) =>
        value.ToString("t", System.Globalization.CultureInfo.CurrentCulture);
}
