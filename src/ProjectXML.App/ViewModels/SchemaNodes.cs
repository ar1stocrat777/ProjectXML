using System.Collections.ObjectModel;

namespace ProjectXML.App.ViewModels;

/// <summary>Узел дерева схемы данных: таблица.</summary>
public sealed class SchemaTableNode
{
    public string Name { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    /// <summary>Таблицы в дереве раскрыты по умолчанию.</summary>
    public bool IsExpanded { get; init; } = true;

    /// <summary>Группы: поля, индексы, связи.</summary>
    public ObservableCollection<SchemaItemNode> Items { get; } = new();

    public string Header => $"{Title} · {Name}";
}

/// <summary>Узел дерева схемы данных: группа или строка описания.</summary>
public sealed class SchemaItemNode
{
    public string Text { get; init; } = string.Empty;

    /// <summary>Группы (поля/индексы/связи) по умолчанию свёрнуты, чтобы были видны все таблицы.</summary>
    public bool IsExpanded { get; init; }

    public ObservableCollection<SchemaItemNode> Children { get; } = new();
}
