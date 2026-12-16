using ProjectXML.Core.Models;

namespace ProjectXML.Core.Import;

/// <summary>Одно «сырое» поле исходной записи.</summary>
public sealed record RawField(string Name, string Value);

/// <summary>Строка/запись файла в исходном виде.</summary>
public sealed class ParsedRow
{
    /// <summary>Номер строки (для CSV — номер записи, для XML — номер строки в файле).</summary>
    public int SourceLine { get; init; }

    public List<RawField> Fields { get; init; } = new();
}

/// <summary>Результат разбора файла до записи в БД.</summary>
public sealed class ParsedFile
{
    public FileFormat Format { get; init; }

    public string? SourceName { get; init; }

    public DateTime? PeriodFrom { get; init; }

    public DateTime? PeriodTo { get; init; }

    public List<ParsedRow> Rows { get; init; } = new();
}
