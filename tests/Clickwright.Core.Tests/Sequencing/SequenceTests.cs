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

    private sealed class FakeDelay : IDelay
    {
        public Task WaitAsync(TimeSpan duration, CancellationToken cancellationToken)
        {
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