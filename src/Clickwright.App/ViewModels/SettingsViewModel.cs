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

public partial class SettingsViewModel(ISettingsStore store, IHotkeys hotkeys, IThemeService themes, ITrayService tray, IAutostart autostart) : ObservableObject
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

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "";

    public IReadOnlyCollection<KeyAction> SequenceKeys { get; set; } = [];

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

    public bool RecordMovement
    {
        get => _settings.RecordMovement;
        set => ChangeRecordMovement(value);
    }

    public bool PanelOpen
    {
        get => _settings.PanelOpen;
        set => ChangePanelOpen(value);
    }

    public ClickPreferences ClickPreferences => _settings.Click;

    public IReadOnlyList<SequencePreferences> Sequences => _settings.Sequences;

    public int SelectedSequence => _settings.SelectedSequence;

    public void SaveTabs(
        ClickPreferences click, IReadOnlyList<SequencePreferences> sequences, int selectedSequence)
    {
        _settings = _settings with
        {
            Click = click,
            Sequences = [.. sequences],
            SelectedSequence = selectedSequence
        };
        Save();
    }

    public void ApplyTheme() => themes.Apply(Theme);

    public void ApplyTray() => tray.SetEnabled(MinimizeToTray);

    public void RegisterHotkey() =>
        ErrorMessage = hotkeys.TryRegister(HotkeyIds.StartStop, StartStopKey) ? "" : Taken(StartStopKey);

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

    private void ChangeRecordMovement(bool value)
    {
        if (value == RecordMovement)
        {
            return;
        }

        _settings = _settings with { RecordMovement = value };
        OnPropertyChanged(nameof(RecordMovement));
        Save();
    }

    private void ChangePanelOpen(bool value)
    {
        if (value == PanelOpen)
        {
            return;
        }

        _settings = _settings with { PanelOpen = value };
        OnPropertyChanged(nameof(PanelOpen));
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

        if (key == RecordKey || SequenceKeys.Contains(key))
        {
            ErrorMessage = Taken(key);
            Revert();
            return;
        }

        if (!hotkeys.TryRegister(HotkeyIds.StartStop, key))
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

        if (key == StartStopKey || SequenceKeys.Contains(key))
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