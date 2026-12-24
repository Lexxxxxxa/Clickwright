using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Clickwright.App.Localization;
using Clickwright.App.Services;
using Clickwright.App.ViewModels;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
using Clickwright.Core.Settings;
using Clickwright.Infrastructure.Input;
using Clickwright.Infrastructure.Settings;

namespace Clickwright.App;

public partial class App : Application
{
    private SingleInstance? _instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instance = new SingleInstance();
        if (!_instance.IsFirst)
        {
            _instance.NotifyFirst();
            Shutdown();
            return;
        }

        var startedByWindows = e.Args.Contains(WindowsAutostart.TrayArgument);

        var settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Clickwright", "settings.json");
        var store = new JsonSettingsStore(settingsPath);

        Loc.Use(store.Load().EffectiveLanguage);

        var sender = new WindowsInputSender();
        var delay = new WindowsDelay();
        var clickEngine = new ClickEngine(sender, delay, TimeProvider.System, Random.Shared);
        var sequenceEngine = new SequenceEngine(sender, delay);

        var hotkeys = new AppHotkeys();
        var tray = new TrayService();
        var autostart = new WindowsAutostart(Environment.ProcessPath ?? "");
        var settings = new SettingsViewModel(store, hotkeys, new ThemeService(), tray, autostart);
        settings.ApplyTheme();

        var pointPicker = new PointPicker();
        var click = new ClickViewModel(pointPicker);
        click.Restore(settings.ClickPreferences);
        var recorder = new AppInputRecorder(new WindowsInputRecorder());
        var sequence = new SequenceViewModel(pointPicker, recorder, settings, hotkeys);
        sequence.Restore(settings.Sequences, settings.SelectedSequence);
        var viewModel = new MainViewModel(clickEngine, sequenceEngine, click, sequence, settings);

        var saver = new DelayedSaver(
            () => settings.SaveTabs(click.ToPreferences(), sequence.ToPreferencesList(), sequence.SelectedIndex),
            TimeSpan.FromMilliseconds(500),
            context: new DispatcherSynchronizationContext(Dispatcher));
        click.Changed += saver.Request;
        sequence.Changed += saver.Request;

        var window = new MainWindow { DataContext = viewModel };
        window.SourceInitialized += (_, _) =>
        {
            hotkeys.Attach(window, id =>
            {
                if (id == HotkeyIds.StartStop)
                {
                    viewModel.ToggleCommand.Execute(null);
                }
                else
                {
                    _ = viewModel.PressSequenceKeyAsync(id);
                }
            });
            settings.RegisterHotkey();
            sequence.RegisterHotkeys();
        };
        window.Closing += (_, _) => settings.SaveTabs(
            click.ToPreferences(), sequence.ToPreferencesList(), sequence.SelectedIndex);

        tray.Attach(window);
        tray.Restoring += () => sequence.StopRecording(dropLastInput: true);
        settings.ApplyTray();

        _instance.Listen(() => Dispatcher.InvokeAsync(() =>
        {
            sequence.StopRecording(dropLastInput: true);
            window.Show();
            window.WindowState = WindowState.Normal;
            window.Activate();
        }));

        if (startedByWindows && settings.MinimizeToTray)
        {
            new WindowInteropHelper(window).EnsureHandle();
        }
        else
        {
            if (startedByWindows)
            {
                window.WindowState = WindowState.Minimized;
            }

            window.Show();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        base.OnExit(e);
    }
}