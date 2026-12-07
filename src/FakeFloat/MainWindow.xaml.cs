using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using FakeFloat.Capture;
using FakeFloat.Models;
using FakeFloat.Windows;

namespace FakeFloat;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DefaultFpsCombo.ItemsSource = FpsOption.All;
        DefaultFpsCombo.SelectedItem = FpsOption.All.First(o => o.Value == 30);
        DefaultOpacityLabel.Text = "100%";
        FloaterList.ItemsSource = App.Manager.Floaters;
        App.Manager.Floaters.CollectionChanged += OnFloatersChanged;
        Loaded += (_, _) =>
        {
            RefreshSources();
            UpdateFloaterState();
        };
        WindowList.MouseDoubleClick += (_, _) => OnStartFloater(this, new RoutedEventArgs());
        MonitorList.MouseDoubleClick += (_, _) => OnStartFloater(this, new RoutedEventArgs());
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Native.WindowChromeHelper.Prepare(this);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }

    private void OnExitApp(object sender, RoutedEventArgs e)
    {
        if (Application.Current is App app)
        {
            app.ExitApp();
        }
    }

    private void OnSourceKindChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        UpdateSourcePanels();
    }

    private void OnRefresh(object sender, RoutedEventArgs e) => RefreshSources();

    private void OnDefaultOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (DefaultOpacityLabel is not null)
        {
            DefaultOpacityLabel.Text = $"{(int)Math.Round(DefaultOpacitySlider.Value)}%";
        }
    }

    private void OnPickRegion(object sender, RoutedEventArgs e)
    {
        WindowState previous = WindowState;
        Hide();
        try
        {
            var selection = RegionPickController.Pick();
            if (selection is { } rect)
            {
                StartSafely(() => App.Manager.StartRegion(rect.X, rect.Y, rect.Width, rect.Height, CurrentOpacity(), CurrentFps()));
            }
        }
        finally
        {
            Show();
            WindowState = previous == WindowState.Minimized ? WindowState.Normal : previous;
            Activate();
        }
    }

    private void OnStartFloater(object sender, RoutedEventArgs e)
    {
        if (RegionSourceRadio.IsChecked == true)
        {
            OnPickRegion(sender, e);
            return;
        }

        if (WindowSourceRadio.IsChecked == true)
        {
            if (WindowList.SelectedItem is not WindowEntry window)
            {
                MessageBox.Show(this, "请先在列表中选择一个窗口。", "FakeFloat", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            StartSafely(() => App.Manager.StartWindow(window, CurrentOpacity(), CurrentFps()));
            return;
        }

        if (MonitorList.SelectedItem is not MonitorEntry monitor)
        {
            MessageBox.Show(this, "请先选择一台显示器。", "FakeFloat", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        StartSafely(() => App.Manager.StartMonitor(monitor, CurrentOpacity(), CurrentFps()));
    }

    private void OnCloseFloater(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: FloaterViewModel viewModel })
        {
            viewModel.Close();
        }
    }

    private void OnShowFloater(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: FloaterViewModel viewModel })
        {
            viewModel.ActivateFloater();
        }
    }

    private void OnFloaterFpsLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not ComboBox combo || combo.DataContext is not FloaterViewModel viewModel)
        {
            return;
        }

        combo.ItemsSource = FpsOption.All;
        combo.SelectedItem = FpsOption.All.FirstOrDefault(o => o.Value == viewModel.Fps);
        combo.Tag = viewModel;
    }

    private void OnFloaterFpsChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { SelectedItem: FpsOption option, DataContext: FloaterViewModel viewModel })
        {
            viewModel.Fps = option.Value;
        }
    }

    private void OnFloatersChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateFloaterState();

    private void RefreshSources()
    {
        var previousWindow = WindowList.SelectedItem as WindowEntry;
        var previousMonitor = MonitorList.SelectedItem as MonitorEntry;
        WindowList.ItemsSource = WindowEnumerator.Enumerate();
        MonitorList.ItemsSource = MonitorEnumerator.Enumerate();
        if (previousWindow is not null)
        {
            WindowList.SelectedItem = WindowList.Items.OfType<WindowEntry>().FirstOrDefault(w => w.Handle == previousWindow.Handle);
        }

        if (previousMonitor is not null)
        {
            MonitorList.SelectedItem = MonitorList.Items.OfType<MonitorEntry>().FirstOrDefault(m => m.Handle == previousMonitor.Handle);
        }

        UpdateSourcePanels();
    }

    private void UpdateSourcePanels()
    {
        bool region = RegionSourceRadio.IsChecked == true;
        bool monitor = MonitorSourceRadio.IsChecked == true;
        WindowList.Visibility = !region && !monitor ? Visibility.Visible : Visibility.Collapsed;
        MonitorList.Visibility = monitor ? Visibility.Visible : Visibility.Collapsed;
        RegionPanel.Visibility = region ? Visibility.Visible : Visibility.Collapsed;
        SourceHint.Text = region
            ? "在屏幕上拖出要浮起的矩形区域"
            : monitor
                ? "选择要完整浮起的显示器"
                : "选择要浮起的应用程序窗口";
        StartButton.Content = region ? "拖选并开始浮窗" : "开始浮窗";
    }

    private void UpdateFloaterState()
    {
        int count = App.Manager.Floaters.Count;
        FloaterCountText.Text = count == 0 ? "无" : $"{count} 个";
        EmptyHint.Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed;
        FloaterList.Visibility = count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private double CurrentOpacity() => Math.Clamp(DefaultOpacitySlider.Value / 100.0, 0.2, 1.0);

    private int CurrentFps() => DefaultFpsCombo.SelectedItem is FpsOption option ? option.Value : 30;

    private void StartSafely(Action start)
    {
        try
        {
            start();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                BuildErrorMessage(ex),
                "无法创建浮窗",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private static string BuildErrorMessage(Exception ex)
    {
        Exception root = ex;
        while (root.InnerException is not null)
        {
            root = root.InnerException;
        }

        string detail = string.IsNullOrWhiteSpace(root.Message) ? root.GetType().Name : root.Message;

        // Programming / interop null bugs should not be disguised as "capture denied".
        if (root is NullReferenceException or InvalidCastException or ArgumentNullException)
        {
            string stack = root.StackTrace ?? ex.StackTrace ?? "";
            if (stack.Length > 1200)
            {
                stack = stack[..1200] + "...";
            }

            return "创建浮窗时发生内部错误（" + root.GetType().Name + "）：\n" + detail +
                   "\n\n这通常是程序缺陷，而不是窗口最小化、权限或 DRM 问题。\n\n" + stack;
        }

        if (root is UnauthorizedAccessException or COMException)
        {
            return "创建浮窗失败。常见原因包括：源窗口已关闭或最小化、该窗口以管理员权限运行、内容受 DRM 保护，或系统不允许捕获。\n\n" + detail;
        }

        return "创建浮窗失败：\n" + detail +
               "\n\n若源窗口已最小化、以管理员权限运行、受 DRM 保护，或系统拒绝捕获，也可能出现此问题。";
    }
}
