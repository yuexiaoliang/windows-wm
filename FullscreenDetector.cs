using System.Runtime.InteropServices;

namespace WindowsWM;

public static class FullscreenDetector
{
    private const int GWL_STYLE = -16;
    private const int GWL_EXSTYLE = -20;

    private const uint WS_BORDER = 0x00800000;
    private const uint WS_CAPTION = 0x00C00000;
    private const uint WS_THICKFRAME = 0x00040000;
    private const uint WS_SYSMENU = 0x00080000;
    private const uint WS_MAXIMIZE = 0x01000000;
    private const uint WS_POPUP = 0x80000000;
    private const uint WS_VISIBLE = 0x10000000;

    private const uint WS_EX_TOPMOST = 0x00000008;

    private const uint MONITOR_DEFAULTTONEAREST = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left, top, right, bottom;
        public override string ToString() => $"({left},{top},{right},{bottom})";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public uint cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WINDOWPLACEMENT
    {
        public uint length;
        public uint flags;
        public uint showCmd;
        public POINT ptMinPosition;
        public POINT ptMaxPosition;
        public RECT rcNormalPosition;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x, y;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint hwnd, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(nint hMonitor, ref MONITORINFO lpmi);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(nint hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLongPtr(nint hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetWindowPlacement(nint hWnd, ref WINDOWPLACEMENT lpwndpl);

    private static nint GetWindowLongWrapper(nint hWnd, int nIndex)
    {
        if (nint.Size == 8)
            return GetWindowLongPtr(hWnd, nIndex);
        return GetWindowLong(hWnd, nIndex);
    }

    public static (bool byGeometry, bool byStyle, bool byBorderless, bool byPlacement) GetFullscreenStates(nint hwnd)
    {
        if (hwnd == 0 || !IsWindowVisible(hwnd))
            return (false, false, false, false);

        uint styleVal = (uint)GetWindowLongWrapper(hwnd, GWL_STYLE);

        bool hasCaption = (styleVal & WS_CAPTION) == WS_CAPTION;
        bool hasThickFrame = (styleVal & WS_THICKFRAME) == WS_THICKFRAME;
        bool hasBorder = (styleVal & WS_BORDER) == WS_BORDER;

        bool fullscreenByGeometry = false;
        if (GetWindowRect(hwnd, out RECT windowRect))
        {
            nint hMonitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            var mi = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
            if (GetMonitorInfo(hMonitor, ref mi))
            {
                fullscreenByGeometry =
                    windowRect.left <= mi.rcMonitor.left &&
                    windowRect.top <= mi.rcMonitor.top &&
                    windowRect.right >= mi.rcMonitor.right &&
                    windowRect.bottom >= mi.rcMonitor.bottom;
            }
        }

        bool fullscreenByStyle = !hasCaption && !hasThickFrame;
        bool fullscreenByBorderless = !hasBorder && !hasCaption;

        bool fullscreenByPlacement = false;
        var placement = new WINDOWPLACEMENT { length = (uint)Marshal.SizeOf<WINDOWPLACEMENT>() };
        if (GetWindowPlacement(hwnd, ref placement))
        {
            fullscreenByPlacement = placement.showCmd == 3;
        }

        return (fullscreenByGeometry, fullscreenByStyle, fullscreenByBorderless, fullscreenByPlacement);
    }

}
