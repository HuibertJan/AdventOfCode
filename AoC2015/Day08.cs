using AdventOfCode;

namespace AoC2015;

public partial class Day08 : DayBase
{
    public override string Part1()
    {
        var total = 0;
        foreach (var line in Input.AsSpan().EnumerateLines())
        {
            total += line.Length;
            for (var i = 1; i < line.Length - 1; i++)
            {
                if (line[i] == '\\')
                {
                    if (line[i + 1] == 'x')
                        i += 3;
                    else
                        i++;
                }
                total--;
            }
        }
        return total.ToString();
    }

    public override string Part2()
    {
        var total = 0;
        foreach (var line in Input.AsSpan().EnumerateLines())
        {
            total += 2;
            foreach (var c in line)
            {
                if (c is '"' or '\\')
                    total++;
            }
        }
        return total.ToString();
    }
}
