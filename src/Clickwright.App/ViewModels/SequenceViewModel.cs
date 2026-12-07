using Clickwright.App.Controls;
using Clickwright.App.Services;
using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Clickwright.App.ViewModels;

public partial class SequenceViewModel(IPointPicker pointPicker) : ObservableObject
{
    public IReadOnlyList<Option<StepKind>> Kinds { get; } =
    [
        new(StepKind.Click, "Click"),
        new(StepKind.Key, "Key"),
        new(StepKind.Pause, "Pause")
    ];

    public IReadOnlyList<Option<MouseButton>> Buttons { get; } =
    [
        new(MouseButton.Left, "Left"),
        new(MouseButton.Right, "Right"),
        new(MouseButton.Middle, "Middle"),
        new(MouseButton.Back, "Back"),
        new(MouseButton.Forward, "Forward")
    ];

    public IReadOnlyList<Option<bool>> PositionOptions { get; } =
    [
        new(false, "Current cursor"),
        new(true, "Fixed point")
    ];

    public IReadOnlyList<Option<bool>> RepeatOptions { get; } =
    [
        new(false, "Number of times"),
        new(true, "Until stopped")
    ];

    public ObservableCollection<StepItem> Steps { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsClick))]
    [NotifyPropertyChangedFor(nameof(IsKey))]
    [NotifyPropertyChangedFor(nameof(IsPause))]
    public partial StepKind Kind { get; set; } = StepKind.Click;

    [ObservableProperty]
    public partial MouseButton Button { get; set; } = MouseButton.Left;

    [ObservableProperty]
    public partial bool UseFixedPoint { get; set; }

    [ObservableProperty]
    public partial string XText { get; set; } = "0";

    [ObservableProperty]
    public partial string YText { get; set; } = "0";

    [ObservableProperty]
    public partial KeyAction? Key { get; set; }

    [ObservableProperty]
    public partial string PauseText { get; set; } = "500";

    [ObservableProperty]
    public partial string FormError { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditRepeatCount))]
    public partial bool UntilStopped { get; set; }

    [ObservableProperty]
    public partial string RepeatText { get; set; } = "1";

    public bool IsClick => Kind == StepKind.Click;

    public bool IsKey => Kind == StepKind.Key;

    public bool IsPause => Kind == StepKind.Pause;

    public bool CanEditRepeatCount => !UntilStopped;

    public bool TryCreateSettings(
        [NotNullWhen(true)] out SequenceSettings? settings, out string error)
    {
        settings = null;

        if (Steps.Count == 0)
        {
            error = "Add at least one step first.";
            return false;
        }

        int? repeat = null;

        if (!UntilStopped)
        {
            if (!int.TryParse(RepeatText, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
                || count < 1 || count > ClickSettings.MaxRepeat)
            {
                error = "Repeat must be a whole number from 1 to 1,000,000.";
                return false;
            }

            repeat = count;
        }

        settings = new SequenceSettings([.. Steps.Select(item => item.Step)], repeat);
        error = "";
        return true;
    }

    [RelayCommand]
    private void AddStep()
    {
        if (Steps.Count >= SequenceSettings.MaxSteps)
        {
            FormError = $"A sequence can have up to {SequenceSettings.MaxSteps} steps.";
            return;
        }

        StepItem? item;
        string error;

        var created = Kind switch
        {
            StepKind.Click => TryCreateClick(out item, out error),
            StepKind.Key => TryCreateKey(out item, out error),
            _ => TryCreatePause(out item, out error)
        };

        if (!created)
        {
            FormError = error;
            return;
        }

        Steps.Add(item!);
        FormError = "";
    }

    [RelayCommand]
    private void RemoveStep(StepItem item) => Steps.Remove(item);

    [RelayCommand]
    private void PickPoint()
    {
        if (pointPicker.Pick() is { } point)
        {
            XText = point.X.ToString(CultureInfo.InvariantCulture);
            YText = point.Y.ToString(CultureInfo.InvariantCulture);
        }
    }

    private StepItem? Fail(string error)
    {
        FormError = error;
        return null;
    }

    private bool TryCreateClick([NotNullWhen(true)] out StepItem? item, out string error)
    {
        item = null;
        ScreenPoint? position = null;

        if (UseFixedPoint)
        {
            if (!int.TryParse(XText, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var x) ||
                !int.TryParse(YText, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var y))
            {
                error = "X and Y must be whole numbers.";
                return false;
            }

            position = new ScreenPoint(x, y);
        }

        var button = Buttons.First(option => option.Value == Button).Label;
        var where = position is { } point ? $"{point.X}, {point.Y}" : "the cursor";

        item = new StepItem(
            new ActionStep(new MouseButtonAction(Button), position), $"{button} click at {where}");
        error = "";
        return true;
    }

    private bool TryCreateKey([NotNullWhen(true)] out StepItem? item, out string error)
    {
        item = null;

        if (Key is null)
        {
            error = "Choose a key first.";
            return false;
        }

        item = new StepItem(new ActionStep(Key), $"Press {KeyText.Describe(Key)}");
        error = "";
        return true;
    }

    private bool TryCreatePause([NotNullWhen(true)] out StepItem? item, out string error)
    {
        item = null;
        var maxMilliseconds = (int)PauseStep.Maximum.TotalMilliseconds;

        if (!int.TryParse(PauseText, NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds)
            || milliseconds < 1 || milliseconds > maxMilliseconds)
        {
            error = $"Pause must be a whole number of ms from 1 to {maxMilliseconds:N0}.";
            return false;
        }

        item = new StepItem(
            new PauseStep(TimeSpan.FromMilliseconds(milliseconds)), $"Wait {milliseconds} ms");
        error = "";
        return true;
    }
}