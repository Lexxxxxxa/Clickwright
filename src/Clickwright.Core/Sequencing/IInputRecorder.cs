using Clickwright.Core.Actions;
using Clickwright.Core.Engine;

namespace Clickwright.Core.Sequencing;

public interface IInputRecorder
{
    void Start(
        KeyAction stopKey,
        Action<InputAction, ScreenPoint?> onInput,
        Action<MouseButton, ScreenPoint, bool> onMouse,
        Action<ScreenPoint> onMove,
        Action onStopRequested);

    void Stop();
}