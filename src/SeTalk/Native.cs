using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SeTalk;

internal static class Native
{
    public const int HotkeyMessage = 0x0312;
    public const int ClipboardHotkey = 1;
    public const uint CtrlAltNoRepeat = 0x4003;
    public const int Space = 0x20;

    [DllImport("user32.dll")]
    public static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, int key);

    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr window, int id);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern IntPtr WindowFromPoint(System.Drawing.Point point);

    [DllImport("user32.dll")]
    public static extern IntPtr GetAncestor(IntPtr window, uint flags);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int key);

    [DllImport("user32.dll")]
    public static extern uint GetDoubleClickTime();

    [DllImport("user32.dll")]
    public static extern uint GetDpiForWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr window, int index, int value);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y,
        int width, int height, uint flags);

    public static void MakePassive(Window window)
    {
        const int extendedStyle = -20, noActivate = 0x08000000, toolWindow = 0x80;
        var hwnd = new WindowInteropHelper(window).EnsureHandle();
        SetWindowLong(hwnd, extendedStyle, GetWindowLong(hwnd, extendedStyle) | noActivate | toolWindow);
    }

    public static void Move(Window window, int x, int y)
    {
        const uint noSize = 1, noZOrder = 4, noActivate = 16;
        SetWindowPos(new WindowInteropHelper(window).Handle, IntPtr.Zero, x, y, 0, 0,
            noSize | noZOrder | noActivate);
    }
}
