using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using SleepReminder.Core;
using SleepReminder.WinUI.Services;

namespace SleepReminder.WinUI;

public sealed partial class ReminderWindow : Window
{
    private string action = ReminderActions.Dismiss;
    private readonly bool soundEnabled;

    public event Action<string>? Responded;
    internal event Action? MissedReminderAccepted;

    public ReminderDelivery Delivery { get; }

    public ReminderWindow(ReminderDelivery delivery, DateTime? missedDue, bool soundEnabled)
    {
        InitializeComponent();
        Delivery = delivery;
        this.soundEnabled = soundEnabled;
        if (delivery.IsPreview)
        {
            Title = Heading.Text = "测试提醒";
            Description.Text = "仅预览效果。任何选择都不会修改计划或写入记录。";
        }
        else if (delivery.Stage == ReminderStage.Advance)
        {
            Title = Heading.Text = "睡前预提醒";
            Description.Text = $"计划在 {delivery.Target:MM-dd HH:mm} 就寝，可以开始准备休息了。";
            Actions.Visibility = Visibility.Collapsed;
            AdvanceActions.Visibility = Visibility.Visible;
        }
        else if (missedDue.HasValue)
        {
            Heading.Text = "错过了提醒";
            Description.Text = $"程序关闭期间错过了 {missedDue:HH:mm} 的提醒。现在补发吗？";
            Actions.Visibility = Visibility.Collapsed;
            MissedActions.Visibility = Visibility.Visible;
        }
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsAlwaysOnTop = true;
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
        }
        var size = WindowAppearance.Configure(this, Root, 460, 254);
        DisplayArea area = DisplayArea.Primary;
        RectInt32 bounds = area.WorkArea;
        AppWindow.Move(new PointInt32(bounds.X + (bounds.Width - size.Width) / 2,
            bounds.Y + (bounds.Height - size.Height) / 2));
        Closed += (_, _) => Responded?.Invoke(action);
    }

    internal void SetFont(FontFamily family) => Root.DataContext = family;

    public void ShowReminder(bool playSound)
    {
        Activate();
        if (soundEnabled && playSound && MissedActions.Visibility != Visibility.Visible) MessageBeep(0x00000040);
    }

    private void Deliver_Click(object sender, RoutedEventArgs e)
    {
        Heading.Text = "该准备睡觉了";
        Description.Text = "放下手头的事，准备休息吧。";
        MissedActions.Visibility = Visibility.Collapsed;
        Actions.Visibility = Visibility.Visible;
        if (soundEnabled) MessageBeep(0x00000040);
        MissedReminderAccepted?.Invoke();
    }

    private void Rest_Click(object sender, RoutedEventArgs e) => Finish(ReminderActions.Rest);
    private void Snooze_Click(object sender, RoutedEventArgs e) => Finish(ReminderActions.Snooze);
    private void Dismiss_Click(object sender, RoutedEventArgs e) => Finish(ReminderActions.Dismiss);
    private void SkipTonight_Click(object sender, RoutedEventArgs e) => Finish(ReminderActions.SkipTonight);

    private void Finish(string result)
    {
        action = result;
        Close();
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MessageBeep(uint type);
}
