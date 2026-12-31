namespace SleepReminder.WinUI.Services;

public static class StartupLog
{
    public static void Mark(string message)
    {
        try
        {
            string folder = SettingsStore.Folder;
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "startup.log"), $"{DateTime.Now:O} {message}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static void Write(Exception error)
    {
        try
        {
            string folder = SettingsStore.Folder;
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "startup.log"),
                $"{DateTime.Now:O}{Environment.NewLine}{error}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
