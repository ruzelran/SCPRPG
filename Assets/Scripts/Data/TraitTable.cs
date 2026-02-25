using System;
using System.Collections.Generic;
using UnityEngine;

public class TraitTable : ITable
{
    private const string DefaultResourcePath = "Tables/112_trait";
    private const char ArrayPrimaryDelimiter = '/';
    private const char ArrayLegacyDelimiter = '|';
    private static readonly IReadOnlyList<TraitRow> EmptyRows = Array.Empty<TraitRow>();

    private readonly Dictionary<int, TraitRow> _byId = new();
    private readonly List<TraitRow> _all = new();

    public string TableName => "112_trait";
    public bool IsLoaded { get; private set; }
    public int Count => _byId.Count;

    public void Load()
    {
        LoadInternal(DefaultResourcePath);
    }

    private void LoadInternal(string resourcesPath)
    {
        if (IsLoaded)
        {
            return;
        }

        TextAsset csv = Resources.Load<TextAsset>(resourcesPath);
        if (csv == null)
        {
            Debug.LogError("[TraitTable] CSV not found at Resources/" + resourcesPath + ".csv");
            return;
        }

        _byId.Clear();
        _all.Clear();

        List<List<string>> records = CsvTableParser.Parse(csv.text);
        int colId = -1;
        int colNameKey = -1;
        int colDescKey = -1;
        int colNickNameKey = -1;
        int colRarity = -1;
        int colBonusType = -1;
        int colBonusValue = -1;
        int colSkillId = -1;
        bool headerFound = false;

        for (int i = 0; i < records.Count; i++)
        {
            List<string> cols = records[i];
            if (cols == null || cols.Count == 0)
            {
                continue;
            }

            if (!headerFound)
            {
                CsvTableParser.NormalizeHeaderFirstToken(cols);
                int maybeId = CsvTableParser.FindCol(cols, "id");
                if (maybeId >= 0)
                {
                    headerFound = true;
                    colId = maybeId;
                    colNameKey = ResolveColumn(cols, colId, "nameKey", 1);
                    colDescKey = ResolveColumn(cols, colId, "descKey", 2);
                    colNickNameKey = ResolveColumn(cols, colId, "nickNameKey", 3);
                    colRarity = ResolveColumn(cols, colId, "rarity", 4);
                    colBonusType = ResolveColumn(cols, colId, "bonusStatType", 5);
                    colBonusValue = ResolveColumn(cols, colId, "bonusStatValue", 6);
                    colSkillId = ResolveColumn(cols, colId, "skillId", 7);
                }

                continue;
            }

            if (colId < 0 || colId >= cols.Count)
            {
                continue;
            }

            string idCell = CsvTableParser.GetCol(cols, colId);
            if (!int.TryParse(idCell, out int id))
            {
                continue;
            }

            if (_byId.ContainsKey(id))
            {
                Debug.LogWarning($"[TraitTable] Duplicate id skipped: {id}");
                continue;
            }

            var row = new TraitRow
            {
                Id = id,
                NameKey = CsvTableParser.GetCol(cols, colNameKey),
                DescKey = CsvTableParser.GetCol(cols, colDescKey),
                NickNameKey = CsvTableParser.GetCol(cols, colNickNameKey),
                Rarity = ParseInt(cols, colRarity)
            };

            ParseBonusArrays(
                id,
                CsvTableParser.GetCol(cols, colBonusType),
                CsvTableParser.GetCol(cols, colBonusValue),
                row.BonusStatTypes,
                row.BonusStatValues);

            ParseIntArray(CsvTableParser.GetCol(cols, colSkillId), row.SkillIds);

            _byId.Add(id, row);
            _all.Add(row);
        }

        if (!headerFound)
        {
            Debug.LogError("[TraitTable] Header parse failed: required 'id' column was not found. Load aborted.");
            _byId.Clear();
            _all.Clear();
            IsLoaded = false;
            return;
        }

        IsLoaded = true;
        Debug.Log("[TraitTable] Loaded: " + Count);
    }

    public bool TryGetById(int id, out TraitRow row)
    {
        if (!IsLoaded) Load();
        return _byId.TryGetValue(id, out row);
    }

    public IReadOnlyList<TraitRow> GetAll()
    {
        if (!IsLoaded) Load();
        return _all.Count == 0 ? EmptyRows : _all;
    }

    private static int ResolveColumn(List<string> header, int colId, string name, int offsetFromId)
    {
        int headerCol = CsvTableParser.FindCol(header, name);
        if (headerCol >= 0)
        {
            return headerCol;
        }

        int fallback = colId + offsetFromId;
        if (fallback < header.Count)
        {
            Debug.LogWarning($"[TraitTable] '{name}' column not found. Fallback to id+{offsetFromId} column.");
            return fallback;
        }

        Debug.LogWarning($"[TraitTable] '{name}' column not found and fallback(id+{offsetFromId}) out of range.");
        return -1;
    }

    private static int ParseInt(List<string> cols, int index)
    {
        string cell = CsvTableParser.GetCol(cols, index);
        return int.TryParse(cell, out int value) ? value : 0;
    }

    private static void ParseBonusArrays(
        int id,
        string bonusTypeRaw,
        string bonusValueRaw,
        List<string> outTypes,
        List<int> outValues)
    {
        outTypes.Clear();
        outValues.Clear();

        if (string.IsNullOrEmpty(bonusTypeRaw) || string.IsNullOrEmpty(bonusValueRaw))
        {
            return;
        }

        List<string> typeTokens = SplitTokens(bonusTypeRaw);
        List<string> valueTokens = SplitTokens(bonusValueRaw);
        int count = Math.Min(typeTokens.Count, valueTokens.Count);

        if (typeTokens.Count != valueTokens.Count)
        {
            Debug.LogWarning($"[TraitTable] bonus length mismatch. id={id}, types={typeTokens.Count}, values={valueTokens.Count}");
        }

        for (int i = 0; i < count; i++)
        {
            if (string.IsNullOrEmpty(typeTokens[i]))
            {
                continue;
            }

            if (!int.TryParse(valueTokens[i], out int value))
            {
                continue;
            }

            outTypes.Add(typeTokens[i]);
            outValues.Add(value);
        }
    }

    private static void ParseIntArray(string raw, List<int> outValues)
    {
        outValues.Clear();
        if (string.IsNullOrEmpty(raw))
        {
            return;
        }

        List<string> tokens = SplitTokens(raw);
        for (int i = 0; i < tokens.Count; i++)
        {
            if (int.TryParse(tokens[i], out int value))
            {
                outValues.Add(value);
            }
        }
    }

    private static List<string> SplitTokens(string raw)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(raw))
        {
            return result;
        }

        char delimiter = '\0';
        if (raw.IndexOf(ArrayPrimaryDelimiter) >= 0)
        {
            delimiter = ArrayPrimaryDelimiter;
        }
        else if (raw.IndexOf(ArrayLegacyDelimiter) >= 0)
        {
            delimiter = ArrayLegacyDelimiter;
        }

        string[] tokens = delimiter == '\0' ? new[] { raw } : raw.Split(delimiter);
        for (int i = 0; i < tokens.Length; i++)
        {
            string token = CsvTableParser.CleanCell(tokens[i]).Trim();
            if (string.IsNullOrEmpty(token))
            {
                continue;
            }

            result.Add(token);
        }

        return result;
    }
}
