using Clickwright.Core.Engine;

namespace Clickwright.App.Services;

public interface IPointPicker
{
    /// <summary>Returns null if the user cancels.</summary>
    ScreenPoint? Pick();
}