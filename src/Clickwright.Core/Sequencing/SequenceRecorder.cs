using Clickwright.Core.Actions;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;
public sealed class SequenceRecorder(TimeProvider time, int maxSteps)
{
    private static readonly TimeSpan MinimumPause = TimeSpan.FromMilliseconds(20);

    private readonly List<SequenceStep> _steps = [];
    private long? _lastTimestamp;
    private int _countBeforeLast;

    public IReadOnlyList<SequenceStep> Steps => _steps;

    public bool IsFull => _steps.Count >= maxSteps;

    public void Add(InputAction action, ScreenPoint? position)
    {
        if (IsFull)
        {
            return;
        }

        _countBeforeLast = _steps.Count;
        var now = time.GetTimestamp();

        if (_lastTimestamp != null && _steps.Count + 2 <= maxSteps)
        {
            var elapsed = time.GetElapsedTime(_lastTimestamp.Value, now);

            if (elapsed >= MinimumPause)
            {
                if (elapsed > PauseStep.Maximum)
                {
                    elapsed = PauseStep.Maximum;
                }

                _steps.Add(new PauseStep(TimeSpan.FromMilliseconds(Math.Round(elapsed.TotalMilliseconds))));
            }
        }

        _steps.Add(new ActionStep(action, position));
        _lastTimestamp = now;
    }

    public void DropLast() => _steps.RemoveRange(_countBeforeLast, _steps.Count - _countBeforeLast);
}