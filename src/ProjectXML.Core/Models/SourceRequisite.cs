using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectXML.Core.Models;

/// <summary>
/// Исходный реквизит — «сырое» поле из файла импорта, сохранённое без потерь.
/// Позволяет восстановить исходную запись и объяснить, откуда взялось значение в чеке.
/// </summary>
public class SourceRequisite
{
    public long Id { get; set; }

    /// <summary>Чек, к которому относится реквизит.</summary>
    public long ReceiptId { get; set; }

    public Receipt? Receipt { get; set; }

    /// <summary>Порядковый номер реквизита в исходной записи.</summary>
    public int OrdinalPosition { get; set; }

    /// <summary>Имя поля так, как оно записано в источнике.</summary>
    public string FieldName { get; set; } = string.Empty;

    /// <summary>Исходное значение поля (как текст).</summary>
    public string? FieldValue { get; set; }

    /// <summary>Тип значения: string, decimal, integer, date.</summary>
    public string DataType { get; set; } = "string";

    /// <summary>Имя файла-источника.</summary>
    public string? SourceFile { get; set; }

    /// <summary>Номер строки/записи в файле-источнике.</summary>
    public int SourceLine { get; set; }

    /// <summary>Является ли реквизит ключевым идентификатором чека.</summary>
    public bool IsKey { get; set; }

    /// <summary>Комментарий (например, куда отображён реквизит).</summary>
    public string? Comment { get; set; }

    [NotMapped]
    public string DataTypeText => DisplayText.DataType(DataType);

    [NotMapped]
    public string IsKeyText => IsKey ? "ключ" : string.Empty;
}
