using SleepReminder.Core;
using Xunit;

namespace SleepReminder.Core.Tests;

public sealed class BedtimeJournalTests
{
    private static readonly DateTime Goal = new(2027, 1, 1, 23, 45, 0);
    private static readonly DateOnly Night = DateOnly.FromDateTime(Goal);
    private static readonly ReminderDelivery Bedtime = new(Goal, ScheduledFor: Goal);

    [Fact]
    public void TestAndAdvanceStayOutOfTheJournalAndEachBedtimeIsCountedOnce()
    {
        var original = new ReminderSettings();
        var advance = new ReminderDelivery(Goal, ReminderStage.Advance, Goal.AddMinutes(-30));
        Assert.Same(original, BedtimeJournal.RecordTrigger(original, ReminderDelivery.Preview, Goal));
        Assert.Same(original, BedtimeJournal.RecordTrigger(original, advance, Goal.AddMinutes(-30)));

        var triggered = BedtimeJournal.RecordTrigger(original, Bedtime, Goal.AddSeconds(1));
        Assert.Same(triggered, BedtimeJournal.RecordTrigger(triggered, Bedtime, Goal.AddMinutes(2)));
        Assert.Empty(triggered.History);
        Assert.Equal(Goal, Assert.Single(triggered.ReminderTriggers).ScheduledFor);
    }

    [Fact]
    public void SnoozeAfterMidnightStillBelongsToOriginalPlan()
    {
        var bedtime = Goal.AddMinutes(13);
        var delivery = new ReminderDelivery(bedtime, ScheduledFor: bedtime);
        var triggered = BedtimeJournal.RecordTrigger(new ReminderSettings(), delivery, bedtime);
        var snoozed = ReminderEngine.Respond(triggered, delivery, ReminderActions.Snooze, bedtime);
        var snoozeDue = bedtime.AddMinutes(10);
        var second = BedtimeJournal.RecordTrigger(snoozed, delivery with { ScheduledFor = snoozeDue }, snoozeDue);
        var final = ReminderEngine.Respond(second, delivery, ReminderActions.Rest, snoozeDue);
        var nights = BedtimeJournal.RecentNights(final, Night.AddDays(1));

        Assert.Equal(0, nights[0].TriggerCount);
        Assert.Equal(0, nights[0].ResponseCount);
        Assert.Equal(2, nights[1].TriggerCount);
        Assert.Equal(2, nights[1].ResponseCount);
        Assert.All(final.History, response => Assert.Equal(bedtime, response.Target));
    }

    [Fact]
    public void LegacyResponsesAreReadableWithoutInventingTriggersOrReportedTimes()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.FilePath,
            """{"bedtime":"23:45","history":[{"at":"2027-01-01T23:46:00","action":"rest"}]}""");

        var settings = folder.Store.LoadOrRecover(out var backup);
        var night = BedtimeJournal.RecentNights(settings, Night)[0];
        Assert.Null(backup);
        Assert.Equal(1, night.ResponseCount);
        Assert.Equal(0, night.TriggerCount);
        Assert.Null(night.ReportedAt);
        Assert.Null(night.DifferenceMinutes);
    }

    [Fact]
    public void EditingACrossMidnightReportKeepsTheOriginalPlan()
    {
        var settings = BedtimeJournal.RecordTrigger(new ReminderSettings { Bedtime = "23:45" }, Bedtime, Goal);
        var actual = Goal.AddMinutes(35);
        var saved = BedtimeJournal.RecordBedtime(settings, Night, actual, actual.AddMinutes(1));
        var edited = BedtimeJournal.RecordBedtime(saved with { Bedtime = "22:00" }, Night, actual.AddMinutes(5),
            actual.AddMinutes(30));

        var entry = Assert.Single(edited.BedtimeEntries);
        Assert.Equal(Night, entry.Day);
        Assert.Equal(Goal, entry.PlannedAt);
        Assert.Equal(actual.AddMinutes(5), entry.ReportedAt);
        var rows = BedtimeJournal.RecentNights(edited, Night.AddDays(1));
        Assert.Equal(7, rows.Count);
        Assert.Equal(40, rows[1].DifferenceMinutes);
        Assert.Null(rows[0].ReportedAt);
    }

    [Fact]
    public void SuggestsNextPlanWhenRecordingBeforeMidnight()
    {
        var settings = new ReminderSettings { Bedtime = "22:45", WeekendBedtime = "00:15" };
        var actual = Goal.AddMinutes(10); // Friday 23:55, before the Saturday 00:15 target.
        var saturday = Night.AddDays(1);
        Assert.Equal(saturday, BedtimeJournal.SuggestedDay(settings, actual));
        var saved = BedtimeJournal.RecordBedtime(settings, saturday, actual, actual);
        var night = BedtimeJournal.RecentNights(saved, Night)[0];
        Assert.Equal(saturday, night.Day);
        Assert.Equal(-20, night.DifferenceMinutes);
    }

    [Fact]
    public void InvalidOrFutureReportIsRejected()
    {
        var settings = new ReminderSettings();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BedtimeJournal.RecordBedtime(settings, Night, Goal.AddMinutes(1), Goal));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BedtimeJournal.RecordBedtime(settings, Night, Goal.AddDays(-2), Goal));
    }

    [Fact]
    public void ClearingRecordDataLeavesCurrentScheduleAndPreferencesOnDisk()
    {
        using var folder = new TestFolder();
        var original = new ReminderSettings
        {
            Bedtime = "23:45", WeekendBedtime = "00:15", AdvanceReminder = true,
            UseWindowsNotifications = true, PlaySound = false, FontFamily = ReadingFonts.PingFang,
            Plan = new ReminderPlan(Goal, Skip: true)
        };
        var triggered = BedtimeJournal.RecordTrigger(original, Bedtime, Goal);
        var responded = ReminderEngine.Respond(triggered, Bedtime, ReminderActions.Dismiss, Goal);
        var recorded = BedtimeJournal.RecordBedtime(responded, Night, Goal, Goal);
        folder.Store.Save(recorded);
        var stored = folder.Store.Load();
        Assert.Single(stored.History);
        Assert.Single(stored.ReminderTriggers);
        Assert.Single(stored.BedtimeEntries);

        var singleRemoved = BedtimeJournal.RemoveBedtime(stored, Night);
        Assert.Empty(singleRemoved.BedtimeEntries);
        Assert.Single(singleRemoved.History);
        Assert.Single(singleRemoved.ReminderTriggers);

        folder.Store.Save(BedtimeJournal.Clear(stored));
        var cleared = folder.Store.Load();
        Assert.Empty(cleared.History);
        Assert.Empty(cleared.ReminderTriggers);
        Assert.Empty(cleared.BedtimeEntries);
        Assert.Equal(original.Plan, cleared.Plan);
        Assert.Equal(original.WeekendBedtime, cleared.WeekendBedtime);
        Assert.True(cleared.AdvanceReminder);
        Assert.True(cleared.UseWindowsNotifications);
        Assert.False(cleared.PlaySound);
        Assert.Equal(ReadingFonts.PingFang, cleared.FontFamily);
    }
}
