using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Clickwright.App.Controls;
using Clickwright.Core.Actions;
using Clickwright.Infrastructure.Input;

namespace Clickwright.App.Services;

public sealed class AppHotkeys : IHotkeys
{
    private readonly Dictionary<int, Entry> _entries = [];
    private nint _handle;

    public void Attach(Window window, Action<int> pressed)
    {
        _handle = new WindowInteropHelper(window).Handle;

        HwndSource.FromHwnd(_handle)!.AddHook(
            (_, message, wParam, _, ref handled) =>
            {
                int? hit = null;

                foreach (var (id, entry) in _entries)
                {
                    if (entry.Hotkey.Matches(message, wParam))
                    {
                        hit = id;
                        break;
                    }
                }

                if (hit is { } pressedId)
                {
                    handled = true;

                    if (!ComponentDispatcher.IsThreadModal &&
                        Keyboard.FocusedElement is not KeyCaptureBox)
                    {
                        pressed(pressedId);
                    }
                }

                return 0;
            });

        window.Closed += (_, _) =>
        {
            foreach (var entry in _entries.Values)
            {
                entry.Hotkey.Unregister();
            }
        };
    }

    public bool TryRegister(int id, KeyAction key)
    {
        if (_handle == 0)
        {
            return false;
        }

        _entries.TryGetValue(id, out var entry);
        var hotkey = entry?.Hotkey ?? new WindowsHotkey(_handle, id);

        hotkey.Unregister();

        if (hotkey.TryRegister(key))
        {
            _entries[id] = new Entry(hotkey, key);
            return true;
        }

        if (entry != null)
        {
            _ = hotkey.TryRegister(entry.Key);
        }

        return false;
    }

    public void Unregister(int id)
    {
        if (_entries.Remove(id, out var entry))
        {
            entry.Hotkey.Unregister();
        }
    }

    private sealed record Entry(WindowsHotkey Hotkey, KeyAction Key);
}