using Clickwright.Core.Actions;
using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public sealed record DragStep : SequenceStep
{
    public DragStep(MouseButton button, ScreenPoint from, ScreenPoint to, TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, ClickInterval.Minimum);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(duration, PauseStep.Maximum);

        Button = button;
        From = from;
        To = to;
        Duration = duration;
    }

    public MouseButton Button { get; }

    public ScreenPoint From { get; }

    public ScreenPoint To { get; }

    /// <summary>
    /// How long the button is held while the cursor glides from start to end
    /// </summary>
    public TimeSpan Duration { get; }
}