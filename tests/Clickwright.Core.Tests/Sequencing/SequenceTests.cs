using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;

namespace Clickwright.Core.Tests.Sequencing;

public sealed class SequenceTests
{
    [Fact]
    public async Task Runs_the_steps_in_order_for_every_repeat()
    {
        var sender = new FakeSender();
        var engine = new SequenceEngine(sender, new FakeDelay());
        var settings = new SequenceSettings(
            [
                new ActionStep(new MouseButtonAction(MouseButton.Left), new ScreenPoint(10, 20)),
                new PauseStep(TimeSpan.FromMilliseconds(5)),
                new ActionStep(new KeyAction(0x41))
            ],
            repeat: 2);

        await engine.RunAsync(settings, TestContext.Current.CancellationToken);

        string[] once = ["move 10,20", "press Left", "release Left", "press key65", "release key65"];
        string[] expected = [.. once, .. once];
        Assert.Equal(expected, sender.Events);
    }

    [Fact]
    public async Task Stops_when_cancelled()
    {
        var engine = new SequenceEngine(new FakeSender(), new FakeDelay());
        var settings = new SequenceSettings([new PauseStep(TimeSpan.FromMilliseconds(5))]);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => engine.RunAsync(settings, cancellation.Token));
    }

    [Fact]
    public void Rejects_an_empty_sequence() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new SequenceSettings([]));

    [Fact]
    public void Rejects_a_zero_pause() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PauseStep(TimeSpan.Zero));

    [Fact]
    public async Task Move_glides_from_the_cursor_to_the_target()
    {
        var sender = new FakeSender { Position = new ScreenPoint(0, 0) };
        var engine = new SequenceEngine(sender, new FakeDelay());
        var settings = new SequenceSettings(
            [new MoveStep(new ScreenPoint(100, 0), TimeSpan.FromMilliseconds(40))],
            repeat: 1);

        await engine.RunAsync(settings, TestContext.Current.CancellationToken);

        Assert.Equal(["move 25,0", "move 50,0", "move 75,0", "move 100,0"], sender.Events);
    }

    [Fact]
    public async Task Move_takes_the_whole_duration()
    {
        var delay = new FakeDelay();
        var engine = new SequenceEngine(new FakeSender(), delay);
        var settings = new SequenceSettings(
            [new MoveStep(new ScreenPoint(100, 0), TimeSpan.FromMilliseconds(40))],
            repeat: 1);

        await engine.RunAsync(settings, TestContext.Current.CancellationToken);

        var glide = delay.Waits.Skip(1).SkipLast(1).Sum(wait => wait.TotalMilliseconds);
        Assert.Equal(40, glide);
    }

    [Fact]
    public async Task Short_move_jumps_straight_to_the_target()
    {
        var sender = new FakeSender();
        var engine = new SequenceEngine(sender, new FakeDelay());
        var settings = new SequenceSettings(
            [new MoveStep(new ScreenPoint(50, 50), TimeSpan.FromMilliseconds(1))],
            repeat: 1);

        await engine.RunAsync(settings, TestContext.Current.CancellationToken);

        Assert.Equal(["move 50,50"], sender.Events);
    }

    [Fact]
    public async Task Drag_holds_the_button_while_gliding()
    {
        var sender = new FakeSender();
        var engine = new SequenceEngine(sender, new FakeDelay());
        var settings = new SequenceSettings(
            [new DragStep(MouseButton.Left, new ScreenPoint(10, 20), new ScreenPoint(50, 20), TimeSpan.FromMilliseconds(40))],
            repeat: 1);

        await engine.RunAsync(settings, TestContext.Current.CancellationToken);

        string[] expected =
        [
            "move 10,20", "press Left", "move 20,20", "move 30,20", "move 40,20", "move 50,20", "release Left"
        ];
        Assert.Equal(expected, sender.Events);
    }

    [Fact]
    public async Task Drag_releases_the_button_when_cancelled()
    {
        var sender = new FakeSender();
        using var cancellation = new CancellationTokenSource();
        var delay = new FakeDelay { OnWait = count => { if (count == 3) cancellation.Cancel(); } };
        var engine = new SequenceEngine(sender, delay);
        var settings = new SequenceSettings(
            [new DragStep(MouseButton.Left, new ScreenPoint(10, 20), new ScreenPoint(50, 20), TimeSpan.FromMilliseconds(40))]);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => engine.RunAsync(settings, cancellation.Token));

        Assert.Equal("release Left", sender.Events[^1]);
    }

    [Fact]
    public void Rejects_a_zero_move() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new MoveStep(new ScreenPoint(1, 1), TimeSpan.Zero));

    [Fact]
    public void Rejects_a_zero_drag() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DragStep(MouseButton.Left, new ScreenPoint(1, 1), new ScreenPoint(2, 2), TimeSpan.Zero));

    [Fact]
    public void Rejects_a_drag_longer_than_the_limit() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DragStep(
                MouseButton.Left,
                new ScreenPoint(1, 1),
                new ScreenPoint(2, 2),
                PauseStep.Maximum + TimeSpan.FromMilliseconds(1)));

    private sealed class FakeDelay : IDelay
    {
        public List<TimeSpan> Waits { get; } = [];

        public Action<int>? OnWait { get; set; }

        public Task WaitAsync(TimeSpan duration, CancellationToken cancellationToken)
        {
            Waits.Add(duration);
            OnWait?.Invoke(Waits.Count);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSender : IInputSender
    {
        public List<string> Events { get; } = [];

        public ScreenPoint Position { get; set; }

        public ScreenPoint GetPosition() => Position;

        public void MoveTo(ScreenPoint point)
        {
            Position = point;
            Events.Add($"move {point.X},{point.Y}");
        }

        public void Press(InputAction action) => Events.Add($"press {Name(action)}");

        public void Release(InputAction action) => Events.Add($"release {Name(action)}");

        private static string Name(InputAction action) => action switch
        {
            MouseButtonAction mouse => mouse.Button.ToString(),
            KeyAction key => $"key{key.KeyCode}",
            _ => "unknown"
        };
    }
}