using System.IO;
using System.Windows;
using Clickwright.App.Services;
using Clickwright.App.ViewModels;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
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

        var sender = new WindowsInputSender();
        var delay = new WindowsDelay();
        var clickEngine = new ClickEngine(sender, delay, TimeProvider.System, Random.Shared);
        var sequenceEngine = new SequenceEngine(sender, delay);

        var hotkey = new StartStopHotkey();
        var settings = new SettingsViewModel(
            new JsonSettingsStore(settingsPath), hotkey, new ThemeService());
        settings.ApplyTheme();

        var pointPicker = new PointPicker();
        var click = new ClickViewModel(pointPicker);
        click.Restore(settings.ClickPreferences);
        var recorder = new AppInputRecorder(new WindowsInputRecorder());
        var sequence = new SequenceViewModel(pointPicker, recorder, settings);
        sequence.Restore(settings.SequencePreferences);
        var viewModel = new MainViewModel(clickEngine, sequenceEngine, click, sequence, settings);

        var window = new MainWindow { DataContext = viewModel };
        window.SourceInitialized += (_, _) =>
        {
            hotkey.Attach(window, () => viewModel.ToggleCommand.Execute(null));
            settings.RegisterHotkey();
        };
        window.Closing += (_, _) => settings.SaveTabs(click.ToPreferences(), sequence.ToPreferences());
        window.Show();
    }
}