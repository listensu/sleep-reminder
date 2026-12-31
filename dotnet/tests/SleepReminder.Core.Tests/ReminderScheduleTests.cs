using SleepReminder.Core;
using Xunit;

namespace SleepReminder.Core.Tests;

public sealed class ReminderScheduleTests
{
    [Theory]
    [InlineData("14", "15", true)]
    [InlineData("0", "0", true)]
    [InlineData("23", "59", true)]
    [InlineData("24", "0", false)]
    [InlineData("14", "60", false)]
    [InlineData("x", "15", false)]
    public void ValidatesTimeParts(string hour, string minute, bool valid)
    {
        Assert.Equal(valid, ReminderSchedule.TryParse(hour, minute, out _));
    }

    [Fact]
    public void NextRollsOverAtBedtime()
    {
        DateTime now = new(2026, 12, 30, 23, 0, 0);
        Assert.Equal(new DateTime(2026, 12, 31, 23, 0, 0),
            ReminderSchedule.Next(now, new TimeOnly(23, 0)));
    }

    [Fact]
    public void NextUsesTodayBeforeBedtime()
    {
        DateTime now = new(2026, 12, 30, 20, 0, 0);
        Assert.Equal(new DateTime(2026, 12, 30, 23, 0, 0),
            ReminderSchedule.Next(now, new TimeOnly(23, 0)));
    }

    [Fact]
    public void SnoozeAndDeliveryRespectLimits()
    {
        DateTime now = new(2026, 12, 30, 23, 0, 0);
        Assert.Equal(now.AddMinutes(10), ReminderSchedule.Snooze(now));
        Assert.True(ReminderSchedule.ShouldDeliver(now.AddMinutes(30), now));
        Assert.False(ReminderSchedule.ShouldDeliver(now.AddMinutes(31), now));
        Assert.False(ReminderSchedule.ShouldDeliver(now.AddSeconds(-1), now));
    }
}
