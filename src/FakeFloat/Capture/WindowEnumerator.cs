using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FakeFloat.Models;
using FakeFloat.Native;

namespace FakeFloat.Capture;

internal static class WindowEnumerator
{
    public static IReadOnlyList<WindowEntry> Enumerate()
    {
        var results = new List<WindowEntry>();
        uint currentPid = (uint)Environment.ProcessId;

        NativeMethods.EnumWindows((hWnd, _) =>
        {
            if (!IsCandidate(hWnd, currentPid))
            {
                return true;
            }

            string title = NativeMethods.GetWindowTitle(hWnd);
            if (string.IsNullOrWhiteSpace(title))
            {
                return true;
            }

            string processName = GetProcessName(hWnd);
            results.Add(new WindowEntry
            {
                Handle = hWnd,
                Title = title,
                ProcessName = processName,
                Icon = TryGetIcon(hWnd)
            });
            return true;
        }, IntPtr.Zero);

        return results
            .OrderBy(w => w.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    private static bool IsCandidate(IntPtr hWnd, uint currentPid)
    {
        if (!NativeMethods.IsWindowVisible(hWnd) || NativeMethods.IsIconic(hWnd))
        {
            return false;
        }

        NativeMethods.GetWindowThreadProcessId(hWnd, out uint pid);
        if (pid == currentPid || pid == 0)
        {
            return false;
        }

        if (NativeMethods.DwmGetWindowAttribute(hWnd, NativeMethods.DwmwaCloaked, out int cloaked, sizeof(int)) == 0
            && cloaked != 0)
        {
            return false;
        }

        IntPtr owner = NativeMethods.GetWindow(hWnd, NativeMethods.GwOwner);
        long exStyle = NativeMethods.GetWindowLongPtr(hWnd, NativeMethods.GwlExStyle).ToInt64();
        bool isTool = (exStyle & NativeMethods.WsExToolWindow) != 0;
        bool isApp = (exStyle & NativeMethods.WsExAppWindow) != 0;
        if (isTool && !isApp)
        {
            return false;
        }

        if (owner != IntPtr.Zero && !isApp)
        {
            return false;
        }

        if (!NativeMethods.GetWindowRect(hWnd, out RECT rect) || rect.Width <= 0 || rect.Height <= 0)
        {
            return false;
        }

        string className = NativeMethods.GetWindowClass(hWnd);
        if (className is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "NotifyIconOverflowWindow")
        {
            return false;
        }

        return true;
    }

    private static string GetProcessName(IntPtr hWnd)
    {
        try
        {
            NativeMethods.GetWindowThreadProcessId(hWnd, out uint pid);
            using var process = Process.GetProcessById((int)pid);
            return process.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static ImageSource? TryGetIcon(IntPtr hWnd)
    {
        IntPtr icon = NativeMethods.SendMessage(hWnd, NativeMethods.WmGetIcon, new IntPtr(NativeMethods.IconSmall2), IntPtr.Zero);
        if (icon == IntPtr.Zero)
        {
            icon = NativeMethods.SendMessage(hWnd, NativeMethods.WmGetIcon, new IntPtr(NativeMethods.IconSmall), IntPtr.Zero);
        }

        if (icon == IntPtr.Zero)
        {
            icon = NativeMethods.SendMessage(hWnd, NativeMethods.WmGetIcon, new IntPtr(NativeMethods.IconBig), IntPtr.Zero);
        }

        if (icon == IntPtr.Zero)
        {
            icon = NativeMethods.GetClassLongPtr(hWnd, NativeMethods.GclpHIconSm);
        }

        if (icon == IntPtr.Zero)
        {
            icon = NativeMethods.GetClassLongPtr(hWnd, NativeMethods.GclpHIcon);
        }

        if (icon == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var source = Imaging.CreateBitmapSourceFromHIcon(
                icon,
                Int32Rect.Empty,
                BitmapSizeOptions.FromWidthAndHeight(16, 16));
            source.Freeze();
            return source;
        }
        catch
        {
            return null;
        }
    }
}
