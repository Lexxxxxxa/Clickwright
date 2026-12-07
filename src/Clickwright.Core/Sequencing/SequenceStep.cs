using Clickwright.Core.Actions;
using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public abstract record SequenceStep;

public sealed record ActionStep : SequenceStep
{
    public ActionStep(InputAction action, ScreenPoint? position = null)
    {
        if (position is not null && action is KeyAction)
        {
            throw new ArgumentException("A key action cannot have a position.", nameof(position));
        }

        Action = action;
        Position = position;
    }

    public InputAction Action { get; }

    /// <summary>
    /// Null means "at the current cursor position"
    /// </summary>
    public ScreenPoint? Position { get; }
}

public sealed record PauseStep : SequenceStep
{
    public static readonly TimeSpan Maximum = TimeSpan.FromHours(1);

    public PauseStep(TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, ClickInterval.Minimum);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(duration, Maximum);

        Duration = duration;
    }

    public TimeSpan Duration { get; }
}