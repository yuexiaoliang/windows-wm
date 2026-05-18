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
            return;
        }

        _config = AppConfig.Load();

        // 设置开机自启
        UpdateAutoStart(_config.AutoStartOnBoot);

        // 初始化自动关闭定时器
        WindowManager.InitAutoClose(_config.AutoCloseAfterMinutes);

        _targetHwnd = WindowFinder.Find(_config.TargetWindow);
        if (_targetHwnd != 0)
        {
            WindowManager.HideWindow(_targetHwnd);
        }

        using var hook = new KeyboardHook(_config.Hotkey);
        hook.Pressed += () =>
        {
            var hwnd = WindowFinder.Find(_config.TargetWindow);
            if (hwnd != 0)
            {
                WindowManager.ToggleWindow(hwnd);
            }
        };

        // 启动最小化监控
        FocusMonitor.UpdateConfig(_config);
        FocusMonitor.Start();

        // 监听系统锁定/解锁事件
        SystemEvents.SessionSwitch += OnSessionSwitch;

        Application.Run();
    }

    static void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock)
        {
            // 锁定时隐藏目标窗口
            _targetHwnd = WindowFinder.Find(_config!.TargetWindow);
            if (_targetHwnd != 0)
            {
                WindowManager.HideWindow(_targetHwnd);
            }
        }
        else if (e.Reason == SessionSwitchReason.SessionUnlock)
        {
            // 解锁后重新查找窗口句柄（可能被重置）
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
