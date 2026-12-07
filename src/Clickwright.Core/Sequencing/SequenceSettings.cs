using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public sealed record SequenceSettings
{
    public const int MaxSteps = 100;

    public SequenceSettings(IReadOnlyList<SequenceStep> steps, int? repeat = null)
    {
        if (steps.Count is 0 or > MaxSteps)
        {
            throw new ArgumentOutOfRangeException(nameof(steps));
        }

        if (repeat is < 1 or > ClickSettings.MaxRepeat)
        {
            throw new ArgumentOutOfRangeException(nameof(repeat));
        }

        Steps = [.. steps];
        Repeat = repeat;
    }

    public IReadOnlyList<SequenceStep> Steps { get; }

    /// <summary>
    /// Null means "until stopped"
    /// </summary>
    public int? Repeat { get; }
}