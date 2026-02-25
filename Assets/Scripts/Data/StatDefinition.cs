using System;
using UnityEngine;

[Serializable]
public class StatDefinition
{
    private static bool _warnedMissingTextKey;

    public int id;
    public string nameKey;
    public string type;
    public string percentageType;
    public double ratio;

    public string GetDisplayName()
    {
        // Fallback policy:
        // - NameKey is empty -> return id.ToString()
        // - TextKey database is not ready -> return NameKey
        if (string.IsNullOrEmpty(nameKey))
        {
            return id.ToString();
        }

        GameDatabase db = GameDatabase.Instance;
        if (db == null || !db.IsInitialized || db.TextKey == null)
        {
            if (!_warnedMissingTextKey)
            {
                _warnedMissingTextKey = true;
                Debug.LogWarning("[StatDefinition] TextKey not ready. Falling back to nameKey.");
            }

            return nameKey;
        }

        // Keep stat definition fields as-is; display text is resolved lazily via TextKey.
        return GameDatabase.Instance.TextKey.GetKorOrKey(nameKey);
    }
}
