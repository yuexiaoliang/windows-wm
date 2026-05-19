using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WindowsWM;

class Program
{
    private static AppConfig? _config;
    private static nint _targetHwnd;

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length >= 2 && args[0] == "--action")
        {
            switch (args[1].ToLowerInvariant())
            {
                case "start": InstanceManager.Start(); break;
                case "stop": InstanceManager.Stop(); break;
                case "restart": InstanceManager.Restart(); break;
            }
            return;
        }

        if (!InstanceManager.TryAcquireMutex())
        {
            Logger.Info("Another instance is already running. Exiting.");
            return;
        }

        try
        {
            _config = AppConfig.Load();
            _config.Validate();
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to load or validate configuration.", ex);
            return;
        }

        Logger.Info("Windows WM started.");

        UpdateAutoStart(_config.AutoStartOnBoot);

        WindowManager.InitAutoClose(_config.AutoCloseAfterMinutes);

        _targetHwnd = WindowFinder.Find(_config.TargetWindow);
        if (_targetHwnd != 0)
        {
            Logger.Info($"Target window found (hwnd={_targetHwnd}). Hiding on startup.");
            WindowManager.HideWindow(_targetHwnd);
        }
        else
        {
            Logger.Info("Target window not found on startup.");
        }

        using var hook = new KeyboardHook(_config.Hotkey);
        hook.Pressed += () =>
        {
            var hwnd = WindowFinder.Find(_config.TargetWindow);
            if (hwnd != 0)
            {
                WindowManager.ToggleWindow(hwnd);
            }
            else
            {
                Logger.Info("Target window not found on hotkey press.");
            }
        };

        FocusMonitor.UpdateConfig(_config);
        FocusMonitor.Start();

        SystemEvents.SessionSwitch += OnSessionSwitch;

        Application.Run();

        FocusMonitor.Stop();
        Logger.Info("Windows WM stopped.");
    }

    static void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock)
        {
            _targetHwnd = WindowFinder.Find(_config!.TargetWindow);
            if (_targetHwnd != 0)
            {
                Logger.Info("Session locked. Hiding target window.");
                WindowManager.HideWindow(_targetHwnd);
            }
        }
        else if (e.Reason == SessionSwitchReason.SessionUnlock)
        {
            _targetHwnd = WindowFinder.Find(_config!.TargetWindow);
        }
    }

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunKeyName = "WindowsWM";

    static void UpdateAutoStart(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true)
            ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);

        string exePath = AppDomain.CurrentDomain.BaseDirectory + "Windows WM.exe";

        if (enabled)
            key.SetValue(RunKeyName, $"\"{exePath}\"");
        else
            key.DeleteValue(RunKeyName, false);
    }
}
