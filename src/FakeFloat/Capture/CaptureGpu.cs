using Vortice.Direct3D11;
using Windows.Graphics.DirectX.Direct3D11;

namespace FakeFloat.Capture;

internal sealed class CaptureGpu : IDisposable
{
    private readonly object _sync = new();
    private bool _disposed;

    public CaptureGpu(ID3D11Device device, ID3D11DeviceContext context, IDirect3DDevice winRtDevice)
    {
        Device = device;
        Context = context;
        WinRtDevice = winRtDevice;
    }

    public ID3D11Device Device { get; }

    public ID3D11DeviceContext Context { get; }

    public IDirect3DDevice WinRtDevice { get; }

    public static CaptureGpu Create()
    {
        (ID3D11Device device, ID3D11DeviceContext context, IDirect3DDevice winRtDevice) = Direct3D11Helper.CreateDevices();
        return new CaptureGpu(device, context, winRtDevice);
    }

    public void Execute(Action action)
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            action();
        }
    }

    public T Execute<T>(Func<T> action)
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return action();
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Context.Dispose();
            Device.Dispose();
        }
    }
}
