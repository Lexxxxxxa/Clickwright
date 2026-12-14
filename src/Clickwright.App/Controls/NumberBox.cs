using System.Windows.Controls;
using System.Windows.Input;

namespace Clickwright.App.Controls;

public sealed class NumberBox : TextBox
{
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);

        if (Text.Length == 0)
        {
            Text = "0";
        }
    }
}