using SleepReminder.Core;
using Xunit;

namespace SleepReminder.Core.Tests;

public sealed class ReminderEngineTests
{
    private static readonly DateTime Target = new(2026, 12, 31, 23, 58, 0);

    private static ReminderSettings Tonight() =>
        ReminderEngine.Start(new ReminderSettings { Bedtime = "23:58" }, Target.AddHours(-1));

    [Theory]
    [InlineData(ReminderActions.Rest)]
    [InlineData(ReminderActions.Snooze)]
    [InlineData(ReminderActions.Dismiss)]
    public void PreviewLeavesTheOriginalPlanAndHistoryUnchanged(string action)
    {
        foreach (var settings in new[] { Tonight(), ReminderEngine.ToggleSkip(Tonight()),
                     new ReminderSettings { Enabled = false } })
        {
            Assert.Same(settings, ReminderEngine.Respond(settings, ReminderDelivery.Preview,
                action, Target.AddMinutes(-1)));
            Assert.Empty(settings.History);
        }
    }

    [Fact]
    public void PreviewResponseAfterRealDeliveryCannotOverwriteIt()
    {
        var (next, real) = ReminderEngine.Tick(Tonight(), Target);
        Assert.NotNull(real);
        var preview = ReminderEngine.Respond(next, ReminderDelivery.Preview, ReminderActions.Snooze, Target);
        Assert.Same(next, preview);
        var final = ReminderEngine.Respond(preview, real, ReminderActions.Rest, Target);
        Assert.Equal(ReminderActions.Rest, Assert.Single(final.History).Action);
        Assert.Equal(Target.AddDays(1), final.Plan!.Due);
        Assert.Null(ReminderEngine.Tick(final, Target.AddMinutes(1)).Delivery);
    }

    private static ReminderSettings Snoozed()
    {
        var (next, delivery) = ReminderEngine.Tick(Tonight(), Target);
        return ReminderEngine.Respond(next, delivery!, ReminderActions.Snooze, Target);
    }

    private static ReminderSettings RoundTrip(ReminderSettings state)
    {
        using var folder = new TestFolder();
        folder.Store.Save(state);
        return folder.Store.Load();
    }

    [Fact]
    public void SnoozeSurvivesYearBoundaryAndRestart()
    {
        var pending = ReminderEngine.Start(RoundTrip(Snoozed()), Target.AddMinutes(4));
        Assert.Equal(Target.AddMinutes(10), pending.Plan!.Due);
        Assert.Equal(Target, pending.Plan.Target);
        Assert.Null(ReminderEngine.Tick(pending, Target.AddMinutes(9)).Delivery);
        var (after, delivery) = ReminderEngine.Tick(pending, Target.AddMinutes(10));
        Assert.Equal(Target, delivery!.Target);
        Assert.Equal(Target.AddDays(1), after.Plan!.Due);
        var restored = ReminderEngine.Start(RoundTrip(after), Target.AddMinutes(11));
        Assert.Null(ReminderEngine.Tick(restored, Target.AddMinutes(11)).Delivery);
        Assert.Equal(ReminderActions.Snooze, Assert.Single(restored.History).Action);
    }

    [Fact]
    public void ChangingOrDisablingReminderDiscardsStaleSnooze()
    {
        var now = Target.AddMinutes(3);
        var pending = Snoozed();
        var saved = ReminderEngine.Configure(pending, new TimeOnly(23, 58), true, now);
        Assert.Equal(pending.Plan, saved.Plan);
        var changed = ReminderEngine.Configure(pending, new TimeOnly(22, 0), true, now);
        Assert.Equal(new DateTime(2027, 1, 1, 22, 0, 0), changed.Plan!.Due);
        Assert.Null(changed.Plan.SnoozeUntil);
        var disabled = ReminderEngine.Configure(pending, new TimeOnly(23, 58), false, now);
        Assert.Null(disabled.Plan);
        Assert.Null(ReminderEngine.Tick(disabled, Target.AddMinutes(10)).Delivery);
        var enabled = ReminderEngine.Configure(disabled, new TimeOnly(23, 58), true, now);
        Assert.Equal(Target.AddDays(1), enabled.Plan!.Due);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SkipOnlyAppliesToOneNightEvenAfterRestart(bool snooze)
    {
        var current = snooze ? Snoozed() : Tonight();
        var skipped = ReminderEngine.ToggleSkip(current);
        var due = skipped.Plan!.Due;
        var loaded = ReminderEngine.Start(RoundTrip(skipped), due.AddSeconds(-1));
        Assert.True(loaded.Plan!.Skip);
        var (next, suppressed) = ReminderEngine.Tick(loaded, due);
        Assert.Null(suppressed);
        Assert.False(next.Plan!.Skip);
        Assert.Equal(Target.AddDays(1), next.Plan.Due);
        Assert.NotNull(ReminderEngine.Tick(next, Target.AddDays(1)).Delivery);
    }

    [Fact]
    public void UndoSkipRestoresTheOriginalSnooze()
    {
        var original = Snoozed();
        var restored = ReminderEngine.ToggleSkip(ReminderEngine.ToggleSkip(original));
        Assert.Equal(original.Plan, restored.Plan);
        Assert.NotNull(ReminderEngine.Tick(restored, Target.AddMinutes(10)).Delivery);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1800, true)]
    [InlineData(1801, false)]
    public void RestartOffersOneDeliveryOnlyWithinGracePeriod(int seconds, bool expected)
    {
        DateTime now = Target.AddSeconds(seconds);
        var settings = ReminderEngine.Start(RoundTrip(Tonight()), now);
        var (next, delivery) = ReminderEngine.Tick(settings, now);
        Assert.Equal(expected, delivery is not null);
        Assert.Equal(Target.AddDays(1), next.Plan!.Due);
        Assert.Null(ReminderEngine.Tick(RoundTrip(next), now).Delivery);
    }

    [Fact]
    public void AfterSeveralDaysOnlyTheLatestNightCanRing()
    {
        var old = ReminderEngine.ToggleSkip(Tonight());
        var now = Target.AddDays(5).AddMinutes(4);
        var (next, delivery) = ReminderEngine.Tick(old, now);
        Assert.Equal(Target.AddDays(5), delivery!.Target);
        Assert.Equal(Target.AddDays(6), next.Plan!.Target);
        Assert.Null(ReminderEngine.Tick(next, now).Delivery);
    }

    [Fact]
    public void PersistedBedtimeUsesLocalClockWithoutUtcOffset()
    {
        var state = ReminderEngine.Start(new ReminderSettings(), DateTime.SpecifyKind(Target, DateTimeKind.Local));
        Assert.Equal(DateTimeKind.Unspecified, RoundTrip(state).Plan!.Target.Kind);
    }
}
