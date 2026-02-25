using System;
using System.Collections.Generic;
using UnityEngine;

public static class StatTable
{
    public static Dictionary<string, StatDefinition> ByType = new();
    public static Dictionary<int, StatDefinition> ById = new();

    public static bool IsLoaded = false;

    public static void Load(string resourcePath = "Tables/3_stat")
    {
        if (IsLoaded) return;

        TextAsset csv = Resources.Load<TextAsset>(resourcePath);
        if (csv == null)
        {
            Debug.LogError("CSV not found at Resources/" + resourcePath + ".csv");
            return;
        }

        ByType.Clear();
        ById.Clear();

        List<List<string>> records = CsvTableParser.Parse(csv.text);

        int colId = -1;
        int colNameKey = -1;
        int colType = -1;
        int colPerType = -1;
        int colRatio = -1;

        bool headerFound = false;

        for (int i = 0; i < records.Count; i++)
        {
            List<string> cols = records[i];
            if (cols == null || cols.Count == 0) continue;

            if (!headerFound)
            {
                CsvTableParser.NormalizeHeaderFirstToken(cols);
                int maybeId = CsvTableParser.FindCol(cols, "id");
                if (maybeId >= 0)
                {
                    headerFound = true;

                    colId = maybeId;
                    colNameKey = CsvTableParser.FindCol(cols, "nameKey");
                    colType = CsvTableParser.FindCol(cols, "type");
                    colPerType = CsvTableParser.FindCol(cols, "percentageType");
                    colRatio = CsvTableParser.FindCol(cols, "ratio");

                    // Keep legacy rule: if nameKey header is missing, try id+1.
                    if (colNameKey < 0)
                    {
                        int fallback = colId + 1;
                        if (fallback < cols.Count)
                        {
                            colNameKey = fallback;
                            Debug.LogWarning("[StatTable] nameKey column not found. Fallback to id+1 column.");
                        }
                        else
                        {
                            Debug.LogWarning("[StatTable] nameKey column not found and id+1 fallback is out of range.");
                        }
                    }

                    if (colType < 0)
                    {
                        colType = colNameKey >= 0 ? colId + 2 : colId + 1;
                    }

                    continue;
                }

                continue;
            }

            if (colId < 0 || colId >= cols.Count) continue;

            string idCell = CsvTableParser.CleanCell(cols[colId]);
            if (!int.TryParse(idCell, out int id))
            {
                continue;
            }

            string nameKey = CsvTableParser.GetCol(cols, colNameKey);
            string type = CsvTableParser.GetCol(cols, colType);
            if (string.IsNullOrEmpty(type)) continue;

            string percentageType = CsvTableParser.GetCol(cols, colPerType);
            string ratioStr = CsvTableParser.GetCol(cols, colRatio);

            double ratio = 0;
            if (!string.IsNullOrEmpty(ratioStr))
            {
                double.TryParse(
                    ratioStr,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out ratio);
            }

            var def = new StatDefinition
            {
                id = id,
                nameKey = nameKey,
                type = type,
                percentageType = percentageType,
                ratio = ratio
            };

            ById[id] = def;
            ByType[type] = def;
        }

        if (!headerFound)
        {
            Debug.LogError("[StatTable] Header parse failed: required 'id' column was not found. Load aborted.");
            ByType.Clear();
            ById.Clear();
            IsLoaded = false;
            return;
        }

        IsLoaded = true;
        Debug.Log("[StatTable] Loaded: " + ById.Count + " rows");
    }

    public static string GetPercentageType(string type)
    {
        if (!IsLoaded) Load();
        return ByType.TryGetValue(type, out var def) ? def.percentageType : "";
    }

    public static string GetDisplayNameById(int statId)
    {
        if (!IsLoaded) Load();
        if (ById.TryGetValue(statId, out var def))
        {
            return def.GetDisplayName();
        }

        return statId.ToString();
    }
}
