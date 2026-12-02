using AdventOfCode;

namespace AoC2026;

public partial class Day02 : DayBase
{
    const string pattern = "roygbv";
    static readonly int[][] distances =
    [
        .. new int[98][],
        /* b */ [.. new int[98], 6, 0, 0, 0, 0, 5, 0, 0, 0, 0, 0, 0, 0, 3, 0, 0, 2, 0, 0, 0, 1, 0, 0, 4],
        null!, null!, null!, null!,
        /* g */ [.. new int[98], 1, 0, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 3, 0, 0, 0, 2, 0, 0, 5],
        null!, null!, null!, null!, null!, null!, null!,
        /* o */ [.. new int[98], 3, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 6, 0, 0, 5, 0, 0, 0, 4, 0, 0, 1],
        null!, null!,
        /* r */ [.. new int[98], 4, 0, 0, 0, 0, 3, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 6, 0, 0, 0, 5, 0, 0, 2],
        null!, null!, null!,
        /* v */ [.. new int[98], 5, 0, 0, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 1, 0, 0, 0, 6, 0, 0, 3],
        null!, null!,
        /* y */ [.. new int[98], 2, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 5, 0, 0, 4, 0, 0, 0, 3, 0, 0, 6],
    ];

    public override string Part1()
    {
        var count = 0;
        var lastPos = 'r';
        foreach (var c in Input)
        {
            count += distances[lastPos][c];
            lastPos = c;
        }
        return count.ToString();
    }

    public override string Part2()
    {
        var input = Input.AsSpan();
        var count = input.Length * 6;

        foreach (var c in pattern)
            if (input.Contains(c))
                count--;

        return count.ToString();
    }
}