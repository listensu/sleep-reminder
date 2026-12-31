using System.Text.Json.Serialization;

namespace SleepReminder.Core;

public sealed record ReminderSettings
{
    [JsonPropertyName("bedtime")]
    public string Bedtime { get; set; } = "23:00";

    [JsonPropertyName("weekendBedtime")]
    public string? WeekendBedtime { get; init; }

    [JsonPropertyName("advanceReminder")]
    public bool AdvanceReminder { get; init; }

    [JsonPropertyName("playSound")]
    public bool PlaySound { get; init; } = true;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("fontFamily")]
    public string FontFamily { get; init; } = ReadingFonts.Auto;

    [JsonPropertyName("useWindowsNotifications")]
    public bool UseWindowsNotifications { get; init; }

    [JsonPropertyName("history")]
    public List<ReminderResponse> History { get; set; } = [];

    [JsonPropertyName("reminderTriggers")]
    public List<ReminderTrigger> ReminderTriggers { get; init; } = [];

    [JsonPropertyName("bedtimeEntries")]
    public List<BedtimeEntry> BedtimeEntries { get; init; } = [];

    [JsonPropertyName("plan")]
    public ReminderPlan? Plan { get; init; }
}

// The original local bedtime stays attached to a snooze even across midnight.
public sealed record ReminderPlan(
    [property: JsonPropertyName("target")] DateTime Target,
    [property: JsonPropertyName("snoozeUntil")] DateTime? SnoozeUntil = null,
    [property: JsonPropertyName("skip")] bool Skip = false,
    [property: JsonPropertyName("advanceHandled")] bool AdvanceHandled = false)
{
    [JsonIgnore]
    public DateTime Due => SnoozeUntil ?? Target;
}

public sealed class ReminderResponse
{
    [JsonPropertyName("at")]
    public string At { get; set; } = "";

    [JsonPropertyName("action")]
    public string Action { get; set; } = "";

    [JsonPropertyName("target")]
    public DateTime? Target { get; init; }
}

public static class ReminderActions
{
    public const string Rest = "rest";
    public const string Snooze = "snooze";
    public const string Dismiss = "dismiss";
    public const string SkipTonight = "skip-tonight";
}
