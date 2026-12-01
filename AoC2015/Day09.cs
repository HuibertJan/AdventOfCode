using AdventOfCode;

namespace AoC2015;

public partial class Day09 : DayBase
{
    public override string Part1()
    {
        return ShortestAndLongestRoute().Shortest.ToString();
    }

    private (int Shortest, int Longest) ShortestAndLongestRoute()
    {
        var indices = new Dictionary<string, int>();
        var edges = new List<(int From, int To, int Distance)>();
        foreach (var line in Input.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(' ');
            var from = indices.TryAdd(parts[0], indices.Count) ? indices.Count - 1 : indices[parts[0]];
            var to = indices.TryAdd(parts[2], indices.Count) ? indices.Count - 1 : indices[parts[2]];
            edges.Add((from, to, int.Parse(parts[4])));
        }

        var n = indices.Count;
        var distances = new int[n, n];
        foreach (var (from, to, distance) in edges)
        {
            distances[from, to] = distance;
            distances[to, from] = distance;
        }

        // Held-Karp: min[mask, i] / max[mask, i] = best path visiting 'mask' and ending at i.
        var full = (1 << n) - 1;
        var min = new int[1 << n, n];
        var max = new int[1 << n, n];
        for (var mask = 1; mask <= full; mask++)
        {
            for (var i = 0; i < n; i++)
            {
                if ((mask & (1 << i)) == 0)
                    continue;
                var previous = mask & ~(1 << i);
                if (previous == 0)
                    continue;

                var best = int.MaxValue;
                var worst = int.MinValue;
                for (var j = 0; j < n; j++)
                {
                    if ((previous & (1 << j)) == 0)
                        continue;
                    best = Math.Min(best, min[previous, j] + distances[j, i]);
                    worst = Math.Max(worst, max[previous, j] + distances[j, i]);
                }
                min[mask, i] = best;
                max[mask, i] = worst;
            }
        }

        var shortest = int.MaxValue;
        var longest = int.MinValue;
        for (var i = 0; i < n; i++)
        {
            shortest = Math.Min(shortest, min[full, i]);
            longest = Math.Max(longest, max[full, i]);
        }
        return (shortest, longest);
    }

    public override string Part2()
    {
        return ShortestAndLongestRoute().Longest.ToString();
    }
}
