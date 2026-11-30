using Clickwright.Core.Clicking;

namespace Clickwright.Core.Engine;

public sealed class ClickEngine(IInputSender sender, IDelay delay, TimeProvider time, Random random)
{
    public static readonly TimeSpan StartDelay = TimeSpan.FromMilliseconds(200);

    public async Task RunAsync(ClickSettings settings, CancellationToken cancellationToken)
    {
        await delay.WaitAsync(StartDelay, cancellationToken);

        if (settings.Mode == ClickMode.Hold)
        {
            await HoldAsync(settings, cancellationToken);
            return;
        }

        for (var i = 0; settings.Repeat is null || i < settings.Repeat; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var started = time.GetTimestamp();

            Click(settings);

            if (i + 1 == settings.Repeat)
            {
                break;
            }

            var remaining = settings.Interval.Next(random) - time.GetElapsedTime(started);
            var wait = remaining > ClickInterval.Minimum ? remaining : ClickInterval.Minimum;
            await delay.WaitAsync(wait, cancellationToken);
        }
    }

    private void Click(ClickSettings settings)
    {
        MoveIfNeeded(settings);

        var presses = settings.Mode == ClickMode.Double ? 2 : 1;

        for (var i = 0; i < presses; i++)
        {
            try
            {
                sender.Press(settings.Action);
            }
            finally
            {
                sender.Release(settings.Action);
            }
        }
    }

    private async Task HoldAsync(ClickSettings settings, CancellationToken cancellationToken)
    {
        MoveIfNeeded(settings);

        try
        {
            sender.Press(settings.Action);
            await delay.WaitAsync(Timeout.InfiniteTimeSpan, cancellationToken);
        }
        finally
        {
            sender.Release(settings.Action);
        }
    }

    private void MoveIfNeeded(ClickSettings settings)
    {
        if (settings.Position is { } point)
        {
            sender.MoveTo(point);
        }
    }
}