using System.Collections.Generic;

public class PlayerCharacter
{
    public int RaceId;
    public string RaceType;
    public int JobClassId;
    public string JobClassType;
    public List<int> TraitIds = new();
    public Dictionary<string, int> Stats = new();

    public string FirstNameKey;
    public string LastNameKey;
    public string NickNameKey;
    public string DisplayName;

    public int RandomPoints;
    public Dictionary<string, int> BaseStats = new();
    public Dictionary<string, int> RaceBonusStats = new();
    public Dictionary<string, int> TraitBonusStats = new();
    public Dictionary<string, int> RandomDistributedStats = new();

    public string GetRaceNameKor()
    {
        if (!GameDatabase.TryGetInstance(out GameDatabase db) || db == null || db.Race == null)
        {
            return RaceType;
        }

        if (db.Race.TryGetById(RaceId, out RaceRow row))
        {
            return row.GetName();
        }

        return RaceType;
    }

    public string GetJobNameKor()
    {
        if (!GameDatabase.TryGetInstance(out GameDatabase db) || db == null || db.JobClass == null)
        {
            return JobClassType;
        }

        if (db.JobClass.TryGetById(JobClassId, out JobClassRow row))
        {
            return row.GetName();
        }

        return JobClassType;
    }
}
