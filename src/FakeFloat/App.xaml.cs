using System.Drawing;
using System.IO;
using System.Windows;
using FakeFloat.Services;
using Windows.Graphics.Capture;
using Forms = System.Windows.Forms;

namespace FakeFloat;

public partial class App : System.Windows.Application
{
    private Forms.NotifyIcon? _tray;

    public static FloaterManager Manager { get; } = new();

    private void OnStartup(object sender, StartupEventArgs e)
    {
        if (!GraphicsCaptureSession.IsSupported())
        {
            System.Windows.MessageBox.Show(
                "当前系统不支持 Windows 图形捕获 API。请使用 Windows 10 版本 2004（内部版本 19041）或更高版本，以及 Windows 11。",
                "FakeFloat",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
            return;
        }

        InitTray();
        ShowMainWindow();
    }

    private void OnExit(object sender, ExitEventArgs e)
    {
        Manager.Dispose();
        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
            _tray = null;
        }
    }

    public void ShowMainWindow()
    {
        if (MainWindow is not MainWindow window)
        {
            window = new MainWindow();
            MainWindow = window;
        }

        window.Show();
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }

    public void ExitApp()
    {
        Manager.CloseAll();
        Shutdown();
    }

    private void InitTray()
    {
        _tray = new Forms.NotifyIcon
        {
            Text = "FakeFloat",
            Visible = true,
            Icon = LoadTrayIcon()
        };
        _tray.DoubleClick += (_, _) => ShowMainWindow();

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("打开主面板", null, (_, _) => ShowMainWindow());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitApp());
        _tray.ContextMenuStrip = menu;
    }

    private static Icon LoadTrayIcon()
    {
        var uri = new Uri("pack://application:,,,/Assets/fakefloat.ico", UriKind.Absolute);
        var resource = GetResourceStream(uri);
        if (resource is null)
        {
            return SystemIcons.Application;
        }

        using Stream stream = resource.Stream;
        using var temp = new MemoryStream();
        stream.CopyTo(temp);
        temp.Position = 0;
        using var icon = new Icon(temp);
        return (Icon)icon.Clone();
    }
}
