using System.IO;
using System.Windows.Input;
using Clickwright.App.Controls;
using Clickwright.App.Services;
using Clickwright.Core.Actions;
using Clickwright.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Clickwright.App.ViewModels;

public partial class SettingsViewModel(
    ISettingsStore store, IStartStopHotkey hotkey, IThemeService themes) : ObservableObject
{
    private AppSettings _settings = store.Load();

    public IReadOnlyList<Option<AppTheme>> Themes { get; } =
    [
        new(AppTheme.Midnight, "Midnight"),
        new(AppTheme.Navy, "Navy"),
        new(AppTheme.Black, "Black")
    ];

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "";

    public string StartStopKeyName => KeyText.Describe(StartStopKey);

    public KeyAction StartStopKey
    {
        get => _settings.StartStopKey;
        set => ChangeStartStopKey(value);
    }

    public AppTheme Theme
    {
        get => _settings.Theme;
        set => ChangeTheme(value);
    }

    public ClickPreferences ClickPreferences => _settings.Click;

    public SequencePreferences SequencePreferences => _settings.Sequence;

    public void SaveTabs(ClickPreferences click, SequencePreferences sequence)
    {
        _settings = _settings with { Click = click, Sequence = sequence };
        Save();
    }

    public void ApplyTheme() => themes.Apply(Theme);

    public void RegisterHotkey() =>
        ErrorMessage = hotkey.TryRegister(StartStopKey) ? "" : Taken(StartStopKey);

    private void ChangeTheme(AppTheme theme)
    {
        if (theme == Theme)
        {
            return;
        }

        _settings = _settings with { Theme = theme };
        themes.Apply(theme);
        OnPropertyChanged(nameof(Theme));
        Save();
    }

    private void ChangeStartStopKey(KeyAction key)
    {
        if (key == StartStopKey)
        {
            return;
        }

        if (KeyText.IsModifier(KeyInterop.KeyFromVirtualKey(key.KeyCode)))
        {
            Revert();
            return;
        }

        if (!hotkey.TryRegister(key))
        {
            ErrorMessage = Taken(key);
            Revert();
            return;
        }

        _settings = _settings with { StartStopKey = key };
        OnPropertyChanged(nameof(StartStopKey));
        OnPropertyChanged(nameof(StartStopKeyName));
        Save();
    }

    private void Revert() =>
        SynchronizationContext.Current?.Post(_ => OnPropertyChanged(nameof(StartStopKey)), null);

    private void Save()
    {
        try
        {
            store.Save(_settings);
            ErrorMessage = "";
        }
        catch (Exception exception)
            when (exception is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Could not save settings: {exception.Message}";
        }
    }

    private static string Taken(KeyAction key) =>
        $"{KeyText.Describe(key)} is already in use. Choose another key.";
}