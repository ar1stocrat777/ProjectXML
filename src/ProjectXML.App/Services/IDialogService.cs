namespace ProjectXML.App.Services;

/// <summary>Диалоги, отвязанные от ViewModel (легко подменить в тестах).</summary>
public interface IDialogService
{
    /// <summary>Диалог выбора файлов; возвращает пустой массив при отмене.</summary>
    string[] OpenFiles(string title, string filter, string? initialDirectory);

    void ShowInfo(string title, string message);

    void ShowError(string title, string message);

    bool Confirm(string title, string message);
}
