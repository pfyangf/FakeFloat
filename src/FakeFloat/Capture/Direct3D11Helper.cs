using System.Runtime.InteropServices;
using SharpGen.Runtime;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Windows.Graphics.DirectX.Direct3D11;
using WinRT;
using static Vortice.Direct3D11.D3D11;

namespace FakeFloat.Capture;

internal static class Direct3D11Helper
{
    private static readonly Guid Id3D11Texture2D = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
    private static readonly FeatureLevel[] FeatureLevels =
    [
        FeatureLevel.Level_11_1,
        FeatureLevel.Level_11_0,
        FeatureLevel.Level_10_1,
        FeatureLevel.Level_10_0
    ];

    public static (ID3D11Device Device, ID3D11DeviceContext Context, IDirect3DDevice WinRtDevice) CreateDevices()
    {
        if (!TryCreateDevice(DriverType.Hardware, out ID3D11Device? device, out ID3D11DeviceContext? context)
            || device is null
            || context is null)
        {
            if (!TryCreateDevice(DriverType.Warp, out device, out context)
                || device is null
                || context is null)
            {
                throw new InvalidOperationException("无法创建 Direct3D 11 设备，硬件加速与 WARP 都失败了。");
            }
        }

        IDirect3DDevice winRtDevice = CreateWinRtDevice(device);
        return (device, context, winRtDevice);
    }

    private static bool TryCreateDevice(
        DriverType driverType,
        out ID3D11Device? device,
        out ID3D11DeviceContext? context)
    {
        Result result = D3D11CreateDevice(
            null,
            driverType,
            DeviceCreationFlags.BgraSupport,
            FeatureLevels,
            out ID3D11Device createdDevice,
            out ID3D11DeviceContext createdContext);

        if (result.Failure)
        {
            device = null;
            context = null;
            return false;
        }

        device = createdDevice;
        context = createdContext;
        return true;
    }

    public static IDirect3DDevice CreateWinRtDevice(ID3D11Device device)
    {
        ArgumentNullException.ThrowIfNull(device);

        using IDXGIDevice dxgiDevice = device.QueryInterface<IDXGIDevice>();

        IntPtr dxgiPointer = dxgiDevice.NativePointer;
        if (dxgiPointer == IntPtr.Zero)
        {
            throw new InvalidOperationException("DXGI 设备指针为空，无法创建 WinRT Direct3D 设备。");
        }

        int hr = Native.NativeMethods.CreateDirect3D11DeviceFromDXGIDevice(dxgiPointer, out IntPtr inspectable);
        Marshal.ThrowExceptionForHR(hr);
        if (inspectable == IntPtr.Zero)
        {
            throw new InvalidOperationException("CreateDirect3D11DeviceFromDXGIDevice 返回了空的 WinRT 设备指针。");
        }

        try
        {
            IDirect3DDevice? winRtDevice = MarshalInspectable<IDirect3DDevice>.FromAbi(inspectable);
            if (winRtDevice is null)
            {
                throw new InvalidOperationException("无法把 DXGI 设备包装为 WinRT IDirect3DDevice（结果为空）。");
            }

            return winRtDevice;
        }
        finally
        {
            Marshal.Release(inspectable);
        }
    }

    public static ID3D11Texture2D CreateTextureFromSurface(IDirect3DSurface surface)
    {
        IntPtr unknown = MarshalInspectable<IDirect3DSurface>.FromManaged(surface);
        try
        {
            Guid accessIid = typeof(IDirect3DDxgiInterfaceAccess).GUID;
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(unknown, ref accessIid, out IntPtr accessPtr));
            try
            {
                var access = (IDirect3DDxgiInterfaceAccess)Marshal.GetObjectForIUnknown(accessPtr);
                Guid textureIid = Id3D11Texture2D;
                Marshal.ThrowExceptionForHR(access.GetInterface(ref textureIid, out IntPtr texturePtr));
                return new ID3D11Texture2D(texturePtr);
            }
            finally
            {
                Marshal.Release(accessPtr);
            }
        }
        finally
        {
            Marshal.Release(unknown);
        }
    }

    [ComImport]
    [Guid("A9B3D012-3DF2-4EE3-B8D1-8695F457D3C1")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDirect3DDxgiInterfaceAccess
    {
        [PreserveSig]
        int GetInterface([In] ref Guid iid, out IntPtr result);
    }
}
