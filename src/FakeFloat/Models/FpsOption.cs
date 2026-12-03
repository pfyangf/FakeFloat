namespace FakeFloat.Models;

public sealed class FpsOption
{
    public static readonly int[] Supported = [1, 5, 15, 30, 60];

    public FpsOption(int value)
    {
        Value = value;
    }

    public int Value { get; }

    public string Label => $"{Value} 帧/秒";

    public static IReadOnlyList<FpsOption> All { get; } = Supported.Select(v => new FpsOption(v)).ToArray();

    public override string ToString() => Label;
}
