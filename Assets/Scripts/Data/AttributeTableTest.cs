using UnityEngine;

public class AttributeTableTest : MonoBehaviour
{
    private void Start()
    {
        if (!GameDatabase.TryGetInstance(out GameDatabase db) || db == null)
        {
            Debug.LogError("[AttributeTableTest] GameDatabase not found.");
            return;
        }

        if (!db.IsInitialized)
        {
            Debug.LogWarning("[AttributeTableTest] GameDatabase is not initialized.");
            return;
        }

        if (db.Attributes == null || !db.Attributes.IsLoaded)
        {
            Debug.LogWarning("[AttributeTableTest] AttributeTable is not available.");
            return;
        }

        const int existingId = 4002005;
        if (db.Attributes.TryGetById(existingId, out AttributeRow row))
        {
            Debug.Log("[AttributeTableTest] id=" + row.Id + " TypeRaw=" + row.TypeRaw + " Type=" + row.Type + " name=" + row.GetDisplayName());
        }
        else
        {
            Debug.Log("[AttributeTableTest] id=" + existingId + " not found");
        }

        // Unknown type warning sample:
        // If CSV has typo like "Lightnig", loader logs:
        // [AttributeTable] Unknown type='Lightnig' (id=..., nameKey=...)

        const int missingId = 999999;
        if (!db.Attributes.TryGetById(missingId, out _))
        {
            Debug.Log("[AttributeTableTest] id=" + missingId + " not found");
        }
    }
}
