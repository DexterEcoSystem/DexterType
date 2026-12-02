using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace DexterType.UI;

/// <summary>
/// Win32-помощники для окна без системного заголовка (WindowStyle=None, AllowsTransparency=True):
/// изменение размера за края и корректное разворачивание (не перекрывать панель задач).
/// </summary>
public static class WindowNative
{
    const int WM_GETMINMAXINFO = 0x0024;
    const int WM_SYSCOMMAND = 0x0112;
    const int SC_SIZE = 0xF000;
    const int MONITOR_DEFAULTTONEAREST = 2;

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int x, y; }

    [StructLayout(LayoutKind.Sequential)]
    struct MINMAXINFO { public POINT ptReserved, ptMaxSize, ptMaxPosition, ptMinTrackSize, ptMaxTrackSize; }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int left, top, right, bottom; }

    [StructLayout(LayoutKind.Sequential)]
    struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }

    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    /// <summary>Вызывать из SourceInitialized.</summary>
    public static void Attach(Window window)
    {
        var src = HwndSource.FromHwnd(new WindowInteropHelper(window).Handle);
        src?.AddHook(Hook);
    }

    /// <param name="direction">1=лево 2=право 3=верх 4=верх-лево 5=верх-право 6=низ 7=низ-лево 8=низ-право</param>
    public static void Resize(Window window, int direction)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        SendMessage(hwnd, WM_SYSCOMMAND, (IntPtr)(SC_SIZE + direction), IntPtr.Zero);
    }

    static IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_GETMINMAXINFO)
        {
            var mmi = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (monitor != IntPtr.Zero)
            {
                var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                if (GetMonitorInfo(monitor, ref info))
                {
                    mmi.ptMaxPosition.x = Math.Abs(info.rcWork.left - info.rcMonitor.left);
                    mmi.ptMaxPosition.y = Math.Abs(info.rcWork.top - info.rcMonitor.top);
                    mmi.ptMaxSize.x = Math.Abs(info.rcWork.right - info.rcWork.left);
                    mmi.ptMaxSize.y = Math.Abs(info.rcWork.bottom - info.rcWork.top);
                }
            }
            Marshal.StructureToPtr(mmi, lParam, true);
            handled = true;
        }
        return IntPtr.Zero;
    }
}
