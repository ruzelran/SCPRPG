using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class JobClassTableTest : MonoBehaviour
{
    private void Start()
    {
        if (!GameDatabase.EnsureInitialized() || !GameDatabase.TryGetInstance(out GameDatabase db) || db == null)
        {
            Debug.LogError("[JobTest] GameDatabase initialize failed.");
            return;
        }

        if (db.JobClass == null)
        {
            Debug.LogError("[JobTest] JobClassTable not available.");
            return;
        }

        Debug.Log("[JobClassTable] Loaded: " + db.JobClass.Count);

        LogJob(db, "Berserker");
        LogJob(db, "Mage");

        System.Func<string, int> statGetter = type =>
        {
            switch (type)
            {
                case "STR": return 50;
                case "CON": return 30;
                case "DEX": return 35;
                case "INT": return 45;
                case "SPI": return 25;
                case "WIT": return 20;
                case "CHA": return 22;
                default: return 0;
            }
        };

        if (db.JobClass.TryGetByType("Berserker", out JobClassRow berserker))
        {
            Debug.Log("[JobTest] MeetsCond(Berserker)=" + berserker.MeetsStatConditions(statGetter));
        }

        List<JobClassRow> available = db.JobClass.GetAvailableAtCreation("HighElf", statGetter);
        Debug.Log("[JobTest] AvailableAtCreation race=HighElf count=" + available.Count);
    }

    private static void LogJob(GameDatabase db, string type)
    {
        if (!db.JobClass.TryGetByType(type, out JobClassRow row))
        {
            Debug.LogWarning("[JobTest] type=" + type + " not found");
            return;
        }

        string open = row.IsAvailableAtCreation ? "True" : "False";
        string exceptRaces = JoinStrings(row.ExceptionRaces);
        string cond = BuildPairString(row.ConditionStatTypes, row.ConditionStatValues, ">=");
        string level = BuildPairString(row.LevelStatTypes, row.LevelStatValues, ":+");

        Debug.Log(
            "[JobTest] type=" + row.Type +
            " openAtCreation=" + open +
            " except=[" + exceptRaces + "]" +
            " cond=[" + cond + "]" +
            " level=[" + level + "]" +
            " name=" + row.GetName() +
            " desc=" + row.GetDesc());
    }

    private static string JoinStrings(List<string> values)
    {
        if (values == null || values.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        for (int i = 0; i < values.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(values[i]);
        }

        return sb.ToString();
    }

    private static string BuildPairString(List<string> types, List<int> values, string sep)
    {
        if (types == null || values == null || types.Count == 0 || values.Count == 0)
        {
            return string.Empty;
        }

        int count = types.Count < values.Count ? types.Count : values.Count;
        var sb = new StringBuilder();
        for (int i = 0; i < count; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(types[i]);
            sb.Append(sep);
            sb.Append(values[i]);
        }

        return sb.ToString();
    }
}
