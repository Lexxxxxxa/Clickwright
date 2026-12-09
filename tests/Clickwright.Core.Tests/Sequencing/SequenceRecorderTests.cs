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

    private sealed class ManualTime : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp() => _ticks;

        public void Advance(int milliseconds) => _ticks += milliseconds;
    }
}