using System;
using System.Collections.Generic;
using System.Text;

public static class CsvTableParser
{
    public static List<List<string>> Parse(string text)
    {
        var records = new List<List<string>>();
        if (string.IsNullOrEmpty(text))
        {
            return records;
        }

        var row = new List<string>();
        var cell = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    bool escapedQuote = i + 1 < text.Length && text[i + 1] == '"';
                    if (escapedQuote)
                    {
                        cell.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    cell.Append(c);
                }

                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
                continue;
            }

            if (c == ',')
            {
                row.Add(cell.ToString());
                cell.Length = 0;
                continue;
            }

            if (c == '\n')
            {
                row.Add(cell.ToString());
                cell.Length = 0;
                records.Add(row);
                row = new List<string>();
                continue;
            }

            if (c == '\r')
            {
                continue;
            }

            cell.Append(c);
        }

        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString());
            records.Add(row);
        }

        return records;
    }

    public static void NormalizeHeaderFirstToken(List<string> cols)
    {
        if (cols == null || cols.Count == 0 || string.IsNullOrEmpty(cols[0]))
        {
            return;
        }

        cols[0] = cols[0].TrimStart('\uFEFF');
    }

    public static int FindCol(List<string> header, string name)
    {
        if (header == null)
        {
            return -1;
        }

        for (int i = 0; i < header.Count; i++)
        {
            if (CleanCell(header[i]).Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    public static string GetCol(List<string> cols, int index)
    {
        if (cols == null || index < 0 || index >= cols.Count)
        {
            return string.Empty;
        }

        return CleanCell(cols[index]);
    }

    public static string CleanCell(string cell)
    {
        if (string.IsNullOrEmpty(cell))
        {
            return string.Empty;
        }

        return cell.Trim().Trim('\r').Trim('\uFEFF');
    }
}
