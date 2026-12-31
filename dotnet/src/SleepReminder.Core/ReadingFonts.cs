namespace SleepReminder.Core;

public static class ReadingFonts
{
    public const string Auto = "auto";
    public const string PingFang = "PingFang SC";
    public const string MiSans = "MiSans";
    public const string Noto = "Noto Sans SC";
    public const string YaHei = "Microsoft YaHei UI";

    public static IReadOnlyList<string> Families { get; } =
        Array.AsReadOnly([PingFang, MiSans, Noto, YaHei]);

    public static string Normalize(string? preference) =>
        Families.FirstOrDefault(name => string.Equals(name, preference, StringComparison.OrdinalIgnoreCase))
        ?? Auto;

    // Keep the user's preference separate from the family available on this machine.
    public static string? Resolve(string? preference, IReadOnlySet<string> available)
    {
        var requested = Normalize(preference);
        return requested != Auto && available.Contains(requested)
            ? requested : Families.FirstOrDefault(available.Contains);
    }
}
