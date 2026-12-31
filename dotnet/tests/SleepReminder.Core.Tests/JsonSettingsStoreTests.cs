using SleepReminder.Core;
using Xunit;

namespace SleepReminder.Core.Tests;

public sealed class JsonSettingsStoreTests
{
    [Fact]
    public void SavesAndLoadsSettings()
    {
        string directory = Path.Combine(Path.GetTempPath(), "SleepReminderTests", Guid.NewGuid().ToString());
        try
        {
            JsonSettingsStore store = new(Path.Combine(directory, "settings.json"));
            Assert.Equal("23:00", store.Load().Bedtime);
            ReminderSettings settings = new() { Bedtime = "22:30", Enabled = false };
            settings.History.Add(new ReminderResponse { At = "2026-12-30T22:30:00", Action = ReminderActions.Rest });
            store.Save(settings);
            ReminderSettings loaded = store.Load();
            Assert.Equal("22:30", loaded.Bedtime);
            Assert.False(loaded.Enabled);
            Assert.Equal(ReminderActions.Rest, Assert.Single(loaded.History).Action);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void RejectsInvalidSettings()
    {
        string directory = Path.Combine(Path.GetTempPath(), "SleepReminderTests", Guid.NewGuid().ToString());
        try
        {
            JsonSettingsStore store = new(Path.Combine(directory, "settings.json"));
            store.Save(new ReminderSettings { Bedtime = "25:00" });
            Assert.Throws<InvalidDataException>(() => store.Load());
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
