using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WindowsWM;

public static class WindowManager
{
    private static readonly HashSet<nint> HiddenWindows = new();
    private static readonly Dictionary<nint, (DateTime Time, uint Pid)> HiddenAt = new();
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

        var now = DateTime.Now;
        var expired = HiddenAt
            .Where(kvp =>
            {
                var (time, expectedPid) = kvp.Value;
                if ((now - time).TotalMinutes < _closeAfterMinutes)
                    return false;

                uint currentPid = GetPid(kvp.Key);
                return currentPid == expectedPid || expectedPid == 0;
            })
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
        HiddenWindows.Add(hwnd);
        HiddenAt[hwnd] = (DateTime.Now, GetPid(hwnd));
    }

    public static void ShowWindow(nint hwnd)
    {
        if (hwnd == 0) return;
        if (!IsWindow(hwnd))
        {
            Cleanup(hwnd);
            return;
        }

        SendMessage(hwnd, WM_SYSCOMMAND, SC_RESTORE, 0);
        ShowWindow(hwnd, SW_RESTORE);

        uint targetThread = GetWindowThreadProcessId(hwnd, out _);
        uint currentThread = GetCurrentThreadId();
        bool attached = false;

        if (targetThread != currentThread)
        {
            attached = AttachThreadInput(currentThread, targetThread, true);
        }

        try
        {
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE);
            SetForegroundWindow(hwnd);
            SetFocus(hwnd);
            SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE);
        }
        finally
        {
            if (attached)
                AttachThreadInput(currentThread, targetThread, false);
        }

        Cleanup(hwnd);
    }

    public static void ToggleWindow(nint hwnd)
    {
        if (hwnd == 0) return;

        if (HiddenWindows.Contains(hwnd))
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
        return hwnd != 0 && HiddenWindows.Contains(hwnd);
    }

    private static void CloseWindow(nint hwnd)
    {
        if (!IsWindow(hwnd))
        {
            Cleanup(hwnd);
            return;
        }

        uint expectedPid = GetPid(hwnd);
        SendMessage(hwnd, WM_CLOSE, 0, 0);

        _ = CloseWithDelayAsync(hwnd, expectedPid);
        Cleanup(hwnd);
    }

    private static async Task CloseWithDelayAsync(nint hwnd, uint expectedPid)
    {
        await Task.Delay(2000);

        if (!IsWindow(hwnd)) return;

        uint currentPid = GetPid(hwnd);
        if (expectedPid != 0 && currentPid != expectedPid) return;

        try
        {
            var proc = Process.GetProcessById((int)currentPid);
            if (!proc.HasExited) proc.Kill();
        }
        catch { }
    }

    private static void Cleanup(nint hwnd)
    {
        HiddenWindows.Remove(hwnd);
        HiddenAt.Remove(hwnd);
    }

    private static uint GetPid(nint hwnd)
    {
        if (hwnd == 0) return 0;
        GetWindowThreadProcessId(hwnd, out uint pid);
        return pid;
    }

    private const int SW_HIDE = 0;
    private const int SW_RESTORE = 9;
    private const uint WM_SYSCOMMAND = 0x0112;
    private const int SC_RESTORE = 0xF120;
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
