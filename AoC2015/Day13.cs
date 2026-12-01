using AdventOfCode;

namespace AoC2015;

public partial class Day13 : DayBase
{
    public override string Part1()
    {
        return OptimalHappiness(ParseHappiness()).ToString();
    }

    private int[,] ParseHappiness()
    {
        var indices = new Dictionary<string, int>();
        var entries = new List<(int Person, int Neighbor, int Change)>();
        foreach (var line in Input.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.TrimEnd('.').Split(' ');
            var person = indices.TryAdd(parts[0], indices.Count) ? indices.Count - 1 : indices[parts[0]];
            var neighbor = indices.TryAdd(parts[10], indices.Count) ? indices.Count - 1 : indices[parts[10]];
            var change = int.Parse(parts[3]);
            entries.Add((person, neighbor, parts[2] == "gain" ? change : -change));
        }

        // Pair happiness is symmetric: both directions summed.
        var n = indices.Count;
        var pair = new int[n, n];
        foreach (var (person, neighbor, change) in entries)
        {
            pair[person, neighbor] += change;
            pair[neighbor, person] += change;
        }
        return pair;
    }

    // Held-Karp over a cycle: fix person 0 as the start, max[mask, i] = best path from 0 through 'mask' ending at i.
    private static int OptimalHappiness(int[,] pair)
    {
        var n = pair.GetLength(0);
        var full = (1 << n) - 1;
        var max = new int[1 << n, n];
        for (var mask = 0; mask <= full; mask++)
            for (var i = 0; i < n; i++)
                max[mask, i] = int.MinValue;
        max[1, 0] = 0;

        for (var mask = 1; mask <= full; mask += 2)
        {
            for (var i = 0; i < n; i++)
            {
                var current = max[mask, i];
                if (current == int.MinValue)
                    continue;
                for (var j = 1; j < n; j++)
                {
                    var bit = 1 << j;
                    if ((mask & bit) != 0)
                        continue;
                    var candidate = current + pair[i, j];
                    if (candidate > max[mask | bit, j])
                        max[mask | bit, j] = candidate;
                }
            }
        }

        var best = int.MinValue;
        for (var i = 1; i < n; i++)
            best = Math.Max(best, max[full, i] + pair[i, 0]);
        return best;
    }

    public override string Part2()
    {
        var pair = ParseHappiness();
        var n = pair.GetLength(0);
        var withMe = new int[n + 1, n + 1];
        for (var i = 0; i < n; i++)
            for (var j = 0; j < n; j++)
                withMe[i, j] = pair[i, j];
        return OptimalHappiness(withMe).ToString();
    }
}
