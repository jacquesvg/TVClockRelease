#if DEBUG
using TvClock.Models;

namespace TvClock.Services;

/// <summary>Generates demo calendars/events for Debug builds when no Google account is linked.</summary>
internal static class SampleData
{
    private static readonly (string Title, int Hour, int Minute, int Minutes, string? Location)[] Templates =
    [
        ("School run", 7, 30, 30, "Greenfield Primary"),
        ("Team stand-up", 9, 0, 15, "Teams"),
        ("Dentist", 10, 0, 45, "Smile Dental, Main Rd"),
        ("Project review", 11, 0, 90, "Board room"),
        ("Lunch with Sam", 12, 30, 60, "Café Roma"),
        ("Swimming lesson", 15, 0, 60, "Aquatic Centre"),
        ("Soccer practice", 16, 30, 90, "Northside Fields"),
        ("Grocery shopping", 17, 0, 45, null),
        ("Family dinner", 18, 30, 90, "Home"),
        ("Book club", 19, 30, 120, "Library"),
        ("Gym", 6, 0, 75, "FitHub"),
    ];

    public static CalendarSnapshot Create()
    {
        var calendars = new List<CalendarInfo>
        {
            new() { AccountId = "demo", AccountEmail = "demo@familywall", Id = "family", Name = "Family", Color = "#4285f4" },
            new() { AccountId = "demo", AccountEmail = "demo@familywall", Id = "work", Name = "Work", Color = "#0b8043" },
            new() { AccountId = "demo", AccountEmail = "demo@familywall", Id = "kids", Name = "Kids", Color = "#f4511e" },
        };

        var random = new Random(42);
        var events = new List<CalendarEvent>();
        var today = DateTime.Today;
        var start = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
        var end = start.AddMonths(3);

        for (var day = start; day < end; day = day.AddDays(1))
        {
            var count = random.Next(1, 5);
            foreach (var t in Templates.OrderBy(_ => random.Next()).Take(count))
            {
                var s = day.AddHours(t.Hour).AddMinutes(t.Minute);
                events.Add(new CalendarEvent
                {
                    CalendarKey = calendars[random.Next(calendars.Count)].Key,
                    Title = t.Title,
                    Location = t.Location,
                    Start = s,
                    End = s.AddMinutes(t.Minutes),
                });
            }
            if (random.Next(8) == 0)
            {
                events.Add(new CalendarEvent
                {
                    CalendarKey = calendars[0].Key,
                    Title = random.Next(2) == 0 ? "Public holiday" : "Grandma visiting",
                    AllDay = true,
                    Start = day,
                    End = day.AddDays(random.Next(1, 3)),
                });
            }
        }

        // Guaranteed overlap today to show side-by-side layout.
        events.Add(new CalendarEvent { CalendarKey = calendars[1].Key, Title = "Client call", Location = "Zoom", Start = today.AddHours(14), End = today.AddHours(15) });
        events.Add(new CalendarEvent { CalendarKey = calendars[2].Key, Title = "Piano lesson", Location = "Music school", Start = today.AddHours(14).AddMinutes(30), End = today.AddHours(15).AddMinutes(30) });
        events.Add(new CalendarEvent { CalendarKey = calendars[0].Key, Title = "Late movie night", Start = today.AddHours(21), End = today.AddHours(23).AddMinutes(30) });

        return new CalendarSnapshot { LastSync = DateTimeOffset.Now, Calendars = calendars, Events = events };
    }
}
#endif
