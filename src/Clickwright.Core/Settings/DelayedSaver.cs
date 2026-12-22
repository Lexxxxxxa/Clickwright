namespace Clickwright.Core.Settings;

public sealed class DelayedSaver : IDisposable
{
    private readonly Action _save;
    private readonly TimeSpan _delay;
    private readonly SynchronizationContext? _context;
    private readonly ITimer _timer;
    private readonly Lock _gate = new();
    private bool _pending;
    private bool _disposed;

    public DelayedSaver(
        Action save, TimeSpan delay, TimeProvider? time = null, SynchronizationContext? context = null)
    {
        ArgumentNullException.ThrowIfNull(save);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(delay, TimeSpan.Zero);

        _save = save;
        _delay = delay;
        _context = context;
        _timer = (time ?? TimeProvider.System).CreateTimer(
            OnTimer, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public void Request()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _pending = true;
            _timer.Change(_delay, Timeout.InfiniteTimeSpan);
        }
    }

    public void Flush()
    {
        lock (_gate)
        {
            if (!_pending)
            {
                return;
            }

            _pending = false;
            _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        _save();
    }

    public void Dispose()
    {
        Flush();

        lock (_gate)
        {
            _disposed = true;
        }

        _timer.Dispose();
    }

    private void OnTimer(object? state)
    {
        lock (_gate)
        {
            if (!_pending)
            {
                return;
            }

            _pending = false;
        }

        if (_context == null)
        {
            _save();
        }
        else
        {
            _context.Post(_ => _save(), null);
        }
    }
}