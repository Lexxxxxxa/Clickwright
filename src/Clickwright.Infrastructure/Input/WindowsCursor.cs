using System.ComponentModel;
using System.Runtime.InteropServices;
using Clickwright.Core.Engine;

namespace Clickwright.Infrastructure.Input;

public static class WindowsCursor
{
    public static ScreenPoint GetPosition() =>
        NativeMethods.GetCursorPos(out var point)
            ? new ScreenPoint(point.X, point.Y)
            : throw new Win32Exception(Marshal.GetLastWin32Error());
}