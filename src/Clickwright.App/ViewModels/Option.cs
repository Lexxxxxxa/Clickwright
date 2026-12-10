using Clickwright.App.Localization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Clickwright.App.ViewModels;

public sealed class Option<T>(T value, string key) : ObservableObject, IOption
{
    public T Value { get; } = value;

    public string Label => Loc.Get(key);

    public void Refresh() => OnPropertyChanged(nameof(Label));

    public override string ToString() => Label;
}