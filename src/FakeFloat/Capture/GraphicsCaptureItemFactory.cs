using System.Runtime.InteropServices;
using Windows.Graphics.Capture;
using WinRT;

namespace FakeFloat.Capture;

internal static class GraphicsCaptureItemFactory
{
    private static readonly Guid GraphicsCaptureItemIid = new("79C3F95B-31F7-4EC2-A464-632EF5D30760");

    public static GraphicsCaptureItem CreateForWindow(IntPtr hwnd)
    {
        var interop = GetInterop();
        Guid iid = GraphicsCaptureItemIid;
        int hr = interop.CreateForWindow(hwnd, ref iid, out IntPtr unknown);
        Marshal.ThrowExceptionForHR(hr);
        try
        {
            return MarshalInterface<GraphicsCaptureItem>.FromAbi(unknown);
        }
        finally
        {
            Marshal.Release(unknown);
        }
    }

    public static GraphicsCaptureItem CreateForMonitor(IntPtr hMonitor)
    {
        var interop = GetInterop();
        Guid iid = GraphicsCaptureItemIid;
        int hr = interop.CreateForMonitor(hMonitor, ref iid, out IntPtr unknown);
        Marshal.ThrowExceptionForHR(hr);
        try
        {
            return MarshalInterface<GraphicsCaptureItem>.FromAbi(unknown);
        }
        finally
        {
            Marshal.Release(unknown);
        }
    }

    private static IGraphicsCaptureItemInterop GetInterop()
    {
        IObjectReference factory = ActivationFactory.Get("Windows.Graphics.Capture.GraphicsCaptureItem");
        Guid iid = typeof(IGraphicsCaptureItemInterop).GUID;
        IntPtr factoryPtr = factory.ThisPtr;
        Marshal.ThrowExceptionForHR(Marshal.QueryInterface(factoryPtr, ref iid, out IntPtr interopPtr));
        try
        {
            return (IGraphicsCaptureItemInterop)Marshal.GetObjectForIUnknown(interopPtr);
        }
        finally
        {
            Marshal.Release(interopPtr);
        }
    }

    [ComImport]
    [Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IGraphicsCaptureItemInterop
    {
        [PreserveSig]
        int CreateForWindow(IntPtr window, [In] ref Guid iid, out IntPtr result);

        [PreserveSig]
        int CreateForMonitor(IntPtr monitor, [In] ref Guid iid, out IntPtr result);
    }
}
