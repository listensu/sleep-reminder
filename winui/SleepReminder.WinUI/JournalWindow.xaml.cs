using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SleepReminder.Core;
using SleepReminder.WinUI.Services;

namespace SleepReminder.WinUI;

public sealed partial class JournalWindow : Window
{
    private readonly Func<ReminderSettings> readSettings;
    private readonly Func<ReminderSettings, bool> saveSettings;
    private bool updatingEditor;
    private bool closing;
    private DateOnly displayedToday;

    internal JournalWindow(Func<ReminderSettings> readSettings, Func<ReminderSettings, bool> saveSettings, FontFamily font)
    {
        InitializeComponent();
        this.readSettings = readSettings;
        this.saveSettings = saveSettings;
        Root.DataContext = font;
        var today = DateOnly.FromDateTime(DateTime.Now);
        NightPicker.MaxDate = new DateTimeOffset(today.AddDays(1).ToDateTime(TimeOnly.MinValue));
        NightPicker.DateChanged += (_, _) => LoadSelectedNight();
        Closed += (_, _) => closing = true;
        var suggested = BedtimeJournal.SuggestedDay(readSettings(), DateTime.Now);
        NightPicker.Date = new DateTimeOffset(suggested.ToDateTime(TimeOnly.MinValue));
        Refresh();
        WindowAppearance.Configure(this, Root, 640, 760);
    }

    internal void SetFont(FontFamily font) => Root.DataContext = font;

    internal void Refresh()
    {
        var settings = readSettings();
        displayedToday = DateOnly.FromDateTime(DateTime.Now);
        NightPicker.MaxDate = new DateTimeOffset(displayedToday.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var nights = BedtimeJournal.RecentNights(settings, displayedToday);
        int reported = nights.Count(n => n.ReportedAt.HasValue);
        SummaryText.Text = $"自报 {reported} / {nights.Count} 晚 · 正式提醒触发 {nights.Sum(n => n.TriggerCount)} 次 · 响应 {nights.Sum(n => n.ResponseCount)} 次";
        NightsList.ItemsSource = nights.Select(JournalRow.FromNight).ToArray();
        RemoveButton.IsEnabled = SelectedDay is { } day && settings.BedtimeEntries.Any(e => e.Day == day);
        ClearButton.IsEnabled = settings.History.Count != 0 || settings.ReminderTriggers.Count != 0 || settings.BedtimeEntries.Count != 0;
    }

    internal void RefreshIfDateChanged(DateOnly today)
    {
        if (today != displayedToday) Refresh();
    }

    private DateOnly? SelectedDay => NightPicker.Date is { } date ? DateOnly.FromDateTime(date.Date) : null;

    private void LoadSelectedNight()
    {
        if (updatingEditor) return;
        var existing = readSettings().BedtimeEntries.LastOrDefault(e => e.Day == SelectedDay);
        if (existing is null)
        {
            DayOffsetBox.SelectedIndex = 0;
            BedtimePicker.SelectedTime = null;
            EditorStatus.Text = "这一晚还没有自报就寝时间。";
        }
        else
        {
            PopulateActual(existing.Day, existing.ReportedAt);
            EditorStatus.Text = $"已记录 {existing.ReportedAt:MM-dd HH:mm}";
        }
        RemoveButton.IsEnabled = existing is not null;
    }

    private void PopulateActual(DateOnly day, DateTime actual)
    {
        updatingEditor = true;
        NightPicker.Date = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue));
        DayOffsetBox.SelectedIndex = (DateOnly.FromDateTime(actual).DayNumber - day.DayNumber) switch
        {
            1 => 1,
            -1 => 2,
            _ => 0
        };
        BedtimePicker.SelectedTime = actual.TimeOfDay;
        updatingEditor = false;
    }

    private void Now_Click(object sender, RoutedEventArgs e)
    {
        var now = DateTime.Now;
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute));
        PopulateActual(BedtimeJournal.SuggestedDay(readSettings(), now), now);
        Refresh();
        EditorStatus.Text = "已填入当前时间。点击保存即可记录。";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedDay is not { } day || BedtimePicker.SelectedTime is not { } time)
        {
            EditorStatus.Text = "请选择计划日期和实际就寝时间。";
            return;
        }
        int offset = DayOffsetBox.SelectedIndex switch { 1 => 1, 2 => -1, _ => 0 };
        var actual = day.AddDays(offset).ToDateTime(TimeOnly.FromTimeSpan(time));
        var now = DateTime.Now;
        if (actual > now)
        {
            EditorStatus.Text = "实际就寝时间不能晚于现在。请检查日期和时间。";
            return;
        }
        if (Save(BedtimeJournal.RecordBedtime(readSettings(), day, actual, now)))
            EditorStatus.Text = $"已保存 {actual:MM-dd HH:mm} 的就寝记录。";
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedDay is not { } day ||
            !await ConfirmAsync("删除该晚的自报记录？", $"将移除 {day:yyyy-MM-dd} 的实际就寝时间，保留该晚的提醒和响应。"))
            return;
        if (Save(BedtimeJournal.RemoveBedtime(readSettings(), day)))
        {
            LoadSelectedNight();
            EditorStatus.Text = "已删除该晚的自报就寝时间。";
        }
    }

    private async void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (!await ConfirmAsync("清空全部本地记录？",
                "将清空历次提醒触发、响应和自报就寝时间。当前提醒计划、暂停状态和偏好设置会保留。"))
            return;
        if (Save(BedtimeJournal.Clear(readSettings())))
        {
            LoadSelectedNight();
            EditorStatus.Text = "本地记录已清空。";
        }
    }

    private async Task<bool> ConfirmAsync(string title, string body)
    {
        if (closing) return false;
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot,
            Title = title,
            Content = body,
            PrimaryButtonText = "确认删除",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close
        };
        try { return await dialog.ShowAsync() == ContentDialogResult.Primary && !closing; }
        catch (InvalidOperationException) { return false; }
    }

    private bool Save(ReminderSettings updated)
    {
        if (!saveSettings(updated))
        {
            EditorStatus.Text = "未能保存记录，请检查本地设置文件的访问权限。";
            return false;
        }
        Refresh();
        return true;
    }

    private void Night_Click(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is JournalRow row)
            NightPicker.Date = new DateTimeOffset(row.Day.ToDateTime(TimeOnly.MinValue));
        LoadSelectedNight();
    }
}

public sealed class JournalRow
{
    public DateOnly Day { get; init; }
    public required string DateLabel { get; init; }
    public required string PlannedTime { get; init; }
    public required string ReportedTime { get; init; }
    public required string Difference { get; init; }
    public required string Triggers { get; init; }
    public required string Responses { get; init; }

    internal static JournalRow FromNight(NightSummary night) => new()
    {
        Day = night.Day,
        DateLabel = night.Day.ToString("MM-dd", CultureInfo.InvariantCulture),
        PlannedTime = night.PlannedAt.ToString("HH:mm", CultureInfo.InvariantCulture),
        ReportedTime = night.ReportedAt is { } actual ? ReportedLabel(night.Day, actual) : "—",
        Difference = night.DifferenceMinutes switch
        {
            null => "—", 0 => "准时",
            > 0 => $"晚 {night.DifferenceMinutes} 分",
            _ => $"早 {-night.DifferenceMinutes} 分"
        },
        Triggers = night.TriggerCount.ToString(CultureInfo.InvariantCulture),
        Responses = night.ResponseCount.ToString(CultureInfo.InvariantCulture)
    };

    private static string ReportedLabel(DateOnly day, DateTime actual)
    {
        var suffix = (DateOnly.FromDateTime(actual).DayNumber - day.DayNumber) switch
        {
            1 => "次日 ", -1 => "前日 ", _ => ""
        };
        return suffix + actual.ToString("HH:mm", CultureInfo.InvariantCulture);
    }
}
