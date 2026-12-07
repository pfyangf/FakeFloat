using System.Collections.ObjectModel;
using System.Windows;
using FakeFloat.Capture;
using FakeFloat.Models;
using FakeFloat.Native;
using FakeFloat.Windows;
using Windows.Graphics;
using Windows.Graphics.Capture;

namespace FakeFloat.Services;

public sealed class FloaterManager : IDisposable
{
    private readonly object _deviceSync = new();
    private CaptureGpu? _gpu;
    private int _placementIndex;
    private bool _disposed;

    public ObservableCollection<FloaterViewModel> Floaters { get; } = [];

    public FloaterViewModel StartWindow(WindowEntry window, double opacity, int fps)
    {
        if (!NativeMethods.IsWindow(window.Handle))
        {
            throw new InvalidOperationException("窗口已关闭，无法捕获。");
        }

        GraphicsCaptureItem item = GraphicsCaptureItemFactory.CreateForWindow(window.Handle);
        string title = string.IsNullOrWhiteSpace(window.Title) ? "窗口浮窗" : window.Title;
        return Start(item, CaptureSourceKind.Window, title, opacity, fps, crop: null);
    }

    public FloaterViewModel StartMonitor(MonitorEntry monitor, double opacity, int fps)
    {
        GraphicsCaptureItem item = GraphicsCaptureItemFactory.CreateForMonitor(monitor.Handle);
        return Start(item, CaptureSourceKind.Monitor, monitor.DisplayName, opacity, fps, crop: null);
    }

    public FloaterViewModel StartRegion(int virtualX, int virtualY, int width, int height, double opacity, int fps)
    {
        MonitorEntry monitor = MonitorEnumerator.FindContaining(virtualX, virtualY, width, height)
            ?? throw new InvalidOperationException("找不到与所选区域相交的显示器。");

        var selected = new RECT
        {
            Left = virtualX,
            Top = virtualY,
            Right = virtualX + width,
            Bottom = virtualY + height
        };
        if (!monitor.Bounds.Intersects(selected, out RECT intersection)
            || intersection.Width < 8
            || intersection.Height < 8)
        {
            throw new InvalidOperationException("所选区域太小，或未能落在同一台显示器上。");
        }

        var crop = new RectInt32
        {
            X = intersection.Left - monitor.Bounds.Left,
            Y = intersection.Top - monitor.Bounds.Top,
            Width = intersection.Width,
            Height = intersection.Height
        };

        GraphicsCaptureItem item = GraphicsCaptureItemFactory.CreateForMonitor(monitor.Handle);
        string title = $"区域 {crop.Width}×{crop.Height} · {monitor.FriendlyName}";
        return Start(item, CaptureSourceKind.Region, title, opacity, fps, crop);
    }

    public void CloseAll()
    {
        foreach (FloaterViewModel floater in Floaters.ToArray())
        {
            floater.Close();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        CloseAll();
        lock (_deviceSync)
        {
            _gpu?.Dispose();
            _gpu = null;
        }
    }

    private FloaterViewModel Start(
        GraphicsCaptureItem item,
        CaptureSourceKind kind,
        string title,
        double opacity,
        int fps,
        RectInt32? crop)
    {
        EnsureDevices();
        if (_gpu?.WinRtDevice is null)
        {
            throw new InvalidOperationException("Direct3D / WinRT 捕获设备尚未就绪。");
        }

        var session = new CaptureSession(_gpu)
        {
            Fps = fps,
            Crop = crop
        };

        var viewModel = new FloaterViewModel
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            Title = title,
            Opacity = opacity,
            Fps = fps
        };

        var window = new FloaterWindow(session, viewModel);

        void OnSourceClosed(object? sender, EventArgs args)
        {
            window.Dispatcher.InvokeAsync(() =>
            {
                if (window.IsLoaded || window.IsVisible)
                {
                    window.Close();
                }
            });
        }

        session.SourceClosed += OnSourceClosed;
        viewModel.CloseRequested = () =>
        {
            if (window.IsLoaded || window.IsVisible)
            {
                window.Close();
            }
        };
        viewModel.ShowRequested = () =>
        {
            if (window.IsVisible)
            {
                window.Activate();
            }
        };
        viewModel.OpacityChanged += (_, value) => window.Opacity = value;
        viewModel.FpsChanged += (_, value) => session.Fps = value;

        window.Closed += (_, _) =>
        {
            session.SourceClosed -= OnSourceClosed;
            session.Dispose();
            Floaters.Remove(viewModel);
        };

        Place(window, item, crop);
        window.Opacity = Math.Clamp(opacity, 0.2, 1.0);
        window.Show();

        try
        {
            session.Start(item);
        }
        catch
        {
            window.Close();
            throw;
        }

        Floaters.Add(viewModel);
        return viewModel;
    }

    private void Place(FloaterWindow window, GraphicsCaptureItem item, RectInt32? crop)
    {
        int sourceWidth = crop?.Width ?? Math.Max(1, item.Size.Width);
        int sourceHeight = crop?.Height ?? Math.Max(1, item.Size.Height);
        double width = Math.Clamp(sourceWidth * 0.4, 280, 720);
        double height = Math.Clamp(width * sourceHeight / (double)sourceWidth, 160, 540);
        window.Width = width;
        window.Height = height;

        double workWidth = SystemParameters.WorkArea.Width;
        double workHeight = SystemParameters.WorkArea.Height;
        int index = _placementIndex++;
        double offset = (index % 6) * 28;
        window.Left = Math.Max(24, workWidth - width - 36 - offset);
        window.Top = Math.Max(24, workHeight - height - 48 - offset);
    }

    private void EnsureDevices()
    {
        lock (_deviceSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_gpu is not null)
            {
                return;
            }

            _gpu = CaptureGpu.Create();
        }
    }
}
