using System;
using System.Collections.Generic;
using UnityEngine;

public class JobClassTable : ITable
{
    private const string DefaultResourcePath = "Tables/102_jobClass";
    private const char ArrayPrimaryDelimiter = '/';
    private const char ArrayLegacyDelimiter = '|';
    private static readonly IReadOnlyList<JobClassRow> EmptyRows = Array.Empty<JobClassRow>();

    private readonly Dictionary<int, JobClassRow> _byId = new();
    private readonly Dictionary<string, JobClassRow> _byType = new(StringComparer.Ordinal);
    private readonly List<JobClassRow> _all = new();

    public string TableName => "102_jobClass";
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
            Debug.LogError("[JobClassTable] CSV not found at Resources/" + resourcesPath + ".csv");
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
        int colOpen = -1;
        int colExceptionRace = -1;
        int colConditionStatType = -1;
        int colConditionStatValue = -1;
        int colLevelStatType = -1;
        int colLevelStatValue = -1;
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
                    colOpen = ResolveColumn(cols, colId, "open", 4);
                    colExceptionRace = ResolveColumn(cols, colId, "exceptionRace", 5);
                    colConditionStatType = ResolveColumn(cols, colId, "conditionStatType", 6);
                    colConditionStatValue = ResolveColumn(cols, colId, "conditionStatValue", 7);
                    colLevelStatType = ResolveColumn(cols, colId, "levelStatType", 8);
                    colLevelStatValue = ResolveColumn(cols, colId, "levelStatValue", 9);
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
                Debug.LogWarning($"[JobClassTable] Duplicate id skipped: {id}");
                continue;
            }

            if (_byType.ContainsKey(type))
            {
                Debug.LogWarning($"[JobClassTable] Duplicate type skipped: {type}");
                continue;
            }

            bool open = ParseOpen(CsvTableParser.GetCol(cols, colOpen), id);
            var row = new JobClassRow
            {
                Id = id,
                NameKey = CsvTableParser.GetCol(cols, colNameKey),
                DescKey = CsvTableParser.GetCol(cols, colDescKey),
                Type = type,
                Open = open
            };

            ParseStringArray(CsvTableParser.GetCol(cols, colExceptionRace), row.ExceptionRaces);
            ParsePairedArrays(
                id,
                CsvTableParser.GetCol(cols, colConditionStatType),
                CsvTableParser.GetCol(cols, colConditionStatValue),
                "condition",
                row.ConditionStatTypes,
                row.ConditionStatValues);
            ParsePairedArrays(
                id,
                CsvTableParser.GetCol(cols, colLevelStatType),
                CsvTableParser.GetCol(cols, colLevelStatValue),
                "level",
                row.LevelStatTypes,
                row.LevelStatValues);

            _byId.Add(id, row);
            _byType.Add(type, row);
            _all.Add(row);
        }

        if (!headerFound)
        {
            Debug.LogError("[JobClassTable] Header parse failed: required 'id' column was not found. Load aborted.");
            _byId.Clear();
            _byType.Clear();
            _all.Clear();
            IsLoaded = false;
            return;
        }

        IsLoaded = true;
        Debug.Log("[JobClassTable] Loaded: " + Count);
    }

    public bool TryGetById(int id, out JobClassRow row)
    {
        if (!IsLoaded) Load();
        return _byId.TryGetValue(id, out row);
    }

    public bool TryGetByType(string type, out JobClassRow row)
    {
        if (!IsLoaded) Load();
        if (string.IsNullOrEmpty(type))
        {
            row = null;
            return false;
        }

        return _byType.TryGetValue(type, out row);
    }

    public IReadOnlyList<JobClassRow> GetAll()
    {
        if (!IsLoaded) Load();
        return _all.Count == 0 ? EmptyRows : _all;
    }

    public List<JobClassRow> GetAvailableAtCreation(string raceType, Func<string, int> statGetter)
    {
        if (!IsLoaded) Load();
        var result = new List<JobClassRow>();
        for (int i = 0; i < _all.Count; i++)
        {
            JobClassRow row = _all[i];
            if (!row.IsAvailableAtCreation) continue;
            if (!row.IsRaceAllowed(raceType)) continue;
            if (!row.MeetsStatConditions(statGetter)) continue;
            result.Add(row);
        }

        return result;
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
            Debug.LogWarning($"[JobClassTable] '{name}' column not found. Fallback to id+{offsetFromId} column.");
            return fallback;
        }

        Debug.LogWarning($"[JobClassTable] '{name}' column not found and fallback(id+{offsetFromId}) out of range.");
        return -1;
    }

    private static bool ParseOpen(string cell, int id)
    {
        if (string.Equals(cell, "0", StringComparison.Ordinal))
        {
            return false;
        }

        if (string.Equals(cell, "1", StringComparison.Ordinal))
        {
            return true;
        }

        if (bool.TryParse(cell, out bool parsed))
        {
            return parsed;
        }

        Debug.LogWarning($"[JobClassTable] Invalid open value. id={id}, value='{cell}', fallback=false");
        return false;
    }

    private static void ParsePairedArrays(
        int id,
        string typeRaw,
        string valueRaw,
        string tag,
        List<string> outTypes,
        List<int> outValues)
    {
        outTypes.Clear();
        outValues.Clear();

        if (string.IsNullOrEmpty(typeRaw) || string.IsNullOrEmpty(valueRaw))
        {
            return;
        }

        List<string> typeTokens = SplitTokens(typeRaw);
        List<string> valueTokens = SplitTokens(valueRaw);
        int count = Math.Min(typeTokens.Count, valueTokens.Count);

        if (typeTokens.Count != valueTokens.Count)
        {
            Debug.LogWarning($"[JobClassTable] {tag} length mismatch. id={id}, types={typeTokens.Count}, values={valueTokens.Count}");
        }

        for (int i = 0; i < count; i++)
        {
            if (!int.TryParse(valueTokens[i], out int value))
            {
                continue;
            }

            outTypes.Add(typeTokens[i]);
            outValues.Add(value);
        }
    }

    private static void ParseStringArray(string raw, List<string> outValues)
    {
        outValues.Clear();
        if (string.IsNullOrEmpty(raw))
        {
            return;
        }

        List<string> tokens = SplitTokens(raw);
        for (int i = 0; i < tokens.Count; i++)
        {
            outValues.Add(tokens[i]);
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
