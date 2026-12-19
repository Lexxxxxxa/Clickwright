using System.Windows;
using Clickwright.App.Controls;
using Clickwright.App.Localization;
using Clickwright.Core.Actions;
using Clickwright.Core.Engine;
using Clickwright.Core.Sequencing;
using Clickwright.Infrastructure.Input;

namespace Clickwright.App.Services;

public sealed class AppInputRecorder(WindowsInputRecorder recorder) : IInputRecorder
{
    public void Start(KeyAction stopKey, Action<InputAction, ScreenPoint?> onInput, Action<MouseButton, ScreenPoint, bool> onMouse, Action<ScreenPoint> onMove, Action onStopRequested)
    {
        recorder.Start(stopKey, onInput, onMouse, onMove, onStopRequested);

        var window = Application.Current.MainWindow;
        window.Title = Loc.Format("Recording.Title", KeyText.Describe(stopKey));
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