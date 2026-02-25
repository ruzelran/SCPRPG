using System;
using System.Collections.Generic;
using UnityEngine;

public class JobClassRow
{
    private static bool _warnedMissingTextKey;

    public int Id;
    public string NameKey;
    public string DescKey;
    public string Type;
    public bool Open;
    public List<string> ExceptionRaces = new();
    public List<string> ConditionStatTypes = new();
    public List<int> ConditionStatValues = new();
    public List<string> LevelStatTypes = new();
    public List<int> LevelStatValues = new();

    public bool IsAvailableAtCreation => !Open;

    public string GetName()
    {
        return ResolveKey(NameKey);
    }

    public string GetDesc()
    {
        return ResolveKey(DescKey);
    }

    public bool IsRaceAllowed(string raceType)
    {
        if (string.IsNullOrEmpty(raceType))
        {
            return true;
        }

        for (int i = 0; i < ExceptionRaces.Count; i++)
        {
            if (string.Equals(ExceptionRaces[i], raceType, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    public bool MeetsStatConditions(Func<string, int> statGetter)
    {
        if (statGetter == null)
        {
            return false;
        }

        int count = Math.Min(ConditionStatTypes.Count, ConditionStatValues.Count);
        for (int i = 0; i < count; i++)
        {
            string type = ConditionStatTypes[i];
            int required = ConditionStatValues[i];
            if (statGetter(type) < required)
            {
                return false;
            }
        }

        return true;
    }

    private static string ResolveKey(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        GameDatabase db = GameDatabase.Instance;
        if (db == null || !db.IsInitialized || db.TextKey == null)
        {
            if (!_warnedMissingTextKey)
            {
                _warnedMissingTextKey = true;
                Debug.LogWarning("[JobClassRow] TextKey not ready. Falling back to key.");
            }

            return key;
        }

        return db.TextKey.GetKorOrKey(key);
    }
}
