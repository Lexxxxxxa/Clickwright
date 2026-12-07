using System.IO;
using System.Windows;
using Clickwright.App.Services;
using Clickwright.App.ViewModels;
using Clickwright.Core.Engine;
using Clickwright.Infrastructure.Input;
using Clickwright.Infrastructure.Settings;

namespace Clickwright.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Clickwright", "settings.json");

        var engine = new ClickEngine(
            new WindowsInputSender(), new WindowsDelay(), TimeProvider.System, Random.Shared);
        var hotkey = new StartStopHotkey();
        var settings = new SettingsViewModel(
            new JsonSettingsStore(settingsPath), hotkey, new ThemeService());
        settings.ApplyTheme();

        var click = new ClickViewModel(new PointPicker());
        click.Restore(settings.ClickPreferences);
        var viewModel = new MainViewModel(engine, click, settings);

        var window = new MainWindow { DataContext = viewModel };
        window.SourceInitialized += (_, _) =>
        {
            hotkey.Attach(window, () => viewModel.ToggleCommand.Execute(null));
            settings.RegisterHotkey();
        };
        window.Closing += (_, _) => settings.SaveClick(click.ToPreferences());
        window.Show();
    }
}