using System.Diagnostics;
using FakeFloat.Models;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Windows.Foundation.Metadata;
using Windows.Graphics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;

namespace FakeFloat.Capture;

internal sealed class CaptureSession : IDisposable
{
    private readonly object _sync = new();
    private readonly CaptureGpu _gpu;

    private GraphicsCaptureItem? _item;
    private Direct3D11CaptureFramePool? _framePool;
    private GraphicsCaptureSession? _session;
    private ID3D11Texture2D? _staging;
    private SizeInt32 _itemSize;
    private byte[] _writeBuffer = [];
    private byte[] _readBuffer = [];
    private long _lastFrameTimestamp;
    private bool _disposed;
    private bool _frameQueued;

    public CaptureSession(CaptureGpu gpu)
    {
        _gpu = gpu;
    }

    public int Fps { get; set; } = 30;

    public RectInt32? Crop { get; set; }

    public SizeInt32 ContentSize => _itemSize;

    public event EventHandler<FrameReadyEventArgs>? FrameArrived;

    public event EventHandler? SourceClosed;

    public void Start(GraphicsCaptureItem item)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _item = item;
        _itemSize = item.Size;
        item.Closed += OnItemClosed;

        _framePool = Direct3D11CaptureFramePool.CreateFreeThreaded(
            _gpu.WinRtDevice,
            DirectXPixelFormat.B8G8R8A8UIntNormalized,
            2,
            item.Size);
        _framePool.FrameArrived += OnFrameArrived;

        _session = _framePool.CreateCaptureSession(item);
        TrySetCursorCapture(_session, true);
        TrySetBorderRequired(_session, false);
        _session.StartCapture();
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
            TearDownUnsafe();
        }

        GC.SuppressFinalize(this);
    }

    private void TearDownUnsafe()
    {
        if (_session is not null)
        {
            _session.Dispose();
            _session = null;
        }

        if (_framePool is not null)
        {
            _framePool.FrameArrived -= OnFrameArrived;
            _framePool.Dispose();
            _framePool = null;
        }

        if (_item is not null)
        {
            _item.Closed -= OnItemClosed;
            _item = null;
        }

        _staging?.Dispose();
        _staging = null;
    }

    private void OnItemClosed(GraphicsCaptureItem sender, object args)
    {
        SourceClosed?.Invoke(this, EventArgs.Empty);
    }

    private void OnFrameArrived(Direct3D11CaptureFramePool sender, object args)
    {
        FrameReadyEventArgs? ready = null;
        SizeInt32? recreate = null;

        lock (_sync)
        {
            if (_disposed || _framePool is null)
            {
                return;
            }

            using Direct3D11CaptureFrame? frame = _framePool.TryGetNextFrame();
            if (frame is null)
            {
                return;
            }

            long now = Stopwatch.GetTimestamp();
            long minInterval = Stopwatch.Frequency / Math.Max(1, Fps);
            if (_lastFrameTimestamp != 0 && now - _lastFrameTimestamp < minInterval)
            {
                return;
            }

            if (_frameQueued)
            {
                return;
            }

            try
            {
                ready = CopyFrame(frame);
                _lastFrameTimestamp = now;
                _frameQueued = true;
                if (frame.ContentSize.Width != _itemSize.Width || frame.ContentSize.Height != _itemSize.Height)
                {
                    recreate = frame.ContentSize;
                }
            }
            catch
            {
                // The next frame may succeed (for example after a mode change).
                return;
            }
        }

        if (recreate is { } newSize)
        {
            lock (_sync)
            {
                if (!_disposed && _framePool is not null)
                {
                    _itemSize = newSize;
                    _framePool.Recreate(_gpu.WinRtDevice, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, newSize);
                }
            }
        }

        if (ready is not null)
        {
            FrameArrived?.Invoke(this, ready);
        }
    }

    /// <summary>
    /// Lets the capture thread know the UI has finished presenting the last queued frame.
    /// </summary>
    public void MarkFramePresented()
    {
        _frameQueued = false;
    }

    private FrameReadyEventArgs CopyFrame(Direct3D11CaptureFrame frame)
    {
        return _gpu.Execute(() => CopyFrameCore(frame));
    }

    private FrameReadyEventArgs CopyFrameCore(Direct3D11CaptureFrame frame)
    {
        using ID3D11Texture2D source = Direct3D11Helper.CreateTextureFromSurface(frame.Surface);
        Texture2DDescription description = source.Description;
        EnsureStaging(description);

        _gpu.Context.CopyResource(_staging, source);
        _gpu.Context.Map(_staging, 0, MapMode.Read, Vortice.Direct3D11.MapFlags.None, out MappedSubresource mapped);
        try
        {
            int contentWidth = Math.Max(1, frame.ContentSize.Width);
            int contentHeight = Math.Max(1, frame.ContentSize.Height);
            int cropX = 0;
            int cropY = 0;
            int width = contentWidth;
            int height = contentHeight;

            if (Crop is { } crop)
            {
                cropX = Math.Clamp(crop.X, 0, contentWidth - 1);
                cropY = Math.Clamp(crop.Y, 0, contentHeight - 1);
                width = Math.Clamp(crop.Width, 1, contentWidth - cropX);
                height = Math.Clamp(crop.Height, 1, contentHeight - cropY);
            }

            int stride = width * 4;
            int length = stride * height;
            if (_writeBuffer.Length != length)
            {
                _writeBuffer = new byte[length];
            }

            unsafe
            {
                byte* srcBase = (byte*)mapped.DataPointer;
                fixed (byte* dstBase = _writeBuffer)
                {
                    for (int y = 0; y < height; y++)
                    {
                        byte* src = srcBase + ((nint)(y + cropY) * mapped.RowPitch) + (cropX * 4);
                        byte* dst = dstBase + (y * stride);
                        Buffer.MemoryCopy(src, dst, stride, stride);
                    }
                }
            }

            (_writeBuffer, _readBuffer) = (_readBuffer, _writeBuffer);
            return new FrameReadyEventArgs
            {
                Pixels = _readBuffer,
                Width = width,
                Height = height
            };
        }
        finally
        {
            _gpu.Context.Unmap(_staging, 0);
        }
    }

    private void EnsureStaging(Texture2DDescription sourceDescription)
    {
        if (_staging is not null
            && _staging.Description.Width == sourceDescription.Width
            && _staging.Description.Height == sourceDescription.Height
            && _staging.Description.Format == sourceDescription.Format)
        {
            return;
        }

        _staging?.Dispose();
        var stagingDescription = new Texture2DDescription
        {
            Width = Math.Max(1, sourceDescription.Width),
            Height = Math.Max(1, sourceDescription.Height),
            MipLevels = 1,
            ArraySize = 1,
            Format = sourceDescription.Format == Format.Unknown ? Format.B8G8R8A8_UNorm : sourceDescription.Format,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Staging,
            BindFlags = BindFlags.None,
            CPUAccessFlags = CpuAccessFlags.Read,
            MiscFlags = ResourceOptionFlags.None
        };
        _staging = _gpu.Device.CreateTexture2D(stagingDescription);
    }

    private static void TrySetCursorCapture(GraphicsCaptureSession session, bool enabled)
    {
        if (ApiInformation.IsPropertyPresent("Windows.Graphics.Capture.GraphicsCaptureSession", nameof(GraphicsCaptureSession.IsCursorCaptureEnabled)))
        {
            session.IsCursorCaptureEnabled = enabled;
        }
    }

    private static void TrySetBorderRequired(GraphicsCaptureSession session, bool required)
    {
        // IsBorderRequired is only available on newer Windows builds; keep this reflection-based
        // so the project still compiles against the 19041 targeting pack.
        try
        {
            System.Reflection.PropertyInfo? property = session.GetType().GetProperty("IsBorderRequired");
            if (property is null || !property.CanWrite)
            {
                return;
            }

            property.SetValue(session, required);
        }
        catch (UnauthorizedAccessException)
        {
            // Unpackaged apps may not be allowed to hide the system capture border.
        }
        catch (Exception)
        {
            // Older OS builds simply lack the property implementation.
        }
    }
}
