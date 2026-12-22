using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;

namespace Clickwright.Core.Tests.Sequencing;

public class PathEditingTests
{
    private static PathPoint Point(int x, int y, int ms) =>
        new(new ScreenPoint(x, y), TimeSpan.FromMilliseconds(ms));

    private static List<PathPoint> Line(int count, int delayMs)
    {
        var points = new List<PathPoint>();
        for (var i = 0; i < count; i++)
        {
            points.Add(Point(i * 10, i * 5, i == 0 ? 0 : delayMs));
        }
        return points;
    }

    private static double TotalMs(IEnumerable<PathPoint> points) =>
        points.Sum(p => p.Delay.TotalMilliseconds);

    [Fact]
    public void Thin_FullPercent_KeepsAllPoints()
    {
        var source = Line(10, 20);

        var result = PathEditor.Thin(source, 100).ToList();

        Assert.Equal(source.Count, result.Count);
    }

    [Fact]
    public void Thin_HalfPercent_RemovesPointsAndKeepsEnds()
    {
        var source = Line(20, 20);

        var result = PathEditor.Thin(source, 50).ToList();

        Assert.True(result.Count < source.Count);
        Assert.True(result.Count >= 2);
        Assert.Equal(source[0].Position, result[0].Position);
        Assert.Equal(source[^1].Position, result[^1].Position);
    }

    [Fact]
    public void Thin_KeepsTotalTime()
    {
        var source = Line(20, 20);

        var result = PathEditor.Thin(source, 30);

        Assert.Equal(TotalMs(source), TotalMs(result));
    }

    [Fact]
    public void Thin_LowPercent_NeverGoesBelowTwoPoints()
    {
        var source = Line(50, 10);

        var result = PathEditor.Thin(source, 1).ToList();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void Stretch_SetsExactTotalTime()
    {
        var source = new List<PathPoint> { Point(0, 0, 0), Point(10, 0, 33), Point(20, 0, 33), Point(30, 0, 33) };

        var result = PathEditor.Stretch(source, TimeSpan.FromMilliseconds(1000));

        Assert.Equal(1000, TotalMs(result));
    }

    [Fact]
    public void Stretch_KeepsProportions()
    {
        var source = new List<PathPoint> { Point(0, 0, 0), Point(10, 0, 100), Point(20, 0, 300) };

        var result = PathEditor.Stretch(source, TimeSpan.FromMilliseconds(800)).ToList();

        Assert.Equal(TimeSpan.Zero, result[0].Delay);
        Assert.Equal(TimeSpan.FromMilliseconds(200), result[1].Delay);
        Assert.Equal(TimeSpan.FromMilliseconds(600), result[2].Delay);
    }

    [Fact]
    public void Stretch_KeepsPositions()
    {
        var source = Line(5, 20);

        var result = PathEditor.Stretch(source, TimeSpan.FromMilliseconds(500)).ToList();

        Assert.Equal(source.Select(p => p.Position), result.Select(p => p.Position));
    }

    [Fact]
    public void Stretch_ZeroDelays_SpreadsTimeEvenly()
    {
        var source = new List<PathPoint> { Point(0, 0, 0), Point(10, 0, 0), Point(20, 0, 0), Point(30, 0, 0) };

        var result = PathEditor.Stretch(source, TimeSpan.FromMilliseconds(300)).ToList();

        Assert.Equal(300, TotalMs(result));
        Assert.Equal(result[1].Delay, result[2].Delay);
        Assert.Equal(result[2].Delay, result[3].Delay);
    }

    [Fact]
    public void Straighten_MovesToLastPoint()
    {
        var step = new PathStep(Line(10, 20));

        var result = PathEditor.Straighten(step);

        Assert.Equal(step.Points[^1].Position, result.Target);
    }

    [Fact]
    public void Straighten_KeepsPathDuration()
    {
        var step = new PathStep(Line(10, 20));

        var result = PathEditor.Straighten(step);

        Assert.Equal(step.Duration, result.Duration);
    }

    [Fact]
    public void Straighten_InstantPath_GetsPositiveDuration()
    {
        var step = new PathStep([Point(0, 0, 0), Point(50, 50, 0)]);

        var result = PathEditor.Straighten(step);

        Assert.True(result.Duration > TimeSpan.Zero);
    }

    [Fact]
    public void PathRecorder_BuildsPathWithDelays()
    {
        var time = new ClockStub();
        var recorder = new PathRecorder(time);

        recorder.Move(new ScreenPoint(0, 0));
        time.Advance(100);
        recorder.Move(new ScreenPoint(50, 0));
        time.Advance(200);
        recorder.Move(new ScreenPoint(100, 0));

        var path = recorder.Build();

        Assert.NotNull(path);
        Assert.Equal(new ScreenPoint(100, 0), path.Points[^1].Position);
        Assert.Equal(TimeSpan.FromMilliseconds(300), path.Duration);
    }

    [Fact]
    public void PathRecorder_SinglePoint_BuildsNothing()
    {
        var recorder = new PathRecorder(new ClockStub());

        recorder.Move(new ScreenPoint(10, 10));

        Assert.Null(recorder.Build());
    }

    [Fact]
    public void PathRecorder_SamePosition_IsNotRecordedTwice()
    {
        var time = new ClockStub();
        var recorder = new PathRecorder(time);

        recorder.Move(new ScreenPoint(10, 10));
        time.Advance(50);
        recorder.Move(new ScreenPoint(10, 10));
        time.Advance(50);
        recorder.Move(new ScreenPoint(10, 10));

        Assert.Null(recorder.Build());
    }

    [Fact]
    public void PathRecorder_LongMovement_StaysUnderPointLimit()
    {
        var time = new ClockStub();
        var recorder = new PathRecorder(time);

        for (var i = 0; i < 6000; i++)
        {
            recorder.Move(new ScreenPoint(i * 5, 0));
            time.Advance(1);
        }

        var path = recorder.Build();

        Assert.NotNull(path);
        Assert.True(path.Points.Count <= PathStep.MaxPoints);
    }

    private sealed class ClockStub : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp() => _ticks;

        public void Advance(int ms) => _ticks += ms;
    }
}