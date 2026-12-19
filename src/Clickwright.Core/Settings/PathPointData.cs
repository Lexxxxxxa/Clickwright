namespace Clickwright.Core.Settings;

public sealed record PathPointData
{
    public int X { get; init; }

    public int Y { get; init; }

    public int Milliseconds { get; init; }
}