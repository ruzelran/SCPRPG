using UnityEngine;

public class TextKeyTableTest : MonoBehaviour
{
    private void Start()
    {
        GameDatabase db = GameDatabase.Instance;
        if (db == null)
        {
            Debug.LogError("[TextKeyTableTest] GameDatabase not found.");
            return;
        }

        if (!db.IsInitialized)
        {
            Debug.LogWarning("[TextKeyTableTest] GameDatabase is not initialized.");
            return;
        }

        if (db.TextKey == null || !db.TextKey.IsLoaded)
        {
            Debug.LogWarning("[TextKeyTableTest] TextKeyTable is not available.");
            return;
        }

        const string existingKey = "4002005_NAME";
        if (db.TextKey.TryGetKor(existingKey, out string kor))
        {
            Debug.Log("[TextKeyTableTest] key=" + existingKey + " kor=" + kor);
        }
        else
        {
            Debug.Log("[TextKeyTableTest] key=" + existingKey + " fallback=" + db.TextKey.GetKorOrKey(existingKey));
        }

        const string missingKey = "NOT_EXIST";
        Debug.Log("[TextKeyTableTest] key=" + missingKey + " fallback=" + db.TextKey.GetKorOrKey(missingKey));
    }
}
