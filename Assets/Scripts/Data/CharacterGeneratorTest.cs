using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class CharacterGeneratorTest : MonoBehaviour
{
    private void Start()
    {
        var rng = new System.Random(12345);
        var generator = new CharacterGenerator();
        PlayerCharacter character = generator.Generate(rng);

        if (character == null)
        {
            Debug.LogError("[Gen] Character generation failed.");
            return;
        }

        Debug.Log("[Gen] Name=\"" + character.DisplayName + "\"");
        Debug.Log("[Gen] Race=" + character.RaceType + "(id=" + character.RaceId + ", name=" + character.GetRaceNameKor() + ")");
        Debug.Log("[Gen] Job=" + character.JobClassType + "(id=" + character.JobClassId + ", name=" + character.GetJobNameKor() + ")");
        Debug.Log("[Gen] Traits=[" + JoinInts(character.TraitIds) + "] nick=\"" + ResolveNickKor(character) + "\"");
        Debug.Log("[Gen] Stats: " + BuildStatsLine(character.Stats));
        Debug.Log(
            "[Gen] Points: base{" + BuildStatsLine(character.BaseStats) + "}" +
            " raceBonus{" + BuildStatsLine(character.RaceBonusStats) + "}" +
            " traitBonus{" + BuildStatsLine(character.TraitBonusStats) + "}" +
            " random(" + character.RandomPoints + "){" + BuildStatsLine(character.RandomDistributedStats) + "}");
    }

    private static string ResolveNickKor(PlayerCharacter character)
    {
        if (string.IsNullOrEmpty(character.NickNameKey))
        {
            return string.Empty;
        }

        if (GameDatabase.TryGetInstance(out GameDatabase db) && db != null && db.TextKey != null)
        {
            return db.TextKey.GetKorOrKey(character.NickNameKey);
        }

        return character.NickNameKey;
    }

    private static string BuildStatsLine(Dictionary<string, int> stats)
    {
        string[] keys = { "STR", "DEX", "CON", "SPI", "INT", "WIT", "CHA", "LUK" };
        var sb = new StringBuilder();
        for (int i = 0; i < keys.Length; i++)
        {
            if (i > 0) sb.Append(' ');
            string key = keys[i];
            int value = stats != null && stats.TryGetValue(key, out int v) ? v : 0;
            sb.Append(key).Append('=').Append(value);
        }

        return sb.ToString();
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
}
