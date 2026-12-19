using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
using Clickwright.Core.Settings;

namespace Clickwright.Core.Tests.Settings;

public sealed class StepDataMapperTests
{
    [Fact]
    public void Round_trips_a_click_at_a_point() =>
        AssertRoundTrip(new ActionStep(new MouseButtonAction(MouseButton.Right), new ScreenPoint(10, -20)));

    [Fact]
    public void Round_trips_a_click_at_the_cursor() =>
        AssertRoundTrip(new ActionStep(new MouseButtonAction(MouseButton.Left)));

    [Fact]
    public void Round_trips_a_key_with_modifiers() =>
        AssertRoundTrip(new ActionStep(new KeyAction(0x43, KeyModifiers.Control | KeyModifiers.Shift)));

    [Fact]
    public void Round_trips_a_pause() =>
        AssertRoundTrip(new PauseStep(TimeSpan.FromMilliseconds(250)));

    [Fact]
    public void Round_trips_a_move() =>
        AssertRoundTrip(new MoveStep(new ScreenPoint(780, 300), TimeSpan.FromMilliseconds(400)));

    [Fact]
    public void Round_trips_a_drag() =>
        AssertRoundTrip(new DragStep(
            MouseButton.Left, new ScreenPoint(412, 300), new ScreenPoint(780, 300), TimeSpan.FromMilliseconds(600)));

    [Fact]
    public void Saves_a_move_with_its_target_and_time()
    {
        var data = StepDataMapper.ToData(new MoveStep(new ScreenPoint(780, 300), TimeSpan.FromMilliseconds(400)));

        Assert.NotNull(data);
        Assert.Equal("move", data.Type);
        Assert.Equal(780, data.X);
        Assert.Equal(300, data.Y);
        Assert.Equal(400, data.Milliseconds);
    }

    [Fact]
    public void Saves_a_drag_with_both_points()
    {
        var step = new DragStep(
            MouseButton.Middle, new ScreenPoint(1, 2), new ScreenPoint(3, 4), TimeSpan.FromMilliseconds(50));

        var data = StepDataMapper.ToData(step);

        Assert.NotNull(data);
        Assert.Equal("drag", data.Type);
        Assert.Equal(MouseButton.Middle, data.Button);
        Assert.Equal((1, 2), (data.X, data.Y));
        Assert.Equal((3, 4), (data.ToX, data.ToY));
        Assert.Equal(50, data.Milliseconds);
    }

    [Fact]
    public void Rejects_a_move_without_a_target() =>
        Assert.Null(StepDataMapper.FromData(new StepData { Type = "move", X = 5, Milliseconds = 400 }));

    [Fact]
    public void Rejects_a_move_with_a_zero_time() =>
        Assert.Null(StepDataMapper.FromData(new StepData { Type = "move", X = 5, Y = 5, Milliseconds = 0 }));

    [Fact]
    public void Rejects_a_drag_without_an_end_point() =>
        Assert.Null(StepDataMapper.FromData(
            new StepData { Type = "drag", X = 1, Y = 2, ToX = 3, Milliseconds = 100 }));

    [Fact]
    public void Rejects_a_pause_longer_than_the_limit()
    {
        var tooLong = (int)PauseStep.Maximum.TotalMilliseconds + 1;

        Assert.Null(StepDataMapper.FromData(new StepData { Type = "pause", Milliseconds = tooLong }));
    }

    [Fact]
    public void Rejects_an_unknown_mouse_button() =>
        Assert.Null(StepDataMapper.FromData(new StepData { Type = "click", Button = (MouseButton)99 }));

    [Fact]
    public void Rejects_a_key_step_without_a_key() =>
        Assert.Null(StepDataMapper.FromData(new StepData { Type = "key" }));

    [Fact]
    public void Rejects_an_unknown_type() =>
        Assert.Null(StepDataMapper.FromData(new StepData { Type = "jump", Milliseconds = 100 }));

    [Fact]
    public void Round_trips_a_path()
    {
        var step = new PathStep([Point(5, 6, 0), Point(7, 8, 12), Point(-3, 40, 30)]);

        var data = StepDataMapper.ToData(step);

        Assert.NotNull(data);
        var restored = Assert.IsType<PathStep>(StepDataMapper.FromData(data));
        Assert.Equal(step.Points, restored.Points);
    }

    [Fact]
    public void Saves_a_path_with_its_points()
    {
        var data = StepDataMapper.ToData(new PathStep([Point(5, 6, 0), Point(7, 8, 12)]));

        Assert.NotNull(data);
        Assert.Equal("path", data.Type);
        Assert.NotNull(data.Points);
        Assert.Equal(2, data.Points.Count);
        Assert.Equal((7, 8, 12), (data.Points[1].X, data.Points[1].Y, data.Points[1].Milliseconds));
    }

    [Fact]
    public void Rejects_a_path_without_points() =>
        Assert.Null(StepDataMapper.FromData(new StepData { Type = "path" }));

    [Fact]
    public void Rejects_a_path_with_one_point() =>
        Assert.Null(StepDataMapper.FromData(
            new StepData { Type = "path", Points = [new PathPointData { X = 1, Y = 1 }] }));

    [Fact]
    public void Rejects_a_path_with_a_negative_delay() =>
        Assert.Null(StepDataMapper.FromData(new StepData
        {
            Type = "path",
            Points = [new PathPointData { X = 1, Y = 1 }, new PathPointData { X = 2, Y = 2, Milliseconds = -5 }]
        }));

    private static PathPoint Point(int x, int y, int milliseconds) =>
        new(new ScreenPoint(x, y), TimeSpan.FromMilliseconds(milliseconds));

    private static void AssertRoundTrip(SequenceStep step)
    {
        var data = StepDataMapper.ToData(step);

        Assert.NotNull(data);
        Assert.Equal(step, StepDataMapper.FromData(data));
    }
}