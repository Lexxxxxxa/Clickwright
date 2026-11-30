namespace Clickwright.Core.Actions;

public sealed record KeyAction : InputAction
{
    public KeyAction(int keyCode, KeyModifiers modifiers = KeyModifiers.None)
        : base(modifiers)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(keyCode, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyCode, 254);

        KeyCode = keyCode;
    }

    public int KeyCode { get; }
}