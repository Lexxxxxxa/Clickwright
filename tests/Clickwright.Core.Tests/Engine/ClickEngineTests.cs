using Clickwright.Core.Actions;
using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Tests.Engine;

public class ClickEngineTests
{
    private readonly FakeSender _sender = new();
    private readonly FakeDelay _delay = new();

    private ClickEngine Engine => new(_sender, _delay, TimeProvider.System, new Random(1));

    private static ClickSettings Settings(
        ClickMode mode = ClickMode.Single, int? repeat = 1, ScreenPoint? position = null) =>
        new(new MouseButtonAction(MouseButton.Left),
            new ClickInterval(TimeSpan.FromMilliseconds(100)),
            mode, repeat, position);

    [Fact]
    public async Task Run_RepeatThree_ClicksThreeTimes()
    {
        await Engine.RunAsync(Settings(repeat: 3), TestContext.Current.CancellationToken);

        Assert.Equal(["press", "release", "press", "release", "press", "release"], _sender.Log);
        Assert.Equal(3, _delay.Waits.Count);
    }

    [Fact]
    public async Task Run_Double_PressesTwice()
    {
        await Engine.RunAsync(Settings(ClickMode.Double), TestContext.Current.CancellationToken);

        Assert.Equal(["press", "release", "press", "release"], _sender.Log);
    }

    [Fact]
    public async Task Run_WithPosition_MovesFirst()
    {
        await Engine.RunAsync(
            Settings(position: new ScreenPoint(10, 20)), TestContext.Current.CancellationToken);

        Assert.Equal(["move 10,20", "press", "release"], _sender.Log);
    }

    [Fact]
    public async Task Run_HoldCancelled_ReleasesButton()
    {
        using var cts = new CancellationTokenSource();
        _delay.OnWait = duration =>
        {
            if (duration == Timeout.InfiniteTimeSpan)
            {
                cts.Cancel();
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Engine.RunAsync(Settings(ClickMode.Hold), cts.Token));

        Assert.Equal(["press", "release"], _sender.Log);
    }

    [Fact]
    public async Task Run_CancelledDuringStartDelay_PressesNothing()
    {
        using var cts = new CancellationTokenSource();
        _delay.OnWait = _ => cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Engine.RunAsync(Settings(), cts.Token));

        Assert.Empty(_sender.Log);
    }

    [Fact]
    public async Task Run_PressFails_StillReleases()
    {
        _sender.FailOnPress = true;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Engine.RunAsync(Settings(), TestContext.Current.CancellationToken));

        Assert.Equal(["release"], _sender.Log);
    }

    [Fact]
    public void Settings_ZeroRepeat_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Settings(repeat: 0));

    [Fact]
    public void Settings_KeyWithPosition_Throws() =>
        Assert.Throws<ArgumentException>(() => new ClickSettings(
            new KeyAction(0x20),
            new ClickInterval(TimeSpan.FromMilliseconds(100)),
            position: new ScreenPoint(1, 1)));

    private sealed class FakeSender : IInputSender
    {
        public List<string> Log { get; } = [];

        public bool FailOnPress { get; set; }

        public ScreenPoint GetPosition() => default;

        public void MoveTo(ScreenPoint point) => Log.Add($"move {point.X},{point.Y}");

        public void Press(InputAction action)
        {
            if (FailOnPress)
            {
                throw new InvalidOperationException("Input failed.");
            }

            Log.Add("press");
        }

        public void Release(InputAction action) => Log.Add("release");
    }

    private sealed class FakeDelay : IDelay
    {
        public List<TimeSpan> Waits { get; } = [];

        public Action<TimeSpan>? OnWait { get; set; }

        public Task WaitAsync(TimeSpan duration, CancellationToken cancellationToken)
        {
            Waits.Add(duration);
            OnWait?.Invoke(duration);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
    }
}