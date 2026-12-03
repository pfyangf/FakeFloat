using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FakeFloat.Models;

public sealed class FloaterViewModel : INotifyPropertyChanged
{
    private string _title = "";
    private double _opacity = 1.0;
    private int _fps = 30;

    public event PropertyChangedEventHandler? PropertyChanged;

    public required Guid Id { get; init; }

    public required CaptureSourceKind Kind { get; init; }

    public string KindLabel => Kind switch
    {
        CaptureSourceKind.Window => "窗口",
        CaptureSourceKind.Region => "区域",
        CaptureSourceKind.Monitor => "显示器",
        _ => "浮窗"
    };

    public string Title
    {
        get => _title;
        set => SetField(ref _title, value);
    }

    public double Opacity
    {
        get => _opacity;
        set
        {
            double clamped = Math.Clamp(value, 0.2, 1.0);
            if (SetField(ref _opacity, clamped))
            {
                OpacityChanged?.Invoke(this, clamped);
            }
        }
    }

    public int OpacityPercent
    {
        get => (int)Math.Round(_opacity * 100);
        set => Opacity = value / 100.0;
    }

    public int Fps
    {
        get => _fps;
        set
        {
            if (SetField(ref _fps, value))
            {
                FpsChanged?.Invoke(this, value);
            }
        }
    }

    public event EventHandler<double>? OpacityChanged;

    public event EventHandler<int>? FpsChanged;

    public Action? CloseRequested { get; set; }

    public Action? ShowRequested { get; set; }

    public void Close() => CloseRequested?.Invoke();

    public void ActivateFloater() => ShowRequested?.Invoke();

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        if (name is nameof(Opacity))
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OpacityPercent)));
        }

        return true;
    }
}
