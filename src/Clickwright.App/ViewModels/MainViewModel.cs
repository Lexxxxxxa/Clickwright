using System.ComponentModel;
using Clickwright.Core.Engine;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Clickwright.App.ViewModels;

public partial class MainViewModel(ClickEngine engine) : ObservableObject
{
    private readonly ClickEngine _engine = engine;
    private CancellationTokenSource? _cancellation;

    public ClickViewModel Click { get; } = new();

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

        if (!Click.TryCreateSettings(out var settings, out var error))
        {
            ErrorMessage = error;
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
}