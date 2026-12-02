using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Clickwright.App.Controls;
using Clickwright.Core.Actions;
using Clickwright.Infrastructure.Input;

namespace Clickwright.App.Services;

public sealed class StartStopHotkey : IStartStopHotkey
{
    private const int Id = 1;

    private WindowsHotkey? _hotkey;
    private KeyAction? _key;

    public void Attach(Window window, Action pressed)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var hotkey = new WindowsHotkey(handle, Id);

        HwndSource.FromHwnd(handle)!.AddHook(
             (_, message, wParam, _, ref handled) =>
             {
                if (hotkey.Matches(message, wParam))
                {
                    handled = true;

                    if (!ComponentDispatcher.IsThreadModal &&
                        Keyboard.FocusedElement is not KeyCaptureBox)
                    {
                        pressed();
                    }
                }

                return 0;
            });

        window.Closed += (_, _) => hotkey.Unregister();
        _hotkey = hotkey;
    }

    public bool TryRegister(KeyAction key)
    {
        if (_hotkey is null)
        {
            return false;
        }

        _hotkey.Unregister();

        if (_hotkey.TryRegister(key))
        {
            _key = key;
            return true;
        }

        if (_key is not null)
        {
            _ = _hotkey.TryRegister(_key);
        }

        return false;
    }
}