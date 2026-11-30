namespace Clickwright.Core.Engine;

public interface IDelay
{
    Task WaitAsync(TimeSpan duration, CancellationToken cancellationToken);
}