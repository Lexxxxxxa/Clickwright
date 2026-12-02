using Clickwright.Core.Actions;

namespace Clickwright.Infrastructure.Input;

public sealed class WindowsHotkey(nint window, int id)
{
    public bool TryRegister(KeyAction key) => NativeMethods.RegisterHotKey(
        window, id, Flags(key.Modifiers) | NativeMethods.NoRepeat, (uint)key.KeyCode);

    public bool Matches(int message, nint wParam) =>
        message == NativeMethods.HotkeyMessage && wParam == id;

    public void Unregister() => _ = NativeMethods.UnregisterHotKey(window, id);

    private static uint Flags(KeyModifiers modifiers) =>
        (modifiers.HasFlag(KeyModifiers.Alt) ? 0x1u : 0) |
        (modifiers.HasFlag(KeyModifiers.Control) ? 0x2u : 0) |
        (modifiers.HasFlag(KeyModifiers.Shift) ? 0x4u : 0) |
        (modifiers.HasFlag(KeyModifiers.Windows) ? 0x8u : 0);
}