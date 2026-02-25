using System;
using System.Collections.Generic;
using UnityEngine;

public class TraitGroupTable : ITable
{
    private const string DefaultResourcePath = "Tables/111_traitGroup";
    private static readonly IReadOnlyList<TraitGroupRow> EmptyRows = Array.Empty<TraitGroupRow>();

    private readonly Dictionary<int, TraitGroupRow> _byId = new();
    private readonly Dictionary<string, List<TraitGroupRow>> _byGroup = new(StringComparer.Ordinal);

    public string TableName => "111_traitGroup";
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
            Debug.LogError("[TraitGroupTable] CSV not found at Resources/" + resourcesPath + ".csv");
            return;
        }

        _byId.Clear();
        _byGroup.Clear();

        List<List<string>> records = CsvTableParser.Parse(csv.text);
        int colId = -1;
        int colGroup = -1;
        int colTraitId = -1;
        int colRateValue = -1;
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
                    colTraitId = CsvTableParser.FindCol(cols, "traitId");
                    colRateValue = CsvTableParser.FindCol(cols, "rateValue");

                    if (colGroup < 0) colGroup = colId + 1;
                    if (colTraitId < 0) colTraitId = colId + 2;
                    if (colRateValue < 0) colRateValue = colId + 3;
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
            string traitIdCell = CsvTableParser.GetCol(cols, colTraitId);
            string rateCell = CsvTableParser.GetCol(cols, colRateValue);

            if (string.IsNullOrEmpty(group) || !int.TryParse(traitIdCell, out int traitId) || !int.TryParse(rateCell, out int rateValue))
            {
                continue;
            }

            if (_byId.ContainsKey(id))
            {
                Debug.LogWarning($"[TraitGroupTable] Duplicate id skipped: {id}");
                continue;
            }

            var row = new TraitGroupRow
            {
                Id = id,
                Group = group,
                TraitId = traitId,
                RateValue = rateValue
            };

            _byId.Add(id, row);
            if (!_byGroup.TryGetValue(group, out var list))
            {
                list = new List<TraitGroupRow>();
                _byGroup.Add(group, list);
            }

            list.Add(row);
        }

        if (!headerFound)
        {
            Debug.LogError("[TraitGroupTable] Header parse failed: required 'id' column was not found. Load aborted.");
            _byId.Clear();
            _byGroup.Clear();
            IsLoaded = false;
            return;
        }

        IsLoaded = true;
        Debug.Log("[TraitGroupTable] Loaded: " + Count);
    }

    public IReadOnlyList<TraitGroupRow> GetByGroup(string group)
    {
        if (!IsLoaded) Load();
        if (string.IsNullOrEmpty(group))
        {
            return EmptyRows;
        }

        return _byGroup.TryGetValue(group, out var list) ? list : EmptyRows;
    }

    public List<int> PickTraits(string group, int count, System.Random rng)
    {
        var picked = new List<int>();
        if (count <= 0)
        {
            return picked;
        }

        rng ??= new System.Random();
        IReadOnlyList<TraitGroupRow> source = GetByGroup(group);
        var candidates = new List<TraitGroupRow>();

        for (int i = 0; i < source.Count; i++)
        {
            TraitGroupRow row = source[i];
            if (row.RateValue <= 0)
            {
                Debug.LogWarning($"[TraitGroupTable] rateValue <= 0 skipped: id={row.Id}, traitId={row.TraitId}, group={row.Group}");
                continue;
            }

            candidates.Add(row);
        }

        if (candidates.Count < count)
        {
            Debug.LogWarning($"[TraitGroupTable] Candidate count is smaller than requested. group={group}, requested={count}, available={candidates.Count}");
        }

        int targetCount = Math.Min(count, candidates.Count);
        for (int pick = 0; pick < targetCount; pick++)
        {
            int totalWeight = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                totalWeight += candidates[i].RateValue;
            }

            if (totalWeight <= 0)
            {
                break;
            }

            int roll = rng.Next(totalWeight);
            int accum = 0;
            int selectedIndex = -1;
            for (int i = 0; i < candidates.Count; i++)
            {
                accum += candidates[i].RateValue;
                if (roll < accum)
                {
                    selectedIndex = i;
                    break;
                }
            }

            if (selectedIndex < 0)
            {
                break;
            }

            picked.Add(candidates[selectedIndex].TraitId);
            candidates.RemoveAt(selectedIndex);
        }

        return picked;
    }
}
