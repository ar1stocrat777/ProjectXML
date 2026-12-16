using System.Text;

namespace ProjectXML.Core.Import;

/// <summary>Разбор CSV с поддержкой кавычек и автоопределением разделителя.</summary>
internal static class CsvTokenizer
{
    public static char DetectDelimiter(string text)
    {
        var header = text.Split('\n').FirstOrDefault(l => !string.IsNullOrWhiteSpace(l)) ?? string.Empty;
        var candidates = new[] { ';', '\t', ',' };
        var best = ';';
        var bestCount = -1;

        foreach (var candidate in candidates)
        {
            var count = header.Count(c => c == candidate);
            if (count > bestCount)
            {
                best = candidate;
                bestCount = count;
            }
        }

        return best;
    }

    public static List<List<string>> Parse(string text, char delimiter)
    {
        var rows = new List<List<string>>();
        var currentRow = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }

                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == delimiter)
            {
                currentRow.Add(field.ToString());
                field.Clear();
            }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                EndRow();
            }
            else
            {
                field.Append(c);
            }
        }

        if (inQuotes)
        {
            throw new FormatException("Некорректный CSV: не закрыта кавычка.");
        }

        EndRow();
        return rows;

        void EndRow()
        {
            currentRow.Add(field.ToString());
            field.Clear();

            if (currentRow.Any(v => !string.IsNullOrWhiteSpace(v)))
            {
                rows.Add(new List<string>(currentRow));
            }

            currentRow.Clear();
        }
    }
}
