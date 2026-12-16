using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;

namespace ProjectXML.Core.Import;

/// <summary>Чтение первого листа XLSX без сторонних библиотек.</summary>
public static class XlsxReader
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static List<(int Line, IReadOnlyList<string> Values)> ReadFirstSheet(string path)
    {
        using var zip = ZipFile.OpenRead(path);

        var workbook = Load(zip, "xl/workbook.xml") ?? throw new FormatException("Это не XLSX-файл.");
        var sheetId = (string?)workbook.Descendants(Main + "sheet").FirstOrDefault()?.Attribute(Rel + "id");
        var target = (string?)Load(zip, "xl/_rels/workbook.xml.rels")?.Root?.Elements()
            .FirstOrDefault(e => (string?)e.Attribute("Id") == sheetId)?.Attribute("Target")
            ?? throw new FormatException("В книге не найден лист.");
        var sheetPath = target.StartsWith('/') ? target[1..] : "xl/" + target;
        var sheet = Load(zip, sheetPath) ?? throw new FormatException("В книге не найден лист.");

        var shared = Load(zip, "xl/sharedStrings.xml")?.Root?.Elements(Main + "si").Select(Text).ToList()
            ?? new List<string>();
        var dateStyles = ReadDateStyles(Load(zip, "xl/styles.xml"));
        var date1904 = (string?)workbook.Root?.Element(Main + "workbookPr")?.Attribute("date1904") is "1" or "true";

        var result = new List<(int, IReadOnlyList<string>)>();
        var line = 0;

        foreach (var row in sheet.Descendants(Main + "row"))
        {
            line = (int?)row.Attribute("r") ?? line + 1;
            var values = new List<string>();

            foreach (var cell in row.Elements(Main + "c"))
            {
                var column = ColumnIndex((string?)cell.Attribute("r")) ?? values.Count;
                while (values.Count < column)
                {
                    values.Add(string.Empty);
                }

                var raw = (string?)cell.Element(Main + "v") ?? string.Empty;
                var value = (string?)cell.Attribute("t") switch
                {
                    "s" => int.TryParse(raw, out var i) && i >= 0 && i < shared.Count ? shared[i] : string.Empty,
                    "inlineStr" => cell.Element(Main + "is") is { } inline ? Text(inline) : string.Empty,
                    "str" or "d" => raw,
                    "b" => raw,
                    "e" => string.Empty,
                    _ => Number(raw, dateStyles.Contains((int?)cell.Attribute("s") ?? 0), date1904)
                };

                values.Add(value);
            }

            if (values.Any(v => !string.IsNullOrWhiteSpace(v)))
            {
                result.Add((line, values));
            }
        }

        return result;
    }

    private static XDocument? Load(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name);
        if (entry is null)
        {
            return null;
        }

        using var stream = entry.Open();
        return XDocument.Load(stream);
    }

    // Фонетические подсказки (rPh) в текст ячейки не входят.
    private static string Text(XElement element) => string.Concat(
        element.Descendants(Main + "t").Where(t => t.Parent?.Name != Main + "rPh").Select(t => t.Value));

    private static int? ColumnIndex(string? reference)
    {
        var index = 0;
        foreach (var ch in (reference ?? string.Empty).TakeWhile(char.IsAsciiLetterUpper))
        {
            index = index * 26 + (ch - 'A' + 1);
        }

        return index == 0 ? null : index - 1;
    }

    private static HashSet<int> ReadDateStyles(XDocument? styles)
    {
        var result = new HashSet<int>();
        if (styles is null)
        {
            return result;
        }

        var custom = styles.Descendants(Main + "numFmt")
            .Where(f => IsDateFormat((string?)f.Attribute("formatCode") ?? string.Empty))
            .Select(f => (int)f.Attribute("numFmtId")!)
            .ToHashSet();

        var formats = styles.Root?.Element(Main + "cellXfs")?.Elements(Main + "xf").ToList() ?? new List<XElement>();
        for (var i = 0; i < formats.Count; i++)
        {
            var id = (int?)formats[i].Attribute("numFmtId") ?? 0;
            if (id is >= 14 and <= 22 or >= 45 and <= 47 || custom.Contains(id))
            {
                result.Add(i);
            }
        }

        return result;
    }

    private static bool IsDateFormat(string code)
    {
        // Убираем литералы в кавычках, блоки [..] и экранированные символы.
        var clean = System.Text.RegularExpressions.Regex.Replace(code, "\"[^\"]*\"|\\[[^\\]]*\\]|\\\\.", string.Empty);
        return clean.IndexOfAny(new[] { 'y', 'd', 'h', 's', 'Y', 'D', 'H' }) >= 0;
    }

    private static string Number(string raw, bool isDate, bool date1904)
    {
        if (raw.Length == 0 || !double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return raw;
        }

        if (isDate && number >= 0 && number < 2958466)
        {
            if (number < 1)
            {
                return DateTime.FromOADate(number).ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            }

            var date = DateTime.FromOADate(number + (date1904 ? 1462 : 0));
            return date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        // Целые числа оставляем как есть; дроби и экспоненту приводим к обычной записи.
        return raw.IndexOfAny(new[] { '.', 'E', 'e' }) < 0
            ? raw
            : ((decimal)number).ToString(CultureInfo.InvariantCulture);
    }
}
