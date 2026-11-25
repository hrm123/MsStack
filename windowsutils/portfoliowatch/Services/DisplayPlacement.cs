using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace PortfolioWatch.Services;

public static class DisplayPlacement
{
    private const int MonitorInfoPrimary = 1;

    private static readonly MonitorEnumProc EnumProc = OnMonitor;

    private static RECT _primary;
    private static bool _found;

    public static void DockTop(Window window, double heightDip)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Height = heightDip;

        if (TryGetPrimary(out RECT pixels))
        {
            DpiScale dpi = VisualTreeHelper.GetDpi(window);
            double scaleX = dpi.DpiScaleX <= 0 ? 1 : dpi.DpiScaleX;
            double scaleY = dpi.DpiScaleY <= 0 ? 1 : dpi.DpiScaleY;
            window.Left = pixels.Left / scaleX;
            window.Top = pixels.Top / scaleY;
            window.Width = Math.Max(640, (pixels.Right - pixels.Left) / scaleX);
            return;
        }

        window.Left = 0;
        window.Top = 0;
        window.Width = SystemParameters.PrimaryScreenWidth;
    }

    public static void DockRight(Window window, double widthDip)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Width = widthDip;

        if (TryGetPrimary(out RECT pixels))
        {
            DpiScale dpi = VisualTreeHelper.GetDpi(window);
            double scaleX = dpi.DpiScaleX <= 0 ? 1 : dpi.DpiScaleX;
            double scaleY = dpi.DpiScaleY <= 0 ? 1 : dpi.DpiScaleY;
            double screenHeight = (pixels.Bottom - pixels.Top) / scaleY;
            double screenWidth = (pixels.Right - pixels.Left) / scaleX;
            window.Top = pixels.Top / scaleY;
            window.Height = Math.Max(480, screenHeight);
            window.Left = pixels.Left / scaleX + screenWidth - widthDip;
            return;
        }

        window.Top = 0;
        window.Height = SystemParameters.PrimaryScreenHeight;
        window.Left = Math.Max(0, SystemParameters.PrimaryScreenWidth - widthDip);
    }

    private static bool TryGetPrimary(out RECT pixels)
    {
        _found = false;
        _primary = default;
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, EnumProc, IntPtr.Zero);
        pixels = _primary;
        return _found;
    }

    private static bool OnMonitor(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (GetMonitorInfo(monitor, ref info) && (info.Flags & MonitorInfoPrimary) != 0)
        {
            _primary = info.Monitor;
            _found = true;
        }

        return true;
    }

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo
    {
        public int Size;
        public RECT Monitor;
        public RECT Work;
        public int Flags;
    }
}
