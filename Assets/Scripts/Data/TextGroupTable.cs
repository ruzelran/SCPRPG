using System;
using System.Collections.Generic;
using UnityEngine;

public class TextGroupTable : ITable
{
    private const string DefaultResourcePath = "Tables/990_textGroup";
    private static readonly IReadOnlyList<TextGroupRow> EmptyRows = Array.Empty<TextGroupRow>();

    private readonly Dictionary<int, TextGroupRow> _byId = new();
    private readonly Dictionary<string, List<TextGroupRow>> _byGroup = new(StringComparer.Ordinal);

    public string TableName => "990_textGroup";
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
            Debug.LogError("[TextGroupTable] CSV not found at Resources/" + resourcesPath + ".csv");
            return;
        }

        _byId.Clear();
        _byGroup.Clear();

        List<List<string>> records = CsvTableParser.Parse(csv.text);
        int colId = -1;
        int colGroup = -1;
        int colNameKey = -1;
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
                    colGroup = CsvTableParser.FindCol(cols, "group");
                    colNameKey = CsvTableParser.FindCol(cols, "nameKey");

                    if (colGroup < 0) colGroup = colId + 1;
                    if (colNameKey < 0) colNameKey = colId + 2;
                }

                continue;
            }

            if (colId < 0 || colId >= cols.Count)
            {
                continue;
            }

            string idCell = CsvTableParser.CleanCell(cols[colId]);
            if (!int.TryParse(idCell, out int id))
            {
                continue;
            }

            string group = CsvTableParser.GetCol(cols, colGroup);
            string nameKey = CsvTableParser.GetCol(cols, colNameKey);
            if (string.IsNullOrEmpty(group) || string.IsNullOrEmpty(nameKey))
            {
                continue;
            }

            if (_byId.ContainsKey(id))
            {
                Debug.LogWarning($"[TextGroupTable] Duplicate id skipped: {id}");
                continue;
            }

            var row = new TextGroupRow
            {
                Id = id,
                Group = group,
                NameKey = nameKey
            };

            _byId.Add(id, row);

            if (!_byGroup.TryGetValue(group, out var list))
            {
                list = new List<TextGroupRow>();
                _byGroup.Add(group, list);
            }

            list.Add(row);
        }

        if (!headerFound)
        {
            Debug.LogError("[TextGroupTable] Header parse failed: required 'id' column was not found. Load aborted.");
            _byId.Clear();
            _byGroup.Clear();
            IsLoaded = false;
            return;
        }

        IsLoaded = true;
        Debug.Log("[TextGroupTable] Loaded: " + Count);
    }

    public IReadOnlyList<TextGroupRow> GetByGroup(string group)
    {
        if (!IsLoaded) Load();
        if (string.IsNullOrEmpty(group))
        {
            return EmptyRows;
        }

        return _byGroup.TryGetValue(group, out var list) ? list : EmptyRows;
    }

    public bool TryGetRandomNameKey(string group, System.Random rng, out string nameKey)
    {
        nameKey = null;
        IReadOnlyList<TextGroupRow> rows = GetByGroup(group);
        if (rows.Count == 0)
        {
            return false;
        }

        rng ??= new System.Random();
        int index = rng.Next(rows.Count);
        nameKey = rows[index].NameKey;
        return !string.IsNullOrEmpty(nameKey);
    }

    public string GetRandomKorText(string group, System.Random rng)
    {
        if (!TryGetRandomNameKey(group, rng, out string nameKey))
        {
            return string.Empty;
        }

        GameDatabase db = GameDatabase.Instance;
        if (db == null || !db.IsInitialized || db.TextKey == null)
        {
            return nameKey;
        }

        return db.TextKey.GetKorOrKey(nameKey);
    }
}
