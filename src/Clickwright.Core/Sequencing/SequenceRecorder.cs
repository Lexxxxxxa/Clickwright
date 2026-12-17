using Clickwright.Core.Actions;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public sealed class SequenceRecorder(TimeProvider time, int maxSteps)
{
    private const int DragDistance = 4;

    private static readonly TimeSpan MinimumPause = TimeSpan.FromMilliseconds(20);
    private static readonly TimeSpan LongestGlide = TimeSpan.FromMilliseconds(800);

    private readonly List<SequenceStep> _steps = [];
    private long? _lastTimestamp;
    private ScreenPoint? _lastPosition;
    private int _countBeforeLast;
    private MouseButton? _pressedButton;
    private ScreenPoint _pressedPosition;
    private long _pressedAt;

    public IReadOnlyList<SequenceStep> Steps => _steps;

    public bool IsFull => _steps.Count >= maxSteps;

    public void Add(InputAction action, ScreenPoint? position)
    {
        if (IsFull)
        {
            return;
        }

        var now = time.GetTimestamp();
        Append(new ActionStep(action, position), now, position, now, position);
    }

    public void Press(MouseButton button, ScreenPoint position)
    {
        if (IsFull || _pressedButton != null)
        {
            return;
        }

        _pressedButton = button;
        _pressedPosition = position;
        _pressedAt = time.GetTimestamp();
    }

    public void Release(MouseButton button, ScreenPoint position)
    {
        if (_pressedButton != button || IsFull)
        {
            return;
        }

        _pressedButton = null;
        var now = time.GetTimestamp();

        if (IsFar(_pressedPosition, position))
        {
            var held = time.GetElapsedTime(_pressedAt, now).TotalMilliseconds;
            var duration = TimeSpan.FromMilliseconds(
                Math.Clamp(Math.Round(held), 1, PauseStep.Maximum.TotalMilliseconds));

            Append(
                new DragStep(button, _pressedPosition, position, duration),
                _pressedAt, _pressedPosition, now, position);
        }
        else
        {
            Append(
                new ActionStep(new MouseButtonAction(button), _pressedPosition),
                _pressedAt, _pressedPosition, now, _pressedPosition);
        }
    }

    public void DropLast() => _steps.RemoveRange(_countBeforeLast, _steps.Count - _countBeforeLast);

    private void Append(
        SequenceStep step, long arrivedAt, ScreenPoint? target, long finishedAt, ScreenPoint? end)
    {
        _countBeforeLast = _steps.Count;
        AddLeadIn(arrivedAt, target);
        _steps.Add(step);
        _lastTimestamp = finishedAt;

        if (end != null)
        {
            _lastPosition = end;
        }
    }

    private void AddLeadIn(long arrivedAt, ScreenPoint? target)
    {
        if (_lastTimestamp is not { } last)
        {
            return;
        }

        var elapsed = time.GetElapsedTime(last, arrivedAt);

        if (elapsed < MinimumPause)
        {
            return;
        }

        if (elapsed > PauseStep.Maximum)
        {
            elapsed = PauseStep.Maximum;
        }

        var glide = TimeSpan.Zero;
        ScreenPoint? moveTo = null;

        if (target is { } point && _lastPosition is { } previous && IsFar(previous, point))
        {
            moveTo = point;
            glide = elapsed < LongestGlide ? elapsed : LongestGlide;
        }

        var pause = elapsed - glide;
        List<SequenceStep> leadIn = [];

        if (pause >= MinimumPause)
        {
            leadIn.Add(new PauseStep(InMilliseconds(pause)));
        }

        if (moveTo is { } destination)
        {
            leadIn.Add(new MoveStep(destination, InMilliseconds(glide)));
        }

        if (_steps.Count + leadIn.Count + 1 <= maxSteps)
        {
            _steps.AddRange(leadIn);
        }
    }

    private static bool IsFar(ScreenPoint first, ScreenPoint second) =>
        Math.Abs(first.X - second.X) > DragDistance || Math.Abs(first.Y - second.Y) > DragDistance;

    private static TimeSpan InMilliseconds(TimeSpan value) =>
        TimeSpan.FromMilliseconds(Math.Round(value.TotalMilliseconds));
} 