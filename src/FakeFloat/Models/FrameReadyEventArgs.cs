namespace FakeFloat.Models;

public sealed class FrameReadyEventArgs : EventArgs
{
    public required byte[] Pixels { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public int Stride => Width * 4;
}
