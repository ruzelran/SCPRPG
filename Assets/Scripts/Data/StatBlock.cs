using System.Collections.Generic;

public class StatBlock
{
    private readonly Dictionary<string, int> _values = new Dictionary<string, int>();

    public void Set(string type, int value)
    {
        if (string.IsNullOrEmpty(type))
        {
            return;
        }

        _values[type] = value;
    }

    public int Get(string type)
    {
        if (string.IsNullOrEmpty(type))
        {
            return 0;
        }

        return _values.TryGetValue(type, out int value) ? value : 0;
    }

    public double GetFinal(string baseType)
    {
        int baseValue = Get(baseType);
        string perType = StatTable.GetPercentageType(baseType);

        if (string.IsNullOrEmpty(perType))
        {
            return baseValue;
        }

        int perValue = Get(perType);
        return baseValue * (1.0 + perValue / 10000.0);
    }
}
