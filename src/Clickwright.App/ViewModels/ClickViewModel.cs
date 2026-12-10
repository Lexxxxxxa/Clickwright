using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Clickwright.App.Localization;
using Clickwright.App.Services;
using Clickwright.Core.Actions;
using Clickwright.Core.Clicking;
using Clickwright.Core.Engine;
using Clickwright.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Clickwright.App.ViewModels;

public partial class ClickViewModel(IPointPicker pointPicker) : ObservableObject
{
    public IReadOnlyList<Option<InputKind>> InputKinds { get; } =
    [
        new(InputKind.Mouse, "Input.Mouse"),
        new(InputKind.Keyboard, "Input.Keyboard")
    ];

    public IReadOnlyList<Option<InputAction>> MouseActions { get; } =
    [
        new(new MouseButtonAction(MouseButton.Left), "Button.Left"),
        new(new MouseButtonAction(MouseButton.Right), "Button.Right"),
        new(new MouseButtonAction(MouseButton.Middle), "Button.Middle"),
        new(new MouseButtonAction(MouseButton.Back), "Button.Back"),
        new(new MouseButtonAction(MouseButton.Forward), "Button.Forward"),
        new(new MouseWheelAction(WheelDirection.Up), "Button.WheelUp"),
        new(new MouseWheelAction(WheelDirection.Down), "Button.WheelDown")
    ];

    public IReadOnlyList<Option<ClickMode>> Modes { get; } =
    [
        new(ClickMode.Single, "Mode.Single"),
        new(ClickMode.Double, "Mode.Double"),
        new(ClickMode.Hold, "Mode.Hold")
    ];

    public IReadOnlyList<Option<bool>> RepeatOptions { get; } =
    [
        new(false, "Repeat.Times"),
        new(true, "Repeat.Forever")
    ];

    public IReadOnlyList<Option<bool>> PositionOptions { get; } =
    [
        new(false, "Position.Cursor"),
        new(true, "Position.Fixed")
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

    [ObservableProperty]
    public partial bool UseFixedPoint { get; set; }

    [ObservableProperty]
    public partial string XText { get; set; } = "0";

    [ObservableProperty]
    public partial string YText { get; set; } = "0";

    public bool IsMouse => Kind == InputKind.Mouse;

    public bool IsKeyboard => Kind == InputKind.Keyboard;

    public bool IsRepeating => Mode != ClickMode.Hold;

    public bool CanEditRepeatCount => IsRepeating && !UntilStopped;

    public void RefreshLanguage() => OptionList.RefreshAll(InputKinds, MouseActions, Modes, RepeatOptions, PositionOptions);

    public bool TryCreateSettings([NotNullWhen(true)] out ClickSettings? settings, out string error)
    {
        settings = null;

        var action = IsMouse ? MouseAction : Key;

        if (action is null)
        {
            error = Loc.Get("Err.ChooseKey");
            return false;
        }

        if (Mode == ClickMode.Hold && action is MouseWheelAction)
        {
            error = Loc.Get("Err.WheelHold");
            return false;
        }

        var duration = ClickInterval.Minimum;
        int? repeat = null;
        ScreenPoint? position = null;

        if (IsRepeating && !TryReadInterval(out duration))
        {
            error = Loc.Get("Err.Interval");
            return false;
        }

        if (CanEditRepeatCount)
        {
            if (!TryRead(RepeatText, ClickSettings.MaxRepeat, out var count) || count < 1)
            {
                error = Loc.Get("Err.Repeat");
                return false;
            }

            repeat = count;
        }

        if (IsMouse && UseFixedPoint)
        {
            if (!TryReadCoordinate(XText, out var x) || !TryReadCoordinate(YText, out var y))
            {
                error = Loc.Get("Err.Coordinates");
                return false;
            }

            position = new ScreenPoint(x, y);
        }

        settings = new ClickSettings(action, new ClickInterval(duration), Mode, repeat, position);
        error = "";
        return true;
    }

    public ClickPreferences ToPreferences() => new()
    {
        HoursText = HoursText,
        MinutesText = MinutesText,
        SecondsText = SecondsText,
        MillisecondsText = MillisecondsText,
        UseKeyboard = IsKeyboard,
        MouseAction = ActionId(MouseAction),
        Key = Key,
        Mode = Mode,
        UntilStopped = UntilStopped,
        RepeatText = RepeatText,
        UseFixedPoint = UseFixedPoint,
        XText = XText,
        YText = YText
    };

    public void Restore(ClickPreferences preferences)
    {
        HoursText = preferences.HoursText;
        MinutesText = preferences.MinutesText;
        SecondsText = preferences.SecondsText;
        MillisecondsText = preferences.MillisecondsText;
        Kind = preferences.UseKeyboard ? InputKind.Keyboard : InputKind.Mouse;
        MouseAction = MouseActions
            .FirstOrDefault(option => ActionId(option.Value) == preferences.MouseAction)?.Value ?? MouseAction;
        Key = preferences.Key;
        Mode = Enum.IsDefined(preferences.Mode) ? preferences.Mode : ClickMode.Single;
        UntilStopped = preferences.UntilStopped;
        RepeatText = preferences.RepeatText;
        UseFixedPoint = preferences.UseFixedPoint;
        XText = preferences.XText;
        YText = preferences.YText;
    }

    [RelayCommand]
    private void PickPoint()
    {
        if (pointPicker.Pick() is { } point)
        {
            XText = point.X.ToString(CultureInfo.InvariantCulture);
            YText = point.Y.ToString(CultureInfo.InvariantCulture);
        }
    }

    private static string ActionId(InputAction action)
    {
        if (action is MouseButtonAction mouse)
        {
            return mouse.Button.ToString();
        }

        if (action is MouseWheelAction { Direction: WheelDirection.Up })
        {
            return "Wheel up";
        }

        return "Wheel down";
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

    private static bool TryReadCoordinate(string text, out int value) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
}