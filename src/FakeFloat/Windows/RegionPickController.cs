using System.Windows.Threading;
using FakeFloat.Capture;
using FakeFloat.Native;
using Windows.Graphics;

namespace FakeFloat.Windows;

internal sealed class RegionPickController
{
    private DispatcherFrame? _frame;

    public POINT? Origin { get; set; }

    public POINT? Current { get; set; }

    public RectInt32? Result { get; private set; }

    public event Action? Changed;

    public static RectInt32? Pick()
    {
        return new RegionPickController().Run();
    }

    public bool TryGetSelection(out RECT rect)
    {
        if (Origin is { } origin && Current is { } current)
        {
            rect = new RECT
            {
                Left = Math.Min(origin.X, current.X),
                Top = Math.Min(origin.Y, current.Y),
                Right = Math.Max(origin.X, current.X),
                Bottom = Math.Max(origin.Y, current.Y)
            };
            return rect.Width >= 1 && rect.Height >= 1;
        }

        rect = default;
        return false;
    }

    public void Begin()
    {
        if (NativeMethods.GetCursorPos(out POINT point))
        {
            Origin = point;
            Current = point;
            Changed?.Invoke();
        }
    }

    public void Track()
    {
        if (Origin is null)
        {
            return;
        }

        if (NativeMethods.GetCursorPos(out POINT point))
        {
            Current = point;
            Changed?.Invoke();
        }
    }

    public void CompleteFromMouse()
    {
        if (TryGetSelection(out RECT rect) && rect.Width >= 8 && rect.Height >= 8)
        {
            Complete(new RectInt32(rect.Left, rect.Top, rect.Width, rect.Height));
            return;
        }

        Complete(null);
    }

    public void Confirm()
    {
        if (TryGetSelection(out RECT rect) && rect.Width >= 8 && rect.Height >= 8)
        {
            Complete(new RectInt32(rect.Left, rect.Top, rect.Width, rect.Height));
        }
    }

    public void Cancel() => Complete(null);

    private RectInt32? Run()
    {
        var monitors = MonitorEnumerator.Enumerate();
        if (monitors.Count == 0)
        {
            return null;
        }

        var overlays = monitors.Select(monitor => new RegionPickerWindow(this, monitor)).ToList();
        foreach (RegionPickerWindow overlay in overlays)
        {
            overlay.Show();
        }

        overlays[0].Activate();
        _frame = new DispatcherFrame();
        Dispatcher.PushFrame(_frame);

        foreach (RegionPickerWindow overlay in overlays)
        {
            overlay.Close();
        }

        return Result;
    }

    private void Complete(RectInt32? result)
    {
        Result = result;
        if (_frame is not null)
        {
            _frame.Continue = false;
        }
    }
}
