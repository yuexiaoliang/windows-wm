using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace WindowsWM;

public static class WindowFinder
{
    public static nint Find(TargetWindowConfig target)
    {
        return target.MatchBy.ToLowerInvariant() switch
        {
            "windowtitle" => FindByTitle(target.Value),
            "windowclass" => FindByClass(target.Value),
            _ => FindByProcessName(target.Value),
        };
    }

    private static nint FindByProcessName(string name)
    {
        nint found = 0;
        uint selfPid = (uint)Environment.ProcessId;

        EnumWindows((hwnd, _) =>
        {
            if (IsSelfWindow(hwnd, selfPid))
                return true;

            GetWindowThreadProcessId(hwnd, out uint pid);
            try
            {
                using var p = Process.GetProcessById((int)pid);
                if (p.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    found = hwnd;
                    return false;
                }
            }
            catch { }
            return true;
        }, 0);

        return found;
    }

    private static nint FindByTitle(string title)
    {
        nint found = 0;
        uint selfPid = (uint)Environment.ProcessId;

        EnumWindows((hwnd, _) =>
        {
            if (IsSelfWindow(hwnd, selfPid))
                return true;

            var sb = new StringBuilder(512);
            GetWindowText(hwnd, sb, sb.Capacity);
            if (sb.ToString().Contains(title, StringComparison.OrdinalIgnoreCase))
            {
                found = hwnd;
                return false;
            }
            return true;
        }, 0);

        return found;
    }

    private static nint FindByClass(string className)
    {
        nint found = 0;
        uint selfPid = (uint)Environment.ProcessId;

        EnumWindows((hwnd, _) =>
        {
            if (IsSelfWindow(hwnd, selfPid))
                return true;

            var sb = new StringBuilder(256);
            GetClassName(hwnd, sb, sb.Capacity);
            if (sb.ToString().Equals(className, StringComparison.OrdinalIgnoreCase))
            {
                found = hwnd;
                return false;
            }
            return true;
        }, 0);

        return found;
    }

    private static bool IsSelfWindow(nint hwnd, uint selfPid)
    {
        GetWindowThreadProcessId(hwnd, out uint pid);
        return pid == selfPid;
    }

    private delegate bool EnumWindowsProc(nint hWnd, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc enumProc, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint hWnd, StringBuilder lpClassName, int nMaxCount);
}
