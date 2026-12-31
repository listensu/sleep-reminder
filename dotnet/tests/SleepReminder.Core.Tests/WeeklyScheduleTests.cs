using SleepReminder.Core;
using Xunit;

namespace SleepReminder.Core.Tests;

public sealed class WeeklyScheduleTests
{
    private static readonly DateTime SaturdayBedtime = new(2027, 1, 2, 0, 15, 0);
    private static readonly DateTime FridayAdvance = SaturdayBedtime.AddMinutes(-30);

    private static ReminderSettings WeekendPlan() => ReminderEngine.Start(
        new ReminderSettings { Bedtime = "22:45", WeekendBedtime = "00:15", AdvanceReminder = true },
        FridayAdvance.AddMinutes(-10));

    private static ReminderSettings Reload(ReminderSettings settings, DateTime now)
    {
        using var folder = new TestFolder();
        folder.Store.Save(settings);
        return ReminderEngine.Start(folder.Store.Load(), now);
    }

    [Fact]
    public void SaturdayBedtimeUsesSaturdayPlanWithFridayAdvance()
    {
        var scheduled = WeekendPlan();
        Assert.Equal(SaturdayBedtime, scheduled.Plan!.Target);
        Assert.Equal(FridayAdvance, ReminderSchedule.AdvanceAt(scheduled));
        Assert.Null(ReminderEngine.Tick(scheduled, FridayAdvance.AddSeconds(-1)).Delivery);

        var (prepared, advance) = ReminderEngine.Tick(scheduled, FridayAdvance);
        Assert.Equal(ReminderStage.Advance, advance!.Stage);
        Assert.Equal(FridayAdvance, advance.ScheduledFor);
        Assert.Equal(SaturdayBedtime, advance.Target);
        var reloaded = Reload(prepared, FridayAdvance.AddMinutes(1));
        Assert.Null(ReminderEngine.Tick(reloaded, FridayAdvance.AddMinutes(1)).Delivery);

        var (next, bedtime) = ReminderEngine.Tick(reloaded, SaturdayBedtime);
        Assert.Equal(ReminderStage.Bedtime, bedtime!.Stage);
        Assert.Equal(SaturdayBedtime, bedtime.ScheduledFor);
        Assert.Equal(SaturdayBedtime.AddDays(1), next.Plan!.Target);
        Assert.Equal(SaturdayBedtime.AddDays(1).AddMinutes(-30), ReminderSchedule.AdvanceAt(next));
    }

    [Fact]
    public void AcknowledgingAdvanceDoesNotCreateAResponseOrChangeBedtime()
    {
        var (prepared, advance) = ReminderEngine.Tick(WeekendPlan(), FridayAdvance);
        var acknowledged = ReminderEngine.Respond(prepared, advance!, ReminderActions.Dismiss, FridayAdvance);
        Assert.Same(prepared, acknowledged);
        Assert.Empty(acknowledged.History);
        Assert.Equal(ReminderStage.Bedtime, ReminderEngine.Tick(acknowledged, SaturdayBedtime).Delivery!.Stage);
    }

    [Fact]
    public void PausingFromAdvanceSuppressesBedtimeAcrossRestart()
    {
        var (prepared, advance) = ReminderEngine.Tick(WeekendPlan(), FridayAdvance);
        var paused = ReminderEngine.Respond(prepared, advance!, ReminderActions.SkipTonight, FridayAdvance.AddMinutes(1));
        Assert.True(paused.Plan!.Skip);
        Assert.Empty(paused.History);
        var (next, cancelled) = ReminderEngine.Tick(Reload(paused, SaturdayBedtime.AddSeconds(-1)), SaturdayBedtime);
        Assert.Null(cancelled);
        Assert.False(next.Plan!.Skip);
        Assert.Equal(SaturdayBedtime.AddDays(1), next.Plan.Target);
        Assert.Same(next, ReminderEngine.Respond(next, advance!, ReminderActions.SkipTonight, SaturdayBedtime));
        Assert.Equal(ReminderStage.Advance,
            ReminderEngine.Tick(next, SaturdayBedtime.AddDays(1).AddMinutes(-30)).Delivery!.Stage);
    }

    [Fact]
    public void PausingBeforeAdvanceSuppressesBothAndCanBeUndoneBeforeBedtime()
    {
        var paused = ReminderEngine.ToggleSkip(WeekendPlan());
        Assert.Null(ReminderEngine.Tick(paused, FridayAdvance).Delivery);
        Assert.Null(ReminderEngine.Tick(paused, SaturdayBedtime).Delivery);
        var resumed = ReminderEngine.ToggleSkip(paused);
        Assert.Equal(ReminderStage.Advance, ReminderEngine.Tick(resumed, FridayAdvance).Delivery!.Stage);
    }

    [Fact]
    public void BedtimeTakesPriorityIfBothStagesAreOverdue()
    {
        var scheduled = WeekendPlan();
        var (next, delivery) = ReminderEngine.Tick(scheduled, SaturdayBedtime.AddMinutes(2));
        Assert.Equal(ReminderStage.Bedtime, delivery!.Stage);
        Assert.Equal(SaturdayBedtime, delivery.Target);
        Assert.Null(ReminderEngine.Tick(next, SaturdayBedtime.AddMinutes(2)).Delivery);
    }

    [Fact]
    public void RestartInsideAdvanceWindowKeepsBedtimeAndOmitsPastAdvance()
    {
        var reloaded = Reload(WeekendPlan(), FridayAdvance.AddMinutes(2));
        Assert.True(reloaded.Plan!.AdvanceHandled);
        Assert.Equal(SaturdayBedtime, reloaded.Plan.Target);
        Assert.Null(ReminderEngine.Tick(reloaded, FridayAdvance.AddMinutes(2)).Delivery);
        Assert.Equal(ReminderStage.Bedtime, ReminderEngine.Tick(reloaded, SaturdayBedtime).Delivery!.Stage);
    }

    [Fact]
    public void SnoozeDoesNotCreateAnotherAdvanceReminder()
    {
        var (next, delivery) = ReminderEngine.Tick(WeekendPlan(), SaturdayBedtime);
        var snoozed = ReminderEngine.Respond(next, delivery!, ReminderActions.Snooze, SaturdayBedtime);
        Assert.Null(ReminderSchedule.AdvanceAt(snoozed));
        Assert.Equal(SaturdayBedtime.AddMinutes(10), snoozed.Plan!.Due);
        var (resumed, again) = ReminderEngine.Tick(Reload(snoozed, SaturdayBedtime.AddMinutes(6)),
            SaturdayBedtime.AddMinutes(10));
        Assert.Equal(ReminderStage.Bedtime, again!.Stage);
        Assert.Equal(SaturdayBedtime, again.Target);
        Assert.Equal(SaturdayBedtime.AddDays(1), resumed.Plan!.Target);
    }

    [Fact]
    public void AfterWeekendNextTargetUsesMondayTime()
    {
        var saturday = WeekendPlan();
        var (sunday, _) = ReminderEngine.Tick(saturday, SaturdayBedtime);
        var (monday, _) = ReminderEngine.Tick(sunday, SaturdayBedtime.AddDays(1));
        Assert.Equal(new DateTime(2027, 1, 4, 22, 45, 0), monday.Plan!.Target);
    }

    [Fact]
    public void SameScheduleSaveKeepsAdvanceHandledAndSoundPreference()
    {
        var (prepared, _) = ReminderEngine.Tick(WeekendPlan(), FridayAdvance);
        var saved = ReminderEngine.Configure(prepared, new TimeOnly(22, 45), new TimeOnly(0, 15),
            enabled: true, advanceReminder: true, FridayAdvance.AddMinutes(1)) with { PlaySound = false };
        var restarted = Reload(saved, FridayAdvance.AddMinutes(2));
        Assert.Equal(prepared.Plan, restarted.Plan);
        Assert.False(restarted.PlaySound);
    }

    [Fact]
    public void ReconfiguringTheWeekendTimeReplacesTheOldTarget()
    {
        var updated = ReminderEngine.Configure(WeekendPlan(), new TimeOnly(22, 45), new TimeOnly(1, 0),
            enabled: true, advanceReminder: true, FridayAdvance);
        Assert.Equal(SaturdayBedtime.AddMinutes(45), updated.Plan!.Target);
        Assert.Equal(SaturdayBedtime.AddMinutes(15), ReminderSchedule.AdvanceAt(updated));
        Assert.Null(ReminderEngine.Tick(updated, FridayAdvance).Delivery);
    }

    [Theory]
    [InlineData(45)]
    [InlineData(55)]
    public void CloseTogetherBedtimesDoNotQueueALateAdvanceAfterTheFirstBedtime(int fridayMinute)
    {
        var fridayBedtime = new DateTime(2027, 1, 1, 23, fridayMinute, 0);
        var friday = ReminderEngine.Start(
            new ReminderSettings { Bedtime = $"23:{fridayMinute}", WeekendBedtime = "00:15", AdvanceReminder = true },
            fridayBedtime.AddHours(-1));
        var (saturday, bedtime) = ReminderEngine.Tick(friday, fridayBedtime);
        Assert.Equal(ReminderStage.Bedtime, bedtime!.Stage);
        Assert.Equal(SaturdayBedtime, saturday.Plan!.Target);
        Assert.Null(ReminderEngine.Tick(saturday, fridayBedtime.AddSeconds(1)).Delivery);
        Assert.Equal(ReminderStage.Bedtime, ReminderEngine.Tick(saturday, SaturdayBedtime).Delivery!.Stage);
    }
}
