namespace Clickwright.Core.Actions;

public sealed record MouseButtonAction(MouseButton Button, KeyModifiers Modifiers = KeyModifiers.None)
    : InputAction(Modifiers);