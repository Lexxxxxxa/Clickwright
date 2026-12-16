using Clickwright.Core.Actions;
using Clickwright.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Clickwright.App.ViewModels;

public partial class SequenceItem(SequencePreferences data, int hotkeyId) : ObservableObject
{
    public int HotkeyId { get; } = hotkeyId;

    public SequencePreferences Data { get; set; } = data;

    public KeyAction? Hotkey { get; set; } = data.Hotkey;

    [ObservableProperty]
    public partial string Name { get; set; } = data.Name;

    public SequencePreferences ToPreferences() => Data with { Name = Name, Hotkey = Hotkey };
}