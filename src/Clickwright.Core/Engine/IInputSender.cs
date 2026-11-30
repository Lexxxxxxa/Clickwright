using Clickwright.Core.Actions;

namespace Clickwright.Core.Engine;

public interface IInputSender
{
    void MoveTo(ScreenPoint point);

    void Press(InputAction action);

    void Release(InputAction action);
}