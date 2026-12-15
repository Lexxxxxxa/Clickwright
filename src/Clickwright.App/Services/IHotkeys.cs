using Clickwright.Core.Actions;

namespace Clickwright.App.Services;

public interface IHotkeys
{
    /// <summary>
    /// Keeps the previous key of this id if the new one is taken
    /// </summary>
    bool TryRegister(int id, KeyAction key);

    void Unregister(int id);
}