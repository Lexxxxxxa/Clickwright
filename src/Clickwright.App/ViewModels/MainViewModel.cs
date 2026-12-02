using System.ComponentModel;
using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Clickwright.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ClickEngine _engine;
    private CancellationTokenSource? _cancellation;

    public MainViewModel(ClickEngine engine, ClickViewModel click, SettingsViewModel settings)
    {
        _engine = engine;
        Click = click;
        Settings = settings;
        Settings.PropertyChanged += OnSettingsChanged;
    }

    public ClickViewModel Click { get; }

    public SettingsViewModel Settings { get; }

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

        if (!Click.TryCreateSettings(out var settings, out var error))
        {
            ErrorMessage = error;
            return;
        }

        if (settings.Action is KeyAction key && key == Settings.StartStopKey)
        {
            ErrorMessage = $"{Settings.StartStopKeyName} starts and stops clicking. Choose another key.";
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        ErrorMessage = "";
        IsRunning = true;

        try
        {
            await _engine.RunAsync(settings, cancellation.Token);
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