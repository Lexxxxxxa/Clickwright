using System.ComponentModel;
using System.Runtime.InteropServices;
using Clickwright.Core.Actions;
using Clickwright.Core.Engine;

namespace Clickwright.Infrastructure.Input;

public sealed class WindowsInputSender : IInputSender
{
    public ScreenPoint GetPosition() => WindowsCursor.GetPosition();

    public void MoveTo(ScreenPoint point)
    {
        if (!NativeMethods.SetCursorPos(point.X, point.Y))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public void Press(InputAction action) => Send(InputFactory.Press(action));

    public void Release(InputAction action) => Send(InputFactory.Release(action));

    private static void Send(NativeMethods.Input[] inputs)
    {
        if (inputs.Length == 0)
        {
            return;
        }

        var sent = NativeMethods.SendInput(
            (uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>());

        if (sent != inputs.Length)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }
}