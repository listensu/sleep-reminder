using SleepReminder.Core;

namespace SleepReminder.WinUI.Services;

// Windows selects the storage location. Serialization lives in the shared core.
public static class SettingsStore
{
    private static string? CustomFolder
    {
        get
        {
            var folder = Environment.GetEnvironmentVariable("SLEEP_REMINDER_DATA_DIR");
            return folder is { Length: > 0 } && Path.IsPathFullyQualified(folder) ? folder : null;
        }
    }

    internal static bool IsIsolated => CustomFolder is not null;

    internal static string Folder => CustomFolder
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SleepReminder");

    private static readonly JsonSettingsStore Store = new(Path.Combine(Folder, "settings.json"));

    public static ReminderSettings LoadOrRecover(out string? backupPath) =>
        Store.LoadOrRecover(out backupPath);
    public static void Save(ReminderSettings settings) => Store.Save(settings);
}
