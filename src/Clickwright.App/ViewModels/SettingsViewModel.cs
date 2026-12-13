using System.IO;
using System.Security;
using System.Windows.Input;
using Clickwright.App.Controls;
using Clickwright.App.Localization;
using Clickwright.App.Services;
using Clickwright.Core.Actions;
using Clickwright.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Clickwright.App.ViewModels;

public partial class SettingsViewModel(ISettingsStore store, IStartStopHotkey hotkey, IThemeService themes, ITrayService tray, IAutostart autostart) : ObservableObject
{
    private AppSettings _settings = store.Load();

    public IReadOnlyList<Option<AppTheme>> Themes { get; } =
    [
        new(AppTheme.Midnight, "Midnight"),
        new(AppTheme.Navy, "Navy"),
        new(AppTheme.Black, "Black")
    ];

    public IReadOnlyList<Option<AppLanguage>> Languages { get; } =
    [
        new(AppLanguage.English, "English"),
        new(AppLanguage.German, "Deutsch"),
        new(AppLanguage.Russian, "Русский"),
        new(AppLanguage.Ukrainian, "Українська")
    ];

    public IReadOnlyList<Option<bool>> OnOffOptions { get; } =
    [
        new(false, "Switch.Off"),
        new(true, "Switch.On")
    ];

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "";

    public string StartStopKeyName => KeyText.Describe(StartStopKey);

    public string RecordKeyName => KeyText.Describe(RecordKey);

    public KeyAction StartStopKey
    {
        get => _settings.StartStopKey;
        set => ChangeStartStopKey(value);
    }

    public KeyAction RecordKey
    {
        get => _settings.RecordKey;
        set => ChangeRecordKey(value);
    }

    public AppTheme Theme
    {
        get => _settings.Theme;
        set => ChangeTheme(value);
    }

    public AppLanguage Language
    {
        get => _settings.EffectiveLanguage;
        set => ChangeLanguage(value);
    }

    public bool MinimizeToTray
    {
        get => _settings.MinimizeToTray;
        set => ChangeMinimizeToTray(value);
    }

    public bool StartWithWindows
    {
        get => ReadAutostart();
        set => ChangeStartWithWindows(value);
    }

    public ClickPreferences ClickPreferences => _settings.Click;

    public SequencePreferences SequencePreferences => _settings.Sequence;

    public void SaveTabs(ClickPreferences click, SequencePreferences sequence)
    {
        _settings = _settings with { Click = click, Sequence = sequence };
        Save();
    }

    public void ApplyTheme() => themes.Apply(Theme);

    public void ApplyTray() => tray.SetEnabled(MinimizeToTray);

    public void RegisterHotkey() =>
        ErrorMessage = hotkey.TryRegister(StartStopKey) ? "" : Taken(StartStopKey);

    public void RefreshLanguage() => OptionList.RefreshAll(OnOffOptions);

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

    private void ChangeLanguage(AppLanguage language)
    {
        if (language == Language)
        {
            return;
        }

        _settings = _settings with { Language = language };
        Loc.Use(language);
        OnPropertyChanged(nameof(Language));
        Save();
    }

    private void ChangeMinimizeToTray(bool value)
    {
        if (value == MinimizeToTray)
        {
            return;
        }

        _settings = _settings with { MinimizeToTray = value };
        tray.SetEnabled(value);
        OnPropertyChanged(nameof(MinimizeToTray));
        Save();
    }

    private bool ReadAutostart()
    {
        try
        {
            return autostart.IsEnabled;
        }
        catch (Exception exception)
            when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }
    }

    private void ChangeStartWithWindows(bool value)
    {
        try
        {
            autostart.SetEnabled(value);
            ErrorMessage = "";
        }
        catch (Exception exception)
            when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            ErrorMessage = Loc.Format("Err.Autostart", exception.Message);
        }

        SynchronizationContext.Current?.Post(
            _ => OnPropertyChanged(nameof(StartWithWindows)), null);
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

        if (key == RecordKey)
        {
            ErrorMessage = Taken(key);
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

    private void ChangeRecordKey(KeyAction key)
    {
        if (key == RecordKey)
        {
            return;
        }

        if (KeyText.IsModifier(KeyInterop.KeyFromVirtualKey(key.KeyCode)))
        {
            RevertRecordKey();
            return;
        }

        if (key.Modifiers != KeyModifiers.None)
        {
            ErrorMessage = Loc.Get("Err.RecordKeyModifiers");
            RevertRecordKey();
            return;
        }

        if (key == StartStopKey)
        {
            ErrorMessage = Taken(key);
            RevertRecordKey();
            return;
        }

        _settings = _settings with { RecordKey = key };
        OnPropertyChanged(nameof(RecordKey));
        OnPropertyChanged(nameof(RecordKeyName));
        Save();
    }

    private void RevertRecordKey() =>
        SynchronizationContext.Current?.Post(_ => OnPropertyChanged(nameof(RecordKey)), null);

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
            ErrorMessage = Loc.Format("Err.SaveFailed", exception.Message);
        }
    }

    private static string Taken(KeyAction key) =>
        Loc.Format("Err.KeyTaken", KeyText.Describe(key));
}