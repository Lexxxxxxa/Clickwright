using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Clickwright.App.ViewModels;

namespace Clickwright.App
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private const double ClosedWidth = 500;
        private const double PanelWidth = 266;

        public MainWindow()
        {
            InitializeComponent();
            Height = Math.Min(Height, SystemParameters.WorkArea.Height);
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is MainViewModel oldModel)
            {
                oldModel.PropertyChanged -= OnViewModelChanged;
            }

            if (e.NewValue is MainViewModel newModel)
            {
                newModel.PropertyChanged += OnViewModelChanged;
                ShowPanel(newModel.IsPanelShown);
            }
        }

        private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.IsPanelShown) && sender is MainViewModel model)
            {
                ShowPanel(model.IsPanelShown);
            }
        }

        private void ShowPanel(bool shown)
        {
            var minWidth = shown ? ClosedWidth + PanelWidth : ClosedWidth;

            if (!IsLoaded)
            {
                MinWidth = minWidth;
                Width = minWidth;
                return;
            }

            var width = ActualWidth + (shown ? PanelWidth : -PanelWidth);
            MinWidth = minWidth;

            if (WindowState != WindowState.Normal)
            {
                return;
            }

            Width = Math.Max(minWidth, width);

            var area = SystemParameters.WorkArea;

            if (Left + Width > area.Right)
            {
                Left = Math.Max(area.Left, area.Right - Width);
            }
        }

        private void RenameBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is true && sender is TextBox box)
            {
                Dispatcher.InvokeAsync(() =>
                {
                    box.Focus();
                    box.SelectAll();
                }, DispatcherPriority.Input);
            }
        }
    }
}