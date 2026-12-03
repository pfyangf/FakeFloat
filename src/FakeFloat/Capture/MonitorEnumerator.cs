using System.Runtime.InteropServices;
using FakeFloat.Models;
using FakeFloat.Native;

namespace FakeFloat.Capture;

internal static class MonitorEnumerator
{
    public static IReadOnlyList<MonitorEntry> Enumerate()
    {
        var results = new List<MonitorEntry>();
        NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr hdc, ref RECT rect, IntPtr data) =>
        {
            var info = new MONITORINFOEX
            {
                Size = Marshal.SizeOf<MONITORINFOEX>()
            };
            if (!NativeMethods.GetMonitorInfo(hMonitor, ref info))
            {
                return true;
            }

            results.Add(new MonitorEntry
            {
                Handle = hMonitor,
                DeviceName = info.DeviceName,
                FriendlyName = GetFriendlyName(info.DeviceName),
                Bounds = info.Monitor,
                IsPrimary = (info.Flags & 1) != 0
            });
            return true;
        }, IntPtr.Zero);

        return results
            .OrderByDescending(m => m.IsPrimary)
            .ThenBy(m => m.Bounds.Left)
            .ThenBy(m => m.Bounds.Top)
            .ToArray();
    }

    public static MonitorEntry? FindByHandle(IntPtr handle)
        => Enumerate().FirstOrDefault(m => m.Handle == handle);

    public static MonitorEntry? FindContaining(int x, int y, int width, int height)
    {
        var target = new RECT { Left = x, Top = y, Right = x + width, Bottom = y + height };
        MonitorEntry? best = null;
        int bestArea = 0;
        foreach (var monitor in Enumerate())
        {
            if (monitor.Bounds.Intersects(target, out RECT intersection) && intersection.Area > bestArea)
            {
                best = monitor;
                bestArea = intersection.Area;
            }
        }

        return best;
    }

    private static string GetFriendlyName(string deviceName)
    {
        var display = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        if (NativeMethods.EnumDisplayDevices(deviceName, 0, ref display, 0)
            && !string.IsNullOrWhiteSpace(display.DeviceString))
        {
            return display.DeviceString;
        }

        return deviceName;
    }
}
