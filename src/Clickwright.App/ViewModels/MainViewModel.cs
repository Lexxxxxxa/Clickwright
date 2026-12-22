using System.ComponentModel;
using Clickwright.App.Controls;
using Clickwright.App.Localization;
using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Clickwright.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private const int SequenceTab = 1;

    private readonly ClickEngine _clickEngine;
    private readonly SequenceEngine _sequenceEngine;
    private CancellationTokenSource? _cancellation;

    public MainViewModel(
        ClickEngine clickEngine,
        SequenceEngine sequenceEngine,
        ClickViewModel click,
        SequenceViewModel sequence,
        SettingsViewModel settings)
    {
        _clickEngine = clickEngine;
        _sequenceEngine = sequenceEngine;
        Click = click;
        Sequence = sequence;
        Settings = settings;
        Settings.PropertyChanged += OnSettingsChanged;
        Loc.Changed += RefreshLanguage;
    }

    public ClickViewModel Click { get; }

    public SequenceViewModel Sequence { get; }

    public SettingsViewModel Settings { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPanelShown))]
    public partial int SelectedTab { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    public partial bool IsRunning { get; set; }

    public bool IsIdle => !IsRunning;

    public string ButtonText => Loc.Get(IsRunning ? "Main.Stop" : "Main.Start");

    public bool IsPanelShown => Settings.PanelOpen && SelectedTab == SequenceTab;

    public string PanelGlyph => Settings.PanelOpen ? "\uE76B" : "\uE76C";

    public Task PressSequenceKeyAsync(int hotkeyId)
    {
        if (!IsRunning)
        {
            if (Sequence.IsRecording)
            {
                ErrorMessage = Loc.Get("Err.StopRecordingFirst");
                return Task.CompletedTask;
            }

            if (!Sequence.SelectByHotkeyId(hotkeyId))
            {
                return Task.CompletedTask;
            }
        }

        return RunAsync(CreateSequenceRun);
    }

    [RelayCommand]
    private void TogglePanel() => Settings.PanelOpen = !Settings.PanelOpen;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ToggleAsync()
    {
        if (SelectedTab == SequenceTab)
        {
            return RunAsync(CreateSequenceRun);
        }

        return RunAsync(CreateClickRun);
    }

    private async Task RunAsync(Func<Func<CancellationToken, Task>?> createRun)
    {
        if (IsRunning)
        {
            _cancellation?.Cancel();
            return;
        }

        if (Sequence.IsRecording)
        {
            ErrorMessage = Loc.Get("Err.StopRecordingFirst");
            return;
        }

        var run = createRun();

        if (run is null)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        ErrorMessage = "";
        IsRunning = true;

        try
        {
            await run(cancellation.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Win32Exception exception)
        {
            ErrorMessage = Loc.Format("Err.WindowsRejected", exception.Message);
        }
        finally
        {
            _cancellation = null;
            IsRunning = false;
        }
    }

    private Func<CancellationToken, Task>? CreateClickRun()
    {
        if (!Click.TryCreateSettings(out var settings, out var error))
        {
            ErrorMessage = error;
            return null;
        }

        if (RejectHotkey(settings.Action))
        {
            return null;
        }

        return token => _clickEngine.RunAsync(settings, token);
    }

    private Func<CancellationToken, Task>? CreateSequenceRun()
    {
        if (!Sequence.TryCreateSettings(out var settings, out var error))
        {
            ErrorMessage = error;
            return null;
        }

        if (settings.Steps.OfType<ActionStep>().Any(step => RejectHotkey(step.Action)))
        {
            return null;
        }

        return token => _sequenceEngine.RunAsync(settings, token);
    }

    private bool RejectHotkey(InputAction action)
    {
        if (action is not KeyAction key)
        {
            return false;
        }

        if (key == Settings.StartStopKey)
        {
            ErrorMessage = Loc.Format("Err.StartStopKey", Settings.StartStopKeyName);
            return true;
        }

        if (Settings.SequenceKeys.Contains(key))
        {
            ErrorMessage = Loc.Format("Err.SequenceKey", KeyText.Describe(key));
            return true;
        }

        return false;
    }

    private void RefreshLanguage()
    {
        Click.RefreshLanguage();
        Sequence.RefreshLanguage();
        ErrorMessage = "";
        OnPropertyChanged(nameof(ButtonText));
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.ErrorMessage))
        {
            ErrorMessage = Settings.ErrorMessage;
        }

        if (e.PropertyName == nameof(SettingsViewModel.PanelOpen))
        {
            OnPropertyChanged(nameof(IsPanelShown));
            OnPropertyChanged(nameof(PanelGlyph));
        }
    }
}