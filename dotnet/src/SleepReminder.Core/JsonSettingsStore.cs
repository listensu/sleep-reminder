using System.Globalization;
using System.Text.Json;

namespace SleepReminder.Core;

public sealed class JsonSettingsStore(string filePath)
{
    public ReminderSettings Load()
    {
        string json;
        try { json = File.ReadAllText(filePath); }
        catch (FileNotFoundException) { return new(); }
        catch (DirectoryNotFoundException) { return new(); }
        ReminderSettings settings = JsonSerializer.Deserialize<ReminderSettings>(json)
            ?? throw new InvalidDataException("Settings file is empty.");
        if (!TimeOnly.TryParseExact(settings.Bedtime, "HH:mm", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out _) ||
            (settings.WeekendBedtime is { } weekend && !TimeOnly.TryParseExact(weekend, "HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) || settings.History is null ||
            settings.History.Any(item => item is null) ||
            settings.ReminderTriggers is null || settings.ReminderTriggers.Any(item => item is null) ||
            settings.BedtimeEntries is null || settings.BedtimeEntries.Any(item => item is null))
            throw new InvalidDataException("Settings file has an invalid format.");
        if (settings.Plan is { } plan && (plan.Target == default ||
            plan.Target != ReminderSchedule.BedtimeOn(plan.Target, settings) ||
            plan.SnoozeUntil is { } snooze && snooze <= plan.Target))
            throw new InvalidDataException("Invalid reminder plan.");
        return settings;
    }

    public ReminderSettings LoadOrRecover(out string? backupPath)
    {
        backupPath = null;
        try { return Load(); }
        catch (Exception ex) when (ex is InvalidDataException or JsonException)
        {
            // Never allow a later save to replace an unreadable original without a backup.
            string backup = $"{filePath}.{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.bak";
            File.Copy(filePath, backup);
            backupPath = backup;
            var recovered = new ReminderSettings { Enabled = false };
            Save(recovered);
            return recovered;
        }
    }

    public void Save(ReminderSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);
        string temporary = $"{filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings,
                new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, filePath, true);
        }
        finally { File.Delete(temporary); }
    }
}
