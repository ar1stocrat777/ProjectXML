using System.Globalization;

namespace ProjectXML.Core.Models;

/// <summary>Человекочитаемые подписи и форматирование значений для перечислений и моделей.</summary>
public static class DisplayText
{
    /// <summary>
    /// Фиксированная культура отображения компонента (ru-RU). Не изменяет глобальную
    /// культуру потока/приложения, поэтому компонент одинаково выглядит внутри CheckControl.
    /// </summary>
    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("ru-RU");

    public static string PackageStatus(PackageStatus status) => status switch
    {
        Models.PackageStatus.Processing => "Обработка",
        Models.PackageStatus.Processed => "Обработан",
        Models.PackageStatus.PartiallyProcessed => "Частично обработан",
        Models.PackageStatus.Failed => "Ошибка",
        _ => status.ToString()
    };

    public static string Operation(OperationType operation) => operation switch
    {
        OperationType.Income => "Приход",
        OperationType.Expense => "Расход",
        OperationType.IncomeRefund => "Возврат прихода",
        OperationType.ExpenseRefund => "Возврат расхода",
        _ => operation.ToString()
    };

    public static string Payment(PaymentType payment) => payment switch
    {
        PaymentType.Cash => "Наличные",
        PaymentType.Electronic => "Безналичные",
        PaymentType.Mixed => "Смешанная",
        PaymentType.Prepaid => "Аванс (зачёт)",
        PaymentType.Credit => "Кредит",
        PaymentType.CounterProvision => "Встречное предоставление",
        _ => "Не указан"
    };

    public static string Validation(ValidationStatus status) => status switch
    {
        ValidationStatus.Valid => "Принят",
        ValidationStatus.Warning => "С замечаниями",
        ValidationStatus.Error => "Ошибка",
        _ => status.ToString()
    };

    public static string DataType(string dataType) => dataType switch
    {
        "string" => "строка",
        "decimal" => "число",
        "integer" => "целое",
        "date" => "дата",
        _ => dataType
    };
}
