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
                case "fullscreen":
                {
                    var cfg = AppConfig.Load();
                    var hwnd = WindowFinder.Find(cfg.TargetWindow);
                    if (hwnd != 0)
                    {
                        WindowClicker.ClickAtTopRight(hwnd, 111, 19);
                    }
                    Thread.Sleep(500);
                    break;
                }
            }
            return;
        }

        if (!InstanceManager.TryAcquireMutex())
        {
            return;
        }

        try
        {
            _config = AppConfig.Load();
            _config.Validate();
        }
        catch
        {
            return;
        }

        UpdateAutoStart(_config.AutoStartOnBoot);

        WindowManager.InitAutoClose(_config.AutoCloseAfterMinutes);

        _targetHwnd = WindowFinder.Find(_config.TargetWindow);
        if (_targetHwnd != 0)
        {
            WindowManager.HideWindow(_targetHwnd);
        }

        using var llHook = new KeyboardLLHook(_config.Hotkey);
        llHook.Pressed += () =>
        {
            var hwnd = WindowFinder.Find(_config.TargetWindow);
            if (hwnd != 0)
            {
                bool wasHidden = WindowManager.IsHidden(hwnd);
                WindowManager.ToggleWindow(hwnd);
                if (wasHidden && _config!.AutoFullscreenOnShow)
                {
                    var (byGeometry, _, _, _) = FullscreenDetector.GetFullscreenStates(hwnd);
                    if (!byGeometry)
                    {
                        WindowClicker.ClickAtTopRight(hwnd, 111, 19);
                    }
                }
            }
        };

        FocusMonitor.UpdateConfig(_config);
        FocusMonitor.Start();

        SystemEvents.SessionSwitch += OnSessionSwitch;

        Application.Run();

        FocusMonitor.Stop();
    }

    static void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock)
        {
            _targetHwnd = WindowFinder.Find(_config!.TargetWindow);
            if (_targetHwnd != 0)
            {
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
