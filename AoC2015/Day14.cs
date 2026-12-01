using AdventOfCode;

namespace AoC2015;

public partial class Day14 : DayBase
{
    private const int RaceSeconds = 2503;

    public override string Part1()
    {
        return ParseReindeer().Max(r => Distance(r, RaceSeconds)).ToString();
    }

    private readonly record struct Reindeer(int Speed, int Fly, int Rest);

    private List<Reindeer> ParseReindeer()
    {
        var reindeer = new List<Reindeer>();
        foreach (var line in Input.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(' ');
            reindeer.Add(new Reindeer(int.Parse(parts[3]), int.Parse(parts[6]), int.Parse(parts[13])));
        }
        return reindeer;
    }

    private static int Distance(Reindeer r, int seconds)
    {
        var cycle = r.Fly + r.Rest;
        var flying = seconds / cycle * r.Fly + Math.Min(seconds % cycle, r.Fly);
        return flying * r.Speed;
    }

    public override string Part2()
    {
        var reindeer = ParseReindeer();
        var n = reindeer.Count;
        var distances = new int[n];
        var points = new int[n];

        for (var second = 0; second < RaceSeconds; second++)
        {
            var lead = 0;
            for (var i = 0; i < n; i++)
            {
                var r = reindeer[i];
                if (second % (r.Fly + r.Rest) < r.Fly)
                    distances[i] += r.Speed;
                lead = Math.Max(lead, distances[i]);
            }
            for (var i = 0; i < n; i++)
            {
                if (distances[i] == lead)
                    points[i]++;
            }
        }
        return points.Max().ToString();
    }
}
