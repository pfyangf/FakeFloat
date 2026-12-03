using System.Windows.Media;

namespace FakeFloat.Models;

public sealed class WindowEntry
{
    public required IntPtr Handle { get; init; }
    public required string Title { get; init; }
    public required string ProcessName { get; init; }
    public ImageSource? Icon { get; init; }

    public string Subtitle => string.IsNullOrWhiteSpace(ProcessName) ? "应用程序窗口" : processLabel();

    private string processLabel() => ProcessName;
}
