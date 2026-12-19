using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
using Xunit;

namespace Clickwright.Core.Tests.Sequencing;

public sealed class SequenceRecorderTests
{
    private static readonly MouseButtonAction Left = new(MouseButton.Left);

    [Fact]
    public void Puts_a_pause_between_two_inputs()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        recorder.Add(Left, new ScreenPoint(1, 2));
        time.Advance(500);
        recorder.Add(Left, new ScreenPoint(3, 4));

        SequenceStep[] expected =
        [
            new ActionStep(Left, new ScreenPoint(1, 2)),
            new PauseStep(TimeSpan.FromMilliseconds(500)),
            new ActionStep(Left, new ScreenPoint(3, 4))
        ];
        Assert.Equal(expected, recorder.Steps);
    }

    [Fact]
    public void Skips_very_short_gaps()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        recorder.Add(Left, null);
        time.Advance(5);
        recorder.Add(Left, null);

        Assert.Equal(2, recorder.Steps.Count);
    }

    [Fact]
    public void Cuts_a_very_long_pause_to_the_maximum()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        recorder.Add(Left, null);
        time.Advance(2 * 60 * 60 * 1000);
        recorder.Add(Left, null);

        Assert.Equal(new PauseStep(PauseStep.Maximum), recorder.Steps[1]);
    }

    [Fact]
    public void Stops_taking_inputs_when_full()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 3);

        recorder.Add(Left, null);
        time.Advance(100);
        recorder.Add(Left, null);
        time.Advance(100);
        recorder.Add(Left, null);

        Assert.True(recorder.IsFull);
        Assert.Equal(3, recorder.Steps.Count);
    }

    [Fact]
    public void Drops_the_last_input_with_its_pause()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        recorder.Add(Left, null);
        time.Advance(500);
        recorder.Add(Left, null);
        recorder.DropLast();

        Assert.Single(recorder.Steps);
    }

    [Fact]
    public void Press_and_release_in_one_place_make_a_click()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        recorder.Press(MouseButton.Left, new ScreenPoint(10, 20));
        time.Advance(80);
        recorder.Release(MouseButton.Left, new ScreenPoint(10, 20));

        Assert.Equal([new ActionStep(Left, new ScreenPoint(10, 20))], recorder.Steps);
    }

    [Fact]
    public void A_small_shift_is_still_a_click()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        recorder.Press(MouseButton.Left, new ScreenPoint(10, 20));
        recorder.Release(MouseButton.Left, new ScreenPoint(13, 22));

        Assert.Equal([new ActionStep(Left, new ScreenPoint(10, 20))], recorder.Steps);
    }

    [Fact]
    public void Press_and_release_far_apart_make_a_drag()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        recorder.Press(MouseButton.Left, new ScreenPoint(10, 20));
        time.Advance(600);
        recorder.Release(MouseButton.Left, new ScreenPoint(200, 20));

        SequenceStep[] expected =
        [
            new DragStep(MouseButton.Left, new ScreenPoint(10, 20), new ScreenPoint(200, 20), TimeSpan.FromMilliseconds(600))
        ];
        Assert.Equal(expected, recorder.Steps);
    }

    [Fact]
    public void A_very_fast_drag_lasts_at_least_a_millisecond()
    {
        var recorder = new SequenceRecorder(new ManualTime(), 10);

        recorder.Press(MouseButton.Left, new ScreenPoint(0, 0));
        recorder.Release(MouseButton.Left, new ScreenPoint(100, 0));

        var drag = Assert.IsType<DragStep>(Assert.Single(recorder.Steps));
        Assert.Equal(TimeSpan.FromMilliseconds(1), drag.Duration);
    }

    [Fact]
    public void Ignores_a_release_without_a_press()
    {
        var recorder = new SequenceRecorder(new ManualTime(), 10);

        recorder.Release(MouseButton.Left, new ScreenPoint(5, 5));

        Assert.Empty(recorder.Steps);
    }

    [Fact]
    public void Ignores_another_button_while_one_is_held()
    {
        var recorder = new SequenceRecorder(new ManualTime(), 10);

        recorder.Press(MouseButton.Left, new ScreenPoint(0, 0));
        recorder.Press(MouseButton.Right, new ScreenPoint(50, 50));
        recorder.Release(MouseButton.Right, new ScreenPoint(50, 50));

        Assert.Empty(recorder.Steps);

        recorder.Release(MouseButton.Left, new ScreenPoint(0, 0));

        Assert.Equal([new ActionStep(Left, new ScreenPoint(0, 0))], recorder.Steps);
    }

    [Fact]
    public void Moves_the_cursor_before_a_click_in_a_new_place()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        Click(recorder, 0, 0);
        time.Advance(500);
        Click(recorder, 100, 100);

        SequenceStep[] expected =
        [
            new ActionStep(Left, new ScreenPoint(0, 0)),
            new MoveStep(new ScreenPoint(100, 100), TimeSpan.FromMilliseconds(500)),
            new ActionStep(Left, new ScreenPoint(100, 100))
        ];
        Assert.Equal(expected, recorder.Steps);
    }

    [Fact]
    public void Splits_a_long_wait_into_a_pause_and_a_move()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        Click(recorder, 0, 0);
        time.Advance(2000);
        Click(recorder, 100, 100);

        SequenceStep[] expected =
        [
            new ActionStep(Left, new ScreenPoint(0, 0)),
            new PauseStep(TimeSpan.FromMilliseconds(1200)),
            new MoveStep(new ScreenPoint(100, 100), TimeSpan.FromMilliseconds(800)),
            new ActionStep(Left, new ScreenPoint(100, 100))
        ];
        Assert.Equal(expected, recorder.Steps);
    }

    [Fact]
    public void Does_not_move_when_the_cursor_stays_in_place()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        Click(recorder, 0, 0);
        time.Advance(500);
        Click(recorder, 2, 2);

        SequenceStep[] expected =
        [
            new ActionStep(Left, new ScreenPoint(0, 0)),
            new PauseStep(TimeSpan.FromMilliseconds(500)),
            new ActionStep(Left, new ScreenPoint(2, 2))
        ];
        Assert.Equal(expected, recorder.Steps);
    }

    [Fact]
    public void Does_not_move_before_a_key()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);
        var key = new KeyAction(0x41);

        Click(recorder, 0, 0);
        time.Advance(500);
        recorder.Add(key, null);

        SequenceStep[] expected =
        [
            new ActionStep(Left, new ScreenPoint(0, 0)),
            new PauseStep(TimeSpan.FromMilliseconds(500)),
            new ActionStep(key)
        ];
        Assert.Equal(expected, recorder.Steps);
    }

    [Fact]
    public void Starts_the_next_move_from_the_end_of_a_drag()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        recorder.Press(MouseButton.Left, new ScreenPoint(0, 0));
        time.Advance(400);
        recorder.Release(MouseButton.Left, new ScreenPoint(100, 100));
        time.Advance(300);
        Click(recorder, 100, 100);

        SequenceStep[] expected =
        [
            new DragStep(MouseButton.Left, new ScreenPoint(0, 0), new ScreenPoint(100, 100), TimeSpan.FromMilliseconds(400)),
            new PauseStep(TimeSpan.FromMilliseconds(300)),
            new ActionStep(Left, new ScreenPoint(100, 100))
        ];
        Assert.Equal(expected, recorder.Steps);
    }

    [Fact]
    public void Drops_the_move_when_there_is_no_room_for_it()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 2);

        Click(recorder, 0, 0);
        time.Advance(500);
        Click(recorder, 100, 100);

        SequenceStep[] expected =
        [
            new ActionStep(Left, new ScreenPoint(0, 0)),
            new ActionStep(Left, new ScreenPoint(100, 100))
        ];
        Assert.Equal(expected, recorder.Steps);
        Assert.True(recorder.IsFull);
    }

    [Fact]
    public void Drops_a_drag_together_with_its_move()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        Click(recorder, 0, 0);
        time.Advance(500);
        recorder.Press(MouseButton.Left, new ScreenPoint(100, 100));
        time.Advance(300);
        recorder.Release(MouseButton.Left, new ScreenPoint(300, 100));
        recorder.DropLast();

        Assert.Single(recorder.Steps);
    }

    [Fact]
    public void Records_the_path_before_a_click()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10, recordMovement: true);

        Click(recorder, 0, 0);
        time.Advance(100);
        recorder.Move(new ScreenPoint(10, 0));
        time.Advance(50);
        recorder.Move(new ScreenPoint(20, 0));
        time.Advance(50);
        recorder.Move(new ScreenPoint(30, 0));
        time.Advance(100);
        Click(recorder, 30, 0);

        Assert.Equal(4, recorder.Steps.Count);
        Assert.Equal(new PauseStep(TimeSpan.FromMilliseconds(100)), recorder.Steps[1]);
        var path = Assert.IsType<PathStep>(recorder.Steps[2]);
        Assert.Equal<PathPoint>([Point(10, 0, 0), Point(20, 0, 50), Point(30, 0, 50)], path.Points);
        Assert.Equal(new ActionStep(Left, new ScreenPoint(30, 0)), recorder.Steps[3]);
    }

    [Fact]
    public void Ends_the_path_at_the_click_point()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10, recordMovement: true);

        Click(recorder, 0, 0);
        time.Advance(100);
        recorder.Move(new ScreenPoint(10, 0));
        time.Advance(50);
        recorder.Move(new ScreenPoint(28, 0));
        time.Advance(50);
        Click(recorder, 30, 0);

        var path = Assert.IsType<PathStep>(recorder.Steps[2]);
        Assert.Equal<PathPoint>([Point(10, 0, 0), Point(28, 0, 50), Point(30, 0, 50)], path.Points);
    }

    [Fact]
    public void Records_the_path_before_a_key()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10, recordMovement: true);
        var key = new KeyAction(0x41);

        Click(recorder, 0, 0);
        time.Advance(100);
        recorder.Move(new ScreenPoint(10, 10));
        time.Advance(100);
        recorder.Move(new ScreenPoint(40, 10));
        time.Advance(100);
        recorder.Add(key, null);

        Assert.Equal(4, recorder.Steps.Count);
        var path = Assert.IsType<PathStep>(recorder.Steps[2]);
        Assert.Equal<PathPoint>([Point(10, 10, 0), Point(40, 10, 100)], path.Points);
        Assert.Equal(new ActionStep(key), recorder.Steps[3]);
    }

    [Fact]
    public void Keeps_a_straight_move_when_movement_is_off()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10);

        Click(recorder, 0, 0);
        time.Advance(100);
        recorder.Move(new ScreenPoint(150, 0));
        time.Advance(100);
        Click(recorder, 300, 0);

        SequenceStep[] expected =
        [
            new ActionStep(Left, new ScreenPoint(0, 0)),
            new MoveStep(new ScreenPoint(300, 0), TimeSpan.FromMilliseconds(200)),
            new ActionStep(Left, new ScreenPoint(300, 0))
        ];
        Assert.Equal(expected, recorder.Steps);
    }

    [Fact]
    public void Falls_back_to_a_move_when_the_path_has_one_point()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10, recordMovement: true);

        Click(recorder, 0, 0);
        time.Advance(100);
        recorder.Move(new ScreenPoint(10, 10));
        time.Advance(50);
        recorder.Move(new ScreenPoint(10, 10));
        time.Advance(50);
        Click(recorder, 10, 10);

        SequenceStep[] expected =
        [
            new ActionStep(Left, new ScreenPoint(0, 0)),
            new MoveStep(new ScreenPoint(10, 10), TimeSpan.FromMilliseconds(200)),
            new ActionStep(Left, new ScreenPoint(10, 10))
        ];
        Assert.Equal(expected, recorder.Steps);
    }

    [Fact]
    public void Leaves_movement_during_a_drag_out_of_the_path()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10, recordMovement: true);

        Click(recorder, 0, 0);
        time.Advance(100);
        recorder.Move(new ScreenPoint(50, 50));
        time.Advance(100);
        recorder.Press(MouseButton.Left, new ScreenPoint(100, 100));
        time.Advance(100);
        recorder.Move(new ScreenPoint(150, 100));
        time.Advance(100);
        recorder.Release(MouseButton.Left, new ScreenPoint(200, 100));

        Assert.Equal(4, recorder.Steps.Count);
        var path = Assert.IsType<PathStep>(recorder.Steps[2]);
        Assert.Equal<PathPoint>([Point(50, 50, 0), Point(100, 100, 100)], path.Points);
        var drag = Assert.IsType<DragStep>(recorder.Steps[3]);
        Assert.Equal(TimeSpan.FromMilliseconds(200), drag.Duration);
    }

    [Fact]
    public void Skips_tiny_steps_of_the_cursor()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10, recordMovement: true);

        Click(recorder, 0, 0);
        time.Advance(100);

        for (var x = 1; x <= 100; x++)
        {
            recorder.Move(new ScreenPoint(x, 0));
            time.Advance(2);
        }

        Click(recorder, 100, 0);

        var path = Assert.IsType<PathStep>(recorder.Steps[2]);
        Assert.Equal(34, path.Points.Count);
        Assert.Equal(new ScreenPoint(100, 0), path.Points[^1].Position);
    }

    [Fact]
    public void Keeps_a_long_trail_within_the_path_limit()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10, recordMovement: true);

        Click(recorder, 0, 0);
        time.Advance(100);

        for (var i = 1; i <= 5000; i++)
        {
            recorder.Move(new ScreenPoint(i * 3, 0));
            time.Advance(1);
        }

        Click(recorder, 15000, 0);

        var path = Assert.IsType<PathStep>(recorder.Steps[2]);
        Assert.True(path.Points.Count <= PathStep.MaxPoints);
        Assert.Equal(new ScreenPoint(3, 0), path.Points[0].Position);
        Assert.Equal(new ScreenPoint(15000, 0), path.Points[^1].Position);
    }

    [Fact]
    public void Drops_the_path_together_with_the_last_input()
    {
        var time = new ManualTime();
        var recorder = new SequenceRecorder(time, 10, recordMovement: true);

        Click(recorder, 0, 0);
        time.Advance(100);
        recorder.Move(new ScreenPoint(10, 0));
        time.Advance(100);
        recorder.Move(new ScreenPoint(30, 0));
        time.Advance(100);
        Click(recorder, 30, 0);
        recorder.DropLast();

        Assert.Single(recorder.Steps);
    }

    private static PathPoint Point(int x, int y, int milliseconds) =>
        new(new ScreenPoint(x, y), TimeSpan.FromMilliseconds(milliseconds));

    private static void Click(SequenceRecorder recorder, int x, int y)
    {
        recorder.Press(MouseButton.Left, new ScreenPoint(x, y));
        recorder.Release(MouseButton.Left, new ScreenPoint(x, y));
    }

    private sealed class ManualTime : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp() => _ticks;

        public void Advance(int milliseconds) => _ticks += milliseconds;
    }
}