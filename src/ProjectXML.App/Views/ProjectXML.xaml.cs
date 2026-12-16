using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ProjectXML.App.ViewModels;
using ProjectXML.Core.Models;

namespace ProjectXML.App.Views;

/// <summary>
/// Представление компонента импорта фискальных чеков. Является <see cref="UserControl"/>,
/// поэтому встраивается в любое окно или контейнер CheckControl без собственного <c>App</c>.
/// </summary>
public partial class ProjectXMLView : UserControl
{
    private readonly ProjectXMLViewModel _viewModel;
    private bool _isSubscribed;

    public ProjectXMLView(ProjectXMLViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        // Подписка на события ViewModel живёт ровно столько, сколько представление загружено в хост.
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>ViewModel компонента (доступна хосту для дополнительной интеграции).</summary>
    public ProjectXMLViewModel ViewModel => _viewModel;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_isSubscribed)
        {
            return;
        }

        _viewModel.RequisitesRequested += OnRequisitesRequested;
        _viewModel.ReceiptsRequested += OnReceiptsRequested;
        _isSubscribed = true;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (!_isSubscribed)
        {
            return;
        }

        _viewModel.RequisitesRequested -= OnRequisitesRequested;
        _viewModel.ReceiptsRequested -= OnReceiptsRequested;
        _isSubscribed = false;
    }

    private void OnRequisitesRequested()
    {
        MainTabs.SelectedIndex = 2;
    }

    private void OnReceiptsRequested()
    {
        MainTabs.SelectedIndex = 1;
    }

    private void ReceiptsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Реагируем только на двойной клик по строке, а не по заголовку/полосе прокрутки.
        var source = e.OriginalSource as DependencyObject;
        while (source is not null && source is not DataGridRow)
        {
            source = VisualTreeHelper.GetParent(source);
        }

        if (source is DataGridRow { Item: Receipt receipt })
        {
            _viewModel.SelectedReceipt = receipt;
            _viewModel.OpenRequisitesCommand.Execute(null);
        }
    }

    private void View_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void View_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            e.Handled = true;
            await _viewModel.ImportFilesAsync(files);
        }
    }
}
