using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SleepReminder.Core;
using SleepReminder.WinUI.Services;

namespace SleepReminder.WinUI;

public sealed partial class MainWindow : Window
{
    private readonly DispatcherQueueTimer timer;
    private readonly FontCatalog fonts = new();
    private readonly TrayIcon tray;
    private readonly WindowsNotifications notifications;
    private ReminderSettings settings = new() { Enabled = false };
    private ReminderWindow? reminderWindow;
    private JournalWindow? journalWindow;
    private PendingNotification? pendingNotification;
    private bool exiting;
    private bool changingLoginStartup;
    private readonly DateTime startedAt = DateTime.Now;

    private sealed record PendingNotification(uint Id, string Token, DateTimeOffset ExpiresAt, ReminderDelivery Delivery);

    public MainWindow()
    {
        InitializeComponent();
        for (int hour = 0; hour < 24; hour++)
        {
            HourBox.Items.Add(hour.ToString("00"));
            WeekendHourBox.Items.Add(hour.ToString("00"));
        }
        for (int minute = 0; minute < 60; minute++)
        {
            MinuteBox.Items.Add(minute.ToString("00"));
            WeekendMinuteBox.Items.Add(minute.ToString("00"));
        }

        try
        {
            var loaded = SettingsStore.LoadOrRecover(out string? backup);
            settings = ReminderEngine.Start(loaded, startedAt);
            if (backup is not null)
                Feedback($"原设置损坏，提醒已暂停。请重新设置并保存。原文件已备份至 {backup}");
            if (loaded.Plan != settings.Plan) SaveToDisk(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A read or backup failure must never be followed by a write of defaults.
            SaveButton.IsEnabled = false;
            Feedback($"无法安全读取或备份设置，已暂停并禁止覆盖。请检查权限后重启。{ex.Message}");
        }

        var weekday = TimeOnly.ParseExact(settings.Bedtime, "HH:mm", CultureInfo.InvariantCulture);
        var weekend = settings.WeekendBedtime is { } weekendText
            ? TimeOnly.ParseExact(weekendText, "HH:mm", CultureInfo.InvariantCulture) : weekday;
        SetTimeInputs(HourBox, MinuteBox, weekday);
        SetTimeInputs(WeekendHourBox, WeekendMinuteBox, weekend);
        WeekendModeBox.IsChecked = settings.WeekendBedtime is not null;
        bool userSetWeekend = WeekendModeBox.IsChecked == true;
        WeekendModeBox.Checked += (_, _) =>
        {
            if (!userSetWeekend && ReminderSchedule.TryParse(HourBox.Text, MinuteBox.Text, out var time))
                SetTimeInputs(WeekendHourBox, WeekendMinuteBox, time);
            userSetWeekend = true;
            UpdateWeekendControls();
        };
        WeekendModeBox.Unchecked += (_, _) => UpdateWeekendControls();
        UpdateWeekendControls();
        EnabledSwitch.IsOn = settings.Enabled;
        AdvanceReminderBox.IsChecked = settings.AdvanceReminder;
        SoundBox.IsChecked = settings.PlaySound;
        WindowsNotificationsBox.IsChecked = settings.UseWindowsNotifications;
        InitializeLoginStartup();
        InitializeFonts();
        notifications = new WindowsNotifications(DispatcherQueue, NotificationInvoked);
        tray = new TrayIcon(this, BringToFront, ShowJournal, GetPauseLabel, ToggleTonightPause, ExitApp);
        if (!tray.EnsureIcon()) TrayHint.Text = "系统托盘暂不可用。请最小化窗口以继续提醒。";
        RefreshStatus();
        timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += (_, _) => CheckDue(DateTime.Now);
        timer.Start();
        AppWindow.Closing += (_, args) =>
        {
            if (exiting || !tray.EnsureIcon()) return;
            args.Cancel = true;
            AppWindow.Hide();
            Trace("Tray background: hidden");
        };
        Closed += (_, _) =>
        {
            timer.Stop();
            CloseReminder();
            journalWindow?.Close();
            tray.Dispose();
            notifications.Dispose();
        };
        WindowAppearance.Configure(this, Root, 600, 810);
    }

    private void InitializeLoginStartup()
    {
        if (!LoginStartup.CanConfigure)
        {
            LoginStartBox.IsEnabled = false;
            return;
        }

        try { LoginStartBox.IsChecked = LoginStartup.IsEnabled(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            LoginStartBox.IsEnabled = false;
            Feedback($"无法读取登录启动项。{ex.Message}");
            return;
        }
        LoginStartBox.Checked += (_, _) => SetLoginStartup(true);
        LoginStartBox.Unchecked += (_, _) => SetLoginStartup(false);
    }

    private void SetLoginStartup(bool enable)
    {
        if (changingLoginStartup) return;
        try
        {
            LoginStartup.SetEnabled(enable);
            Feedback("");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            changingLoginStartup = true;
            LoginStartBox.IsChecked = !enable;
            changingLoginStartup = false;
            Feedback($"无法变更登录启动项。{ex.Message}");
        }
    }

    internal void ShowAtStartup(bool background)
    {
        if (background && tray.EnsureIcon())
        {
            Trace("Tray background: login");
            return;
        }
        BringToFront();
    }

    private static void Trace(string message)
    {
        if (Environment.GetEnvironmentVariable("SLEEP_REMINDER_DISPLAY_DIAGNOSTICS") == "1")
            StartupLog.Mark(message);
    }

    private string SelectedFont => (FontBox.SelectedItem as ComboBoxItem)?.Tag as string ?? ReadingFonts.Auto;

    private void InitializeFonts()
    {
        var saved = ReadingFonts.Normalize(settings.FontFamily);
        foreach (var key in ReadingFonts.Families.Prepend(ReadingFonts.Auto))
        {
            bool installed = key == ReadingFonts.Auto || fonts.Has(key);
            var item = new ComboBoxItem
            {
                Tag = key,
                Content = FontCatalog.Label(key) + (installed ? "" : "（未安装）"),
                FontFamily = fonts.Family(key),
                IsEnabled = installed
            };
            FontBox.Items.Add(item);
            if (key == saved) FontBox.SelectedItem = item;
        }
        FontBox.SelectionChanged += (_, _) => PreviewFont();
        PreviewFont();
    }

    private void PreviewFont()
    {
        var choice = SelectedFont;
        var family = fonts.Family(choice);
        Root.DataContext = family;
        journalWindow?.SetFont(family);
        bool pending = choice != ReadingFonts.Normalize(settings.FontFamily);
        var effective = fonts.Effective(choice);
        var name = effective is null ? "系统默认字体" : FontCatalog.Label(effective);
        var preferred = choice == ReadingFonts.Auto ? ReadingFonts.PingFang : choice;
        var missing = fonts.Has(preferred) ? "" : $"未安装{FontCatalog.Label(preferred)}，";
        FontHint.Text = pending
            ? $"{missing}正在预览 {name}，保存后生效。"
            : $"{missing}当前使用 {name}。";
        if (reminderWindow is { } open && (open.Delivery.IsPreview || !pending))
            open.SetFont(family);
    }

    private void Feedback(string message)
    {
        FeedbackText.Text = message;
        FeedbackText.Visibility = message.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    internal void BringToFront()
    {
        if (exiting) return;
        if (!AppWindow.IsVisible) AppWindow.Show();
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
            presenter.Restore();
        Activate();
        reminderWindow?.Activate();
    }

    private static void SetTimeInputs(ComboBox hours, ComboBox minutes, TimeOnly bedtime)
    {
        hours.SelectedIndex = bedtime.Hour;
        minutes.SelectedIndex = bedtime.Minute;
        hours.Text = bedtime.Hour.ToString("00");
        minutes.Text = bedtime.Minute.ToString("00");
    }

    private void UpdateWeekendControls()
    {
        bool enabled = WeekendModeBox.IsChecked == true;
        BedtimeLabel.Text = enabled ? "工作日就寝时间" : "每日就寝时间";
        WeekendTimeRow.Visibility = WeekendHint.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshStatus()
    {
        var plan = settings.Plan;
        SkipButton.IsEnabled = GetPauseLabel() is not null;
        SkipButton.Content = plan?.Skip == true ? "撤销暂停" : "今晚暂停";
        StatusText.Text = plan switch
        {
            null => "每日提醒已暂停",
            { Skip: true } => $"已跳过 {plan.Due:MM-dd HH:mm}，下次就寝 {ReminderSchedule.Next(plan.Target, settings):MM-dd HH:mm}",
            { SnoozeUntil: not null } => $"已延后，下次提醒 {plan.Due:MM-dd HH:mm:ss}",
            _ when ReminderSchedule.AdvanceAt(settings) is { } advance =>
                $"预提醒 {advance:MM-dd HH:mm} · 就寝提醒 {plan.Target:MM-dd HH:mm}",
            _ => $"下次提醒 {plan.Due:MM-dd HH:mm}"
        };
    }

    private bool HasActiveReminder => ActiveStage is not null;

    private ReminderStage? ActiveStage => reminderWindow?.Delivery is { IsPreview: false } active
        ? active.Stage : pendingNotification is { } pending && !pending.Delivery.IsPreview &&
            DateTimeOffset.Now <= pending.ExpiresAt ? pending.Delivery.Stage : null;

    private string? GetPauseLabel() => settings.Plan is { } plan && ActiveStage != ReminderStage.Bedtime
        ? (plan.Skip ? "撤销今晚暂停" : "今晚暂停")
        : null;

    private bool SaveToDisk(ReminderSettings candidate)
    {
        try
        {
            SettingsStore.Save(candidate);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback($"保存失败，重启后可能丢失本次更改。{ex.Message}");
            return false;
        }
    }

    private void Journal_Click(object sender, RoutedEventArgs e) => ShowJournal();

    internal void ShowJournal()
    {
        if (exiting) return;
        if (journalWindow is null)
        {
            journalWindow = new JournalWindow(() => settings, SaveJournalSettings, fonts.Family(SelectedFont));
            journalWindow.Closed += (_, _) => journalWindow = null;
        }
        journalWindow.Refresh();
        journalWindow.Activate();
    }

    private bool SaveJournalSettings(ReminderSettings updated)
    {
        if (!SaveButton.IsEnabled || !SaveToDisk(updated)) return false;
        settings = updated;
        return true;
    }

    private void TrackReminderTrigger(ReminderDelivery delivery)
    {
        var updated = BedtimeJournal.RecordTrigger(settings, delivery, DateTime.Now);
        if (ReferenceEquals(settings, updated)) return;
        settings = updated;
        SaveToDisk(settings);
        journalWindow?.Refresh();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!ReminderSchedule.TryParse(HourBox.Text, MinuteBox.Text, out TimeOnly bedtime))
        {
            Feedback("请检查每日或工作日时间。小时应为 0–23，分钟应为 0–59。");
            return;
        }
        TimeOnly? weekend = null;
        if (WeekendModeBox.IsChecked == true)
        {
            if (!ReminderSchedule.TryParse(WeekendHourBox.Text, WeekendMinuteBox.Text, out var weekendTime))
            {
                Feedback("请检查周末时间。小时应为 0–23，分钟应为 0–59。");
                return;
            }
            weekend = weekendTime;
        }
        var updated = ReminderEngine.Configure(settings, bedtime, weekend, EnabledSwitch.IsOn,
            AdvanceReminderBox.IsChecked == true, DateTime.Now) with
        {
            FontFamily = SelectedFont,
            UseWindowsNotifications = WindowsNotificationsBox.IsChecked == true,
            PlaySound = SoundBox.IsChecked == true
        };
        if (!SaveToDisk(updated)) return;
        if (settings.Bedtime != updated.Bedtime || settings.WeekendBedtime != updated.WeekendBedtime ||
            settings.Enabled != updated.Enabled || (settings.AdvanceReminder && !updated.AdvanceReminder && ActiveStage == ReminderStage.Advance))
            CloseReminder();
        settings = updated;
        SetTimeInputs(HourBox, MinuteBox, bedtime);
        if (weekend.HasValue) SetTimeInputs(WeekendHourBox, WeekendMinuteBox, weekend.Value);
        PreviewFont();
        Feedback("");
        RefreshStatus();
    }

    private void Skip_Click(object sender, RoutedEventArgs e) => ToggleTonightPause();

    private void ToggleTonightPause()
    {
        var displayed = settings.Plan;
        CheckDue(DateTime.Now);
        if (displayed is null || displayed.Target != settings.Plan?.Target || ActiveStage == ReminderStage.Bedtime) return;
        var updated = ReminderEngine.ToggleSkip(settings);
        if (!SaveToDisk(updated)) return;
        settings = updated;
        if (settings.Plan?.Skip == true && ActiveStage == ReminderStage.Advance) CloseReminder();
        Feedback("");
        RefreshStatus();
    }

    private void CheckDue(DateTime now)
    {
        if (exiting) return;
        journalWindow?.RefreshIfDateChanged(DateOnly.FromDateTime(now));
        if (pendingNotification is { } pending && DateTimeOffset.Now > pending.ExpiresAt)
        {
            _ = ForgetNotification();
            RefreshStatus();
        }
        var (next, delivery) = ReminderEngine.Tick(settings, now);
        if (ReferenceEquals(settings, next)) return;
        settings = next;
        SaveToDisk(settings);
        if (delivery is not null)
        {
            DateTime? missed = delivery.Stage == ReminderStage.Bedtime && delivery.ScheduledFor <= startedAt
                ? delivery.ScheduledFor : null;
            Deliver(delivery, missed, settings.UseWindowsNotifications);
        }
        RefreshStatus();
    }

    private void Test_Click(object sender, RoutedEventArgs e)
    {
        if (reminderWindow is { Delivery.IsPreview: false } active) active.Activate();
        else if (HasActiveReminder) Feedback("正式提醒已发送，请在 Windows 通知中心处理。");
        else Deliver(ReminderDelivery.Preview, null, WindowsNotificationsBox.IsChecked == true);
    }

    private void Deliver(ReminderDelivery delivery, DateTime? missedDue, bool useNotifications)
    {
        CloseReminder();
        if (useNotifications && missedDue is null)
        {
            string token = Guid.NewGuid().ToString("N");
            var expiresAt = delivery.Stage == ReminderStage.Advance && delivery.Target is { } bedtime
                ? new DateTimeOffset(bedtime) : DateTimeOffset.Now.AddMinutes(delivery.IsPreview ? 5 : 30);
            if (notifications.TryShow(delivery, token, expiresAt, ShouldPlaySound(delivery)) is { } id)
            {
                pendingNotification = new PendingNotification(id, token, expiresAt, delivery);
                TrackReminderTrigger(delivery);
                Trace($"System notification submitted: id={id} preview={delivery.IsPreview} stage={delivery.Stage}");
                if (delivery.IsPreview)
                    Feedback("测试通知已发送，可在 Windows 通知中心查看。");
                return;
            }
            Trace("System notification unavailable; using reminder window.");
            Feedback("Windows 系统通知不可用，已改用弹窗。请检查系统通知设置。");
        }
        ShowPopup(delivery, missedDue);
    }

    private void NotificationInvoked(string token, string action)
    {
        if (exiting || pendingNotification is not { } pending || pending.Token != token ||
            DateTimeOffset.Now > pending.ExpiresAt) return;
        Trace($"System notification response: {action}, preview={pending.Delivery.IsPreview}");
        if (action == WindowsNotifications.Open)
        {
            _ = ForgetNotification();
            ShowPopup(pending.Delivery, playSound: false);
        }
        else if (action is ReminderActions.Rest or ReminderActions.Snooze or ReminderActions.Dismiss or ReminderActions.SkipTonight)
        {
            _ = ForgetNotification();
            Respond(pending.Delivery, action);
        }
        RefreshStatus();
    }

    private void Respond(ReminderDelivery delivery, string action)
    {
        var updated = ReminderEngine.Respond(settings, delivery, action, DateTime.Now);
        if (!ReferenceEquals(updated, settings))
        {
            settings = updated;
            SaveToDisk(settings);
            journalWindow?.Refresh();
        }
    }

    private Task ForgetNotification()
    {
        if (pendingNotification is not { } previous) return Task.CompletedTask;
        pendingNotification = null;
        return notifications.RemoveAsync(previous.Id);
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => ExitApp();

    internal async void ExitApp()
    {
        if (exiting) return;
        exiting = true;
        try { await ForgetNotification().WaitAsync(TimeSpan.FromSeconds(2)); }
        catch (TimeoutException) { }
        Close();
    }

    private void CloseReminder()
    {
        _ = ForgetNotification();
        var window = reminderWindow;
        reminderWindow = null;
        window?.Close();
    }

    private bool ShouldPlaySound(ReminderDelivery delivery) =>
        delivery.IsPreview ? SoundBox.IsChecked == true : settings.PlaySound;

    private void ShowPopup(ReminderDelivery delivery, DateTime? missedDue = null, bool playSound = true)
    {
        try
        {
            var window = new ReminderWindow(delivery, missedDue, ShouldPlaySound(delivery));
            window.SetFont(fonts.Family(delivery.IsPreview ? SelectedFont : settings.FontFamily));
            reminderWindow = window;
            window.MissedReminderAccepted += () => TrackReminderTrigger(delivery);
            window.Responded += action =>
            {
                if (!ReferenceEquals(reminderWindow, window)) return;
                reminderWindow = null;
                Respond(delivery, action);
                RefreshStatus();
            };
            window.ShowReminder(playSound);
            if (!missedDue.HasValue) TrackReminderTrigger(delivery);
            Trace($"Reminder window displayed: preview={delivery.IsPreview} stage={delivery.Stage}");
            RefreshStatus();
        }
        catch (Exception ex)
        {
            CloseReminder();
            StartupLog.Write(ex);
            Feedback($"提醒窗口打开失败。{ex.Message}");
        }
    }
}
