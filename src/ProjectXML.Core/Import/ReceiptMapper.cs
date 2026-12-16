using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ProjectXML.Core.Models;

namespace ProjectXML.Core.Import;

/// <summary>
/// Преобразование исходной записи в нормализованный <see cref="Receipt"/>
/// и набор <see cref="SourceRequisite"/>. Понимает разные имена полей (русские и английские).
/// </summary>
public static class ReceiptMapper
{
    private const int MaxRequisiteValueLength = 2000;

    private static readonly Dictionary<string, string[]> AliasTable = new()
    {
        ["FiscalDocumentNumber"] = new[]
        {
            "ФД", "НомерФД", "Номер документа", "НомерДокумента",
            "FiscalDocumentNumber", "FiscalDocument", "DocumentNumber", "FD"
        },
        ["FiscalSign"] = new[]
        {
            "ФПД", "Фискальный признак", "Фискальный признак документа",
            "FiscalSign", "FiscalSignDocument", "FPD"
        },
        ["FiscalDriveNumber"] = new[]
        {
            "ФН", "НомерФН", "Номер фискального накопителя", "Заводской номер ФН",
            "FiscalDriveNumber", "FiscalDrive", "FN"
        },
        ["RegistrationNumber"] = new[]
        {
            "ККТ", "РегНомер", "Рег. номер ККТ", "Регистрационный номер ККТ", "Номер ККТ", "РНМ",
            "RegistrationNumber", "KKT", "KktRegNumber", "KKTRegNumber"
        },
        ["TaxpayerInn"] = new[]
        {
            "ИНН", "ИНН пользователя", "ИНН налогоплательщика",
            "TaxpayerInn", "INN", "UserInn"
        },
        ["TaxpayerName"] = new[]
        {
            "Наименование", "Наименование пользователя", "Наименование организации", "Покупатель",
            "TaxpayerName", "Buyer", "Name", "Organization"
        },
        ["SettlementDate"] = new[]
        {
            "Дата", "Дата расчёта", "Дата расчета", "Дата и время расчёта", "ДатаВремяРасчета",
            "SettlementDate", "DateTime", "Date", "ReceiptDate"
        },
        ["OperationType"] = new[]
        {
            "Тип", "Тип операции", "Признак расчёта", "Тип расчёта",
            "Operation", "OperationType"
        },
        ["TotalSum"] = new[]
        {
            "Сумма", "Сумма расчёта", "Сумма расчета", "Сумма документа", "Итог",
            "TotalSum", "Total", "Sum"
        },
        ["CashSum"] = new[]
        {
            "Наличными", "Сумма наличными", "Наличные",
            "CashSum", "Cash"
        },
        ["ElectronicSum"] = new[]
        {
            "Безналичными", "Сумма безналичными", "Безнал", "Электронными",
            "ElectronicSum", "Electronic"
        },
        ["VatSum"] = new[]
        {
            "НДС", "Сумма НДС", "НДС итог",
            "VatSum", "VAT"
        },
        ["TaxationSystem"] = new[]
        {
            "СНО", "Система налогообложения",
            "TaxationSystem", "TaxSystem"
        },
        ["SettlementTime"] = new[] { "Время", "Время расчёта", "Время чека", "Time", "SettlementTime" },
        ["PaymentType"] = new[] { "Тип оплаты", "Форма оплаты", "Способ оплаты", "Вид оплаты", "PaymentType", "PaymentMethod" },
        ["VatRate"] = new[] { "Ставка НДС", "VatRate" },
        ["PrepaidSum"] = new[] { "Предоплата", "Аванс", "Сумма аванса", "PrepaidSum", "Prepaid" },
        ["CreditSum"] = new[] { "Постоплата", "Кредит", "Сумма кредита", "CreditSum", "Credit" },
        ["ProvisionSum"] = new[] { "Встречное предоставление", "Встречным предоставлением", "ProvisionSum" },
        ["ShiftNumber"] = new[] { "Смена", "Номер смены", "ShiftNumber", "Shift" },
        ["NumberInShift"] = new[] { "Номер чека", "Номер чека за смену", "NumberInShift", "RequestNumber" },
        ["Cashier"] = new[] { "Кассир", "Cashier", "Operator" },
        ["SettlementAddress"] = new[] { "Адрес расчётов", "Адрес расчетов", "RetailPlaceAddress", "SettlementAddress" },
        ["SettlementPlace"] = new[] { "Место расчётов", "Место расчетов", "RetailPlace", "SettlementPlace" },
        ["BuyerContact"] = new[] { "Email покупателя", "Телефон покупателя", "Телефон или email покупателя", "BuyerContact", "BuyerEmail", "BuyerPhone" }
    };

    private static readonly Dictionary<string, string> AliasToCanonical = BuildAliasMap();

    private static readonly string[] DateFormats =
    {
        "dd.MM.yyyy HH:mm:ss", "dd.MM.yyyy HH:mm", "dd.MM.yyyy",
        "d.M.yyyy H:mm:ss", "d.M.yyyy H:mm", "d.M.yyyy",
        "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.fff", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd",
        "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm", "dd/MM/yyyy",
        "MM/dd/yyyy HH:mm:ss", "MM/dd/yyyy"
    };

    /// <summary>
    /// Нормализация имени поля: нижний регистр, только буквы и цифры, «ё» → «е».
    /// </summary>
    public static string Normalize(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var ch in name.Trim().ToLowerInvariant())
        {
            if (ch == 'ё')
            {
                builder.Append('е');
            }
            else if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Строит чек и исходные реквизиты. Возвращает null, если запись не прошла проверку
    /// (текст причины — в <paramref name="error"/>).
    /// </summary>
    public static Receipt? Map(ParsedRow row, string sourceFile, out string? error)
    {
        error = null;

        var lookup = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in row.Fields)
        {
            var key = Normalize(field.Name);
            if (key.Length > 0 && !lookup.ContainsKey(key))
            {
                lookup[key] = field.Value;
            }
        }

        var fdText = OnlyDigits(Get(lookup, "FiscalDocumentNumber"));
        if (!long.TryParse(fdText, out var fiscalDocumentNumber) || fiscalDocumentNumber <= 0)
        {
            error = "не указан или некорректен номер фискального документа (ФД)";
            return null;
        }

        var dateText = Get(lookup, "SettlementDate");
        if (!TryParseDate(dateText, out var settlementDate))
        {
            error = $"не удалось прочитать дату расчёта «{dateText}»";
            return null;
        }

        string? timeError = null;
        // Дата и время могут лежать в разных колонках.
        var timeText = Get(lookup, "SettlementTime").Trim();
        if (timeText.Length > 0 && settlementDate.TimeOfDay == TimeSpan.Zero)
        {
            if (TimeSpan.TryParse(timeText, CultureInfo.InvariantCulture, out var time)
                && time >= TimeSpan.Zero && time < TimeSpan.FromDays(1))
            {
                settlementDate = settlementDate.Date + time;
            }
            else
            {
                timeError = $"не удалось прочитать время «{timeText}»";
            }
        }

        var totalText = Get(lookup, "TotalSum");
        if (!TryParseMoney(totalText, out var total))
        {
            error = $"не удалось прочитать сумму чека «{totalText}»";
            return null;
        }

        if (total <= 0)
        {
            error = "сумма чека должна быть больше нуля";
            return null;
        }

        var warnings = new List<string>();
        if (timeError is not null)
        {
            warnings.Add(timeError);
        }

        var fiscalSign = Get(lookup, "FiscalSign").Trim();
        if (fiscalSign.Length == 0)
        {
            warnings.Add("не указан ФПД");
        }
        else if (!IsDigits(fiscalSign, 10, 10))
        {
            warnings.Add("ФПД должен состоять из 10 цифр");
        }

        var fiscalDrive = Get(lookup, "FiscalDriveNumber").Trim();
        if (fiscalDrive.Length == 0)
        {
            warnings.Add("не указан ФН");
        }
        else if (!IsDigits(fiscalDrive, 10, 16))
        {
            warnings.Add("ФН должен состоять из 10–16 цифр");
        }

        var registrationNumber = Get(lookup, "RegistrationNumber").Trim();
        if (registrationNumber.Length == 0)
        {
            warnings.Add("не указан регистрационный номер ККТ");
        }
        else if (!IsDigits(registrationNumber, 14, 16))
        {
            warnings.Add("регистрационный номер ККТ должен состоять из 14–16 цифр");
        }

        var inn = Get(lookup, "TaxpayerInn").Trim();
        if (inn.Length == 0)
        {
            warnings.Add("не указан ИНН");
        }
        else if (!IsDigits(inn, 10, 12) || (inn.Length != 10 && inn.Length != 12))
        {
            warnings.Add("ИНН должен состоять из 10 или 12 цифр");
        }

        var cash = ParseOptionalMoney(lookup, "CashSum", "наличных", warnings);
        var electronic = ParseOptionalMoney(lookup, "ElectronicSum", "безналичных", warnings);
        var vat = ParseOptionalMoney(lookup, "VatSum", "НДС", warnings);

        var prepaid = ParseOptionalMoney(lookup, "PrepaidSum", "аванса", warnings);
        var credit = ParseOptionalMoney(lookup, "CreditSum", "кредита", warnings);
        var provision = ParseOptionalMoney(lookup, "ProvisionSum", "встречного предоставления", warnings);

        var parts = new (PaymentType Type, decimal Sum)[]
        {
            (PaymentType.Cash, cash),
            (PaymentType.Electronic, electronic),
            (PaymentType.Prepaid, prepaid),
            (PaymentType.Credit, credit),
            (PaymentType.CounterProvision, provision)
        }.Where(p => p.Sum > 0).ToList();

        var paid = parts.Sum(p => p.Sum);
        if (parts.Count > 1 && Math.Abs(paid - total) > 0.01m)
        {
            warnings.Add($"сумма оплат ({paid:N2}) не совпадает с итогом ({total:N2})");
        }

        var paymentType = ParsePayment(Get(lookup, "PaymentType"), warnings)
            ?? (parts.Count == 0 ? PaymentType.Unknown : parts.Count == 1 ? parts[0].Type : PaymentType.Mixed);

        // НДС по отдельным колонкам ставок («НДС 22%», «Сумма НДС 10/110» и т. п.).
        var vatRate = Get(lookup, "VatRate").Trim();
        var rates = new List<string>();
        var vatByRates = 0m;
        foreach (var (suffix, title) in VatRates)
        {
            var text = new[] { "ндс", "суммандс", "vat", "vatsum" }
                .Select(prefix => lookup.GetValueOrDefault(prefix + suffix))
                .FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
            if (text is null)
            {
                continue;
            }

            if (!TryParseMoney(text, out var value))
            {
                warnings.Add($"не удалось прочитать НДС {title} «{text}»");
            }
            else if (value != 0)
            {
                vatByRates += value;
                rates.Add(title);
            }
        }

        if (string.IsNullOrWhiteSpace(Get(lookup, "VatSum")))
        {
            vat = vatByRates;
        }

        if (vatRate.Length == 0)
        {
            vatRate = string.Join(", ", rates);
        }

        var now = DateTime.Now;
        if (settlementDate > now.AddDays(1))
        {
            warnings.Add("дата расчёта находится в будущем");
        }
        else if (settlementDate < new DateTime(2000, 1, 1))
        {
            warnings.Add("дата расчёта слишком ранняя");
        }

        var operation = ParseOperation(OperationSource(lookup), warnings);
        var taxpayerName = Get(lookup, "TaxpayerName").Trim();
        var taxationSystem = Get(lookup, "TaxationSystem").Trim();

        var receipt = new Receipt
        {
            FiscalDocumentNumber = fiscalDocumentNumber,
            FiscalSign = fiscalSign,
            FiscalDriveNumber = fiscalDrive,
            RegistrationNumber = registrationNumber,
            TaxpayerInn = inn,
            TaxpayerName = taxpayerName.Length > 0 ? taxpayerName : null,
            OperationType = operation,
            SettlementDate = settlementDate,
            TotalSum = total,
            CashSum = cash,
            ElectronicSum = electronic,
            VatSum = vat,
            TaxationSystem = ParseTaxation(taxationSystem),
            PaymentType = paymentType,
            VatRate = Optional(vatRate, 100),
            PrepaidSum = prepaid,
            CreditSum = credit,
            ProvisionSum = provision,
            ShiftNumber = ParseNumber(Get(lookup, "ShiftNumber")),
            NumberInShift = ParseNumber(Get(lookup, "NumberInShift")),
            Cashier = Optional(Get(lookup, "Cashier"), 200),
            SettlementAddress = Optional(Get(lookup, "SettlementAddress"), 500),
            SettlementPlace = Optional(Get(lookup, "SettlementPlace"), 300),
            BuyerContact = Optional(Get(lookup, "BuyerContact"), 200),
            ValidationStatus = warnings.Count > 0 ? ValidationStatus.Warning : ValidationStatus.Valid,
            ValidationMessage = warnings.Count > 0 ? string.Join("; ", warnings) : null,
            SourceRowNumber = row.SourceLine,
            RowHash = ComputeRowHash(row.Fields)
        };

        for (var i = 0; i < row.Fields.Count; i++)
        {
            var field = row.Fields[i];
            var canonical = ResolveCanonical(field.Name);
            var value = field.Value.Length > MaxRequisiteValueLength
                ? field.Value[..MaxRequisiteValueLength]
                : field.Value;

            receipt.Requisites.Add(new SourceRequisite
            {
                OrdinalPosition = i + 1,
                FieldName = field.Name,
                FieldValue = value,
                DataType = ResolveDataType(canonical, value),
                SourceFile = sourceFile,
                SourceLine = row.SourceLine,
                IsKey = canonical is "FiscalDocumentNumber" or "FiscalSign" or "FiscalDriveNumber"
                    or "RegistrationNumber" or "TaxpayerInn",
                Comment = canonical is null ? "не отображён в поля чека" : "→ " + canonical
            });
        }

        return receipt;
    }

    public static bool TryParseDate(string? text, out DateTime value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        if (DateTime.TryParseExact(trimmed, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out value))
        {
            return true;
        }

        var ru = new CultureInfo("ru-RU");
        return DateTime.TryParse(trimmed, ru, DateTimeStyles.AllowWhiteSpaces, out value)
               || DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out value);
    }

    public static bool TryParseMoney(string? text, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var s = text.Trim()
            .Replace('\u00A0', ' ')
            .Replace("\u2009", string.Empty)
            .Replace(" ", string.Empty)
            .Replace("₽", string.Empty)
            .Replace("руб.", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("руб", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("RUB", string.Empty, StringComparison.OrdinalIgnoreCase);

        if (s.Length == 0)
        {
            return false;
        }

        var lastComma = s.LastIndexOf(',');
        var lastDot = s.LastIndexOf('.');

        if (lastComma >= 0 && lastDot >= 0)
        {
            if (lastComma > lastDot)
            {
                s = s.Replace(".", string.Empty).Replace(',', '.');
            }
            else
            {
                s = s.Replace(",", string.Empty);
            }
        }
        else if (lastComma >= 0)
        {
            s = s.Count(c => c == ',') > 1
                ? s.Replace(",", string.Empty)
                : s.Replace(',', '.');
        }
        else if (lastDot >= 0 && s.Count(c => c == '.') > 1)
        {
            s = s.Replace(".", string.Empty);
        }

        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    private static decimal ParseOptionalMoney(
        Dictionary<string, string> lookup,
        string canonical,
        string title,
        List<string> warnings)
    {
        var text = Get(lookup, canonical);
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0m;
        }

        if (TryParseMoney(text, out var value))
        {
            return value;
        }

        warnings.Add($"не удалось прочитать сумму {title} «{text}»");
        return 0m;
    }

    private static readonly (string Suffix, string Title)[] VatRates =
    {
        ("22", "22%"), ("20", "20%"), ("18", "18%"), ("10", "10%"), ("7", "7%"), ("5", "5%"),
        ("22122", "22/122"), ("20120", "20/120"), ("18118", "18/118"), ("10110", "10/110"),
        ("7107", "7/107"), ("5105", "5/105")
    };

    private static PaymentType? ParsePayment(string raw, List<string> warnings)
    {
        var n = Normalize(raw);
        if (n.Length == 0)
        {
            return null;
        }

        var electronic = n.Contains("безнал") || n.Contains("карт") || n.Contains("электрон")
            || n.Contains("эквайр") || n is "сбп" or "card" or "electronic";
        var cash = (n.Contains("налич") && !n.Contains("безнал")) || n.StartsWith("налич") || n == "cash";

        if (n.Contains("смешан") || n == "mixed" || (cash && electronic)) return PaymentType.Mixed;
        if (cash) return PaymentType.Cash;
        if (electronic) return PaymentType.Electronic;
        if (n.Contains("аванс") || n.Contains("предоплат") || n == "prepaid") return PaymentType.Prepaid;
        if (n.Contains("кредит") || n.Contains("постоплат") || n == "credit") return PaymentType.Credit;
        if (n.Contains("встречн")) return PaymentType.CounterProvision;

        warnings.Add($"нераспознанный тип оплаты «{raw}»");
        return null;
    }

    // Коды СНО по ФФД (тег 1055); прочие значения сохраняются как в файле.
    private static string? ParseTaxation(string raw) => raw.Trim() switch
    {
        "" => null,
        "1" => "ОСН",
        "2" => "УСН доход",
        "4" => "УСН доход − расход",
        "8" => "ЕНВД",
        "16" => "ЕСХН",
        "32" => "Патент",
        var other => Optional(other, 100)
    };

    private static int? ParseNumber(string raw) =>
        int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static string? Optional(string value, int maxLength)
    {
        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    private static OperationType ParseOperation(string raw, List<string> warnings)
    {
        var n = Normalize(raw);

        if (n.Length == 0)
        {
            warnings.Add("не указан тип операции — принят «Приход»");
            return OperationType.Income;
        }

        if (n is "1" or "приход" or "income" or "приходный")
        {
            return OperationType.Income;
        }

        if (n is "2" or "возвратприхода" or "возврат" or "incomerefund")
        {
            return OperationType.IncomeRefund;
        }

        if (n is "3" or "расход" or "expense")
        {
            return OperationType.Expense;
        }

        if (n is "4" or "возвратрасхода" or "expenserefund")
        {
            return OperationType.ExpenseRefund;
        }

        if (n.Contains("возврат") && n.Contains("приход"))
        {
            return OperationType.IncomeRefund;
        }

        if (n.Contains("возврат") && n.Contains("расход"))
        {
            return OperationType.ExpenseRefund;
        }

        if (n.Contains("возврат"))
        {
            return OperationType.IncomeRefund;
        }

        if (n.Contains("расход"))
        {
            return OperationType.Expense;
        }

        if (n.Contains("приход"))
        {
            return OperationType.Income;
        }

        warnings.Add($"нераспознанный тип операции «{raw}» — принят «Приход»");
        return OperationType.Income;
    }

    // Раньше колонка PaymentType означала тип операции — поддерживаем такие файлы.
    private static string OperationSource(Dictionary<string, string> lookup)
    {
        var operation = Get(lookup, "OperationType");
        if (operation.Length > 0)
        {
            return operation;
        }

        var legacy = lookup.GetValueOrDefault("paymenttype") ?? string.Empty;
        var n = Normalize(legacy);
        return n.Contains("приход") || n.Contains("расход") || n.Contains("возврат")
            || n.Contains("income") || n.Contains("expense") ? legacy : string.Empty;
    }

    private static string Get(Dictionary<string, string> lookup, string canonical)
    {
        if (!AliasTable.TryGetValue(canonical, out var aliases))
        {
            return string.Empty;
        }

        foreach (var alias in aliases)
        {
            if (lookup.TryGetValue(Normalize(alias), out var value) && !string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return string.Empty;
    }

    private static string? ResolveCanonical(string fieldName)
    {
        return AliasToCanonical.TryGetValue(Normalize(fieldName), out var canonical) ? canonical : null;
    }

    private static string ResolveDataType(string? canonical, string value)
    {
        return canonical switch
        {
            "FiscalDocumentNumber" => "integer",
            "SettlementDate" => "date",
            "TotalSum" or "CashSum" or "ElectronicSum" or "VatSum" or "PrepaidSum" or "CreditSum" or "ProvisionSum" => "decimal",
            "ShiftNumber" or "NumberInShift" => "integer",
            "PaymentType" or "VatRate" or "Cashier" or "BuyerContact" => "string",
            "FiscalSign" or "FiscalDriveNumber" or "RegistrationNumber" or "TaxpayerInn" => "string",
            _ => InferDataType(value)
        };
    }

    private static string InferDataType(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "string";
        }

        var trimmed = value.Trim();

        if (TryParseDate(trimmed, out _))
        {
            return "date";
        }

        if (long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return "integer";
        }

        if (TryParseMoney(trimmed, out _))
        {
            return "decimal";
        }

        return "string";
    }

    private static string ComputeRowHash(IEnumerable<RawField> fields)
    {
        var payload = string.Join("|", fields.Select(f => f.Name + "=" + f.Value));
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }

    private static string OnlyDigits(string value)
    {
        return new string(value.Where(char.IsDigit).ToArray());
    }

    private static bool IsDigits(string value, int minLength, int maxLength)
    {
        return value.Length >= minLength && value.Length <= maxLength && value.All(char.IsDigit);
    }

    private static Dictionary<string, string> BuildAliasMap()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var (canonical, aliases) in AliasTable)
        {
            foreach (var alias in aliases)
            {
                var key = Normalize(alias);
                if (key.Length > 0)
                {
                    map.TryAdd(key, canonical);
                }
            }
        }

        return map;
    }
}
