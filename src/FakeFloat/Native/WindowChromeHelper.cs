using System.Windows;
using System.Windows.Interop;

namespace FakeFloat.Native;

internal static class WindowChromeHelper
{
    public static void Prepare(Window window)
    {
        var hwnd = new WindowInteropHelper(window).EnsureHandle();
        NativeMethods.SetWindowDisplayAffinity(hwnd, (uint)NativeMethods.WdaExcludeFromCapture);
        int preference = NativeMethods.DwmwcpRound;
        NativeMethods.DwmSetWindowAttribute(
            hwnd,
            NativeMethods.DwmwaWindowCornerPreference,
            ref preference,
            sizeof(int));
    }

    public static void Place(Window window, int x, int y, int width, int height)
    {
        var hwnd = new WindowInteropHelper(window).EnsureHandle();
        NativeMethods.SetWindowPos(
            hwnd,
            IntPtr.Zero,
            x,
            y,
            width,
            height,
            NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate);
    }
}
