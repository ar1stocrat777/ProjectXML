using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectXML.Core.Models;

/// <summary>
/// Кассовый чек (фискальный документ), разобранный из пакета импорта.
/// Хранит нормализованные реквизиты, пригодные для поиска и отчётности.
/// </summary>
public class Receipt
{
    public long Id { get; set; }

    /// <summary>Пакет импорта, из которого получен чек.</summary>
    public int ImportPackageId { get; set; }

    public ImportPackage? ImportPackage { get; set; }

    /// <summary>Номер фискального документа (ФД).</summary>
    public long FiscalDocumentNumber { get; set; }

    /// <summary>Фискальный признак документа (ФПД).</summary>
    public string FiscalSign { get; set; } = string.Empty;

    /// <summary>Номер фискального накопителя (ФН).</summary>
    public string FiscalDriveNumber { get; set; } = string.Empty;

    /// <summary>Регистрационный номер ККТ.</summary>
    public string RegistrationNumber { get; set; } = string.Empty;

    /// <summary>ИНН налогоплательщика (пользователя ККТ).</summary>
    public string TaxpayerInn { get; set; } = string.Empty;

    /// <summary>Наименование налогоплательщика / покупателя.</summary>
    public string? TaxpayerName { get; set; }

    /// <summary>Тип операции расчёта.</summary>
    public OperationType OperationType { get; set; }

    /// <summary>Дата и время расчёта.</summary>
    public DateTime SettlementDate { get; set; }

    /// <summary>Итоговая сумма чека.</summary>
    public decimal TotalSum { get; set; }

    /// <summary>Оплачено наличными.</summary>
    public decimal CashSum { get; set; }

    /// <summary>Оплачено электронными средствами.</summary>
    public decimal ElectronicSum { get; set; }

    /// <summary>Итоговая сумма НДС.</summary>
    public decimal VatSum { get; set; }

    /// <summary>Система налогообложения (СНО).</summary>
    public string? TaxationSystem { get; set; }

    /// <summary>Тип оплаты.</summary>
    public PaymentType PaymentType { get; set; }

    /// <summary>Ставка НДС (или несколько ставок через запятую).</summary>
    public string? VatRate { get; set; }

    /// <summary>Зачёт аванса (предоплаты).</summary>
    public decimal PrepaidSum { get; set; }

    /// <summary>Оплата в кредит (постоплата).</summary>
    public decimal CreditSum { get; set; }

    /// <summary>Встречное предоставление.</summary>
    public decimal ProvisionSum { get; set; }

    /// <summary>Номер смены.</summary>
    public int? ShiftNumber { get; set; }

    /// <summary>Номер чека за смену.</summary>
    public int? NumberInShift { get; set; }

    /// <summary>Кассир.</summary>
    public string? Cashier { get; set; }

    /// <summary>Адрес расчётов.</summary>
    public string? SettlementAddress { get; set; }

    /// <summary>Место расчётов.</summary>
    public string? SettlementPlace { get; set; }

    /// <summary>Email/телефон покупателя, куда отправлен чек.</summary>
    public string? BuyerContact { get; set; }

    /// <summary>Результат проверки чека при импорте.</summary>
    public ValidationStatus ValidationStatus { get; set; }

    /// <summary>Замечания проверки (если есть).</summary>
    public string? ValidationMessage { get; set; }

    /// <summary>Номер строки/записи в исходном файле.</summary>
    public int SourceRowNumber { get; set; }

    /// <summary>SHA-256 исходной записи — контроль дублей.</summary>
    public string RowHash { get; set; } = string.Empty;

    /// <summary>Исходные реквизиты записи (как они были в файле).</summary>
    public List<SourceRequisite> Requisites { get; set; } = new();

    [NotMapped]
    public string OperationText => DisplayText.Operation(OperationType);

    [NotMapped]
    public string PaymentText => DisplayText.Payment(PaymentType);

    [NotMapped]
    public string DetailsText => string.Join("  ·  ", new[]
    {
        "Оплата: " + PaymentText,
        TaxationSystem is null ? null : "СНО: " + TaxationSystem,
        VatRate is null ? null : "Ставка НДС: " + VatRate,
        ShiftNumber is null ? null : "Смена: " + ShiftNumber,
        NumberInShift is null ? null : "Чек за смену: " + NumberInShift,
        Cashier is null ? null : "Кассир: " + Cashier,
        SettlementAddress is null ? null : "Адрес: " + SettlementAddress,
        SettlementPlace is null ? null : "Место: " + SettlementPlace,
        BuyerContact is null ? null : "Отправлен: " + BuyerContact
    }.Where(x => x is not null));

    [NotMapped]
    public string ValidationText => DisplayText.Validation(ValidationStatus);

    [NotMapped]
    public string PackageName => ImportPackage?.FileName ?? "—";

    [NotMapped]
    public string SettlementDateText => SettlementDate.ToString("dd.MM.yyyy HH:mm", DisplayText.Culture);

    [NotMapped]
    public string ReceiptTitle => $"ФД {FiscalDocumentNumber} от {SettlementDate.ToString("dd.MM.yyyy HH:mm", DisplayText.Culture)}";

    [NotMapped]
    public string TotalSumText => $"{TotalSum.ToString("N2", DisplayText.Culture)} ₽";

    [NotMapped]
    public bool HasValidationIssues => ValidationStatus != ValidationStatus.Valid;
}
