using AdventOfCode;

namespace AoC2015;

public partial class Day24 : DayBase
{
    public override string Part1() => Solve(3).ToString();

    private long Solve(int groups)
    {
        var weights = Input
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(int.Parse)
            .OrderByDescending(w => w)
            .ToArray();
        var target = weights.Sum() / groups;

        for (var size = 1; size <= weights.Length; size++)
        {
            var best = long.MaxValue;
            Search(weights, 0, size, target, 1, ref best);
            if (best != long.MaxValue)
            {
                return best;
            }
        }

        throw new InvalidOperationException("No configuration found.");
    }

    private static void Search(int[] weights, int start, int remaining, int target, long product, ref long best)
    {
        if (remaining == 0)
        {
            if (target == 0 && product < best)
            {
                best = product;
            }
            return;
        }

        if (product >= best) return;

        for (var i = start; i <= weights.Length - remaining; i++)
        {
            if (weights[i] > target) continue;
            Search(weights, i + 1, remaining - 1, target - weights[i], product * weights[i], ref best);
        }
    }

    public override string Part2() => Solve(4).ToString();
}
