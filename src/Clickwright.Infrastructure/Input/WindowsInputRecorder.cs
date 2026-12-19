using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;

namespace Clickwright.Infrastructure.Input;

public sealed unsafe class WindowsInputRecorder : IInputRecorder
{
    private const int MouseInjected = 0x01;
    private const int KeyInjected = 0x10;
    private const int MouseMoveMessage = 0x200;

    private static WindowsInputRecorder? _active;

    private nint _mouseHook;
    private nint _keyboardHook;
    private Action<InputAction, ScreenPoint?>? _onInput;
    private Action<MouseButton, ScreenPoint, bool>? _onMouse;
    private Action<ScreenPoint>? _onMove;
    private Action? _onStopRequested;
    private uint _heldKey;
    private uint _stopKey;

    public void Start(
        KeyAction stopKey,
        Action<InputAction, ScreenPoint?> onInput,
        Action<MouseButton, ScreenPoint, bool> onMouse,
        Action<ScreenPoint> onMove,
        Action onStopRequested)
    {
        if (_active != null)
        {
            throw new InvalidOperationException("Recording is already running.");
        }

        var module = NativeMethods.GetModuleHandle(null);

        var mouseHook = NativeMethods.SetWindowsHookEx(
            NativeMethods.MouseHookType,
            (nint)(delegate* unmanaged[Stdcall]<int, nint, nint, nint>)&MouseProcedure,
            module,
            0);

        if (mouseHook == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        var keyboardHook = NativeMethods.SetWindowsHookEx(
            NativeMethods.KeyboardHookType,
            (nint)(delegate* unmanaged[Stdcall]<int, nint, nint, nint>)&KeyboardProcedure,
            module,
            0);

        if (keyboardHook == 0)
        {
            var error = Marshal.GetLastWin32Error();
            _ = NativeMethods.UnhookWindowsHookEx(mouseHook);
            throw new Win32Exception(error);
        }

        _mouseHook = mouseHook;
        _keyboardHook = keyboardHook;
        _onInput = onInput;
        _onMouse = onMouse;
        _onMove = onMove;
        _onStopRequested = onStopRequested;
        _stopKey = (uint)stopKey.KeyCode;
        _heldKey = 0;
        _active = this;
    }

    public void Stop()
    {
        if (_active != this)
        {
            return;
        }

        _active = null;
        _ = NativeMethods.UnhookWindowsHookEx(_mouseHook);
        _ = NativeMethods.UnhookWindowsHookEx(_keyboardHook);
        _mouseHook = 0;
        _keyboardHook = 0;
        _onInput = null;
        _onMouse = null;
        _onMove = null;
        _onStopRequested = null;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint MouseProcedure(int code, nint wParam, nint lParam)
    {
        try
        {
            if (code >= 0)
            {
                _active?.OnMouse((int)wParam, *(NativeMethods.MouseHook*)lParam);
            }
        }
        catch (Exception)
        {

        }

        return NativeMethods.CallNextHookEx(0, code, wParam, lParam);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint KeyboardProcedure(int code, nint wParam, nint lParam)
    {
        try
        {
            if (code >= 0)
            {
                _active?.OnKeyboard((int)wParam, *(NativeMethods.KeyboardHook*)lParam);
            }
        }
        catch (Exception)
        {

        }

        return NativeMethods.CallNextHookEx(0, code, wParam, lParam);
    }

    private void OnMouse(int message, NativeMethods.MouseHook data)
    {
        if ((data.Flags & MouseInjected) != 0)
        {
            return;
        }

        if (message == MouseMoveMessage)
        {
            _onMove?.Invoke(new ScreenPoint(data.X, data.Y));
            return;
        }

        var isDown = message is 0x201 or 0x204 or 0x207;
        var isUp = message is 0x202 or 0x205 or 0x208;

        if (!isDown && !isUp)
        {
            return;
        }

        var button = message switch
        {
            0x201 or 0x202 => MouseButton.Left,
            0x204 or 0x205 => MouseButton.Right,
            _ => MouseButton.Middle
        };

        _onMouse?.Invoke(button, new ScreenPoint(data.X, data.Y), isDown);
    }

    private void OnKeyboard(int message, NativeMethods.KeyboardHook data)
    {
        if ((data.Flags & KeyInjected) != 0)
        {
            return;
        }

        var keyCode = data.VirtualKey;
        var isKeyUp = message == 0x101 || message == 0x105;
        var isKeyDown = message == 0x100 || message == 0x104;

        if (isKeyUp && keyCode == _heldKey)
        {
            _heldKey = 0;
            return;
        }

        if (!isKeyDown || keyCode == _heldKey)
        {
            return;
        }

        _heldKey = keyCode;

        if (keyCode == _stopKey)
        {
            _onStopRequested?.Invoke();
            return;
        }

        if (keyCode is < 1 or > 254 || IsModifier(keyCode))
        {
            return;
        }

        _onInput?.Invoke(new KeyAction((int)keyCode, CurrentModifiers()), null);
    }

    private static bool IsModifier(uint keyCode) =>
        keyCode is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C || keyCode is >= 0xA0 and <= 0xA5;

    private static KeyModifiers CurrentModifiers()
    {
        var result = KeyModifiers.None;

        if (IsDown(0x11))
        {
            result |= KeyModifiers.Control;
        }

        if (IsDown(0x10))
        {
            result |= KeyModifiers.Shift;
        }

        if (IsDown(0x12))
        {
            result |= KeyModifiers.Alt;
        }

        if (IsDown(0x5B) || IsDown(0x5C))
        {
            result |= KeyModifiers.Windows;
        }

        return result;
    }

    private static bool IsDown(int keyCode) => (NativeMethods.GetAsyncKeyState(keyCode) & 0x8000) != 0;
}