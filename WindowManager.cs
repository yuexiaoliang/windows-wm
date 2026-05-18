using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WindowsWM;

public static class WindowManager
{
    private static readonly Dictionary<nint, bool> HiddenWindows = new();
    private static readonly Dictionary<nint, DateTime> HiddenAt = new();
    private static System.Windows.Forms.Timer? _closeTimer;
    private static double _closeAfterMinutes;

    public static void InitAutoClose(double minutes)
    {
        _closeAfterMinutes = minutes;

        _closeTimer?.Stop();
        _closeTimer?.Dispose();
        _closeTimer = null;

        if (minutes > 0)
        {
            _closeTimer = new System.Windows.Forms.Timer { Interval = 5000 };
            _closeTimer.Tick += CheckCloseTimeout;
            _closeTimer.Start();
        }
    }

    private static void CheckCloseTimeout(object? sender, EventArgs e)
    {
        if (_closeAfterMinutes <= 0) return;

        var expired = HiddenAt
            .Where(kvp => (DateTime.Now - kvp.Value).TotalMinutes >= _closeAfterMinutes)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var hwnd in expired)
        {
            CloseWindow(hwnd);
        }
    }

    public static void HideWindow(nint hwnd)
    {
        if (hwnd == 0) return;
        if (!IsWindow(hwnd)) return;

        ShowWindow(hwnd, SW_HIDE);
        HiddenWindows[hwnd] = true;
        HiddenAt[hwnd] = DateTime.Now;
    }

    public static void ShowWindow(nint hwnd)
    {
        if (hwnd == 0) return;
        if (!IsWindow(hwnd))
        {
            HiddenWindows.Remove(hwnd);
            HiddenAt.Remove(hwnd);
            return;
        }

        // 先恢复窗口状态（处理全屏/最小化）
        SendMessage(hwnd, WM_SYSCOMMAND, SC_RESTORE, 0);
        ShowWindow(hwnd, SW_RESTORE);

        // 窗口可见后再强制获取焦点和前景窗口
        uint targetThread = GetWindowThreadProcessId(hwnd, out _);
        uint currentThread = GetCurrentThreadId();
        bool attached = false;

        if (targetThread != currentThread)
        {
            attached = AttachThreadInput(currentThread, targetThread, true);
        }

        try
        {
            SetForegroundWindow(hwnd);
            SendMessage(hwnd, WM_ACTIVATE, WA_ACTIVE, 0);
            SetFocus(hwnd);
        }
        finally
        {
            if (attached)
                AttachThreadInput(currentThread, targetThread, false);
        }

        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE);
        SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE);

        HiddenWindows.Remove(hwnd);
        HiddenAt.Remove(hwnd);
    }

    public static void ToggleWindow(nint hwnd)
    {
        if (hwnd == 0) return;

        if (HiddenWindows.ContainsKey(hwnd) && HiddenWindows[hwnd])
        {
            ShowWindow(hwnd);
        }
        else
        {
            HideWindow(hwnd);
        }
    }

    public static bool IsHidden(nint hwnd)
    {
        return hwnd != 0 && HiddenWindows.TryGetValue(hwnd, out bool hidden) && hidden;
    }

    private static void CloseWindow(nint hwnd)
    {
        if (!IsWindow(hwnd))
        {
            HiddenWindows.Remove(hwnd);
            HiddenAt.Remove(hwnd);
            return;
        }

        // Try graceful close first
        SendMessage(hwnd, WM_CLOSE, 0, 0);

        // If still alive after 2s, kill the process
        if (IsWindow(hwnd))
        {
            try
            {
                GetWindowThreadProcessId(hwnd, out uint pid);
                var proc = Process.GetProcessById((int)pid);
                if (!proc.HasExited) proc.Kill();
            }
            catch { }
        }

        HiddenWindows.Remove(hwnd);
        HiddenAt.Remove(hwnd);
    }

    private const int SW_HIDE = 0;
    private const int SW_RESTORE = 9;
    private const uint WM_SYSCOMMAND = 0x0112;
    private const int SC_RESTORE = 0xF120;
    private const uint WM_ACTIVATE = 0x0006;
    private const int WA_ACTIVE = 1;
    private const uint WM_CLOSE = 0x0010;
    private const nint HWND_TOPMOST = (-1);
    private const nint HWND_NOTOPMOST = (-2);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("user32.dll")]
    private static extern nint SetFocus(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint hWnd, uint Msg, int wParam, int lParam);
}
