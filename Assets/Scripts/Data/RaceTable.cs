using System;
using System.Collections.Generic;
using UnityEngine;

public class RaceTable : ITable
{
    private const string DefaultResourcePath = "Tables/101_race";
    private const char BonusSplitPrimaryDelimiter = '/';
    private const char BonusSplitLegacyDelimiter = '|';
    private static readonly IReadOnlyList<RaceRow> EmptyRows = Array.Empty<RaceRow>();

    private readonly Dictionary<int, RaceRow> _byId = new();
    private readonly Dictionary<string, RaceRow> _byType = new(StringComparer.Ordinal);
    private readonly List<RaceRow> _all = new();

    public string TableName => "101_race";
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
            Debug.LogError("[RaceTable] CSV not found at Resources/" + resourcesPath + ".csv");
            return;
        }

        _byId.Clear();
        _byType.Clear();
        _all.Clear();

        List<List<string>> records = CsvTableParser.Parse(csv.text);
        int colId = -1;
        int colNameKey = -1;
        int colDescKey = -1;
        int colType = -1;
        int colStr = -1;
        int colDex = -1;
        int colCon = -1;
        int colSpi = -1;
        int colInt = -1;
        int colWit = -1;
        int colCha = -1;
        int colLuk = -1;
        int colMinRandomStat = -1;
        int colMaxRandomStat = -1;
        int colBonusStatType = -1;
        int colBonusStatValue = -1;
        int colTraitGroup = -1;
        int colMaxTrait = -1;
        int colFirstNameGroup = -1;
        int colLastNameGroup = -1;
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
                    colType = ResolveColumn(cols, colId, "type", 3);
                    colStr = ResolveColumn(cols, colId, "STR", 4);
                    colDex = ResolveColumn(cols, colId, "DEX", 5);
                    colCon = ResolveColumn(cols, colId, "CON", 6);
                    colSpi = ResolveColumn(cols, colId, "SPI", 7);
                    colInt = ResolveColumn(cols, colId, "INT", 8);
                    colWit = ResolveColumn(cols, colId, "WIT", 9);
                    colCha = ResolveColumn(cols, colId, "CHA", 10);
                    colLuk = ResolveColumn(cols, colId, "LUK", 11);
                    colMinRandomStat = ResolveColumn(cols, colId, "minRandomStat", 12);
                    colMaxRandomStat = ResolveColumn(cols, colId, "maxRandomStat", 13);
                    colBonusStatType = ResolveColumn(cols, colId, "bonusStatType", 14);
                    colBonusStatValue = ResolveColumn(cols, colId, "bonusStatValue", 15);
                    colTraitGroup = ResolveColumn(cols, colId, "traitGroup", 16);
                    colMaxTrait = ResolveColumn(cols, colId, "maxTrait", 17);
                    colFirstNameGroup = ResolveColumn(cols, colId, "firstNameGroup", 18);
                    colLastNameGroup = ResolveColumn(cols, colId, "lastNameGroup", 19);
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

            string type = CsvTableParser.GetCol(cols, colType);
            if (string.IsNullOrEmpty(type))
            {
                continue;
            }

            if (_byId.ContainsKey(id))
            {
                Debug.LogWarning($"[RaceTable] Duplicate id skipped: {id}");
                continue;
            }

            if (_byType.ContainsKey(type))
            {
                Debug.LogWarning($"[RaceTable] Duplicate type skipped: {type}");
                continue;
            }

            var row = new RaceRow
            {
                Id = id,
                NameKey = CsvTableParser.GetCol(cols, colNameKey),
                DescKey = CsvTableParser.GetCol(cols, colDescKey),
                Type = type,
                STR = ParseInt(cols, colStr),
                DEX = ParseInt(cols, colDex),
                CON = ParseInt(cols, colCon),
                SPI = ParseInt(cols, colSpi),
                INT = ParseInt(cols, colInt),
                WIT = ParseInt(cols, colWit),
                CHA = ParseInt(cols, colCha),
                LUK = ParseInt(cols, colLuk),
                MinRandomStat = ParseInt(cols, colMinRandomStat),
                MaxRandomStat = ParseInt(cols, colMaxRandomStat),
                TraitGroup = CsvTableParser.GetCol(cols, colTraitGroup),
                MaxTrait = ParseInt(cols, colMaxTrait),
                FirstNameGroup = CsvTableParser.GetCol(cols, colFirstNameGroup),
                LastNameGroup = CsvTableParser.GetCol(cols, colLastNameGroup)
            };

            ParseBonusStats(
                id,
                CsvTableParser.GetCol(cols, colBonusStatType),
                CsvTableParser.GetCol(cols, colBonusStatValue),
                row.BonusStatTypes,
                row.BonusStatValues);

            _byId.Add(id, row);
            _byType.Add(type, row);
            _all.Add(row);
        }

        if (!headerFound)
        {
            Debug.LogError("[RaceTable] Header parse failed: required 'id' column was not found. Load aborted.");
            _byId.Clear();
            _byType.Clear();
            _all.Clear();
            IsLoaded = false;
            return;
        }

        IsLoaded = true;
        Debug.Log("[RaceTable] Loaded: " + Count);
    }

    public bool TryGetById(int id, out RaceRow row)
    {
        if (!IsLoaded) Load();
        return _byId.TryGetValue(id, out row);
    }

    public bool TryGetByType(string type, out RaceRow row)
    {
        if (!IsLoaded) Load();
        if (string.IsNullOrEmpty(type))
        {
            row = null;
            return false;
        }

        return _byType.TryGetValue(type, out row);
    }

    public IReadOnlyList<RaceRow> GetAll()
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
            Debug.LogWarning($"[RaceTable] '{name}' column not found. Fallback to id+{offsetFromId} column.");
            return fallback;
        }

        Debug.LogWarning($"[RaceTable] '{name}' column not found and fallback(id+{offsetFromId}) out of range.");
        return -1;
    }

    private static int ParseInt(List<string> cols, int index)
    {
        string cell = CsvTableParser.GetCol(cols, index);
        if (int.TryParse(cell, out int value))
        {
            return value;
        }

        return 0;
    }

    private static void ParseBonusStats(
        int raceId,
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

        List<string> typeTokens = SplitBonusTokens(bonusTypeRaw);
        List<string> valueTokens = SplitBonusTokens(bonusValueRaw);
        int count = Math.Min(typeTokens.Count, valueTokens.Count);

        if (typeTokens.Count != valueTokens.Count)
        {
            Debug.LogWarning($"[RaceTable] bonus stat length mismatch. id={raceId}, types={typeTokens.Count}, values={valueTokens.Count}");
        }

        for (int i = 0; i < count; i++)
        {
            string type = typeTokens[i];
            string valueText = valueTokens[i];
            if (string.IsNullOrEmpty(type))
            {
                continue;
            }

            if (!int.TryParse(valueText, out int value))
            {
                continue;
            }

            outTypes.Add(type);
            outValues.Add(value);
        }
    }

    private static List<string> SplitBonusTokens(string raw)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(raw))
        {
            return result;
        }

        char delimiter = '\0';
        if (raw.IndexOf(BonusSplitPrimaryDelimiter) >= 0)
        {
            delimiter = BonusSplitPrimaryDelimiter;
        }
        else if (raw.IndexOf(BonusSplitLegacyDelimiter) >= 0)
        {
            delimiter = BonusSplitLegacyDelimiter;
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
