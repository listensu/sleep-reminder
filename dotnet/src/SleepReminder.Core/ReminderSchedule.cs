using System.Globalization;

namespace SleepReminder.Core;

public static class ReminderSchedule
{
    public const int AdvanceMinutes = 30;

    public static bool TryParse(string? hour, string? minute, out TimeOnly bedtime)
    {
        bedtime = default;
        if (!int.TryParse(hour?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int h)
            || !int.TryParse(minute?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int m)
            || h is < 0 or > 23 || m is < 0 or > 59) return false;
        bedtime = new TimeOnly(h, m);
        return true;
    }

    // Use the device's local wall-clock time.
    public static DateTime Next(DateTime now, TimeOnly bedtime)
    {
        DateTime candidate = now.Date.Add(bedtime.ToTimeSpan());
        return candidate > now ? candidate : candidate.AddDays(1);
    }

    public static DateTime BedtimeOn(DateTime date, ReminderSettings settings)
    {
        string value = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
            ? settings.WeekendBedtime ?? settings.Bedtime : settings.Bedtime;
        TimeOnly time = TimeOnly.ParseExact(value, "HH:mm", CultureInfo.InvariantCulture);
        return date.Date.Add(time.ToTimeSpan());
    }

    public static DateTime Next(DateTime now, ReminderSettings settings)
    {
        DateTime today = BedtimeOn(now, settings);
        return today > now ? today : BedtimeOn(now.AddDays(1), settings);
    }

    public static DateTime Latest(DateTime now, ReminderSettings settings)
    {
        DateTime today = BedtimeOn(now, settings);
        return today <= now ? today : BedtimeOn(now.AddDays(-1), settings);
    }

    public static DateTime? AdvanceAt(ReminderSettings settings) =>
        settings.AdvanceReminder && settings.Plan is { AdvanceHandled: false, SnoozeUntil: null, Skip: false } plan
            ? plan.Target.AddMinutes(-AdvanceMinutes) : null;

    public static DateTime Snooze(DateTime now) => now.AddMinutes(10);

    public static bool ShouldDeliver(DateTime now, DateTime due) =>
        now >= due && now - due <= TimeSpan.FromMinutes(30);
}
