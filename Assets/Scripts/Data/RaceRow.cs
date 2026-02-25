using System.Collections.Generic;
using UnityEngine;

public class RaceRow
{
    private static bool _warnedMissingTextKey;

    public int Id;
    public string NameKey;
    public string DescKey;
    public string Type;

    public int STR;
    public int DEX;
    public int CON;
    public int SPI;
    public int INT;
    public int WIT;
    public int CHA;
    public int LUK;

    public int MinRandomStat;
    public int MaxRandomStat;

    public List<string> BonusStatTypes = new();
    public List<int> BonusStatValues = new();

    public string TraitGroup;
    public int MaxTrait;
    public string FirstNameGroup;
    public string LastNameGroup;

    public string GetName()
    {
        return ResolveNameKey(NameKey);
    }

    public string GetDesc()
    {
        return ResolveNameKey(DescKey);
    }

    private static string ResolveNameKey(string key)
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
                Debug.LogWarning("[RaceRow] TextKey not ready. Falling back to key.");
            }

            return key;
        }

        return db.TextKey.GetKorOrKey(key);
    }
}
