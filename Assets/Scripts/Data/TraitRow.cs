using System.Collections.Generic;
using UnityEngine;

public class TraitRow
{
    private static bool _warnedMissingTextKey;

    public int Id;
    public string NameKey;
    public string DescKey;
    public string NickNameKey;
    public int Rarity;
    public List<string> BonusStatTypes = new();
    public List<int> BonusStatValues = new();
    public List<int> SkillIds = new();

    public bool HasNickName => !string.IsNullOrEmpty(NickNameKey);

    public string GetName()
    {
        return ResolveKey(NameKey);
    }

    public string GetDesc()
    {
        return ResolveKey(DescKey);
    }

    public string GetNickName()
    {
        if (string.IsNullOrEmpty(NickNameKey))
        {
            return string.Empty;
        }

        return ResolveKey(NickNameKey);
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
                Debug.LogWarning("[TraitRow] TextKey not ready. Falling back to key.");
            }

            return key;
        }

        return db.TextKey.GetKorOrKey(key);
    }
}
