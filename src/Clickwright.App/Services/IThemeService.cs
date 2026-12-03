using Clickwright.Core.Settings;

namespace Clickwright.App.Services;

public interface IThemeService
{
    void Apply(AppTheme theme);
}