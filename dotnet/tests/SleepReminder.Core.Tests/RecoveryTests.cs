using SleepReminder.Core;
using Xunit;

namespace SleepReminder.Core.Tests;

internal sealed class TestFolder : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("SleepReminder-");
    public string FilePath => Path.Combine(root.FullName, "settings.json");
    public JsonSettingsStore Store => new(FilePath);
    public void Dispose() => root.Delete(true);
}

public sealed class RecoveryTests
{
    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("")]
    [InlineData("""{"bedtime":"25:00"}""")]
    [InlineData("""{"history":null}""")]
    [InlineData("""{"history":[null]}""")]
    [InlineData("""{"plan":{"target":"2026-12-31T19:30:00"}}""")]
    [InlineData("""{"plan":{"target":"2026-12-31T23:00:00","snoozeUntil":"2026-12-31T22:10:00"}}""")]
    public void RecoveryPreservesExactOriginalBytesAndStartsPaused(string malformed)
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.FilePath, malformed);
        byte[] original = File.ReadAllBytes(folder.FilePath);
        var state = folder.Store.LoadOrRecover(out var backup);
        Assert.NotNull(backup);
        Assert.EndsWith(".bak", backup);
        Assert.Equal(original, File.ReadAllBytes(backup));
        Assert.False(state.Enabled);
        Assert.Null(state.Plan);
        Assert.False(folder.Store.LoadOrRecover(out var secondBackup).Enabled);
        Assert.Null(secondBackup);
    }

    [Fact]
    public void OlderSettingsRetainHistoryAndTimeWithoutBackup()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.FilePath,
            """{"bedtime":"00:05","enabled":true,"history":[{"at":"2026-12-30T23:59:00","action":"rest"}]}""");
        var old = folder.Store.LoadOrRecover(out var backup);
        Assert.Null(backup);
        Assert.False(old.UseWindowsNotifications);
        Assert.Null(old.WeekendBedtime);
        Assert.False(old.AdvanceReminder);
        Assert.True(old.PlaySound);
        var next = ReminderEngine.Start(old, new DateTime(2026, 12, 31, 23, 58, 0));
        Assert.Equal(new DateTime(2027, 1, 1, 0, 5, 0), next.Plan!.Target);
        folder.Store.Save(next);
        Assert.Equal(ReminderActions.Rest, Assert.Single(folder.Store.Load().History).Action);
    }

    [Fact]
    public void NotificationPreferenceSurvivesSchedulingAndRoundTrip()
    {
        using var folder = new TestFolder();
        var now = new DateTime(2026, 12, 31, 19, 0, 0);
        var original = ReminderEngine.Start(new ReminderSettings { UseWindowsNotifications = true }, now);
        var (updated, delivery) = ReminderEngine.Tick(original, original.Plan!.Target);
        Assert.NotNull(delivery);
        folder.Store.Save(ReminderEngine.Respond(updated, delivery, ReminderActions.Snooze, now.AddHours(4)));

        var reloaded = folder.Store.Load();
        Assert.True(reloaded.UseWindowsNotifications);
        Assert.NotNull(reloaded.Plan!.SnoozeUntil);
        Assert.Equal(ReminderActions.Snooze, Assert.Single(reloaded.History).Action);
    }

    [Fact]
    public void ReadFailuresDoNotSilentlyResetTheSettings()
    {
        using var folder = new TestFolder();
        Directory.CreateDirectory(folder.FilePath);
        Assert.Throws<UnauthorizedAccessException>(() => folder.Store.LoadOrRecover(out _));
        Assert.True(Directory.Exists(folder.FilePath));
    }
}
