using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Clickwright.App.Controls;

public static class TitleBarTheme
{
    private const int UseImmersiveDarkMode = 20;
    private const int CaptionColor = 35;
    private const int TextColor = 36;

    public static readonly DependencyProperty FollowProperty =
        DependencyProperty.RegisterAttached("Follow", typeof(bool), typeof(TitleBarTheme),
            new PropertyMetadata(false, OnFollowChanged));

    public static bool GetFollow(DependencyObject element) => (bool)element.GetValue(FollowProperty);

    public static void SetFollow(DependencyObject element, bool value) => element.SetValue(FollowProperty, value);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private static void OnFollowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Window window || e.NewValue is not true)
        {
            return;
        }

        window.SourceInitialized += (_, _) => Apply(window);

        var descriptor = DependencyPropertyDescriptor.FromProperty(Control.BackgroundProperty, typeof(Window));
        descriptor.AddValueChanged(window, (_, _) =>
            window.Dispatcher.InvokeAsync(() => Apply(window), DispatcherPriority.Background));
    }

    private static void Apply(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero || window.Background is not SolidColorBrush background)
        {
            return;
        }

        var color = background.Color;
        var isDark = 0.299 * color.R + 0.587 * color.G + 0.114 * color.B < 128;

        SetValue(handle, UseImmersiveDarkMode, isDark ? 1 : 0);
        SetValue(handle, CaptionColor, ToColorRef(color));

        if (window.TryFindResource("TextBrush") is SolidColorBrush text)
        {
            SetValue(handle, TextColor, ToColorRef(text.Color));
        }
    }

    private static void SetValue(IntPtr handle, int attribute, int value) =>
        DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int));

    private static int ToColorRef(Color color) => color.R | color.G << 8 | color.B << 16;
}