using Clickwright.Core.Sequencing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Clickwright.App.ViewModels;

public sealed partial class StepItem(SequenceStep step, string description) : ObservableObject
{
    [ObservableProperty]
    public partial SequenceStep Step { get; set; } = step;

    [ObservableProperty]
    public partial string Description { get; set; } = description;
}