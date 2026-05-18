using System.Runtime.InteropServices;

namespace WindowsWM;

public static class FocusMonitor
{
    private static readonly System.Windows.Forms.Timer _timer;
    private static AppConfig? _config;

    static FocusMonitor()
    {
        _timer = new System.Windows.Forms.Timer { Interval = 200 };
        _timer.Tick += OnTick;
    }

    public static void Start()
    {
        _timer.Start();
    }

    private static void OnTick(object? sender, EventArgs e)
    {
        if (_config == null) return;

        var hwnd = WindowFinder.Find(_config.TargetWindow);
        if (hwnd == 0) return;

        if (WindowManager.IsHidden(hwnd)) return;

        // 窗口被最小化，也进行隐藏
        if (IsIconic(hwnd))
        {
            WindowManager.HideWindow(hwnd);
        }
    }

    public static void UpdateConfig(AppConfig config)
    {
        _config = config;
    }

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint hWnd);
}
