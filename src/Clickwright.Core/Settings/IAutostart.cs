namespace Clickwright.Core.Settings;

public interface IAutostart
{
    bool IsEnabled { get; }

    void SetEnabled(bool enabled);
}