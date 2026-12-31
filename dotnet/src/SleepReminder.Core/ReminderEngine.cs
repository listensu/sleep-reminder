using System.Globalization;

namespace SleepReminder.Core;

public enum ReminderStage { Bedtime, Advance }

public sealed record ReminderDelivery(DateTime? Target, ReminderStage Stage = ReminderStage.Bedtime,
    DateTime? ScheduledFor = null)
{
    public static ReminderDelivery Preview { get; } = new(Target: null);
    public bool IsPreview => Target is null;
}

// Pass the clock explicitly. The platform owns the timer, windows and disk writes.
public static class ReminderEngine
{
    private static TimeOnly ReadTime(string value) =>
        TimeOnly.ParseExact(value, "HH:mm", CultureInfo.InvariantCulture);

    public static ReminderSettings Configure(ReminderSettings settings, TimeOnly bedtime,
        bool enabled, DateTime now) =>
        Configure(settings, bedtime, settings.WeekendBedtime is { } weekend ? ReadTime(weekend) : null,
            enabled, settings.AdvanceReminder, now);

    public static ReminderSettings Configure(ReminderSettings settings, TimeOnly weekday, TimeOnly? weekend,
        bool enabled, bool advanceReminder, DateTime now)
    {
        var updated = settings with
        {
            Bedtime = weekday.ToString("HH:mm", CultureInfo.InvariantCulture),
            WeekendBedtime = weekend?.ToString("HH:mm", CultureInfo.InvariantCulture),
            Enabled = enabled,
            AdvanceReminder = advanceReminder
        };
        bool sameTimes = settings.Bedtime == updated.Bedtime && settings.WeekendBedtime == updated.WeekendBedtime;
        var plan = enabled
            ? (settings.Enabled && sameTimes ? settings.Plan : null)
                ?? new ReminderPlan(ReminderSchedule.Next(LocalClock(now), updated))
            : null;
        if (advanceReminder && (!settings.AdvanceReminder || !sameTimes || settings.Plan is null))
            plan = SkipElapsedAdvance(plan, now);
        return updated with { Plan = plan };
    }

    public static ReminderSettings Start(ReminderSettings settings, DateTime now)
    {
        var updated = Configure(settings, ReadTime(settings.Bedtime), settings.Enabled, now);
        // The advance reminder is informational. Only a missed bedtime can be offered on startup.
        return updated.AdvanceReminder ? updated with { Plan = SkipElapsedAdvance(updated.Plan, now) } : updated;
    }

    private static ReminderPlan? SkipElapsedAdvance(ReminderPlan? plan, DateTime now) =>
        plan is { AdvanceHandled: false } && now >= plan.Target.AddMinutes(-ReminderSchedule.AdvanceMinutes)
            ? plan with { AdvanceHandled = true } : plan;

    // Avoid converting a saved bedtime to a different local hour after a time-zone change.
    private static DateTime LocalClock(DateTime now) => DateTime.SpecifyKind(now, DateTimeKind.Unspecified);

    public static ReminderSettings ToggleSkip(ReminderSettings settings) =>
        settings is { Enabled: true, Plan: { } plan }
            ? settings with { Plan = plan with { Skip = !plan.Skip } }
            : settings;

    public static (ReminderSettings State, ReminderDelivery? Delivery) Tick(
        ReminderSettings settings, DateTime now)
    {
        if (!settings.Enabled || settings.Plan is not { } plan)
            return (settings, null);
        if (now < plan.Due)
        {
            if (ReminderSchedule.AdvanceAt(settings) is not { } advanceAt || now < advanceAt)
                return (settings, null);
            return (settings with { Plan = plan with { AdvanceHandled = true } },
                new ReminderDelivery(plan.Target, ReminderStage.Advance, advanceAt));
        }

        // A long sleep can span several nights. Consider only the newest occurrence.
        var next = new ReminderPlan(ReminderSchedule.Next(LocalClock(now), settings));
        var latest = ReminderSchedule.Latest(LocalClock(now), settings);
        if (latest > plan.Target && latest > plan.Due)
            plan = new ReminderPlan(latest);

        var delivery = !plan.Skip && ReminderSchedule.ShouldDeliver(now, plan.Due)
            ? new ReminderDelivery(plan.Target, ScheduledFor: plan.Due) : null;
        // Advance before showing the window so a restart cannot replay a handled alarm.
        // A bedtime reminder takes priority if it overlaps the next date's advance reminder.
        return (settings with { Plan = delivery is null ? next : SkipElapsedAdvance(next, now) }, delivery);
    }

    public static ReminderSettings Respond(ReminderSettings settings, ReminderDelivery delivery,
        string action, DateTime now)
    {
        if (delivery.Target is not { } target || !settings.Enabled) return settings;
        if (delivery.Stage == ReminderStage.Advance)
        {
            return action == ReminderActions.SkipTonight && settings.AdvanceReminder &&
                settings.Plan is { Skip: false } plan && plan.Target == target && now < target
                ? ToggleSkip(settings) : settings;
        }
        if (action is not (ReminderActions.Rest or ReminderActions.Snooze or ReminderActions.Dismiss))
            throw new ArgumentOutOfRangeException(nameof(action));
        var response = new ReminderResponse
        {
            At = now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            Action = action,
            Target = target
        };
        return settings with
        {
            History = [.. settings.History, response],
            Plan = action == ReminderActions.Snooze
                ? new ReminderPlan(target, ReminderSchedule.Snooze(LocalClock(now)), AdvanceHandled: true) : settings.Plan
        };
    }
}
