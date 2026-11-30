using System.ComponentModel;
using Clickwright.Core.Actions;
using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Clickwright.App.ViewModels;

public partial class MainViewModel(ClickEngine engine) : ObservableObject
{
    private readonly ClickEngine _engine = engine;
    private CancellationTokenSource? _cancellation;

    [ObservableProperty]
    public partial string IntervalText { get; set; } = "500";

    [ObservableProperty]
    public partial string RepeatText { get; set; } = "10";

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    public partial bool IsRunning { get; set; }

    public bool IsIdle => !IsRunning;

    public string ButtonText => IsRunning ? "Stop clicking" : "Start clicking";

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ToggleAsync()
    {
        if (IsRunning)
        {
            _cancellation?.Cancel();
            return;
        }

        if (!int.TryParse(IntervalText, out var interval) || interval < 1 ||
            !int.TryParse(RepeatText, out var repeat) ||
            repeat < 1 || repeat > ClickSettings.MaxRepeat)
        {
            ErrorMessage = "Enter whole numbers: interval from 1, repeat from 1 to 1,000,000.";
            return;
        }

        var settings = new ClickSettings(
            new MouseButtonAction(MouseButton.Left),
            new ClickInterval(TimeSpan.FromMilliseconds(interval)),
            repeat: repeat);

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
}