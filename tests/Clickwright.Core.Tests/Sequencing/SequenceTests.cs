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

    [Fact]
    public async Task Path_moves_through_every_point_and_waits_between_them()
    {
        var sender = new FakeSender();
        var delay = new FakeDelay();
        var engine = new SequenceEngine(sender, delay);
        var settings = new SequenceSettings(
            [new PathStep([Point(10, 10, 0), Point(20, 10, 5), Point(30, 15, 7)])],
            repeat: 1);

        await engine.RunAsync(settings, TestContext.Current.CancellationToken);

        Assert.Equal(["move 10,10", "move 20,10", "move 30,15"], sender.Events);
        Assert.Equal(
            [TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(7)],
            delay.Waits.Skip(1).Take(2));
    }

    [Fact]
    public async Task Path_does_not_press_any_button()
    {
        var sender = new FakeSender();
        var engine = new SequenceEngine(sender, new FakeDelay());
        var settings = new SequenceSettings([new PathStep([Point(1, 1, 0), Point(2, 2, 3)])], repeat: 1);

        await engine.RunAsync(settings, TestContext.Current.CancellationToken);

        Assert.All(sender.Events, entry => Assert.StartsWith("move", entry));
    }

    [Fact]
    public async Task Path_stops_when_cancelled()
    {
        var sender = new FakeSender();
        using var cancellation = new CancellationTokenSource();
        var delay = new FakeDelay { OnWait = count => { if (count == 2) cancellation.Cancel(); } };
        var engine = new SequenceEngine(sender, delay);
        var settings = new SequenceSettings(
            [new PathStep([Point(10, 10, 0), Point(20, 10, 5), Point(30, 10, 5)])]);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => engine.RunAsync(settings, cancellation.Token));

        Assert.Equal(["move 10,10"], sender.Events);
    }

    [Fact]
    public void Path_adds_up_its_delays() =>
        Assert.Equal(
            TimeSpan.FromMilliseconds(12),
            new PathStep([Point(1, 1, 0), Point(2, 2, 5), Point(3, 3, 7)]).Duration);

    [Fact]
    public void Rejects_a_path_with_one_point() =>
        Assert.Throws<ArgumentException>(() => new PathStep([Point(1, 1, 0)]));

    [Fact]
    public void Rejects_a_path_with_a_negative_delay() =>
        Assert.Throws<ArgumentException>(() => new PathStep([Point(1, 1, 0), Point(2, 2, -1)]));

    [Fact]
    public void Rejects_a_path_with_too_many_points() =>
        Assert.Throws<ArgumentException>(
            () => new PathStep([.. Enumerable.Range(0, PathStep.MaxPoints + 1).Select(i => Point(i, 0, 1))]));

    [Fact]
    public void Rejects_a_path_longer_than_the_limit() =>
        Assert.Throws<ArgumentException>(
            () => new PathStep([Point(1, 1, 0), new PathPoint(new ScreenPoint(2, 2), PauseStep.Maximum + TimeSpan.FromMilliseconds(1))]));

    private static PathPoint Point(int x, int y, int milliseconds) =>
        new(new ScreenPoint(x, y), TimeSpan.FromMilliseconds(milliseconds));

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