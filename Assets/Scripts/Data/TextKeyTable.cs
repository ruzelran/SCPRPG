using System;
using System.Collections.Generic;
using UnityEngine;

public class TextKeyTable : ITable
{
    private const string DefaultResourcePath = "Tables/991_textKey";

    public string TableName => "991_textKey";
    private readonly Dictionary<int, TextKeyRow> _byId = new();
    // key comparison is strict and case-sensitive by design.
    private readonly Dictionary<string, TextKeyRow> _byKey = new(StringComparer.Ordinal);
    private readonly HashSet<string> _missingKeyLogged = new(StringComparer.Ordinal);

    public bool IsLoaded { get; private set; }
    public int Count => _byId.Count;

    public void Load()
    {
        LoadInternal(DefaultResourcePath);
    }

    private void LoadInternal(string resourcePath)
    {
        if (IsLoaded)
        {
            return;
        }

        TextAsset csv = Resources.Load<TextAsset>(resourcePath);
        if (csv == null)
        {
            Debug.LogError("[TextKeyTable] CSV not found at Resources/" + resourcePath + ".csv");
            return;
        }

        _byId.Clear();
        _byKey.Clear();
        _missingKeyLogged.Clear();

        List<List<string>> records = CsvTableParser.Parse(csv.text);

        int colId = -1;
        int colKey = -1;
        int colKor = -1;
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
                    colKey = CsvTableParser.FindCol(cols, "key");
                    colKor = CsvTableParser.FindCol(cols, "kor");

                    // Keep same rule as existing tables: use right-side columns from id when explicit header is missing.
                    if (colKey < 0) colKey = colId + 1;
                    if (colKor < 0) colKor = colId + 2;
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

            string key = CsvTableParser.GetCol(cols, colKey);
            string kor = CsvTableParser.GetCol(cols, colKor);
            if (string.IsNullOrEmpty(key))
            {
                continue;
            }

            if (_byId.ContainsKey(id))
            {
                Debug.LogWarning($"[TextKeyTable] Duplicate id skipped: {id}");
                continue;
            }

            if (_byKey.ContainsKey(key))
            {
                Debug.LogWarning($"[TextKeyTable] Duplicate key skipped: {key}");
                continue;
            }

            var row = new TextKeyRow
            {
                Id = id,
                Key = key,
                Kor = kor
            };

            _byId.Add(id, row);
            _byKey.Add(key, row);
        }

        if (!headerFound)
        {
            Debug.LogError("[TextKeyTable] Header parse failed: required 'id' column was not found. Load aborted.");
            _byId.Clear();
            _byKey.Clear();
            IsLoaded = false;
            return;
        }

        IsLoaded = true;
        Debug.Log("[TextKeyTable] Loaded: " + Count);
    }

    public bool TryGetById(int id, out TextKeyRow row)
    {
        if (!IsLoaded) Load();
        return _byId.TryGetValue(id, out row);
    }

    public bool TryGetByKey(string key, out TextKeyRow row)
    {
        if (!IsLoaded) Load();
        if (string.IsNullOrEmpty(key))
        {
            row = null;
            return false;
        }

        return _byKey.TryGetValue(key, out row);
    }

    public bool TryGetKor(string key, out string kor)
    {
        if (string.IsNullOrEmpty(key))
        {
            kor = string.Empty;
            return false;
        }

        if (TryGetByKey(key, out TextKeyRow row))
        {
            if (!string.IsNullOrEmpty(row.Kor))
            {
                kor = row.Kor;
                return true;
            }
        }

        LogMissingKeyOnce(key);
        kor = string.Empty;
        return false;
    }

    public string GetKorOrKey(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        // Policy: if key exists but kor is null/empty, return key as fallback.
        if (TryGetKor(key, out string kor) && !string.IsNullOrEmpty(kor))
        {
            return kor;
        }

        return key;
    }

    private void LogMissingKeyOnce(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        if (!_missingKeyLogged.Add(key))
        {
            return;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.LogWarning("[TextKeyTable] Missing key: " + key + " (fallback to key)");
#endif
    }

    // Future language columns (eng/jpn...) can be mapped by enum/index without changing lookup caches.
    // Current requirement uses only kor.

}
