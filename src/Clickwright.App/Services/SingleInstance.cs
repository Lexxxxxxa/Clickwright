namespace Clickwright.App.Services;

public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\Clickwright.SingleInstance";
    private const string ShowEventName = @"Local\Clickwright.Show";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showEvent;
    private RegisteredWaitHandle? _registration;

    public SingleInstance()
    {
        _mutex = new Mutex(true, MutexName, out var created);
        IsFirst = created;
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
    }

    public bool IsFirst { get; }

    public void NotifyFirst()
    {
        _showEvent.Set();
    }

    public void Listen(Action onShow)
    {
        _registration = ThreadPool.RegisterWaitForSingleObject(
            _showEvent,
            (_, _) => onShow(),
            null,
            Timeout.Infinite,
            false);
    }

    public void Dispose()
    {
        _registration?.Unregister(null);
        _showEvent.Dispose();
        _mutex.Dispose();
    }
}