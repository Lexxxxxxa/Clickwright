namespace Clickwright.Core.Sequencing;

public sealed record PathStep : SequenceStep
{
    public const int MaxPoints = 2000;

    public PathStep(IReadOnlyList<PathPoint> points)
    {
        if (!IsValid(points))
        {
            throw new ArgumentException(
                $"A path needs from 2 to {MaxPoints} points and must fit into one hour.", nameof(points));
        }

        Points = [.. points];
    }

    public IReadOnlyList<PathPoint> Points { get; }

    public TimeSpan Duration => TotalDelay(Points);

    public static bool IsValid(IReadOnlyList<PathPoint> points) =>
        points.Count is >= 2 and <= MaxPoints
        && points.All(point => point.Delay >= TimeSpan.Zero)
        && TotalDelay(points) <= PauseStep.Maximum;

    private static TimeSpan TotalDelay(IReadOnlyList<PathPoint> points) =>
        TimeSpan.FromTicks(points.Sum(point => point.Delay.Ticks));
}