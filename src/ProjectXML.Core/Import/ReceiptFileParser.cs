using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using ProjectXML.Core.Models;

namespace ProjectXML.Core.Import;

/// <summary>Разбор файлов выгрузки чеков в форматах CSV и XML.</summary>
public static class ReceiptFileParser
{
    private static readonly string[] ReceiptElementNames =
    {
        "receipt", "чек", "document", "документ", "check", "fiscaldocument", "фискальныйдокумент"
    };

    static ReceiptFileParser()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static ParsedFile Parse(string path, FileFormat format)
    {
        return format switch
        {
            FileFormat.Csv => ParseCsv(path),
            FileFormat.Xlsx => ParseTable(XlsxReader.ReadFirstSheet(path), FileFormat.Xlsx),
            _ => ParseXml(path)
        };
    }

    private static ParsedFile ParseCsv(string path)
    {
        var text = ReadText(path, out _);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new FormatException("Файл пуст.");
        }

        var delimiter = CsvTokenizer.DetectDelimiter(text);
        var rows = CsvTokenizer.Parse(text, delimiter);
        return ParseTable(rows.Select((r, i) => (i + 1, (IReadOnlyList<string>)r.ToList())).ToList(), FileFormat.Csv);
    }

    private static ParsedFile ParseTable(List<(int Line, IReadOnlyList<string> Values)> rows, FileFormat format)
    {
        if (rows.Count == 0)
        {
            throw new FormatException("Файл не содержит данных.");
        }

        var header = rows[0].Values
            .Select(h => h.Trim().TrimStart('\uFEFF'))
            .ToList();

        if (header.All(string.IsNullOrWhiteSpace))
        {
            throw new FormatException("Не найдена строка заголовков.");
        }

        var parsed = new ParsedFile
        {
            Format = format,
            SourceName = format.ToString().ToUpperInvariant() + "-файл"
        };

        for (var rowIndex = 1; rowIndex < rows.Count; rowIndex++)
        {
            var values = rows[rowIndex].Values;
            var fields = new List<RawField>();

            for (var column = 0; column < header.Count; column++)
            {
                var name = header[column];
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                var value = column < values.Count ? values[column].Trim() : string.Empty;
                fields.Add(new RawField(name, value));
            }

            if (fields.All(f => string.IsNullOrWhiteSpace(f.Value)))
            {
                continue;
            }

            parsed.Rows.Add(new ParsedRow
            {
                SourceLine = rows[rowIndex].Line,
                Fields = fields
            });
        }

        if (parsed.Rows.Count == 0)
        {
            throw new FormatException("В файле нет ни одной записи.");
        }

        return parsed;
    }

    private static ParsedFile ParseXml(string path)
    {
        XDocument document;
        using (var stream = File.OpenRead(path))
        {
            document = XDocument.Load(stream, LoadOptions.SetLineInfo);
        }

        var root = document.Root ?? throw new FormatException("XML-документ пуст.");

        var parsed = new ParsedFile
        {
            Format = FileFormat.Xml,
            SourceName = Attribute(root, "source", "operator", "источник", "оператор") ?? "XML-файл",
            PeriodFrom = ParseDate(Attribute(root, "periodFrom", "dateFrom", "началоПериода")),
            PeriodTo = ParseDate(Attribute(root, "periodTo", "dateTo", "конецПериода"))
        };

        var candidates = root.DescendantsAndSelf()
            .Where(IsReceiptElement)
            .Where(e => !e.Ancestors().Any(IsReceiptElement))
            .ToList();

        if (candidates.Count == 0)
        {
            // Файл может содержать один чек без обёртки <Receipt>.
            if (root.HasElements)
            {
                var childContainers = root.Elements().Where(e => e.HasElements).ToList();
                candidates.AddRange(childContainers.Count > 0 ? childContainers : new[] { root });
            }
            else
            {
                throw new FormatException("В XML не найдены записи чеков.");
            }
        }

        foreach (var element in candidates)
        {
            var fields = new List<RawField>();

            foreach (var attribute in element.Attributes())
            {
                if (!attribute.IsNamespaceDeclaration)
                {
                    fields.Add(new RawField("@" + attribute.Name.LocalName, attribute.Value.Trim()));
                }
            }

            foreach (var child in element.Elements())
            {
                Flatten(child, string.Empty, fields);
            }

            if (fields.Count == 0)
            {
                continue;
            }

            var lineInfo = (IXmlLineInfo)element;
            parsed.Rows.Add(new ParsedRow
            {
                SourceLine = lineInfo.HasLineInfo() ? lineInfo.LineNumber : parsed.Rows.Count + 1,
                Fields = fields
            });
        }

        if (parsed.Rows.Count == 0)
        {
            throw new FormatException("В XML не найдены реквизиты чеков.");
        }

        return parsed;
    }

    private static void Flatten(XElement element, string prefix, List<RawField> fields)
    {
        var name = string.IsNullOrEmpty(prefix)
            ? element.Name.LocalName
            : prefix + "." + element.Name.LocalName;

        if (element.HasElements)
        {
            foreach (var child in element.Elements())
            {
                Flatten(child, name, fields);
            }
        }
        else
        {
            fields.Add(new RawField(name, element.Value.Trim()));
        }

        foreach (var attribute in element.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
            {
                fields.Add(new RawField(name + "@" + attribute.Name.LocalName, attribute.Value.Trim()));
            }
        }
    }

    private static bool IsReceiptElement(XElement element)
    {
        var name = element.Name.LocalName.ToLowerInvariant();
        return ReceiptElementNames.Contains(name);
    }

    private static string? Attribute(XElement element, params string[] names)
    {
        foreach (var attribute in element.Attributes())
        {
            if (names.Any(n => attribute.Name.LocalName.Equals(n, StringComparison.OrdinalIgnoreCase)))
            {
                return attribute.Value;
            }
        }

        return null;
    }

    private static DateTime? ParseDate(string? text)
    {
        return ReceiptMapper.TryParseDate(text, out var value) ? value : null;
    }

    /// <summary>Чтение файла: UTF-8/UTF-16 по BOM, иначе UTF-8, при ошибке — Windows-1251.</summary>
    private static string ReadText(string path, out byte[] bytes)
    {
        bytes = File.ReadAllBytes(path);

        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        }

        try
        {
            var strictUtf8 = new UTF8Encoding(false, true);
            return strictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1251).GetString(bytes);
        }
    }
}
