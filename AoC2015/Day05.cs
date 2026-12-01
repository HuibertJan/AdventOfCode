using AdventOfCode;

namespace AoC2015;

public partial class Day05 : DayBase
{
    public override string Part1()
    {
        return Input
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Count(IsNice)
            .ToString();
    }

    private static bool IsNice(string s)
    {
        string[] forbidden = ["ab", "cd", "pq", "xy"];
        if (forbidden.Any(s.Contains))
            return false;

        var vowels = s.Count(c => "aeiou".Contains(c));
        if (vowels < 3)
            return false;

        for (var i = 1; i < s.Length; i++)
        {
            if (s[i] == s[i - 1])
                return true;
        }

        return false;
    }

    public override string Part2()
    {
        return Input
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Count(IsNice2)
            .ToString();
    }

    private static bool IsNice2(string s)
    {
        var hasPair = false;
        for (var i = 0; i < s.Length - 1 && !hasPair; i++)
        {
            if (s.IndexOf(s.Substring(i, 2), i + 2, StringComparison.Ordinal) >= 0)
                hasPair = true;
        }

        if (!hasPair)
            return false;

        for (var i = 2; i < s.Length; i++)
        {
            if (s[i] == s[i - 2])
                return true;
        }

        return false;
    }
}
