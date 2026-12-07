using System.Runtime.InteropServices;
using Windows.Graphics.Capture;
using WinRT;

namespace FakeFloat.Capture;

internal static class GraphicsCaptureItemFactory
{
    private static readonly Guid GraphicsCaptureItemIid = new("79C3F95B-31F7-4EC2-A464-632EF5D30760");

    public static GraphicsCaptureItem CreateForWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            throw new ArgumentException("窗口句柄无效。", nameof(hwnd));
        }

        IGraphicsCaptureItemInterop interop = GetInterop();
        Guid iid = GraphicsCaptureItemIid;
        int hr = interop.CreateForWindow(hwnd, ref iid, out IntPtr unknown);
        Marshal.ThrowExceptionForHR(hr);
        if (unknown == IntPtr.Zero)
        {
            throw new InvalidOperationException("无法为该窗口创建捕获项（系统返回了空指针）。");
        }

        try
        {
            GraphicsCaptureItem? item = MarshalInterface<GraphicsCaptureItem>.FromAbi(unknown);
            if (item is null)
            {
                throw new InvalidOperationException("无法为该窗口创建捕获项（WinRT 对象为空）。");
            }

            return item;
        }
        finally
        {
            Marshal.Release(unknown);
        }
    }

    public static GraphicsCaptureItem CreateForMonitor(IntPtr hMonitor)
    {
        if (hMonitor == IntPtr.Zero)
        {
            throw new ArgumentException("显示器句柄无效。", nameof(hMonitor));
        }

        IGraphicsCaptureItemInterop interop = GetInterop();
        Guid iid = GraphicsCaptureItemIid;
        int hr = interop.CreateForMonitor(hMonitor, ref iid, out IntPtr unknown);
        Marshal.ThrowExceptionForHR(hr);
        if (unknown == IntPtr.Zero)
        {
            throw new InvalidOperationException("无法为该显示器创建捕获项（系统返回了空指针）。");
        }

        try
        {
            GraphicsCaptureItem? item = MarshalInterface<GraphicsCaptureItem>.FromAbi(unknown);
            if (item is null)
            {
                throw new InvalidOperationException("无法为该显示器创建捕获项（WinRT 对象为空）。");
            }

            return item;
        }
        finally
        {
            Marshal.Release(unknown);
        }
    }

    private static IGraphicsCaptureItemInterop GetInterop()
    {
        // Prefer the CsWinRT projection helper. The older ActivationFactory +
        // Marshal.GetObjectForIUnknown path can yield a null RCW and then NRE
        // on the first CreateForWindow/CreateForMonitor call.
        IGraphicsCaptureItemInterop? interop = GraphicsCaptureItem.As<IGraphicsCaptureItemInterop>();
        if (interop is null)
        {
            throw new InvalidOperationException("无法获取 Windows 图形捕获互操作接口（GraphicsCaptureItem.As 返回空）。");
        }

        return interop;
    }

}

[ComImport]
[Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IGraphicsCaptureItemInterop
{
    [PreserveSig]
    int CreateForWindow(IntPtr window, [In] ref Guid iid, out IntPtr result);

    [PreserveSig]
    int CreateForMonitor(IntPtr monitor, [In] ref Guid iid, out IntPtr result);
}
