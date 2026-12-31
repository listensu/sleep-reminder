using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

namespace SleepReminder.WinUI.Services;

internal sealed class TrayIcon : IDisposable
{
    private const uint CallbackMessage = 0x8000 + 17;
    private const uint Add = 0, Delete = 2, SetFocus = 3, SetVersion = 4;
    private const uint LeftButtonUp = 0x0202, RightButtonUp = 0x0205, ContextMenu = 0x007B;
    private const uint SelectIcon = 0x0400, SelectIconWithKeyboard = 0x0401;
    private const uint OpenCommand = 1, PauseCommand = 2, ExitCommand = 3, JournalCommand = 4;

    private readonly nint hwnd;
    private readonly uint taskbarCreated;
    private readonly SubclassProc subclass;
    private readonly Action open;
    private readonly Action journal;
    private readonly Func<string?> pauseLabel;
    private readonly Action pause;
    private readonly Action exit;
    private bool attached;
    private bool version4;
    private bool hasIcon;

    internal TrayIcon(Window window, Action open, Action journal, Func<string?> pauseLabel, Action pause, Action exit)
    {
        this.open = open;
        this.journal = journal;
        this.pauseLabel = pauseLabel;
        this.pause = pause;
        this.exit = exit;
        hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
        subclass = OnMessage;
        attached = SetWindowSubclass(hwnd, subclass, 1, 0);
        EnsureIcon();
    }

    internal bool EnsureIcon()
    {
        if (!attached || hasIcon) return hasIcon;
        var icon = CreateData();
        icon.Flags = 0x01 | 0x02 | 0x04 | 0x80; // callback, icon, tooltip, standard tooltip in version 4
        icon.Callback = CallbackMessage;
        icon.Icon = LoadIconW(0, 32512); // shared application icon
        if (icon.Icon == 0) return false;
        icon.Tooltip = "早睡提醒";
        hasIcon = Shell_NotifyIconW(Add, ref icon);
        if (hasIcon)
        {
            icon.Version = 4;
            version4 = Shell_NotifyIconW(SetVersion, ref icon);
        }
        return hasIcon;
    }

    private NotifyIconData CreateData() => new()
    {
        Size = (uint)Marshal.SizeOf<NotifyIconData>(),
        Window = hwnd,
        Id = 1,
        Tooltip = "",
        Info = "",
        InfoTitle = ""
    };

    private nint OnMessage(nint window, uint message, nuint wParam, nint lParam, nuint subclassId, nuint data)
    {
        try
        {
            if (message == CallbackMessage)
            {
                uint action = (uint)lParam & 0xFFFF;
                if (action == SelectIcon || action == SelectIconWithKeyboard || (!version4 && action == LeftButtonUp))
                {
                    // The callback runs in the native window procedure. Close/activate after it returns.
                    Enqueue(open);
                }
                else if (action == ContextMenu || (!version4 && action == RightButtonUp))
                {
                    ShowMenu(wParam);
                }
                return 0;
            }
            if (taskbarCreated != 0 && message == taskbarCreated)
            {
                hasIcon = false;
                EnsureIcon();
            }
        }
        catch (Exception ex)
        {
            StartupLog.Write(ex);
        }
        return DefSubclassProc(window, message, wParam, lParam);
    }

    private static void Enqueue(Action action) =>
        Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().TryEnqueue(() => action());

    private void ShowMenu(nuint coordinates)
    {
        var menu = CreatePopupMenu();
        if (menu == 0) return;
        uint choice;
        try
        {
            AppendMenuW(menu, 0, OpenCommand, "打开早睡提醒");
            AppendMenuW(menu, 0, JournalCommand, "就寝记录");
            var label = pauseLabel();
            AppendMenuW(menu, label is null ? 1u : 0u, PauseCommand, label ?? "今晚暂停");
            AppendMenuW(menu, 0x0800, 0, null);
            AppendMenuW(menu, 0, ExitCommand, "退出程序");
            var point = new Point
            {
                X = unchecked((short)(coordinates & 0xFFFF)),
                Y = unchecked((short)((coordinates >> 16) & 0xFFFF))
            };
            if (!version4 || (point.X == -1 && point.Y == -1))
                GetCursorPos(out point);
            SetForegroundWindow(hwnd);
            choice = TrackPopupMenuEx(menu, 0x0100 | 0x0002, point.X, point.Y, hwnd, 0);
        }
        finally
        {
            DestroyMenu(menu);
        }
        PostMessageW(hwnd, 0, 0, 0); // lets the taskbar menu dismiss normally on the next interaction
        switch (choice)
        {
            case OpenCommand: Enqueue(open); break;
            case JournalCommand: Enqueue(journal); break;
            case PauseCommand: Enqueue(pause); break;
            case ExitCommand: Enqueue(exit); break;
            default:
                var icon = CreateData();
                Shell_NotifyIconW(SetFocus, ref icon);
                break;
        }
    }

    public void Dispose()
    {
        if (hasIcon)
        {
            var icon = CreateData();
            Shell_NotifyIconW(Delete, ref icon);
            hasIcon = false;
        }
        if (attached)
        {
            RemoveWindowSubclass(hwnd, subclass, 1);
            attached = false;
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        internal uint Size;
        internal nint Window;
        internal uint Id, Flags, Callback;
        internal nint Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        internal string Tooltip;
        internal uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        internal string Info;
        internal uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        internal string InfoTitle;
        internal uint InfoFlags;
        internal Guid Guid;
        internal nint BalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { internal int X, Y; }

    private delegate nint SubclassProc(nint hwnd, uint message, nuint wParam, nint lParam, nuint subclassId, nuint data);
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(nint hwnd, SubclassProc proc, nuint id, nuint data);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc proc, nuint id);
    [DllImport("comctl32.dll")] private static extern nint DefSubclassProc(nint hwnd, uint message, nuint wParam, nint lParam);
    [DllImport("shell32.dll", ExactSpelling = true)] private static extern bool Shell_NotifyIconW(uint operation, ref NotifyIconData data);
    [DllImport("user32.dll", ExactSpelling = true)] private static extern nint LoadIconW(nint instance, nint resource);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint RegisterWindowMessageW(string message);
    [DllImport("user32.dll")] private static extern nint CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool AppendMenuW(nint menu, uint flags, nuint id, string? caption);
    [DllImport("user32.dll")] private static extern bool DestroyMenu(nint menu);
    [DllImport("user32.dll")] private static extern uint TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint hwnd, nint parameter);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll", ExactSpelling = true)] private static extern bool PostMessageW(nint hwnd, uint message, nuint wParam, nint lParam);
}
