using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public sealed record MoveStep : SequenceStep
{
    public MoveStep(ScreenPoint target, TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, ClickInterval.Minimum);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(duration, PauseStep.Maximum);

        Target = target;
        Duration = duration;
    }

    public ScreenPoint Target { get; }

    /// <summary>
    /// How long the cursor takes to glide from where it is to the target
    /// </summary>
    public TimeSpan Duration { get; }
}