using System.Text;

namespace NextGenMinds.Evals;

/// <summary>Reads CSV text (RFC 4180: quoted fields, doubled quotes, line breaks inside quotes) into rows of fields.</summary>
internal static class CsvReader
{
    public static IReadOnlyList<IReadOnlyList<string>> Read(string text)
    {
        var rows = new List<IReadOnlyList<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    field.Append(c);
                }

                continue;
            }

            switch (c)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    row.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    EndRow(rows, row, field);
                    row = [];
                    break;
                default:
                    field.Append(c);
                    break;
            }
        }

        EndRow(rows, row, field);
        return rows;
    }

    // A completely empty line is not a row.
    private static void EndRow(List<IReadOnlyList<string>> rows, List<string> row, StringBuilder field)
    {
        if (row.Count == 0 && field.Length == 0)
        {
            return;
        }

        row.Add(field.ToString());
        field.Clear();
        rows.Add(row);
    }
}
