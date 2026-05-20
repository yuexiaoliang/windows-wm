using System.Runtime.InteropServices;
using System.Text;

namespace WindowsWM;

public static class WindowClicker
{
    public static void ClickAtTopRight(nint hwnd, int rightOffset, int topOffset)
    {
        Logger.Info($"[ClickAtTopRight] start hwnd=0x{hwnd:X}, rightOffset={rightOffset}, topOffset={topOffset}");

        if (hwnd == 0)
        {
            Logger.Info("[ClickAtTopRight] hwnd is 0, abort.");
            return;
        }

        if (!IsWindow(hwnd))
        {
            Logger.Info("[ClickAtTopRight] IsWindow returned false, abort.");
            return;
        }

        nint targetHwnd = FindFlutterView(hwnd);
        if (targetHwnd == 0) targetHwnd = hwnd;

        if (!GetWindowRect(targetHwnd, out RECT rect))
        {
            Logger.Info("[ClickAtTopRight] GetWindowRect failed, abort.");
            return;
        }

        int screenX = rect.right - rightOffset;
        int screenY = rect.top + topOffset;
        Logger.Info($"[ClickAtTopRight] targetRect=({rect.left},{rect.top},{rect.right},{rect.bottom}), screenPos=({screenX},{screenY})");

        GetCursorPos(out POINT oldPos);
        Logger.Info($"[ClickAtTopRight] oldCursorPos=({oldPos.x},{oldPos.y})");

        bool moved = SetCursorPos(screenX, screenY);
        Logger.Info($"[ClickAtTopRight] SetCursorPos({screenX},{screenY}) returned {moved}");

        Thread.Sleep(100);
        mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
        Logger.Info("[ClickAtTopRight] LEFTDOWN sent");

        Thread.Sleep(50);
        mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
        Logger.Info("[ClickAtTopRight] LEFTUP sent");

        Thread.Sleep(100);
        bool restored = SetCursorPos(oldPos.x, oldPos.y);
        Logger.Info($"[ClickAtTopRight] restored to ({oldPos.x},{oldPos.y}) returned {restored}");
    }

    private static nint FindFlutterView(nint parent)
    {
        nint found = 0;
        EnumChildWindows(parent, (hwnd, _) =>
        {
            var sb = new StringBuilder(256);
            GetClassName(hwnd, sb, sb.Capacity);
            if (sb.ToString() == "FLUTTERVIEW")
            {
                found = hwnd;
                return false;
            }
            return true;
        }, 0);
        return found;
    }

    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left, top, right, bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int x, y; }

    private delegate bool EnumWindowsProc(nint hWnd, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(nint hWndParent, EnumWindowsProc lpEnumFunc, nint lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, nint dwExtraInfo);
}
