using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public sealed class PathRecorder(TimeProvider time)
{
    private const int Detail = 2;
    private const int MaxTrail = 20000;

    private readonly List<(ScreenPoint Position, long Timestamp)> _trail = [];

    public void Move(ScreenPoint position)
    {
        if (_trail.Count >= MaxTrail || (_trail.Count > 0 && _trail[^1].Position.Equals(position)))
        {
            return;
        }

        _trail.Add((position, time.GetTimestamp()));
    }

    public PathStep? Build()
    {
        if (_trail.Count < 2)
        {
            return null;
        }

        List<(ScreenPoint Position, long Timestamp)> kept = [_trail[0]];

        foreach (var sample in _trail.Skip(1))
        {
            if (Distance(kept[^1].Position, sample.Position) > Detail)
            {
                kept.Add(sample);
            }
        }

        if (!kept[^1].Position.Equals(_trail[^1].Position))
        {
            kept.Add(_trail[^1]);
        }

        if (kept.Count > PathStep.MaxPoints)
        {
            var source = kept;
            kept = [.. Enumerable.Range(0, PathStep.MaxPoints)
                .Select(i => source[i * (source.Count - 1) / (PathStep.MaxPoints - 1)])];
        }

        var points = new List<PathPoint>(kept.Count);

        for (var i = 0; i < kept.Count; i++)
        {
            var delay = i == 0
                ? TimeSpan.Zero
                : TimeSpan.FromMilliseconds(Math.Round(
                    time.GetElapsedTime(kept[i - 1].Timestamp, kept[i].Timestamp).TotalMilliseconds));

            points.Add(new PathPoint(kept[i].Position, delay));
        }

        return PathStep.IsValid(points) ? new PathStep(points) : null;
    }

    private static int Distance(ScreenPoint first, ScreenPoint second) =>
        Math.Max(Math.Abs(first.X - second.X), Math.Abs(first.Y - second.Y));
}