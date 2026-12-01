using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Clickwright.Core.Actions;
using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Clickwright.App.ViewModels;

public partial class ClickViewModel : ObservableObject
{
    public IReadOnlyList<Option<InputKind>> InputKinds { get; } =
    [
        new(InputKind.Mouse, "Mouse"),
        new(InputKind.Keyboard, "Keyboard")
    ];

    public IReadOnlyList<Option<InputAction>> MouseActions { get; } =
    [
        new(new MouseButtonAction(MouseButton.Left), "Left"),
        new(new MouseButtonAction(MouseButton.Right), "Right"),
        new(new MouseButtonAction(MouseButton.Middle), "Middle"),
        new(new MouseButtonAction(MouseButton.Back), "Back"),
        new(new MouseButtonAction(MouseButton.Forward), "Forward"),
        new(new MouseWheelAction(WheelDirection.Up), "Wheel up"),
        new(new MouseWheelAction(WheelDirection.Down), "Wheel down")
    ];

    public IReadOnlyList<Option<ClickMode>> Modes { get; } =
    [
        new(ClickMode.Single, "Single"),
        new(ClickMode.Double, "Double"),
        new(ClickMode.Hold, "Hold")
    ];

    public IReadOnlyList<Option<bool>> RepeatOptions { get; } =
    [
        new(false, "Number of times"),
        new(true, "Until stopped")
    ];

    [ObservableProperty]
    public partial string HoursText { get; set; } = "0";

    [ObservableProperty]
    public partial string MinutesText { get; set; } = "0";

    [ObservableProperty]
    public partial string SecondsText { get; set; } = "0";

    [ObservableProperty]
    public partial string MillisecondsText { get; set; } = "100";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMouse))]
    [NotifyPropertyChangedFor(nameof(IsKeyboard))]
    public partial InputKind Kind { get; set; } = InputKind.Mouse;

    [ObservableProperty]
    public partial InputAction MouseAction { get; set; } = new MouseButtonAction(MouseButton.Left);

    [ObservableProperty]
    public partial KeyAction? Key { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRepeating))]
    [NotifyPropertyChangedFor(nameof(CanEditRepeatCount))]
    public partial ClickMode Mode { get; set; } = ClickMode.Single;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditRepeatCount))]
    public partial bool UntilStopped { get; set; }

    [ObservableProperty]
    public partial string RepeatText { get; set; } = "10";

    public bool IsMouse => Kind == InputKind.Mouse;

    public bool IsKeyboard => Kind == InputKind.Keyboard;

    public bool IsRepeating => Mode != ClickMode.Hold;

    public bool CanEditRepeatCount => IsRepeating && !UntilStopped;

    public bool TryCreateSettings(
        [NotNullWhen(true)] out ClickSettings? settings, out string error)
    {
        settings = null;

        var action = IsMouse ? MouseAction : Key;

        if (action is null)
        {
            error = "Choose a key first.";
            return false;
        }

        if (Mode == ClickMode.Hold && action is MouseWheelAction)
        {
            error = "The wheel cannot be held. Choose Single or Double.";
            return false;
        }

        var duration = ClickInterval.Minimum;
        int? repeat = null;

        if (IsRepeating && !TryReadInterval(out duration))
        {
            error = "Interval: hours 0–999, min and sec 0–59, ms 0–999, at least 1 ms in total.";
            return false;
        }

        if (CanEditRepeatCount)
        {
            if (!TryRead(RepeatText, ClickSettings.MaxRepeat, out var count) || count < 1)
            {
                error = "Repeat must be a whole number from 1 to 1,000,000.";
                return false;
            }

            repeat = count;
        }

        settings = new ClickSettings(action, new ClickInterval(duration), Mode, repeat);
        error = "";
        return true;
    }

    private bool TryReadInterval(out TimeSpan duration)
    {
        duration = default;

        if (!TryRead(HoursText, 999, out var hours) ||
            !TryRead(MinutesText, 59, out var minutes) ||
            !TryRead(SecondsText, 59, out var seconds) ||
            !TryRead(MillisecondsText, 999, out var milliseconds))
        {
            return false;
        }

        duration = new TimeSpan(0, hours, minutes, seconds, milliseconds);
        return duration >= ClickInterval.Minimum;
    }

    private static bool TryRead(string text, int max, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value)
        && value <= max;
}