using Clickwright.Core.Settings;
using Microsoft.Win32;

namespace Clickwright.Infrastructure.Settings;
public sealed class WindowsAutostart(string exePath) : IAutostart
{
    public const string TrayArgument = "--tray";

    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Clickwright";

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue(ValueName) != null;
        }
    }

    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);

        if (enabled)
        {
            key.SetValue(ValueName, $"\"{exePath}\" {TrayArgument}");
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}