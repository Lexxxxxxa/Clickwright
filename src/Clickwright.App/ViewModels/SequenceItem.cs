using Clickwright.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Clickwright.App.ViewModels;

public partial class SequenceItem(SequencePreferences data) : ObservableObject
{
    public SequencePreferences Data { get; set; } = data;

    [ObservableProperty]
    public partial string Name { get; set; } = data.Name;

    public SequencePreferences ToPreferences() => Data with { Name = Name };
}