using System.ComponentModel;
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
    }

    public ClickViewModel Click { get; }

    public SequenceViewModel Sequence { get; }

    public SettingsViewModel Settings { get; }

    [ObservableProperty]
    public partial int SelectedTab { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    public partial bool IsRunning { get; set; }

    public bool IsIdle => !IsRunning;

    public string ButtonText =>
        $"{(IsRunning ? "Stop" : "Start")} clicking ({Settings.StartStopKeyName})";

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ToggleAsync()
    {
        if (IsRunning)
        {
            _cancellation?.Cancel();
            return;
        }

        if (Sequence.IsRecording)
        {
            ErrorMessage = "Stop recording first.";
            return;
        }

        var run = SelectedTab == SequenceTab ? CreateSequenceRun() : CreateClickRun();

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
            ErrorMessage = $"Windows rejected the input: {exception.Message}";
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

        if (IsStartStopKey(settings.Action))
        {
            ErrorMessage = StartStopKeyError();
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

        if (settings.Steps.OfType<ActionStep>().Any(step => IsStartStopKey(step.Action)))
        {
            ErrorMessage = StartStopKeyError();
            return null;
        }

        return token => _sequenceEngine.RunAsync(settings, token);
    }

    private bool IsStartStopKey(InputAction action) =>
        action is KeyAction key && key == Settings.StartStopKey;

    private string StartStopKeyError() =>
        $"{Settings.StartStopKeyName} starts and stops clicking. Choose another key.";

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.ErrorMessage))
        {
            ErrorMessage = Settings.ErrorMessage;
        }
        else if (e.PropertyName == nameof(SettingsViewModel.StartStopKeyName))
        {
            OnPropertyChanged(nameof(ButtonText));
        }
    }
}