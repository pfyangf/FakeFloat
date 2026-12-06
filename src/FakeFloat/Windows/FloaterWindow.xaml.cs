using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Point = System.Windows.Point;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FakeFloat.Capture;
using FakeFloat.Models;
using FakeFloat.Native;

namespace FakeFloat.Windows;

public partial class FloaterWindow : Window
{
    private const int ResizeBorder = 8;

    private readonly CaptureSession _session;
    private readonly FloaterViewModel _viewModel;
    private WriteableBitmap? _bitmap;
    private bool _overlayVisible;
    private bool _syncingControls;

    internal FloaterWindow(CaptureSession session, FloaterViewModel viewModel)
    {
        _session = session;
        _viewModel = viewModel;
        InitializeComponent();
        Title = viewModel.Title;
        TitleText.Text = viewModel.Title;
        FpsCombo.ItemsSource = FpsOption.All;
        SyncControls();
        _session.FrameArrived += OnFrameArrived;
        Closed += (_, _) => _session.FrameArrived -= OnFrameArrived;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowChromeHelper.Prepare(this);
        var hwnd = new WindowInteropHelper(this).Handle;
        HwndSource? source = HwndSource.FromHwnd(hwnd);
        source?.AddHook(WndProc);
    }

    private void SyncControls()
    {
        _syncingControls = true;
        try
        {
            OpacitySlider.Value = _viewModel.OpacityPercent;
            OpacityLabel.Text = $"{_viewModel.OpacityPercent}%";
            FpsCombo.SelectedItem = FpsOption.All.FirstOrDefault(o => o.Value == _viewModel.Fps) ?? FpsOption.All[3];
        }
        finally
        {
            _syncingControls = false;
        }
    }

    private void OnFrameArrived(object? sender, FrameReadyEventArgs e)
    {
        try
        {
            Dispatcher.InvokeAsync(() => Present(e), DispatcherPriority.Render);
        }
        catch (TaskCanceledException)
        {
            _session.MarkFramePresented();
        }
        catch (InvalidOperationException)
        {
            _session.MarkFramePresented();
        }
    }

    private void Present(FrameReadyEventArgs e)
    {
        try
        {
            if (_bitmap is null || _bitmap.PixelWidth != e.Width || _bitmap.PixelHeight != e.Height)
            {
                _bitmap = new WriteableBitmap(e.Width, e.Height, 96, 96, PixelFormats.Bgra32, null);
                PreviewImage.Source = _bitmap;
            }

            _bitmap.WritePixels(new Int32Rect(0, 0, e.Width, e.Height), e.Pixels, e.Stride, 0);
        }
        finally
        {
            _session.MarkFramePresented();
        }
    }

    private void OnMouseEnter(object sender, MouseEventArgs e) => SetOverlayVisible(true);

    private void OnMouseLeave(object sender, MouseEventArgs e)
    {
        if (!IsMouseOver)
        {
            SetOverlayVisible(false);
        }
    }

    private void SetOverlayVisible(bool visible)
    {
        if (_overlayVisible == visible)
        {
            return;
        }

        _overlayVisible = visible;
        OverlayBar.IsHitTestVisible = visible;
        double from = OverlayBar.Opacity;
        double to = visible ? 1 : 0;
        var animation = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(120))
        {
            FillBehavior = FillBehavior.HoldEnd
        };
        OverlayBar.BeginAnimation(OpacityProperty, animation);
    }

    private void OnFpsChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingControls)
        {
            return;
        }

        if (FpsCombo.SelectedItem is FpsOption option)
        {
            _viewModel.Fps = option.Value;
        }
    }

    private void OnOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncingControls)
        {
            return;
        }

        int percent = (int)Math.Round(OpacitySlider.Value);
        OpacityLabel.Text = $"{percent}%";
        _viewModel.Opacity = percent / 100.0;
    }

    private void OnOpenMain(object sender, RoutedEventArgs e)
    {
        if (System.Windows.Application.Current is App app)
        {
            app.ShowMainWindow();
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnContextMenu(object sender, MouseButtonEventArgs e)
    {
        var menu = new ContextMenu();
        var open = new MenuItem { Header = "打开主面板" };
        open.Click += OnOpenMain;
        var close = new MenuItem { Header = "关闭浮窗" };
        close.Click += OnClose;
        menu.Items.Add(open);
        menu.Items.Add(close);
        menu.IsOpen = true;
        e.Handled = true;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != NativeMethods.WmNcHitTest)
        {
            return IntPtr.Zero;
        }

        int x = unchecked((short)(lParam.ToInt64() & 0xFFFF));
        int y = unchecked((short)((lParam.ToInt64() >> 16) & 0xFFFF));
        NativeMethods.GetWindowRect(hwnd, out RECT windowRect);
        int localX = x - windowRect.Left;
        int localY = y - windowRect.Top;
        int width = windowRect.Width;
        int height = windowRect.Height;

        bool left = localX <= ResizeBorder;
        bool right = localX >= width - ResizeBorder;
        bool top = localY <= ResizeBorder;
        bool bottom = localY >= height - ResizeBorder;

        if (top && left)
        {
            handled = true;
            return new IntPtr(NativeMethods.HtTopLeft);
        }

        if (top && right)
        {
            handled = true;
            return new IntPtr(NativeMethods.HtTopRight);
        }

        if (bottom && left)
        {
            handled = true;
            return new IntPtr(NativeMethods.HtBottomLeft);
        }

        if (bottom && right)
        {
            handled = true;
            return new IntPtr(NativeMethods.HtBottomRight);
        }

        if (left)
        {
            handled = true;
            return new IntPtr(NativeMethods.HtLeft);
        }

        if (right)
        {
            handled = true;
            return new IntPtr(NativeMethods.HtRight);
        }

        if (top)
        {
            handled = true;
            return new IntPtr(NativeMethods.HtTop);
        }

        if (bottom)
        {
            handled = true;
            return new IntPtr(NativeMethods.HtBottom);
        }

        uint dpi = NativeMethods.GetDpiForWindow(hwnd);
        double scale = dpi == 0 ? 1.0 : dpi / 96.0;
        var dipPoint = new Point(localX / scale, localY / scale);
        if (_overlayVisible && IsInteractive(dipPoint))
        {
            handled = true;
            return new IntPtr(NativeMethods.HtClient);
        }

        handled = true;
        return new IntPtr(NativeMethods.HtCaption);
    }

    private bool IsInteractive(Point windowPoint)
    {
        IInputElement? hit = InputHitTest(windowPoint);
        DependencyObject? current = hit as DependencyObject;
        while (current is not null)
        {
            if (current is Button or Slider or ComboBox or ComboBoxItem)
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }
}
