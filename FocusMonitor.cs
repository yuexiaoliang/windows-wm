using System.Runtime.InteropServices;

namespace WindowsWM;

public static class FocusMonitor
{
    private static readonly System.Windows.Forms.Timer _timer;
    private static AppConfig? _config;
    private static DateTime _hideAllowedAt = DateTime.MinValue;
    private const int GracePeriodMs = 1000;

    static FocusMonitor()
    {
        _timer = new System.Windows.Forms.Timer { Interval = 200 };
        _timer.Tick += OnTick;
    }

    public static void Start(AppConfig config)
    {
        _config = config;
        if (config.AutoHideOnFocusLost)
            _timer.Start();
        else
            _timer.Stop();
    }

    // 显示窗口后调用，推迟自动隐藏
    public static void PostShow()
    {
        _hideAllowedAt = DateTime.Now.AddMilliseconds(GracePeriodMs);
    }

    private static void OnTick(object? sender, EventArgs e)
    {
        if (_config == null) return;

        var hwnd = WindowFinder.Find(_config.TargetWindow);
        if (hwnd == 0) return;

        if (WindowManager.IsHidden(hwnd)) return;

        if (DateTime.Now < _hideAllowedAt) return;

        var fg = GetForegroundWindow();
        if (fg != hwnd)
        {
            WindowManager.HideWindow(hwnd);
        }
    }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();
}
