using System.Globalization;
using System.Text.Json.Serialization;

namespace SleepReminder.Core;

public sealed record ReminderTrigger(
    [property: JsonPropertyName("target")] DateTime Target,
    [property: JsonPropertyName("scheduledFor")] DateTime ScheduledFor,
    [property: JsonPropertyName("triggeredAt")] DateTime TriggeredAt);

public sealed record BedtimeEntry(
    [property: JsonPropertyName("day")] DateOnly Day,
    [property: JsonPropertyName("plannedAt")] DateTime PlannedAt,
    [property: JsonPropertyName("reportedAt")] DateTime ReportedAt);

public sealed record NightSummary(DateOnly Day, DateTime PlannedAt, DateTime? ReportedAt,
    int TriggerCount, int ResponseCount)
{
    public int? DifferenceMinutes => ReportedAt is { } actual
        ? (int)(actual - PlannedAt).TotalMinutes : null;
}

public static class BedtimeJournal
{
    public static ReminderSettings RecordTrigger(ReminderSettings settings, ReminderDelivery delivery, DateTime now)
    {
        if (delivery.Target is not { } target || delivery.Stage != ReminderStage.Bedtime) return settings;
        DateTime scheduled = delivery.ScheduledFor ?? target;
        if (settings.ReminderTriggers.Any(t => t.Target == target && t.ScheduledFor == scheduled))
            return settings;
        var entry = new ReminderTrigger(target, scheduled, DateTime.SpecifyKind(now, DateTimeKind.Unspecified));
        return settings with { ReminderTriggers = [.. settings.ReminderTriggers, entry] };
    }

    public static ReminderSettings RecordBedtime(ReminderSettings settings, DateOnly day, DateTime actual, DateTime now)
    {
        if (actual > now || Math.Abs(DateOnly.FromDateTime(actual).DayNumber - day.DayNumber) > 1)
            throw new ArgumentOutOfRangeException(nameof(actual));
        var planned = PlannedTime(settings, day);
        var entry = new BedtimeEntry(day, planned, DateTime.SpecifyKind(actual, DateTimeKind.Unspecified));
        return settings with { BedtimeEntries = [.. settings.BedtimeEntries.Where(e => e.Day != day), entry] };
    }

    public static ReminderSettings RemoveBedtime(ReminderSettings settings, DateOnly day) =>
        settings with { BedtimeEntries = [.. settings.BedtimeEntries.Where(e => e.Day != day)] };

    public static ReminderSettings Clear(ReminderSettings settings) =>
        settings with { History = [], ReminderTriggers = [], BedtimeEntries = [] };

    public static DateOnly SuggestedDay(ReminderSettings settings, DateTime actual)
    {
        var day = DateOnly.FromDateTime(actual);
        return new[] { day, day.AddDays(-1), day.AddDays(1) }
            .MinBy(candidate => Math.Abs((PlannedTime(settings, candidate) - actual).Ticks));
    }

    public static IReadOnlyList<NightSummary> RecentNights(ReminderSettings settings, DateOnly today)
    {
        var tomorrow = today.AddDays(1);
        // A report entered early for tomorrow's plan should appear immediately.
        var latest = settings.BedtimeEntries.Any(e => e.Day == tomorrow) ? tomorrow : today;
        var triggers = settings.ReminderTriggers.ToLookup(t => DateOnly.FromDateTime(t.Target));
        var responses = settings.History.ToLookup(ResponseDay);
        var reports = settings.BedtimeEntries.ToLookup(e => e.Day);
        var nights = new List<NightSummary>(7);
        for (int index = 0; index < 7; index++)
        {
            var day = latest.AddDays(-index);
            var entry = reports[day].LastOrDefault();
            var dayTriggers = triggers[day];
            var plan = entry?.PlannedAt ?? dayTriggers.FirstOrDefault()?.Target
                ?? ReminderSchedule.BedtimeOn(day.ToDateTime(TimeOnly.MinValue), settings);
            nights.Add(new NightSummary(day, plan, entry?.ReportedAt, dayTriggers.Count(), responses[day].Count()));
        }
        return nights;
    }

    private static DateTime PlannedTime(ReminderSettings settings, DateOnly day) =>
        settings.BedtimeEntries.LastOrDefault(e => e.Day == day)?.PlannedAt ??
        settings.ReminderTriggers.FirstOrDefault(t => DateOnly.FromDateTime(t.Target) == day)?.Target ??
        ReminderSchedule.BedtimeOn(day.ToDateTime(TimeOnly.MinValue), settings);

    private static DateOnly? ResponseDay(ReminderResponse response)
    {
        if (response.Target is { } target) return DateOnly.FromDateTime(target);
        // Older versions stored only the local timestamp of the response.
        var date = response.At.AsSpan();
        return date.Length >= 10 && DateOnly.TryParseExact(date[..10], "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;
    }
}
