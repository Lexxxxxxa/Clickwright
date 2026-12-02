using System.Windows;
using Clickwright.App.Views;
using Clickwright.Core.Engine;
using Clickwright.Infrastructure.Input;

namespace Clickwright.App.Services;

public sealed class PointPicker : IPointPicker
{
    public ScreenPoint? Pick()
    {
        var main = Application.Current.MainWindow;
        main.Hide();

        try
        {
            return new PickPointWindow().ShowDialog() == true ? WindowsCursor.GetPosition() : null;
        }
        finally
        {
            main.Show();
        }
    }
}