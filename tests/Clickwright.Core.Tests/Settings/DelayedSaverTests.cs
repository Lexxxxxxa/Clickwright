using Clickwright.Core.Settings;

namespace Clickwright.Core.Tests.Settings;

public class DelayedSaverTests
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);

    private static TimeSpan Ms(int value) => TimeSpan.FromMilliseconds(value);

    [Fact]
    public void Request_SavesAfterDelay()
    {
        var clock = new ManualTimerClock();
        var saves = 0;
        using var saver = new DelayedSaver(() => saves++, Delay, clock);

        saver.Request();
        clock.Advance(Delay);

        Assert.Equal(1, saves);
    }

    [Fact]
    public void Request_BeforeDelay_DoesNotSave()
    {
        var clock = new ManualTimerClock();
        var saves = 0;
        using var saver = new DelayedSaver(() => saves++, Delay, clock);

        saver.Request();
        clock.Advance(Ms(499));

        Assert.Equal(0, saves);
    }

    [Fact]
    public void RepeatedRequests_RestartTheWait_AndSaveOnce()
    {
        var clock = new ManualTimerClock();
        var saves = 0;
        using var saver = new DelayedSaver(() => saves++, Delay, clock);

        saver.Request();
        clock.Advance(Ms(300));
        saver.Request();
        clock.Advance(Ms(300));

        Assert.Equal(0, saves);

        clock.Advance(Ms(200));

        Assert.Equal(1, saves);
    }

    [Fact]
    public void Request_AfterSave_SavesAgain()
    {
        var clock = new ManualTimerClock();
        var saves = 0;
        using var saver = new DelayedSaver(() => saves++, Delay, clock);

        saver.Request();
        clock.Advance(Delay);
        saver.Request();
        clock.Advance(Delay);

        Assert.Equal(2, saves);
    }

    [Fact]
    public void Flush_SavesImmediately()
    {
        var clock = new ManualTimerClock();
        var saves = 0;
        using var saver = new DelayedSaver(() => saves++, Delay, clock);

        saver.Request();
        saver.Flush();

        Assert.Equal(1, saves);
    }

    [Fact]
    public void Flush_CancelsTheWait()
    {
        var clock = new ManualTimerClock();
        var saves = 0;
        using var saver = new DelayedSaver(() => saves++, Delay, clock);

        saver.Request();
        saver.Flush();
        clock.Advance(Delay);

        Assert.Equal(1, saves);
    }

    [Fact]
    public void Flush_WithoutRequest_DoesNothing()
    {
        var clock = new ManualTimerClock();
        var saves = 0;
        using var saver = new DelayedSaver(() => saves++, Delay, clock);

        saver.Flush();

        Assert.Equal(0, saves);
    }

    [Fact]
    public void Dispose_SavesPendingChanges()
    {
        var clock = new ManualTimerClock();
        var saves = 0;
        var saver = new DelayedSaver(() => saves++, Delay, clock);

        saver.Request();
        saver.Dispose();
        clock.Advance(Delay);

        Assert.Equal(1, saves);
    }

    [Fact]
    public void Request_AfterDispose_DoesNothing()
    {
        var clock = new ManualTimerClock();
        var saves = 0;
        var saver = new DelayedSaver(() => saves++, Delay, clock);

        saver.Dispose();
        saver.Request();
        clock.Advance(Delay);

        Assert.Equal(0, saves);
    }

    [Fact]
    public void Timer_SavesThroughGivenContext()
    {
        var clock = new ManualTimerClock();
        var context = new CountingContext();
        var saves = 0;
        using var saver = new DelayedSaver(() => saves++, Delay, clock, context);

        saver.Request();
        clock.Advance(Delay);

        Assert.Equal(1, context.Posts);
        Assert.Equal(1, saves);
    }

    [Fact]
    public void Flush_DoesNotUseTheContext()
    {
        var clock = new ManualTimerClock();
        var context = new CountingContext();
        var saves = 0;
        using var saver = new DelayedSaver(() => saves++, Delay, clock, context);

        saver.Request();
        saver.Flush();

        Assert.Equal(0, context.Posts);
        Assert.Equal(1, saves);
    }

    [Fact]
    public void Constructor_ZeroDelay_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DelayedSaver(() => { }, TimeSpan.Zero));
    }

    [Fact]
    public void Constructor_NullAction_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new DelayedSaver(null!, Delay));
    }

    private sealed class CountingContext : SynchronizationContext
    {
        public int Posts { get; private set; }

        public override void Post(SendOrPostCallback d, object? state)
        {
            Posts++;
            d(state);
        }
    }
}