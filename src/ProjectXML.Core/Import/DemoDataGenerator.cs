using System.Globalization;
using System.Text;
using System.Xml.Linq;
using ProjectXML.Core.Data;
using ProjectXML.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ProjectXML.Core.Import;

/// <summary>
/// Генератор демонстрационных пакетов. Формирует реальные CSV- и XML-файлы во временной папке
/// и импортирует их штатным <see cref="ImportService"/> — демо-данные проходят тот же путь, что и пользовательские.
/// </summary>
public sealed class DemoDataGenerator
{
    private const string XmlSource = "ОФД «Такском»";

    private static readonly string[] CsvColumns =
    {
        "НомерФД", "ФискальныйПризнак", "НомерФН", "РегНомерККТ", "ИНН", "Наименование",
        "ДатаРасчета", "ТипОперации", "Сумма", "Наличными", "Безналичными", "НДС", "СНО", "АдресРасчета"
    };

    private static readonly string[] XmlColumns =
    {
        "Fd", "Fpd", "Fn", "KktRegNumber", "Inn", "Buyer",
        "DateTime", "Operation", "Total", "Cash", "Electronic", "Vat", "TaxSystem", "Address"
    };

    private static readonly Company[] Companies =
    {
        new("7701234567", "ООО «Ромашка»", "г. Москва, ул. Тверская, д. 12", "0001234567890123", "7380440500112233"),
        new("7812345678", "ООО «ТехноСервис»", "г. Санкт-Петербург, Невский пр-т, д. 45", "0002234567890456", "7380440500114455"),
        new("504712345678", "ИП Иванов А.А.", "г. Химки, ул. Мира, д. 3, кв. 17", "0003234567890789", "7380440500116677"),
        new("6601234567", "ООО «Северный ветер»", "г. Екатеринбург, ул. Ленина, д. 101", "0004234567890111", "7380440500118899"),
        new("2465012345", "ООО «Сибирь-Трейд»", "г. Красноярск, пр-т Мира, д. 8", "0005234567890222", "7380440500119900"),
        new("6312345678", "ООО «Волга-Маркет»", "г. Самара, ул. Куйбышева, д. 21", "0006234567890333", "7380440500113344"),
        new("5260123456", "ООО «Нижегородский продукт»", "г. Нижний Новгород, ул. Большая Покровская, д. 5", "0007234567890444", "7380440500115566"),
        new("4205123456", "ООО «Кузбасс-Сервис»", "г. Кемерово, пр-т Советский, д. 30", "0008234567890555", "7380440500117788")
    };

    private readonly ImportService _importService;

    public DemoDataGenerator(IDbContextFactory<FiscalDbContext> factory)
    {
        _importService = new ImportService(factory);
    }

    /// <summary>
    /// Создаёт и импортирует <paramref name="packageCount"/> пакетов за последние месяцы.
    /// Нечётные пакеты — XML, чётные — CSV. При <paramref name="includeInvalidRows"/> последний пакет
    /// дополняется заведомо ошибочными строками (частичный импорт).
    /// </summary>
    public IReadOnlyList<ImportResult> Generate(int seed, int packageCount = 2, bool includeInvalidRows = false)
    {
        var random = new Random(seed);
        var results = new List<ImportResult>();
        var directory = Path.Combine(Path.GetTempPath(), "ProjectXMLDemo", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            for (var index = 0; index < packageCount; index++)
            {
                var isXml = index % 2 == 1;
                var period = currentMonth.AddMonths(-(packageCount - index));
                var fileName = isXml
                    ? $"ofd_export_{period:yyyy_MM}.xml"
                    : $"receipts_{period:yyyy_MM}.csv";
                var path = Path.Combine(directory, fileName);

                var rows = BuildRows(random, period, isXml ? XmlColumns : CsvColumns);
                if (includeInvalidRows && index == packageCount - 1)
                {
                    var columns = isXml ? XmlColumns : CsvColumns;
                    rows.AddRange(BuildInvalidRows(random, period, columns, isXml));
                }

                if (isXml)
                {
                    WriteXml(path, period, rows);
                }
                else
                {
                    WriteCsv(path, rows);
                }

                results.Add(_importService.ImportFile(path));
            }
        }
        finally
        {
            try
            {
                Directory.Delete(directory, recursive: true);
            }
            catch (IOException)
            {
                // Временная папка не критична для результата импорта.
            }
        }

        return results;
    }

    private static List<List<(string Name, string Value)>> BuildRows(Random random, DateTime period, string[] columns)
    {
        var rows = new List<List<(string Name, string Value)>>();
        var count = random.Next(18, 34);
        var isCurrentMonth = period.Year == DateTime.Today.Year && period.Month == DateTime.Today.Month;
        var maxDay = isCurrentMonth ? Math.Max(1, Math.Min(28, DateTime.Today.Day)) : DateTime.DaysInMonth(period.Year, period.Month);

        for (var i = 0; i < count; i++)
        {
            var company = Companies[random.Next(Companies.Length)];
            var date = period
                .AddDays(random.Next(0, maxDay))
                .AddHours(random.Next(8, 22))
                .AddMinutes(random.Next(0, 60))
                .AddSeconds(random.Next(0, 60));

            if (date > DateTime.Now)
            {
                date = DateTime.Now.AddMinutes(-random.Next(5, 600));
                if (date < period)
                {
                    date = period;
                }
            }

            var operation = PickOperation(random);
            var total = random.Next(100, 2_500_000) / 100m;
            var (cash, electronic) = SplitPayment(random, total);
            var taxSystem = PickTaxSystem(random);
            var vat = CalculateVat(random, total, taxSystem);

            var values = new[]
            {
                (1000 + random.Next(1, 90000)).ToString(CultureInfo.InvariantCulture),
                random.NextInt64(1_000_000_000, 9_999_999_999).ToString(CultureInfo.InvariantCulture),
                company.FiscalDrive,
                company.RegistrationNumber,
                company.Inn,
                company.Name,
                date.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture),
                DisplayText.Operation(operation),
                total.ToString("0.00", CultureInfo.InvariantCulture),
                cash.ToString("0.00", CultureInfo.InvariantCulture),
                electronic.ToString("0.00", CultureInfo.InvariantCulture),
                vat.ToString("0.00", CultureInfo.InvariantCulture),
                taxSystem,
                company.Address
            };

            rows.Add(columns.Zip(values, (name, value) => (name, value)).ToList());
        }

        return rows;
    }

    /// <summary>Три заведомо ошибочные строки (отклоняются) и одна с замечанием (импортируется).</summary>
    private static List<List<(string Name, string Value)>> BuildInvalidRows(
        Random random,
        DateTime period,
        string[] columns,
        bool isXml)
    {
        var dateFormat = isXml ? "yyyy-MM-ddTHH:mm:ss" : "dd.MM.yyyy HH:mm:ss";
        var date = period.AddDays(10).AddHours(12).ToString(dateFormat, CultureInfo.InvariantCulture);

        var rows = new List<string[]>
        {
            // 1. Не указана сумма — запись отклоняется.
            new[]
            {
                string.Empty, "1234567890", "7380440500999001", "0009234567890666", "7701234567", "ООО «Ромашка»",
                date, "Приход", string.Empty, "0.00", "0.00", "208.33", "ОСН", "г. Москва, ул. Тверская, д. 12"
            },
            // 2. Некорректная дата — запись отклоняется.
            new[]
            {
                string.Empty, "1234567891", "7380440500999002", "0009234567890667", "7701234567", "ООО «Ромашка»",
                "32.13.2026 10:00:00", "Приход", "1250.00", "0.00", "1250.00", "208.33", "ОСН", "г. Москва, ул. Тверская, д. 12"
            },
            // 3. Отрицательная сумма — запись отклоняется.
            new[]
            {
                string.Empty, "1234567892", "7380440500999003", "0009234567890668", "7701234567", "ООО «Ромашка»",
                date, "Приход", "-500.00", "-500.00", "0.00", "0.00", "ОСН", "г. Москва, ул. Тверская, д. 12"
            },
            // 4. Слишком короткий ИНН — запись импортируется с замечанием.
            new[]
            {
                string.Empty, "1234567893", "7380440500999004", "0009234567890669", "77012345", "ООО «Ромашка»",
                date, "Приход", "1250.00", "1250.00", "0.00", "208.33", "ОСН", "г. Москва, ул. Тверская, д. 12"
            }
        };

        var result = new List<List<(string Name, string Value)>>();

        foreach (var row in rows)
        {
            var fd = (900000 + random.Next(1, 9999)).ToString(CultureInfo.InvariantCulture);
            var values = (string[])row.Clone();
            values[0] = fd;
            result.Add(columns.Zip(values, (name, value) => (name, value)).ToList());
        }

        return result;
    }

    private static OperationType PickOperation(Random random)
    {
        var roll = random.Next(100);
        return roll switch
        {
            < 72 => OperationType.Income,
            < 84 => OperationType.IncomeRefund,
            < 94 => OperationType.Expense,
            _ => OperationType.ExpenseRefund
        };
    }

    private static string PickTaxSystem(Random random)
    {
        var roll = random.Next(100);
        return roll switch
        {
            < 62 => "ОСН",
            < 80 => "УСН доход",
            < 92 => "УСН доход-расход",
            _ => "Патент"
        };
    }

    private static (decimal Cash, decimal Electronic) SplitPayment(Random random, decimal total)
    {
        switch (random.Next(3))
        {
            case 0:
                return (total, 0m);
            case 1:
                return (0m, total);
            default:
                var cashPercent = random.Next(20, 81);
                var cash = Math.Round(total * cashPercent / 100m, 2, MidpointRounding.AwayFromZero);
                return (cash, total - cash);
        }
    }

    private static decimal CalculateVat(Random random, decimal total, string taxSystem)
    {
        if (taxSystem != "ОСН")
        {
            return 0m;
        }

        var rate = random.Next(100) < 80 ? 20m : 10m;
        return Math.Round(total * rate / (100m + rate), 2, MidpointRounding.AwayFromZero);
    }

    private static void WriteCsv(string path, List<List<(string Name, string Value)>> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(';', CsvColumns.Select(EscapeCsv)));

        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(';', row.Select(field => EscapeCsv(field.Value))));
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(';') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }

    private static void WriteXml(string path, DateTime period, List<List<(string Name, string Value)>> rows)
    {
        var root = new XElement("Receipts",
            new XAttribute("source", XmlSource),
            new XAttribute("periodFrom", period.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            new XAttribute("periodTo", period.AddMonths(1).AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));

        foreach (var row in rows)
        {
            var receipt = new XElement("Receipt");
            foreach (var (name, value) in row)
            {
                receipt.Add(new XElement(name, value));
            }

            root.Add(receipt);
        }

        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        document.Save(path);
    }

    private sealed record Company(string Inn, string Name, string Address, string RegistrationNumber, string FiscalDrive);
}
