using System.Runtime.InteropServices;
using System.Text;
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
                        Logger.Info($"Clicking fullscreen button on hwnd=0x{hwnd:X}");
                        WindowClicker.ClickAtTopRight(hwnd, 111, 19);
                    }
                    else
                    {
                        Logger.Info("Target window not found.");
                    }
                    Thread.Sleep(500);
                    break;
                }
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
                bool wasHidden = WindowManager.IsHidden(hwnd);
                WindowManager.ToggleWindow(hwnd);
                if (wasHidden)
                {
                    var (byGeometry, _, _, _) = FullscreenDetector.GetFullscreenStates(hwnd);
                    if (!byGeometry)
                    {
                        Logger.Info("Window shown, triggering fullscreen.");
                        WindowClicker.ClickAtTopRight(hwnd, 111, 19);
                    }
                }
            }
            else
            {
                Logger.Info("Target window not found on hotkey press.");
            }
        };

        using var mouseHook = new MouseHook();
        mouseHook.Clicked += LogMouseClick;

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

    static void LogMouseClick(nint hwnd, int x, int y, uint button)
    {
        var sbClass = new StringBuilder(256);
        GetClassName(hwnd, sbClass, sbClass.Capacity);

        var sbText = new StringBuilder(512);
        GetWindowText(hwnd, sbText, sbText.Capacity);

        GetWindowThreadProcessId(hwnd, out uint pid);

        nint rootHwnd = GetAncestor(hwnd, GA_ROOT);
        var sbRootClass = new StringBuilder(256);
        GetClassName(rootHwnd, sbRootClass, sbRootClass.Capacity);

        var sbRootText = new StringBuilder(512);
        GetWindowText(rootHwnd, sbRootText, sbRootText.Capacity);

        string buttonName = button switch
        {
            0x0201 => "LMB",
            0x0204 => "RMB",
            0x0207 => "MMB",
            _ => $"0x{button:X}"
        };

        Logger.Info($"[鼠标点击] button={buttonName}, pos=({x},{y}), hwnd=0x{hwnd:X}, class='{sbClass}', text='{sbText}', pid={pid}, rootHwnd=0x{rootHwnd:X}, rootClass='{sbRootClass}', rootText='{sbRootText}'");
    }

    private const int GA_ROOT = 2;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern nint GetAncestor(nint hwnd, uint gaFlags);
}
