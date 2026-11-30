namespace Clickwright.Core.Actions;

public sealed record MouseWheelAction(WheelDirection Direction, KeyModifiers Modifiers = KeyModifiers.None)
    : InputAction(Modifiers);