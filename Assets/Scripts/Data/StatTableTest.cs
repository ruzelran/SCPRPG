using UnityEngine;

public class StatTableTest : MonoBehaviour
{
    private void Start()
    {
        GameDatabase.EnsureInitialized();
        StatTable.Load();

        Debug.Log("STR %Type=" + StatTable.GetPercentageType("STR"));
        Debug.Log("ATK %Type=" + StatTable.GetPercentageType("ATK"));

        if (StatTable.ById.TryGetValue(3000001, out var row1))
        {
            Debug.Log("[StatTableTest] id=" + row1.id + " nameKey=" + row1.nameKey + " name=" + row1.GetDisplayName());
        }

        if (StatTable.ById.TryGetValue(3001001, out var row2))
        {
            Debug.Log("[StatTableTest] id=" + row2.id + " nameKey=" + row2.nameKey + " name=" + row2.GetDisplayName());
        }

        var missingNameKeyRow = new StatDefinition { id = -1, nameKey = "" };
        Debug.Log("[StatTableTest] fallback-empty-nameKey name=" + missingNameKeyRow.GetDisplayName());

        StatBlock stats = new StatBlock();
        stats.Set("STR", 10);
        stats.Set("STRPer", 1500);
        Debug.Log("Final STR = " + stats.GetFinal("STR"));
    }
}
