using SleepReminder.Core;
using Xunit;

namespace SleepReminder.Core.Tests;

public sealed class ReadingFontsTests
{
    [Theory]
    [InlineData(ReadingFonts.Auto, ReadingFonts.PingFang)]
    [InlineData(null, ReadingFonts.PingFang)]
    [InlineData("unknown", ReadingFonts.PingFang)]
    [InlineData("misans", ReadingFonts.MiSans)]
    [InlineData(ReadingFonts.Noto, ReadingFonts.Noto)]
    [InlineData(ReadingFonts.YaHei, ReadingFonts.YaHei)]
    public void InstalledPreferencesOverrideAutoOrder(string? preference, string expected)
    {
        var available = ReadingFonts.Families.ToHashSet();
        Assert.Equal(expected, ReadingFonts.Resolve(preference, available));
    }

    [Fact]
    public void MissingFamiliesFallBackInOrderAndRecoverWhenInstalled()
    {
        var available = ReadingFonts.Families.ToHashSet();
        foreach (var family in ReadingFonts.Families)
        {
            Assert.Equal(family, ReadingFonts.Resolve(ReadingFonts.Auto, available));
            Assert.Equal(family, ReadingFonts.Resolve(ReadingFonts.PingFang, available));
            available.Remove(family);
        }
        Assert.Null(ReadingFonts.Resolve(ReadingFonts.Auto, available));
        available.Add(ReadingFonts.PingFang);
        Assert.Equal(ReadingFonts.PingFang, ReadingFonts.Resolve(ReadingFonts.Auto, available));
    }

    [Fact]
    public void OldFileDefaultsToAutoAndFontChangePreservesHistoryAndSkip()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.FilePath,
            """{"bedtime":"22:10","enabled":true,"history":[{"action":"rest"}]}""");
        var now = new DateTime(2026, 12, 30, 21, 0, 0);
        var old = ReminderEngine.ToggleSkip(ReminderEngine.Start(folder.Store.Load(), now));
        Assert.Equal(ReadingFonts.Auto, old.FontFamily);
        var updated = ReminderEngine.Configure(old, new TimeOnly(22, 10), true, now)
            with { FontFamily = ReadingFonts.Noto };
        folder.Store.Save(updated);
        var reloaded = ReminderEngine.Start(folder.Store.Load(), now.AddMinutes(1));
        Assert.Equal(ReadingFonts.Noto, reloaded.FontFamily);
        Assert.Equal(old.Plan, reloaded.Plan);
        Assert.True(reloaded.Plan!.Skip);
        Assert.Equal("rest", Assert.Single(reloaded.History).Action);
    }

    [Fact]
    public void FontPreferenceSurvivesSnoozingAndRestartEvenIfMissing()
    {
        using var folder = new TestFolder();
        var now = new DateTime(2026, 12, 30, 23, 0, 0);
        var state = new ReminderSettings { FontFamily = ReadingFonts.PingFang };
        var (next, delivery) = ReminderEngine.Tick(ReminderEngine.Start(state, now.AddMinutes(-1)), now);
        var snoozed = ReminderEngine.Respond(next, delivery!, ReminderActions.Snooze, now);
        folder.Store.Save(snoozed);
        var restored = ReminderEngine.Start(folder.Store.Load(), now.AddMinutes(1));
        Assert.Equal(ReadingFonts.MiSans,
            ReadingFonts.Resolve(restored.FontFamily, new HashSet<string> { ReadingFonts.MiSans }));
        Assert.Equal(ReadingFonts.PingFang, restored.FontFamily);
        Assert.Equal(now.AddMinutes(10), restored.Plan!.Due);
    }
}
