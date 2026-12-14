using Clickwright.Core.Engine;

namespace Clickwright.Infrastructure.Input;

public sealed class WindowsDelay : IDelay
{
    private static readonly TimeSpan PreciseBelow = TimeSpan.FromMilliseconds(50);

    private static readonly TimeSpan LongestWait = TimeSpan.FromDays(1);

    public async Task WaitAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        var raised = duration > TimeSpan.Zero
            && duration < PreciseBelow
            && NativeMethods.timeBeginPeriod(1) == 0;

        try
        {
            var left = duration;

            while (left > LongestWait)
            {
                await Task.Delay(LongestWait, cancellationToken);
                left -= LongestWait;
            }

            await Task.Delay(left, cancellationToken);
        }
        finally
        {
            if (raised)
            {
                _ = NativeMethods.timeEndPeriod(1);
            }
        }
    }
}