using AdventOfCode;

namespace AoC2026;

public partial class Day02 : DayBase
{
    const string pattern = "roygbv";

    public override string Part1()
    {
        int pos = 0;
        var searchString = string.Concat(Enumerable.Repeat(pattern, Input.Length+2));
        foreach (var c in Input)
        {
            pos = searchString.IndexOf(c, pos+1);
        }

        return pos.ToString();
    }

    public override string Part2()
    {
        var dict = Input.Select(s => s).GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count());
        var count = dict['r'] * 6;
        var multiplier = 5;
        if (dict.ContainsKey('v'))
        {
            count += multiplier;
            count += (dict['v'] - 1) * 6;
            multiplier = 5;
        }
        else
        {
            multiplier--;
        }
        if (dict.ContainsKey('b'))
        {
            count += multiplier;
            count += (dict['b'] - 1) * 6;
            multiplier = 5;
        }
        else
        {
            multiplier--;
        }
        if (dict.ContainsKey('g'))
        {
            count += multiplier;
            count += (dict['g'] - 1) * 6;
            multiplier = 5;
        }
        else
        {
            multiplier--;
        }
        if (dict.ContainsKey('y'))
        {
            count += multiplier;
            count += (dict['y'] - 1) * 6;
            multiplier = 5;
        }
        else
        {
            multiplier--;
        }
        if (dict.ContainsKey('o'))
        {
            count += multiplier;
            count += (dict['o'] - 1) * 6;
            multiplier = 5;
        }
        else
        {
            multiplier--;
        }

        return count.ToString();
    }
}