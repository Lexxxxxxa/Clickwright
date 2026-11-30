using Clickwright.Core.Actions;
using static Clickwright.Infrastructure.Input.NativeMethods;

namespace Clickwright.Infrastructure.Input;

internal static class InputFactory
{
    private static readonly (KeyModifiers Modifier, int KeyCode)[] ModifierKeys =
    [
        (KeyModifiers.Control, 0x11),
        (KeyModifiers.Shift, 0x10),
        (KeyModifiers.Alt, 0x12),
        (KeyModifiers.Windows, 0x5B)
    ];

    public static NativeMethods.Input[] Press(InputAction action) =>
        [.. Modifiers(action.Modifiers).Select(code => Key(code, false)), Main(action, false)];

    public static NativeMethods.Input[] Release(InputAction action)
    {
        var modifiers = Modifiers(action.Modifiers).Reverse().Select(code => Key(code, true));

        return action is MouseWheelAction
            ? [.. modifiers]
            : [Main(action, true), .. modifiers];
    }

    private static IEnumerable<int> Modifiers(KeyModifiers modifiers) =>
        ModifierKeys.Where(m => modifiers.HasFlag(m.Modifier)).Select(m => m.KeyCode);

    private static NativeMethods.Input Main(InputAction action, bool up) => action switch
    {
        KeyAction key => Key(key.KeyCode, up),
        MouseButtonAction mouse => Button(mouse.Button, up),
        MouseWheelAction wheel => Mouse(Wheel, wheel.Direction == WheelDirection.Up ? 120 : -120),
        _ => throw new NotSupportedException($"Unknown action: {action.GetType().Name}")
    };

    private static NativeMethods.Input Button(MouseButton button, bool up) => button switch
    {
        MouseButton.Left => Mouse(up ? LeftUp : LeftDown),
        MouseButton.Right => Mouse(up ? RightUp : RightDown),
        MouseButton.Middle => Mouse(up ? MiddleUp : MiddleDown),
        MouseButton.Back => Mouse(up ? XUp : XDown, 1),
        MouseButton.Forward => Mouse(up ? XUp : XDown, 2),
        _ => throw new ArgumentOutOfRangeException(nameof(button))
    };

    private static NativeMethods.Input Mouse(uint flags, int data = 0) => new()
    {
        Type = InputMouse,
        Data = new InputData { Mouse = new MouseInput { Flags = flags, Data = data } }
    };

    private static NativeMethods.Input Key(int keyCode, bool up)
    {
        var flags = up ? KeyUp : 0;

        if (IsExtended(keyCode))
        {
            flags |= KeyExtended;
        }

        return new NativeMethods.Input
        {
            Type = InputKeyboard,
            Data = new InputData
            {
                Keyboard = new KeyboardInput
                {
                    VirtualKey = (ushort)keyCode,
                    ScanCode = (ushort)MapVirtualKey((uint)keyCode, 0),
                    Flags = flags
                }
            }
        };
    }

    private static bool IsExtended(int keyCode) => keyCode is
        (>= 0x21 and <= 0x28) or 0x2D or 0x2E or (>= 0x5B and <= 0x5D) or
        0x6F or 0x90 or 0xA3 or 0xA5;
}