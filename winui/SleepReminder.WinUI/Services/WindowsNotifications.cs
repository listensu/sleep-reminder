using Microsoft.UI.Dispatching;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using SleepReminder.Core;

namespace SleepReminder.WinUI.Services;

internal sealed class WindowsNotifications(DispatcherQueue dispatcher, Action<string, string> invoked) : IDisposable
{
    internal const string Open = "open";
    private AppNotificationManager? manager;

    internal uint? TryShow(ReminderDelivery delivery, string token, DateTimeOffset expiresAt, bool playSound)
    {
        try
        {
            if (manager is null)
            {
                var candidate = AppNotificationManager.Default;
                candidate.NotificationInvoked += OnInvoked;
                try { candidate.Register(); }
                catch
                {
                    candidate.NotificationInvoked -= OnInvoked;
                    throw;
                }
                manager = candidate;
            }

            if (manager.Setting != AppNotificationSetting.Enabled) return null;

            var builder = new AppNotificationBuilder()
                .AddArgument("token", token)
                .AddArgument("action", Open);
            if (delivery.Stage == ReminderStage.Advance)
            {
                builder.AddText("早睡提醒 · 睡前预提醒")
                    .AddText($"计划在 {delivery.Target:MM-dd HH:mm} 就寝，可以开始准备休息了。");
                AddButton(builder, "知道了", ReminderActions.Dismiss, token);
                AddButton(builder, "今晚暂停", ReminderActions.SkipTonight, token);
            }
            else
            {
                builder.AddText(delivery.IsPreview ? "早睡提醒 · 测试通知" : "早睡提醒 · 该准备睡觉了")
                    .AddText(delivery.IsPreview ? "预览系统通知。操作不会影响提醒计划。"
                        : "放下手头的事，准备休息吧。");
                AddButton(builder, "去休息", ReminderActions.Rest, token);
                AddButton(builder, "延后 10 分钟", ReminderActions.Snooze, token);
                AddButton(builder, "关闭", ReminderActions.Dismiss, token);
            }
            if (!playSound) builder.MuteAudio();

            var notification = builder.BuildNotification();
            notification.Expiration = expiresAt;
            manager.Show(notification);
            return notification.Id == 0 ? null : notification.Id;
        }
        catch (Exception ex)
        {
            StartupLog.Write(ex);
            return null;
        }
    }

    private static void AddButton(AppNotificationBuilder builder, string label, string action, string token) =>
        builder.AddButton(new AppNotificationButton(label).AddArgument("action", action).AddArgument("token", token));

    private void OnInvoked(AppNotificationManager sender, AppNotificationActivatedEventArgs args)
    {
        if (args.Arguments.TryGetValue("token", out var token) &&
            args.Arguments.TryGetValue("action", out var action))
        {
            dispatcher.TryEnqueue(() => invoked(token, action));
        }
    }

    internal async Task RemoveAsync(uint id)
    {
        var current = manager;
        if (current is null) return;
        try { await current.RemoveByIdAsync(id); }
        catch (Exception ex) { StartupLog.Write(ex); }
    }

    public void Dispose()
    {
        if (manager is not { } current) return;
        manager = null;
        current.NotificationInvoked -= OnInvoked;
        try { current.Unregister(); }
        catch (Exception ex) { StartupLog.Write(ex); }
    }
}
