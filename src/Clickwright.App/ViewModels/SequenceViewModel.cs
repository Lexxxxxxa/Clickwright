using Clickwright.App.Controls;
using Clickwright.App.Services;
using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
using Clickwright.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Clickwright.App.ViewModels;

public partial class SequenceViewModel(
    IPointPicker pointPicker, IInputRecorder inputRecorder, SettingsViewModel settings)
    : ObservableObject
{
    private SequenceRecorder? _recorder;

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

    [ObservableProperty]
    public partial bool IsRecording { get; set; }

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

    public SequencePreferences ToPreferences()
    {
        var data = new List<StepData>();

        foreach (var item in Steps)
        {
            if (item.Step is ActionStep action)
            {
                if (action.Action is MouseButtonAction mouse)
                {
                    data.Add(new StepData
                    {
                        Type = "click",
                        Button = mouse.Button,
                        X = action.Position?.X,
                        Y = action.Position?.Y
                    });
                }
                else if (action.Action is KeyAction key)
                {
                    data.Add(new StepData { Type = "key", Key = key });
                }
            }
            else if (item.Step is PauseStep pause)
            {
                data.Add(new StepData
                {
                    Type = "pause",
                    Milliseconds = (int)pause.Duration.TotalMilliseconds
                });
            }
        }

        return new SequencePreferences
        {
            Steps = data,
            UntilStopped = UntilStopped,
            RepeatText = RepeatText
        };
    }

    public void Restore(SequencePreferences preferences)
    {
        Steps.Clear();

        foreach (var data in preferences.Steps.Take(SequenceSettings.MaxSteps))
        {
            var item = ReadStep(data);

            if (item != null)
            {
                Steps.Add(item);
            }
        }

        UntilStopped = preferences.UntilStopped;
        RepeatText = preferences.RepeatText;
    }

    public string RecordButtonText => IsRecording ? "Stop recording (F8)" : "Record steps";

    partial void OnIsRecordingChanged(bool value) => OnPropertyChanged(nameof(RecordButtonText));

    [RelayCommand]
    private void ToggleRecording()
    {
        if (IsRecording)
        {
            StopRecording();
            return;
        }

        var freePlaces = SequenceSettings.MaxSteps - Steps.Count;

        if (freePlaces < 1)
        {
            FormError = $"A sequence can have up to {SequenceSettings.MaxSteps} steps.";
            return;
        }

        _recorder = new SequenceRecorder(TimeProvider.System, freePlaces);

        try
        {
            inputRecorder.Start(OnRecordedInput, () => StopRecording());
        }
        catch (Win32Exception exception)
        {
            _recorder = null;
            FormError = $"Could not start recording: {exception.Message}";
            return;
        }

        FormError = "";
        IsRecording = true;
    }

    private void OnRecordedInput(InputAction action, ScreenPoint? position)
    {
        if (action is KeyAction key && key == settings.StartStopKey)
        {
            return;
        }

        _recorder?.Add(action, position);

        if (_recorder is { IsFull: true })
        {
            StopRecording();
        }
    }

    public void StopRecording(bool dropLastInput = false)
    {
        var recorder = _recorder;
        _recorder = null;

        if (recorder == null) return;

        inputRecorder.Stop();
        IsRecording = false;

        if (dropLastInput) recorder.DropLast();

        foreach (var step in recorder.Steps)
        {
            var item = MakeItem(step);

            if (item != null)
            {
                Steps.Add(item);
            }
        }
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

        if (Kind == StepKind.Click)
        {
            item = CreateClickStep();
        }
        else if (Kind == StepKind.Key)
        {
            item = CreateKeyStep();
        }
        else
        {
            item = CreatePauseStep();
        }

        if (item == null)
        {
            return;
        }

        Steps.Add(item);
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

    private StepItem? CreateClickStep()
    {
        ScreenPoint? position = null;

        if (UseFixedPoint)
        {
            var styles = NumberStyles.AllowLeadingSign;

            if (!int.TryParse(XText, styles, CultureInfo.InvariantCulture, out var x) ||
                !int.TryParse(YText, styles, CultureInfo.InvariantCulture, out var y))
            {
                FormError = "X and Y must be whole numbers.";
                return null;
            }

            position = new ScreenPoint(x, y);
        }

        return MakeClickItem(Button, position);
    }

    private StepItem? CreateKeyStep()
    {
        if (Key == null)
        {
            FormError = "Choose a key first.";
            return null;
        }

        return MakeKeyItem(Key);
    }

    private StepItem? CreatePauseStep()
    {
        var maxMilliseconds = (int)PauseStep.Maximum.TotalMilliseconds;

        if (!int.TryParse(PauseText, NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds) ||
            milliseconds < 1 ||
            milliseconds > maxMilliseconds)
        {
            FormError = $"Pause must be a whole number of ms from 1 to {maxMilliseconds:N0}";
            return null;
        }

        return MakePauseItem(milliseconds);
    }

    private StepItem? ReadStep(StepData data)
    {
        if (data.Type == "click" && Enum.IsDefined(data.Button))
        {
            ScreenPoint? position = null;

            if (data.X != null && data.Y != null)
            {
                position = new ScreenPoint(data.X.Value, data.Y.Value);
            }

            return MakeClickItem(data.Button, position);
        }

        if (data.Type == "key" && data.Key != null)
        {
            return MakeKeyItem(data.Key);
        }

        var maxMilliseconds = (int)PauseStep.Maximum.TotalMilliseconds;

        if (data.Type == "pause" && data.Milliseconds >= 1 && data.Milliseconds <= maxMilliseconds)
        {
            return MakePauseItem(data.Milliseconds);
        }

        return null;
    }

    private StepItem? MakeItem(SequenceStep step)
    {
        if (step is PauseStep pause)
        {
            return MakePauseItem((int)pause.Duration.TotalMilliseconds);
        }

        if (step is ActionStep action)
        {
            if (action.Action is MouseButtonAction mouse)
            {
                return MakeClickItem(mouse.Button, action.Position);
            }

            if (action.Action is KeyAction key)
            {
                return MakeKeyItem(key);
            }
        }

        return null;
    }

    private StepItem MakeClickItem(MouseButton button, ScreenPoint? position)
    {
        var buttonName = Buttons.First(option => option.Value == button).Label;
        var placeName = "the cursor";

        if (position != null)
        {
            placeName = $"{position.Value.X}, {position.Value.Y}";
        }

        var step = new ActionStep(new MouseButtonAction(button), position);
        return new StepItem(step, $"{buttonName} click at {placeName}");
    }

    private static StepItem MakeKeyItem(KeyAction key) =>
        new(new ActionStep(key), $"Press {KeyText.Describe(key)}");

    private static StepItem MakePauseItem(int milliseconds) =>
        new(new PauseStep(TimeSpan.FromMilliseconds(milliseconds)), $"Wait {milliseconds} ms");
}