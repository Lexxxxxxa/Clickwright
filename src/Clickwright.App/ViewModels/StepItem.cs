using Clickwright.Core.Sequencing;

namespace Clickwright.App.ViewModels;

public sealed class StepItem(SequenceStep step, string description)
{
    public SequenceStep Step { get; } = step;

    public string Description { get; } = description;
}