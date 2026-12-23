using Clickwright.App.Localization;
using System.ComponentModel;
using System.Windows;
using Forms = System.Windows.Forms;

namespace Clickwright.App.Services;

public sealed class TrayService : ITrayService
{
    private const string IconPath = "pack://application:,,,/Assets/Clickwright.ico";

    private readonly Forms.NotifyIcon _icon = new();
    private Forms.ToolStripItem? _openItem;
    private Forms.ToolStripItem? _exitItem;
    private System.Drawing.Icon? _appIcon;
    private Window? _window;
    private bool _enabled;
    private bool _exiting;
    public event Action? Restoring;

    public void Attach(Window window)
    {
        _window = window;

        _appIcon = LoadIcon();
        _icon.Icon = _appIcon ?? System.Drawing.SystemIcons.Application;
        _icon.Text = "Clickwright";
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                Restore();
            }
        };

        var menu = new Forms.ContextMenuStrip();
        _openItem = menu.Items.Add(Loc.Get("Tray.Open"), null, (_, _) => Restore());
        _exitItem = menu.Items.Add(Loc.Get("Tray.Exit"), null, (_, _) => Exit());
        _icon.ContextMenuStrip = menu;
        Loc.Changed += UpdateMenuTexts;

        window.StateChanged += OnStateChanged;
        window.Closing += OnClosing;
        window.Closed += (_, _) =>
        {
            _icon.Dispose();
            _appIcon?.Dispose();
        };

        Application.Current.SessionEnding += (_, _) => _exiting = true;
    }

    public void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        _icon.Visible = enabled;
    }

    private static System.Drawing.Icon? LoadIcon()
    {
        var resource = Application.GetResourceStream(new Uri(IconPath));

        if (resource == null)
        {
            return null;
        }

        using var stream = resource.Stream;
        return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
    }

    private void UpdateMenuTexts()
    {
        _openItem?.Text = Loc.Get("Tray.Open");
        _exitItem?.Text = Loc.Get("Tray.Exit");
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (_window == null)
        {
            return;
        }

        _icon.Text = _window.Title.Length <= 63 ? _window.Title : "Clickwright";

        if (_enabled && _window.WindowState == WindowState.Minimized)
        {
            _window.Hide();
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_enabled && !_exiting && _window != null)
        {
            e.Cancel = true;
            _window.Hide();
        }
    }

    private void Restore()
    {
        if (_window == null)
        {
            return;
        }

        Restoring?.Invoke();
        _window.Show();
        _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void Exit()
    {
        _exiting = true;
        _window?.Close();
    }
}