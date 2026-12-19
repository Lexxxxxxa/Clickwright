using Clickwright.Core.Actions;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public sealed class SequenceRecorder(TimeProvider time, int maxSteps, bool recordMovement = false)
{
    private const int DragDistance = 4;
    private const int PathDetail = 2;
    private const int MaxTrail = 20000;

    private static readonly TimeSpan MinimumPause = TimeSpan.FromMilliseconds(20);
    private static readonly TimeSpan LongestGlide = TimeSpan.FromMilliseconds(800);

    private readonly List<SequenceStep> _steps = [];
    private readonly List<(ScreenPoint Position, long Timestamp)> _trail = [];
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

    public void Move(ScreenPoint position)
    {
        if (!recordMovement || IsFull || _pressedButton != null || _trail.Count >= MaxTrail)
        {
            return;
        }

        if (_trail.Count > 0 && _trail[^1].Position.Equals(position))
        {
            return;
        }

        _trail.Add((position, time.GetTimestamp()));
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
        _trail.Clear();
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

        var leadIn = BuildPath(last, arrivedAt, target) ?? BuildStraight(elapsed, target);

        if (_steps.Count + leadIn.Count + 1 <= maxSteps)
        {
            _steps.AddRange(leadIn);
        }
    }

    private List<SequenceStep>? BuildPath(long last, long arrivedAt, ScreenPoint? target)
    {
        if (_trail.Count == 0)
        {
            return null;
        }

        var points = Simplify();

        if (target is { } end && !points[^1].Position.Equals(end))
        {
            points.Add((end, arrivedAt));
        }

        if (points.Count < 2)
        {
            return null;
        }

        var path = new List<PathPoint>();

        for (var i = 0; i < points.Count; i++)
        {
            var delay = i == 0
                ? TimeSpan.Zero
                : InMilliseconds(time.GetElapsedTime(points[i - 1].Timestamp, points[i].Timestamp));

            path.Add(new PathPoint(points[i].Position, delay));
        }

        if (!PathStep.IsValid(path))
        {
            return null;
        }

        List<SequenceStep> leadIn = [];
        var idle = time.GetElapsedTime(last, points[0].Timestamp);

        if (idle > PauseStep.Maximum)
        {
            idle = PauseStep.Maximum;
        }

        if (idle >= MinimumPause)
        {
            leadIn.Add(new PauseStep(InMilliseconds(idle)));
        }

        leadIn.Add(new PathStep(path));
        return leadIn;
    }

    private List<SequenceStep> BuildStraight(TimeSpan elapsed, ScreenPoint? target)
    {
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

        return leadIn;
    }

    private List<(ScreenPoint Position, long Timestamp)> Simplify()
    {
        List<(ScreenPoint Position, long Timestamp)> kept = [_trail[0]];

        foreach (var sample in _trail.Skip(1))
        {
            if (Distance(kept[^1].Position, sample.Position) > PathDetail)
            {
                kept.Add(sample);
            }
        }

        var lastSample = _trail[^1];

        if (!kept[^1].Position.Equals(lastSample.Position))
        {
            kept.Add(lastSample);
        }

        var limit = PathStep.MaxPoints - 1;

        if (kept.Count <= limit)
        {
            return kept;
        }

        return [.. Enumerable.Range(0, limit).Select(i => kept[i * (kept.Count - 1) / (limit - 1)])];
    }

    private static bool IsFar(ScreenPoint first, ScreenPoint second) =>
        Distance(first, second) > DragDistance;

    private static int Distance(ScreenPoint first, ScreenPoint second) =>
        Math.Max(Math.Abs(first.X - second.X), Math.Abs(first.Y - second.Y));

    private static TimeSpan InMilliseconds(TimeSpan value) =>
        TimeSpan.FromMilliseconds(Math.Round(value.TotalMilliseconds));
}