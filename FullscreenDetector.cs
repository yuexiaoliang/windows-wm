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

    public static void LogAllDetections(nint hwnd, string source, uint eventType)
    {
        if (hwnd == 0) return;
        if (!IsWindowVisible(hwnd)) return;

        string eventName = GetEventName(eventType);

        uint styleVal = (uint)GetWindowLongWrapper(hwnd, GWL_STYLE);
        uint exStyleVal = (uint)GetWindowLongWrapper(hwnd, GWL_EXSTYLE);

        bool hasCaption = (styleVal & WS_CAPTION) == WS_CAPTION;
        bool hasThickFrame = (styleVal & WS_THICKFRAME) == WS_THICKFRAME;
        bool hasBorder = (styleVal & WS_BORDER) == WS_BORDER;
        bool hasSysMenu = (styleVal & WS_SYSMENU) == WS_SYSMENU;
        bool isMaximize = (styleVal & WS_MAXIMIZE) == WS_MAXIMIZE;
        bool isPopup = (styleVal & WS_POPUP) == WS_POPUP;
        bool isTopMost = (exStyleVal & WS_EX_TOPMOST) == WS_EX_TOPMOST;

        bool fullscreenByGeometry = false;
        string windowRectStr = "N/A";
        string monitorRectStr = "N/A";

        if (GetWindowRect(hwnd, out RECT windowRect))
        {
            windowRectStr = windowRect.ToString();
            nint hMonitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            var mi = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
            if (GetMonitorInfo(hMonitor, ref mi))
            {
                monitorRectStr = mi.rcMonitor.ToString();
                fullscreenByGeometry =
                    windowRect.left <= mi.rcMonitor.left &&
                    windowRect.top <= mi.rcMonitor.top &&
                    windowRect.right >= mi.rcMonitor.right &&
                    windowRect.bottom >= mi.rcMonitor.bottom;
            }
        }

        bool fullscreenByPlacement = false;
        string showCmdStr = "N/A";
        var placement = new WINDOWPLACEMENT { length = (uint)Marshal.SizeOf<WINDOWPLACEMENT>() };
        if (GetWindowPlacement(hwnd, ref placement))
        {
            showCmdStr = placement.showCmd.ToString();
            fullscreenByPlacement = placement.showCmd == 3; // SW_SHOWMAXIMIZED = 3
        }

        bool fullscreenByStyle = !hasCaption && !hasThickFrame;
        bool fullscreenByBorderless = !hasBorder && !hasCaption;

        Logger.Info(
            $"[全屏检测] source={source}, event={eventName}(0x{eventType:X4}), " +
            $"hwnd=0x{hwnd:X}, style=0x{styleVal:X8}, exStyle=0x{exStyleVal:X8}, " +
            $"rect={windowRectStr}, monitor={monitorRectStr}, " +
            $"hasCaption={hasCaption}, hasThickFrame={hasThickFrame}, hasBorder={hasBorder}, hasSysMenu={hasSysMenu}, " +
            $"isMaximize={isMaximize}, isPopup={isPopup}, isTopMost={isTopMost}, showCmd={showCmdStr}, " +
            $"fullscreenByGeometry={fullscreenByGeometry}, fullscreenByStyle={fullscreenByStyle}, " +
            $"fullscreenByBorderless={fullscreenByBorderless}, fullscreenByPlacement={fullscreenByPlacement}");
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

    private static string GetEventName(uint eventType)
    {
        return eventType switch
        {
            0x0001 => "EVENT_SYSTEM_SOUND",
            0x0002 => "EVENT_SYSTEM_ALERT",
            0x0003 => "EVENT_SYSTEM_FOREGROUND",
            0x0005 => "EVENT_SYSTEM_MENUSTART",
            0x0006 => "EVENT_SYSTEM_MENUEND",
            0x0007 => "EVENT_SYSTEM_MENUPOPUPSTART",
            0x0008 => "EVENT_SYSTEM_MENUPOPUPEND",
            0x000A => "EVENT_SYSTEM_CAPTURESTART",
            0x000B => "EVENT_SYSTEM_CAPTUREEND",
            0x000C => "EVENT_SYSTEM_MOVESIZESTART",
            0x000D => "EVENT_SYSTEM_MOVESIZEEND",
            0x000E => "EVENT_SYSTEM_CONTEXTHELPSTART",
            0x000F => "EVENT_SYSTEM_CONTEXTHELPEND",
            0x0010 => "EVENT_SYSTEM_DRAGDROPSTART",
            0x0011 => "EVENT_SYSTEM_DRAGDROPEND",
            0x0012 => "EVENT_SYSTEM_DIALOGSTART",
            0x0013 => "EVENT_SYSTEM_DIALOGEND",
            0x0014 => "EVENT_SYSTEM_SCROLLINGSTART",
            0x0015 => "EVENT_SYSTEM_SCROLLINGEND",
            0x0016 => "EVENT_SYSTEM_MINIMIZESTART",
            0x0017 => "EVENT_SYSTEM_MINIMIZEEND",
            0x0020 => "EVENT_SYSTEM_SWITCHSTART",
            0x0021 => "EVENT_SYSTEM_SWITCHEND",
            0x8000 => "EVENT_OBJECT_CREATE",
            0x8001 => "EVENT_OBJECT_DESTROY",
            0x8002 => "EVENT_OBJECT_SHOW",
            0x8003 => "EVENT_OBJECT_HIDE",
            0x8004 => "EVENT_OBJECT_REORDER",
            0x8005 => "EVENT_OBJECT_FOCUS",
            0x8006 => "EVENT_OBJECT_SELECTION",
            0x8007 => "EVENT_OBJECT_SELECTIONADD",
            0x8008 => "EVENT_OBJECT_SELECTIONREMOVE",
            0x8009 => "EVENT_OBJECT_SELECTIONWITHIN",
            0x800A => "EVENT_OBJECT_STATECHANGE",
            0x800B => "EVENT_OBJECT_LOCATIONCHANGE",
            0x800C => "EVENT_OBJECT_NAMECHANGE",
            0x800D => "EVENT_OBJECT_DESCRIPTIONCHANGE",
            0x800E => "EVENT_OBJECT_VALUECHANGE",
            0x800F => "EVENT_OBJECT_PARENTCHANGE",
            0x8010 => "EVENT_OBJECT_HELPCHANGE",
            0x8011 => "EVENT_OBJECT_DEFACTIONCHANGE",
            0x8012 => "EVENT_OBJECT_ACCELERATORCHANGE",
            0x8016 => "EVENT_OBJECT_INVOKED",
            0x8017 => "EVENT_OBJECT_TEXTSELECTIONCHANGED",
            0x8018 => "EVENT_OBJECT_CONTENTSCROLLED",
            _ => $"UNKNOWN(0x{eventType:X4})",
        };
    }
}
