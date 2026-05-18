using System.Runtime.InteropServices;

namespace WindowsWM;

public static class WindowManager
{
    private static readonly Dictionary<nint, bool> HiddenWindows = new();

    public static void HideWindow(nint hwnd)
    {
        if (hwnd == 0) return;
        if (!IsWindow(hwnd)) return;

        ShowWindow(hwnd, SW_HIDE);
        HiddenWindows[hwnd] = true;
    }

    public static void ShowWindow(nint hwnd)
    {
        if (hwnd == 0) return;
        if (!IsWindow(hwnd))
        {
            HiddenWindows.Remove(hwnd);
            return;
        }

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
            SetFocus(hwnd);
        }
        finally
        {
            if (attached)
                AttachThreadInput(currentThread, targetThread, false);
        }

        ShowWindow(hwnd, SW_SHOW);
        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE);
        SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE);

        HiddenWindows.Remove(hwnd);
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

    private const int SW_HIDE = 0;
    private const int SW_SHOW = 5;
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
}
