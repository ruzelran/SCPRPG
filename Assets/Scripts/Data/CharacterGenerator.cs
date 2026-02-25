using System;
using System.Collections.Generic;
using UnityEngine;

public class CharacterGenerator
{
    private static readonly string[] StatKeys = { "STR", "DEX", "CON", "SPI", "INT", "WIT", "CHA", "LUK" };

    public PlayerCharacter Generate(System.Random rng)
    {
        rng ??= new System.Random();

        if (!GameDatabase.EnsureInitialized() || !GameDatabase.TryGetInstance(out GameDatabase db) || db == null)
        {
            Debug.LogError("[Gen] GameDatabase not initialized.");
            return null;
        }

        RaceRow race = PickRandom(db.Race != null ? db.Race.GetAll() : Array.Empty<RaceRow>(), rng);
        if (race == null)
        {
            Debug.LogError("[Gen] Race selection failed.");
            return null;
        }

        var character = new PlayerCharacter
        {
            RaceId = race.Id,
            RaceType = race.Type
        };

        InitializeStats(character, race);
        ApplyRandomPoints(character, race, rng);
        ApplyBonusStats(character.Stats, character.RaceBonusStats, race.BonusStatTypes, race.BonusStatValues, "Race");
        ApplyTraits(character, race, db, rng);
        GenerateName(character, race, db, rng);
        SelectJobClass(character, race, db, rng);

        return character;
    }

    public static T PickRandom<T>(IReadOnlyList<T> list, System.Random rng)
    {
        if (list == null || list.Count == 0)
        {
            return default;
        }

        rng ??= new System.Random();
        return list[rng.Next(list.Count)];
    }

    private static void InitializeStats(PlayerCharacter character, RaceRow race)
    {
        SetBaseStat(character, "STR", race.STR);
        SetBaseStat(character, "DEX", race.DEX);
        SetBaseStat(character, "CON", race.CON);
        SetBaseStat(character, "SPI", race.SPI);
        SetBaseStat(character, "INT", race.INT);
        SetBaseStat(character, "WIT", race.WIT);
        SetBaseStat(character, "CHA", race.CHA);
        SetBaseStat(character, "LUK", race.LUK);
    }

    private static void SetBaseStat(PlayerCharacter character, string key, int value)
    {
        character.Stats[key] = value;
        character.BaseStats[key] = value;
        character.RaceBonusStats[key] = 0;
        character.TraitBonusStats[key] = 0;
        character.RandomDistributedStats[key] = 0;
    }

    private static void ApplyRandomPoints(PlayerCharacter character, RaceRow race, System.Random rng)
    {
        int min = race.MinRandomStat;
        int max = race.MaxRandomStat;
        if (min > max)
        {
            int temp = min;
            min = max;
            max = temp;
            Debug.LogWarning($"[Gen] Race random stat range swapped. race={race.Type} min={min} max={max}");
        }

        int points = rng.Next(min, max + 1);
        character.RandomPoints = points;

        for (int i = 0; i < points; i++)
        {
            string stat = StatKeys[rng.Next(StatKeys.Length)];
            character.Stats[stat] += 1;
            character.RandomDistributedStats[stat] += 1;
        }
    }

    private static void ApplyBonusStats(
        Dictionary<string, int> totalStats,
        Dictionary<string, int> bonusStats,
        List<string> types,
        List<int> values,
        string sourceTag)
    {
        int count = Math.Min(types != null ? types.Count : 0, values != null ? values.Count : 0);
        for (int i = 0; i < count; i++)
        {
            string type = types[i];
            int value = values[i];

            if (!totalStats.ContainsKey(type))
            {
                Debug.LogWarning($"[Gen] {sourceTag} bonus stat type not found: {type}");
                continue;
            }

            totalStats[type] += value;
            bonusStats[type] += value;
        }
    }

    private static void ApplyTraits(PlayerCharacter character, RaceRow race, GameDatabase db, System.Random rng)
    {
        if (db.TraitGroup == null)
        {
            return;
        }

        List<int> picked = db.TraitGroup.PickTraits(race.TraitGroup, race.MaxTrait, rng);
        for (int i = 0; i < picked.Count; i++)
        {
            int traitId = picked[i];
            character.TraitIds.Add(traitId);

            if (db.Trait == null || !db.Trait.TryGetById(traitId, out TraitRow trait))
            {
                Debug.LogWarning($"[Gen] Trait id not found: {traitId}");
                continue;
            }

            ApplyBonusStats(character.Stats, character.TraitBonusStats, trait.BonusStatTypes, trait.BonusStatValues, "Trait");

            if (string.IsNullOrEmpty(character.NickNameKey) && trait.HasNickName)
            {
                character.NickNameKey = trait.NickNameKey;
            }
        }
    }

    private static void GenerateName(PlayerCharacter character, RaceRow race, GameDatabase db, System.Random rng)
    {
        if (db.TextGroup != null)
        {
            db.TextGroup.TryGetRandomNameKey(race.FirstNameGroup, rng, out string firstKey);
            db.TextGroup.TryGetRandomNameKey(race.LastNameGroup, rng, out string lastKey);
            character.FirstNameKey = firstKey;
            character.LastNameKey = lastKey;
        }

        string firstKor = ResolveKey(character.FirstNameKey, db);
        string lastKor = ResolveKey(character.LastNameKey, db);
        string nickKor = ResolveKey(character.NickNameKey, db);

        if (!string.IsNullOrEmpty(nickKor))
        {
            character.DisplayName = "\"" + nickKor + "\" " + (firstKor + " " + lastKor).Trim();
        }
        else
        {
            character.DisplayName = (firstKor + " " + lastKor).Trim();
        }
    }

    private static string ResolveKey(string key, GameDatabase db)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        if (db == null || !db.IsInitialized || db.TextKey == null)
        {
            return key;
        }

        return db.TextKey.GetKorOrKey(key);
    }

    private static void SelectJobClass(PlayerCharacter character, RaceRow race, GameDatabase db, System.Random rng)
    {
        if (db.JobClass == null)
        {
            Debug.LogError("[Gen] JobClassTable is missing.");
            return;
        }

        Func<string, int> statGetter = statType =>
        {
            if (string.IsNullOrEmpty(statType))
            {
                return 0;
            }

            return character.Stats.TryGetValue(statType, out int value) ? value : 0;
        };

        List<JobClassRow> candidates = db.JobClass.GetAvailableAtCreation(race.Type, statGetter);
        JobClassRow selected = null;

        if (candidates.Count > 0)
        {
            selected = PickRandom(candidates, rng);
        }
        else
        {
            Debug.LogWarning($"[Gen] No job candidates for race={race.Type}. Trying fallback.");
            if (db.JobClass.TryGetByType("Warrior", out JobClassRow warrior) && warrior.IsAvailableAtCreation)
            {
                selected = warrior;
                Debug.LogWarning("[Gen] Fallback job selected: Warrior");
            }
            else
            {
                IReadOnlyList<JobClassRow> all = db.JobClass.GetAll();
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i].IsAvailableAtCreation)
                    {
                        selected = all[i];
                        Debug.LogWarning("[Gen] Fallback job selected: first available open==0 job");
                        break;
                    }
                }
            }
        }

        if (selected == null)
        {
            Debug.LogError("[Gen] Job selection failed.");
            return;
        }

        character.JobClassId = selected.Id;
        character.JobClassType = selected.Type;
    }
}
