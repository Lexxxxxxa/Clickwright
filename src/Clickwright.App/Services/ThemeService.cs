using System.Windows;
using Clickwright.Core.Settings;

namespace Clickwright.App.Services;

public sealed class ThemeService : IThemeService
{
    public void Apply(AppTheme theme) =>
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"/Clickwright.App;component/Themes/{theme}.xaml", UriKind.Relative)
        };
}