using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace SleepReminder.WinUI.Services;

internal static class WindowAppearance
{
    private const int UseImmersiveDarkMode = 20;

    internal static SizeInt32 Configure(Window window, FrameworkElement root, int width, int height)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        void ApplyTheme()
        {
            int dark = root.ActualTheme == ElementTheme.Dark ? 1 : 0;
            if (DwmSetWindowAttribute(hwnd, UseImmersiveDarkMode, ref dark, sizeof(int)) < 0
                && !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18985))
            {
                // Earlier Windows 10 builds used the previous attribute number.
                DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));
            }
        }

        ApplyTheme();
        root.Loaded += (_, _) =>
        {
            ApplyTheme();
            if (Environment.GetEnvironmentVariable("SLEEP_REMINDER_DISPLAY_DIAGNOSTICS") == "1")
            {
                var size = window.AppWindow.Size;
                var perMonitor = AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(hwnd), -4);
                StartupLog.Mark($"{window.GetType().Name} theme={root.ActualTheme} " +
                    $"dpi={GetDpiForWindow(hwnd)} scale={root.XamlRoot.RasterizationScale} " +
                    $"pixels={size.Width}x{size.Height} PerMonitorV2={perMonitor}");
            }
        };
        root.ActualThemeChanged += (_, _) => ApplyTheme();

        // AppWindow dimensions are pixels. WinUI scales the XAML content itself.
        var dpi = GetDpiForWindow(hwnd);
        var scale = dpi > 0 ? dpi / 96.0 : root.XamlRoot?.RasterizationScale ?? 1;
        var appWindow = window.AppWindow;
        var workArea = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var size = new SizeInt32(Math.Min((int)Math.Round(width * scale), workArea.Width),
            Math.Min((int)Math.Round(height * scale), workArea.Height));
        appWindow.Resize(size);
        var position = appWindow.Position;
        int x = Math.Clamp(position.X, workArea.X, workArea.X + workArea.Width - size.Width);
        int y = Math.Clamp(position.Y, workArea.Y, workArea.Y + workArea.Height - size.Height);
        if (x != position.X || y != position.Y) appWindow.Move(new PointInt32(x, y));
        return size;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);

    [DllImport("user32.dll")]
    private static extern nint GetWindowDpiAwarenessContext(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AreDpiAwarenessContextsEqual(nint first, nint second);
}
