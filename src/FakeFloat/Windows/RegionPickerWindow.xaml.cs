using System.Windows;
using System.Windows.Input;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using System.Windows.Interop;
using System.Windows.Media;
using FakeFloat.Models;
using FakeFloat.Native;

namespace FakeFloat.Windows;

public partial class RegionPickerWindow : Window
{
    private readonly RegionPickController _controller;
    private readonly MonitorEntry _monitor;
    private double _dpiScale = 1.0;

    internal RegionPickerWindow(RegionPickController controller, MonitorEntry monitor)
    {
        _controller = controller;
        _monitor = monitor;
        InitializeComponent();
        _controller.Changed += OnSelectionChanged;
        Loaded += OnLoaded;
        Closed += (_, _) => _controller.Changed -= OnSelectionChanged;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowChromeHelper.Prepare(this);
        WindowChromeHelper.Place(
            this,
            _monitor.Bounds.Left,
            _monitor.Bounds.Top,
            _monitor.Bounds.Width,
            _monitor.Bounds.Height);
        var hwnd = new WindowInteropHelper(this).Handle;
        uint dpi = NativeMethods.GetDpiForWindow(hwnd);
        _dpiScale = dpi == 0 ? 1.0 : dpi / 96.0;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Activate();
        Focus();
        UpdateMask();
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        CaptureMouse();
        _controller.Begin();
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_controller.Origin is not null)
        {
            _controller.Track();
        }
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        if (_controller.Origin is not null)
        {
            _controller.CompleteFromMouse();
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _controller.Cancel();
            e.Handled = true;
        }
        else if (e.Key is Key.Enter or Key.Return)
        {
            _controller.Confirm();
            e.Handled = true;
        }
    }

    private void OnSelectionChanged()
    {
        Dispatcher.Invoke(UpdateMask);
    }

    private void UpdateMask()
    {
        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var geometry = new GeometryGroup { FillRule = FillRule.EvenOdd };
        geometry.Children.Add(new RectangleGeometry(new Rect(0, 0, width, height)));

        if (_controller.TryGetSelection(out RECT selection)
            && _monitor.Bounds.Intersects(selection, out RECT intersection))
        {
            Rect local = ToLocal(intersection);
            geometry.Children.Add(new RectangleGeometry(local));
            SelectionBorder.Visibility = Visibility.Visible;
            SelectionBorder.Width = local.Width;
            SelectionBorder.Height = local.Height;
            SelectionBorder.Margin = new Thickness(local.X, local.Y, 0, 0);
            SizeTag.Visibility = Visibility.Visible;
            SizeTag.Margin = new Thickness(local.X, Math.Max(0, local.Y - 28), 0, 0);
            SizeText.Text = $"{intersection.Width} × {intersection.Height}";
        }
        else
        {
            SelectionBorder.Visibility = Visibility.Collapsed;
            SizeTag.Visibility = Visibility.Collapsed;
        }

        DimPath.Data = geometry;
    }

    private Rect ToLocal(RECT virtualPixels)
    {
        double x = (virtualPixels.Left - _monitor.Bounds.Left) / _dpiScale;
        double y = (virtualPixels.Top - _monitor.Bounds.Top) / _dpiScale;
        double w = virtualPixels.Width / _dpiScale;
        double h = virtualPixels.Height / _dpiScale;
        return new Rect(x, y, w, h);
    }
}
