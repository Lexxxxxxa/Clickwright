using Clickwright.Core.Engine;

namespace Clickwright.Infrastructure.Input;

public sealed class WindowsDelay : IDelay
{
    private static readonly TimeSpan PreciseBelow = TimeSpan.FromMilliseconds(50);

    public async Task WaitAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        var raised = duration > TimeSpan.Zero
            && duration < PreciseBelow
            && NativeMethods.timeBeginPeriod(1) == 0;

        try
        {
            await Task.Delay(duration, cancellationToken);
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