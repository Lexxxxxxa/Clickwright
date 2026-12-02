using Clickwright.Core.Actions;

namespace Clickwright.App.Services;

public interface IStartStopHotkey
{
    /// <summary>
    /// Keeps the previous key if the new one is taken
    /// </summary>
    bool TryRegister(KeyAction key);
}