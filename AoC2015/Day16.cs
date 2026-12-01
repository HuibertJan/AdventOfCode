using AdventOfCode;

namespace AoC2015;

public partial class Day16 : DayBase
{
    private static readonly Dictionary<string, int> Ticker = new()
    {
        ["children"] = 3,
        ["cats"] = 7,
        ["samoyeds"] = 2,
        ["pomeranians"] = 3,
        ["akitas"] = 0,
        ["vizslas"] = 0,
        ["goldfish"] = 5,
        ["trees"] = 3,
        ["cars"] = 2,
        ["perfumes"] = 1,
    };

    public override string Part1()
    {
        return FindSue((compound, value) => Ticker[compound] == value).ToString();
    }

    private int FindSue(Func<string, int, bool> matches)
    {
        foreach (var line in Input.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var colon = line.IndexOf(':');
            var all = line[(colon + 1)..]
                .Split(',', StringSplitOptions.TrimEntries)
                .Select(p => p.Split(": "))
                .All(p => matches(p[0], int.Parse(p[1])));
            if (all)
                return int.Parse(line.AsSpan(4, colon - 4));
        }
        throw new InvalidOperationException("No matching Sue found.");
    }

    public override string Part2()
    {
        return FindSue((compound, value) => compound switch
        {
            "cats" or "trees" => value > Ticker[compound],
            "pomeranians" or "goldfish" => value < Ticker[compound],
            _ => value == Ticker[compound]
        }).ToString();
    }
}
