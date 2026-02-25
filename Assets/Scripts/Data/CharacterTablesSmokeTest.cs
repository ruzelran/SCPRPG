using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class CharacterTablesSmokeTest : MonoBehaviour
{
    private void Start()
    {
        if (!GameDatabase.EnsureInitialized() || !GameDatabase.TryGetInstance(out GameDatabase db) || db == null)
        {
            Debug.LogError("[Smoke] GameDatabase initialize failed.");
            return;
        }

        Debug.Log("[TextGroupTable] Loaded: " + (db.TextGroup != null ? db.TextGroup.Count : 0));
        Debug.Log("[TraitGroupTable] Loaded: " + (db.TraitGroup != null ? db.TraitGroup.Count : 0));
        Debug.Log("[TraitTable] Loaded: " + (db.Trait != null ? db.Trait.Count : 0));
        Debug.Log("[RaceTable] Loaded: " + (db.Race != null ? db.Race.Count : 0));

        LogTraitSample(db, 112000002);
        LogTraitSample(db, 112000009);

        if (db.Race == null || !db.Race.TryGetByType("HighElf", out RaceRow race))
        {
            Debug.LogWarning("[Smoke] Race HighElf not found.");
            return;
        }

        Debug.Log(
            "[Smoke] Race=" + race.Type + "(" + race.GetName() + ")" +
            " Desc=" + race.GetDesc() +
            " STR=" + race.STR +
            " DEX=" + race.DEX +
            " CON=" + race.CON +
            " SPI=" + race.SPI +
            " INT=" + race.INT +
            " WIT=" + race.WIT +
            " CHA=" + race.CHA +
            " LUK=" + race.LUK);

        var rng = new System.Random(20260225);

        string firstKor = db.TextGroup != null ? db.TextGroup.GetRandomKorText(race.FirstNameGroup, rng) : string.Empty;
        string lastKor = db.TextGroup != null ? db.TextGroup.GetRandomKorText(race.LastNameGroup, rng) : string.Empty;
        string fullName = (firstKor + " " + lastKor).Trim();

        Debug.Log(
            "[Smoke] Race=" + race.Type + "(" + race.GetName() + ")" +
            " FirstName=" + firstKor +
            " LastName=" + lastKor +
            " FullName=" + fullName);

        List<int> pickedTraits = db.TraitGroup != null
            ? db.TraitGroup.PickTraits(race.TraitGroup, race.MaxTrait, rng)
            : new List<int>();

        Debug.Log("[Smoke] PickTraits group=" + race.TraitGroup + " max=" + race.MaxTrait + " -> [" + JoinInts(pickedTraits) + "]");

        var pickedNames = new List<string>();
        for (int i = 0; i < pickedTraits.Count; i++)
        {
            int traitId = pickedTraits[i];
            if (db.Trait != null && db.Trait.TryGetById(traitId, out TraitRow trait))
            {
                pickedNames.Add(trait.GetName());
            }
            else
            {
                Debug.LogWarning("[Smoke] Missing trait data for traitId=" + traitId + " from group=" + race.TraitGroup);
                pickedNames.Add("MISSING(" + traitId + ")");
            }
        }

        Debug.Log("[Smoke] group=" + race.TraitGroup + " pick=[" + JoinInts(pickedTraits) + "] -> names=[" + JoinStrings(pickedNames) + "]");

        if (db.TextGroup != null && db.TextGroup.GetByGroup(race.FirstNameGroup).Count == 0)
        {
            Debug.LogWarning("[Smoke] firstNameGroup not found: " + race.FirstNameGroup);
        }

        if (db.TextGroup != null && db.TextGroup.GetByGroup(race.LastNameGroup).Count == 0)
        {
            Debug.LogWarning("[Smoke] lastNameGroup not found: " + race.LastNameGroup);
        }

        if (db.TraitGroup != null && db.TraitGroup.GetByGroup(race.TraitGroup).Count == 0)
        {
            Debug.LogWarning("[Smoke] traitGroup not found: " + race.TraitGroup);
        }
    }

    private static string JoinInts(List<int> values)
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

    private static void LogTraitSample(GameDatabase db, int traitId)
    {
        if (db.Trait == null || !db.Trait.TryGetById(traitId, out TraitRow trait))
        {
            Debug.LogWarning("[TraitTest] id=" + traitId + " not found");
            return;
        }

        string bonus = BuildBonusString(trait.BonusStatTypes, trait.BonusStatValues);
        string skills = JoinInts(trait.SkillIds);
        string nick = trait.HasNickName ? trait.GetNickName() : string.Empty;

        Debug.Log(
            "[TraitTest] id=" + trait.Id +
            " name=" + trait.GetName() +
            " desc=" + trait.GetDesc() +
            " nick=" + nick +
            " rarity=" + trait.Rarity +
            " bonus=[" + bonus + "]" +
            " skills=[" + skills + "]");
    }

    private static string BuildBonusString(List<string> types, List<int> values)
    {
        if (types == null || values == null || types.Count == 0 || values.Count == 0)
        {
            return string.Empty;
        }

        int count = types.Count < values.Count ? types.Count : values.Count;
        var sb = new StringBuilder();
        for (int i = 0; i < count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(types[i]);
            sb.Append(":+");
            sb.Append(values[i]);
        }

        return sb.ToString();
    }
}
