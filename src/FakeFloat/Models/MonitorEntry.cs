using FakeFloat.Native;

namespace FakeFloat.Models;

public sealed class MonitorEntry
{
    public required IntPtr Handle { get; init; }
    public required string DeviceName { get; init; }
    public required string FriendlyName { get; init; }
    public required RECT Bounds { get; init; }
    public required bool IsPrimary { get; init; }

    public string DisplayName
    {
        get
        {
            string size = $"{Bounds.Width}×{Bounds.Height}";
            string name = string.IsNullOrWhiteSpace(FriendlyName) ? DeviceName : FriendlyName;
            return IsPrimary ? $"{name}（主显示器，{size}）" : $"{name}（{size}）";
        }
    }
}
