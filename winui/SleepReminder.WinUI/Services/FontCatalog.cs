using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media;
using SleepReminder.Core;

namespace SleepReminder.WinUI.Services;

internal sealed class FontCatalog
{
    private readonly Dictionary<string, string> installed = new();
    private readonly HashSet<string> available;

    public FontCatalog()
    {
        // Probe the Windows font collection, including fonts installed for this user.
        var dc = GetDC(0);
        if (dc != 0)
        {
            try
            {
                Find(dc, ReadingFonts.PingFang, "苹方-简", "苹方 简", "蘋方-簡");
                Find(dc, ReadingFonts.MiSans);
                Find(dc, ReadingFonts.Noto);
                Find(dc, ReadingFonts.YaHei, "微软雅黑 UI");
            }
            finally { ReleaseDC(0, dc); }
        }
        available = installed.Keys.ToHashSet();
    }

    public static string Label(string key) => key switch
    {
        ReadingFonts.Auto => "自动（优先苹方）",
        ReadingFonts.PingFang => "苹方 SC",
        ReadingFonts.YaHei => "微软雅黑 UI",
        _ => key
    };

    public bool Has(string key) => available.Contains(key);
    public string? Effective(string preference) => ReadingFonts.Resolve(preference, available);

    public FontFamily Family(string preference) => Effective(preference) is { } key
        ? new FontFamily(installed[key]) : FontFamily.XamlAutoFontFamily;

    private void Find(nint dc, string key, params string[] aliases)
    {
        foreach (string name in aliases.Prepend(key))
        {
            bool found = false;
            EnumFontFamiliesW(dc, name, (_, _, _, _) => { found = true; return 0; }, 0);
            if (!found) continue;
            installed.Add(key, name);
            break;
        }
    }

    private delegate int FontCallback(nint font, nint metrics, uint type, nint data);

    [DllImport("user32.dll")]
    private static extern nint GetDC(nint window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint window, nint dc);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int EnumFontFamiliesW(nint dc, string family, FontCallback callback, nint data);
}
