using System;
using System.Collections.Generic;
using UnityEngine;

public class AttributeTable : ITable
{
    private const string DefaultResourcePath = "Tables/4_attribute";

    public string TableName => "4_attribute";
    private readonly Dictionary<int, AttributeRow> _byId = new();
    private readonly Dictionary<string, AttributeRow> _byType = new(StringComparer.Ordinal);
    private readonly Dictionary<AttributeType, AttributeRow> _byEnumType = new();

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
            Debug.LogError("[AttributeTable] CSV not found at Resources/" + resourcesPath + ".csv");
            return;
        }

        _byId.Clear();
        _byType.Clear();
        _byEnumType.Clear();

        List<List<string>> records = CsvTableParser.Parse(csv.text);
        int colId = -1;
        int colNameKey = -1;
        int colType = -1;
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
                    colNameKey = CsvTableParser.FindCol(cols, "nameKey");
                    colType = CsvTableParser.FindCol(cols, "type");

                    if (colNameKey < 0) colNameKey = colId + 1;
                    if (colType < 0) colType = colId + 2;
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

            string nameKey = CsvTableParser.GetCol(cols, colNameKey);
            string typeRaw = CsvTableParser.GetCol(cols, colType);
            if (string.IsNullOrEmpty(nameKey) || string.IsNullOrEmpty(typeRaw))
            {
                continue;
            }

            if (_byId.ContainsKey(id))
            {
                Debug.LogWarning($"[AttributeTable] Duplicate id skipped: {id}");
                continue;
            }

            if (_byType.ContainsKey(typeRaw))
            {
                Debug.LogWarning($"[AttributeTable] Duplicate type skipped: {typeRaw}");
                continue;
            }

            AttributeType type = AttributeType.Unknown;
            if (!Enum.TryParse(typeRaw, false, out type))
            {
                type = AttributeType.Unknown;
                Debug.LogWarning($"[AttributeTable] Unknown type='{typeRaw}' (id={id}, nameKey={nameKey})");
            }

            var row = new AttributeRow
            {
                Id = id,
                NameKey = nameKey,
                TypeRaw = typeRaw,
                Type = type
            };

            _byId.Add(id, row);
            _byType.Add(typeRaw, row);
            // Unknown is not cached in enum index to avoid ambiguous lookups for invalid source values.
            if (type != AttributeType.Unknown && !_byEnumType.ContainsKey(type))
            {
                _byEnumType.Add(type, row);
            }
        }

        if (!headerFound)
        {
            Debug.LogError("[AttributeTable] Header parse failed: required 'id' column was not found. Load aborted.");
            _byId.Clear();
            _byType.Clear();
            _byEnumType.Clear();
            IsLoaded = false;
            return;
        }

        IsLoaded = true;
        Debug.Log("[AttributeTable] Loaded: " + Count);
    }

    public bool TryGetById(int id, out AttributeRow row)
    {
        if (!IsLoaded) Load();
        return _byId.TryGetValue(id, out row);
    }

    public bool TryGetByType(string type, out AttributeRow row)
    {
        if (!IsLoaded) Load();
        if (string.IsNullOrEmpty(type))
        {
            row = null;
            return false;
        }

        return _byType.TryGetValue(type, out row);
    }

    public bool TryGetByType(AttributeType type, out AttributeRow row)
    {
        if (!IsLoaded) Load();
        return _byEnumType.TryGetValue(type, out row);
    }
}
