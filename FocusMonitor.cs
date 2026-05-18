using System.Runtime.InteropServices;

namespace WindowsWM;

public static class FocusMonitor
{
    private enum State { Idle, Armed, Watching }

    private static readonly System.Windows.Forms.Timer _timer;
    private static AppConfig? _config;
    private static State _state = State.Idle;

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

    // 显示窗口后调用 — 设为 Armed 状态，等待窗口获取焦点
    public static void PostShow()
    {
        _state = State.Armed;
    }

    private static void OnTick(object? sender, EventArgs e)
    {
        if (_config == null) return;

        var hwnd = WindowFinder.Find(_config.TargetWindow);
        if (hwnd == 0) return;

        if (WindowManager.IsHidden(hwnd))
        {
            _state = State.Idle;
            return;
        }

        // 窗口被最小化，也进行隐藏
        if (IsMinimized(hwnd))
        {
            WindowManager.HideWindow(hwnd);
            _state = State.Idle;
            return;
        }

        if (_state == State.Armed && IsForeground(hwnd))
        {
            // 窗口已获得过焦点，进入监控状态
            _state = State.Watching;
            return;
        }

        if (_state == State.Watching && !IsForeground(hwnd))
        {
            // 失去焦点，自动隐藏
            WindowManager.HideWindow(hwnd);
            _state = State.Idle;
        }
    }

    private static bool IsForeground(nint hwnd) => GetForegroundWindow() == hwnd;
    private static bool IsMinimized(nint hwnd) => IsIconic(hwnd);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint hWnd);
}
