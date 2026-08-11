using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace PrayerApp.Services;

/// <summary>
/// Provides Rainmeter-style desktop layer docking for windows.
/// When docked, the window sits on the desktop (WorkerW layer) — behind all app windows,
/// above the wallpaper, and does not show in taskbar or alt-tab.
/// </summary>
public static class DesktopLayerService
{
    private const int WM_USER = 0x0400;
    private const int SPI_GETWORKAREA = 0x0030;

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam,
        uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetParent(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string? lpszClass, string? lpszWindow);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref RECT pvParam, uint fWinIni);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    private static IntPtr _progman = IntPtr.Zero;
    private static IntPtr _workerW = IntPtr.Zero;

    /// <summary>
    /// Docks the window to the desktop layer (WorkerW). Call after the window is created/shown.
    /// </summary>
    public static bool DockToDesktop(Window window)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero)
            {
                window.SourceInitialized += (_, _) => DockToDesktop(window);
                return false;
            }

            EnsureWorkerW();
            if (_workerW == IntPtr.Zero)
                return false;

            // Remove WS_EX_APPWINDOW so it doesn't show in taskbar/alt-tab
            var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle & ~WS_EX_APPWINDOW | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);

            // Parent to WorkerW
            SetParent(hwnd, _workerW);

            // Ensure correct z-order: behind progman but above wallpaper
            SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);

            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Undocks the window from desktop layer, returning to normal top-level window.
    /// </summary>
    public static void UndockFromDesktop(Window window)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            // Restore normal extended style
            var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle & ~WS_EX_TOOLWINDOW & ~WS_EX_NOACTIVATE | WS_EX_APPWINDOW);

            // Reparent to desktop (null parent)
            SetParent(hwnd, IntPtr.Zero);

            // Put back in normal z-order
            SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }
        catch { }
    }

    /// <summary>
    /// Enables click-through mode (mouse events pass through to windows below).
    /// Useful for purely decorative widgets like Rainmeter skins.
    /// </summary>
    public static void SetClickThrough(Window window, bool enabled)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            if (enabled)
            {
                // Add click-through and layered flags
                SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT | WS_EX_LAYERED);
                SetLayeredWindowAttributes(hwnd, 0, 255, LWA_ALPHA);
            }
            else
            {
                // Remove click-through, keep layered for transparency
                SetWindowLong(hwnd, GWL_EXSTYLE, exStyle & ~WS_EX_TRANSPARENT | WS_EX_LAYERED);
                SetLayeredWindowAttributes(hwnd, 0, (byte)(255 * window.Opacity), LWA_ALPHA);
            }
        }
        catch { }
    }

    private static void EnsureWorkerW()
    {
        if (_workerW != IntPtr.Zero) return;

        _progman = FindWindow("Progman", null);
        if (_progman == IntPtr.Zero) return;

        // Send 0x052C to Progman to spawn WorkerW (undocumented but standard for Rainmeter/Wallpaper Engine)
        const uint SPI_SETWORKAREA = 0x052C;
        SendMessageTimeout(_progman, SPI_SETWORKAREA, IntPtr.Zero, IntPtr.Zero, 0x0002, 1000, out _);

        // Enumerate windows to find the WorkerW that hosts the desktop icons (SHELLDLL_DefView)
        // The "real" WorkerW we want is the one that has a SHELLDLL_DefView child.
        EnumWindows((hWnd, lParam) =>
        {
            var sb = new System.Text.StringBuilder(256);
            GetClassName(hWnd, sb, sb.Capacity);
            if (sb.ToString() == "WorkerW")
            {
                // Check if this WorkerW has a SHELLDLL_DefView child (the desktop icons container)
                var defView = FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (defView != IntPtr.Zero)
                {
                    _workerW = hWnd;
                    return false; // stop enumeration
                }
            }
            return true;
        }, IntPtr.Zero);
    }

    // P/Invoke constants
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_APPWINDOW = 0x00040000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_LAYERED = 0x00080000;
    private const int LWA_ALPHA = 0x00000002;
    private static readonly IntPtr HWND_BOTTOM = new(1);
    private static readonly IntPtr HWND_NOTOPMOST = new(-2);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);
}