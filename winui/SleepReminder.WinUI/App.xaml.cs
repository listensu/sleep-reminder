using Microsoft.UI.Xaml;
using SleepReminder.WinUI.Services;
using System.Security.Cryptography;
using System.Text;

namespace SleepReminder.WinUI;

public partial class App : Application
{
    private MainWindow? window;

    public App()
    {
        try
        {
            InitializeComponent();
        }
        catch (Exception error)
        {
            StartupLog.Write(error);
            throw;
        }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            var arguments = Environment.GetCommandLineArgs();
            bool background = arguments.Contains(LoginStartup.BackgroundArgument);
            bool openJournal = arguments.Contains("--journal");
            // One scheduler per local data directory. Reopening signals the existing window.
            var profile = Path.TrimEndingDirectorySeparator(Path.GetFullPath(SettingsStore.Folder));
            var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(profile.ToUpperInvariant())));
            string exitEventName = @"Local\SleepReminder-Exit-" + key;
            if (arguments.Contains("--exit"))
            {
                if (EventWaitHandle.TryOpenExisting(exitEventName, out var existing))
                {
                    using (existing) existing.Set();
                }
                Exit();
                return;
            }

            var activation = new EventWaitHandle(false, EventResetMode.AutoReset,
                @"Local\SleepReminder-" + key, out bool firstInstance);
            var journalActivation = new EventWaitHandle(false, EventResetMode.AutoReset,
                @"Local\SleepReminder-Journal-" + key);
            if (!firstInstance)
            {
                if (openJournal) journalActivation.Set();
                else if (!background) activation.Set();
                journalActivation.Dispose();
                activation.Dispose();
                Exit();
                return;
            }
            window = new MainWindow();
            var queue = window.DispatcherQueue;
            var exitRequested = new EventWaitHandle(false, EventResetMode.AutoReset, exitEventName);
            var listener = ThreadPool.RegisterWaitForSingleObject(activation,
                (_, _) => queue.TryEnqueue(() => window?.BringToFront()),
                null, Timeout.Infinite, executeOnlyOnce: false);
            var exitListener = ThreadPool.RegisterWaitForSingleObject(exitRequested,
                (_, _) => queue.TryEnqueue(() => window?.ExitApp()),
                null, Timeout.Infinite, executeOnlyOnce: false);
            var journalListener = ThreadPool.RegisterWaitForSingleObject(journalActivation,
                (_, _) => queue.TryEnqueue(() => window?.ShowJournal()),
                null, Timeout.Infinite, executeOnlyOnce: false);
            window.Closed += (_, _) =>
            {
                listener.Unregister(null);
                exitListener.Unregister(null);
                journalListener.Unregister(null);
                activation.Dispose();
                exitRequested.Dispose();
                journalActivation.Dispose();
                window = null;
            };
            window.ShowAtStartup(background || openJournal);
            if (openJournal) window.ShowJournal();
        }
        catch (Exception error)
        {
            StartupLog.Write(error);
            throw;
        }
    }
}
