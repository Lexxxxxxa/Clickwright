using System.Windows;
using Clickwright.App.ViewModels;
using Clickwright.Core.Engine;
using Clickwright.Infrastructure.Input;

namespace Clickwright.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var engine = new ClickEngine(
            new WindowsInputSender(), new WindowsDelay(), TimeProvider.System, Random.Shared);

        new MainWindow { DataContext = new MainViewModel(engine) }.Show();
    }
}