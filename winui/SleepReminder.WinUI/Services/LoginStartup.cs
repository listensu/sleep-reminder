using Microsoft.Win32;

namespace SleepReminder.WinUI.Services;

internal static class LoginStartup
{
    internal const string BackgroundArgument = "--background";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "SleepReminder";

    // Test profiles are independent of the Windows login entry for the real app.
    internal static bool CanConfigure => !SettingsStore.IsIsolated;

    internal static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) is string { Length: > 0 };
    }

    internal static void SetEnabled(bool enabled)
    {
        if (!CanConfigure) return;
        if (!enabled)
        {
            using var existing = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            existing?.DeleteValue(ValueName, throwOnMissingValue: false);
            return;
        }

        var executable = Environment.ProcessPath
            ?? throw new IOException("找不到早睡提醒的程序路径。");
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.SetValue(ValueName, $"\"{executable}\" {BackgroundArgument}", RegistryValueKind.String);
    }
}
