using Clickwright.App.Localization;
using Clickwright.Core.Actions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Clickwright.App.Controls;

public sealed class KeyCaptureBox : TextBox
{
    private static string Placeholder => Loc.Get("Key.Placeholder");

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
        Loc.Changed += ShowShortcut;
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
            new KeyAction(keyCode, KeyText.IsModifier(key) ? KeyModifiers.None : modifiers));
    }

    private static void OnShortcutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((KeyCaptureBox)d).Text =
            e.NewValue is KeyAction action ? KeyText.Describe(action) : Placeholder;

    private void ShowShortcut() =>
        Text = Shortcut is { } action ? KeyText.Describe(action) : Placeholder;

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
}