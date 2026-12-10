using System.Windows;
using Clickwright.App.Localization;
using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
using Clickwright.Infrastructure.Input;

namespace Clickwright.App.Services;

public sealed class AppInputRecorder(WindowsInputRecorder recorder) : IInputRecorder
{
    public void Start(Action<InputAction, ScreenPoint?> onInput, Action onStopRequested)
    {
        recorder.Start(onInput, onStopRequested);

        var window = Application.Current.MainWindow;
        window.Title = Loc.Get("Recording.Title");
        window.WindowState = WindowState.Minimized;
    }

    public void Stop()
    {
        recorder.Stop();

        var window = Application.Current.MainWindow;
        window.Title = "Clickwright";
        window.Show();
        window.WindowState = WindowState.Normal;
        window.Activate();
    }
}