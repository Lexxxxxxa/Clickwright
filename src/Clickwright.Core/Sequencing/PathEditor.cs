using Clickwright.Core.Clicking;

namespace Clickwright.Core.Sequencing;

public static class PathEditor
{
    public static List<PathPoint> Thin(IReadOnlyList<PathPoint> source, int percent)
    {
        var count = Math.Clamp((int)Math.Round(source.Count * percent / 100.0), 2, source.Count);
        var result = new List<PathPoint>(count);
        var previous = -1;

        for (var i = 0; i < count; i++)
        {
            var index = i * (source.Count - 1) / (count - 1);
            var delay = TimeSpan.Zero;

            for (var j = previous + 1; j <= index; j++)
            {
                delay += source[j].Delay;
            }

            result.Add(new PathPoint(source[index].Position, delay));
            previous = index;
        }

        return result;
    }

    public static List<PathPoint> Stretch(IReadOnlyList<PathPoint> points, TimeSpan duration)
    {
        var total = points.Sum(point => point.Delay.TotalMilliseconds);
        var target = Math.Round(duration.TotalMilliseconds);
        var result = new List<PathPoint>(points.Count);
        var exactSum = 0.0;
        var emitted = 0.0;

        for (var i = 0; i < points.Count; i++)
        {
            double exact;

            if (total > 0)
            {
                exact = points[i].Delay.TotalMilliseconds * target / total;
            }
            else
            {
                exact = i == 0 ? 0 : target / (points.Count - 1);
            }

            exactSum += exact;
            var rounded = Math.Round(exactSum);

            result.Add(new PathPoint(points[i].Position, TimeSpan.FromMilliseconds(rounded - emitted)));
            emitted = rounded;
        }

        return result;
    }

    public static MoveStep Straighten(PathStep path)
    {
        var duration = path.Duration < ClickInterval.Minimum ? ClickInterval.Minimum : path.Duration;

        return new MoveStep(path.Points[^1].Position, duration);
    }
}