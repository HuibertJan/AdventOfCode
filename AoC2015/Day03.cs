using AdventOfCode;

namespace AoC2015;

public partial class Day03 : DayBase
{
    private static readonly int[] Part1Delta = CreateDelta();

    private static int[] CreateDelta()
    {
        var delta = new int[128];
        delta['^'] = 256;
        delta['v'] = -256;
        delta['>'] = 1;
        delta['<'] = -1;
        return delta;
    }

    public override string Part1()
    {
        var pos = 128 * 256 + 128;
        int count = 1;
        Span<bool> visited = stackalloc bool[256 * 256];
        visited[pos] = true;

        foreach (var c in Input)
        {
            pos += Part1Delta[c];
            if (!visited[pos])
            {
                visited[pos] = true;
                count++;
            }
        }

        return count.ToString();
    }

    public override string Part2()
    {
        var pos = 128 * 256 + 128;
        var robot = pos;
        int count = 1;
        Span<bool> visited = stackalloc bool[256 * 256];
        visited[pos] = true;

        var enumerator = Input.GetEnumerator();

        while (enumerator.MoveNext())
        {
            pos += Part1Delta[enumerator.Current];
            if (!visited[pos])
            {
                visited[pos] = true;
                count++;
            }
            enumerator.MoveNext();
            robot += Part1Delta[enumerator.Current];
            if (!visited[robot])
            {
                visited[robot] = true;
                count++;
            }
        }

        return count.ToString();
    }
}
