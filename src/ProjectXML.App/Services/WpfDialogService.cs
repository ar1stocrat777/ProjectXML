using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace ProjectXML.App.Services;

public sealed class WpfDialogService : IDialogService
{
    private readonly Func<Window?> _ownerProvider;

    public WpfDialogService()
        : this(null)
    {
    }

    public WpfDialogService(Func<Window?>? ownerProvider)
    {
        _ownerProvider = ownerProvider ?? DefaultOwner;
    }

    public string[] OpenFiles(string title, string filter, string? initialDirectory)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = filter,
            Multiselect = true,
            CheckFileExists = true
        };

        var owner = GetOwner();
        var result = owner is not null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        return result == true ? dialog.FileNames : Array.Empty<string>();
    }

    public void ShowInfo(string title, string message)
    {
        Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void ShowError(string title, string message)
    {
        Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public bool Confirm(string title, string message)
    {
        var owner = GetOwner();
        var result = owner is not null
            ? MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
            : MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return result == MessageBoxResult.Yes;
    }

    private void Show(string message, string title, MessageBoxButton button, MessageBoxImage image)
    {
        var owner = GetOwner();
        if (owner is not null)
        {
            MessageBox.Show(owner, message, title, button, image);
        }
        else
        {
            MessageBox.Show(message, title, button, image);
        }
    }

    private Window? GetOwner() => _ownerProvider();

    private static Window? DefaultOwner()
    {
        return Application.Current?.MainWindow is { IsLoaded: true } window ? window : null;
    }
}
