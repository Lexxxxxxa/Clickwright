using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Clickwright.Core.Actions;

namespace Clickwright.App.Controls;

public sealed class KeyCaptureBox : TextBox
{
    private const string Placeholder = "Click here, then press a key";

    public static readonly DependencyProperty ShortcutProperty = DependencyProperty.Register(
        nameof(Shortcut),
        typeof(KeyAction),
        typeof(KeyCaptureBox),
        new FrameworkPropertyMetadata(
            null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnShortcutChanged));

    public KeyCaptureBox()
    {
        IsReadOnly = true;
        Text = Placeholder;
        InputMethod.SetIsInputMethodEnabled(this, false);
    }

    public KeyAction? Shortcut
    {
        get => (KeyAction?)GetValue(ShortcutProperty);
        set => SetValue(ShortcutProperty, value);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            _ => e.Key
        };

        var modifiers = CurrentModifiers();

        if (key == Key.Tab && (modifiers & ~KeyModifiers.Shift) == KeyModifiers.None)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        e.Handled = true;

        var keyCode = KeyInterop.VirtualKeyFromKey(key);

        if (e.IsRepeat || keyCode is < 1 or > 254)
        {
            return;
        }

        SetCurrentValue(
            ShortcutProperty,
            new KeyAction(keyCode, IsModifier(key) ? KeyModifiers.None : modifiers));
    }

    private static void OnShortcutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((KeyCaptureBox)d).Text = e.NewValue is KeyAction action ? Describe(action) : Placeholder;

    private static KeyModifiers CurrentModifiers()
    {
        var result = KeyModifiers.None;
        var pressed = Keyboard.Modifiers;

        if (pressed.HasFlag(ModifierKeys.Control))
        {
            result |= KeyModifiers.Control;
        }

        if (pressed.HasFlag(ModifierKeys.Shift))
        {
            result |= KeyModifiers.Shift;
        }

        if (pressed.HasFlag(ModifierKeys.Alt))
        {
            result |= KeyModifiers.Alt;
        }

        if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin))
        {
            result |= KeyModifiers.Windows;
        }

        return result;
    }

    private static bool IsModifier(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or
        Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin;

    private static string Describe(KeyAction action)
    {
        var parts = new List<string>();

        if (action.Modifiers.HasFlag(KeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (action.Modifiers.HasFlag(KeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (action.Modifiers.HasFlag(KeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (action.Modifiers.HasFlag(KeyModifiers.Windows))
        {
            parts.Add("Win");
        }

        parts.Add(KeyName(KeyInterop.KeyFromVirtualKey(action.KeyCode)));

        return string.Join(" + ", parts);
    }

    private static string KeyName(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((int)(key - Key.D0)).ToString(),
        Key.Return => "Enter",
        Key.Escape => "Esc",
        Key.Back => "Backspace",
        Key.Capital => "Caps Lock",
        Key.PageUp => "Page Up",
        Key.PageDown => "Page Down",
        Key.LeftCtrl => "Left Ctrl",
        Key.RightCtrl => "Right Ctrl",
        Key.LeftShift => "Left Shift",
        Key.RightShift => "Right Shift",
        Key.LeftAlt => "Left Alt",
        Key.RightAlt => "Right Alt",
        _ => key.ToString()
    };
}