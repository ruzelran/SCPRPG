using UnityEngine;

public class AttributeRow
{
    private static bool _warnedMissingDb;

    public int Id;
    public string NameKey;
    public string TypeRaw;
    public AttributeType Type;

    public string GetDisplayName()
    {
        return GetDisplayName(ResolveDisplayNameFromDatabase);
    }

    public string GetDisplayName(System.Func<string, string> resolver)
    {
        if (resolver == null)
        {
            return NameKey;
        }

        string resolved = resolver(NameKey);
        if (string.IsNullOrEmpty(resolved))
        {
            return NameKey;
        }

        return resolved;
    }

    private static string ResolveDisplayNameFromDatabase(string nameKey)
    {
        if (string.IsNullOrEmpty(nameKey))
        {
            return nameKey;
        }

        GameDatabase db = GameDatabase.Instance;
        if (db == null || !db.IsInitialized || db.TextKey == null)
        {
            if (!_warnedMissingDb)
            {
                _warnedMissingDb = true;
                Debug.LogWarning("[AttributeRow] GameDatabase/TextKey not ready. Falling back to NameKey.");
            }

            return nameKey;
        }

        return GameDatabase.Instance.TextKey.GetKorOrKey(nameKey);
    }
}
