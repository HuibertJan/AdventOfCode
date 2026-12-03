using AdventOfCode;

namespace AoC2026;

public partial class Day03 : DayBase
{
    const string Test = @".#...
....#
.....
#....
...#.";

    const string Test2 = @"..#..
.....
#...#
.....
..#..";

    const string Test3 = @"..#....
....#..
.#....#
...#...
#....#.
..#....
....#..";

    const string Test4 = @"#..#..#
.......
.......
#..#..#
.......
.......
#..#..#";

    const string Test5 = @"#######
#######
#######
#######
#######
#######
#######";

    public override string Part1()
    {
        var count = 0;
        var input = Input;
        var map = ReadLines(input).ToArray();
        for (int i = 0; i < map.Length-1;i++)
        {
            for (int j = 0; j < map[0].Length-1;j++)
            {
                if (map[i][j] != '#') continue;

                var toBottom = map.Length - i;
                var toRight = map[0].Length - j;
                var toSearch = Math.Min(toBottom, toRight);
                for (int k = 1; k < toSearch; k++)
                {
                    if (map[i][j + k] == '#'
                        && map[i + k][j] == '#'
                        && map[i + k][j + k] == '#')
                    {
                        count++;
                    }
                }
            }
        }

        return count.ToString();
    }

    public override string Part2()
    {
        var count = 0;
        var input = Input;
        var map = ReadLines(input).ToArray();
        var positions = new List<(int X, int Y)>(2_000);
        for (int i = 0; i < map.Length; i++)
        {
            for (int j = 0; j < map[0].Length; j++)
            {
                if (map[i][j] == '#')
                    positions.Add((i, j));
            }
        }

        for (int i = 0; i < positions.Count; i++)
        {
            for (int j = i + 1; j < positions.Count; j++)
            {
                var (x, y) = positions[i];
                var (x2, y2) = positions[j];
                if (x2 < x || y2 <= y) continue;

                var ydiff = y2 - y;
                var xdiff = x2 - x;

                var a = x2 + ydiff;
                if (a >= map.Length) continue;
                var b = y2 - xdiff;
                if (b < 0 || b >= map[0].Length) continue;
                var c = x + ydiff;
                if (c >= map.Length) continue;
                var d = y - xdiff;
                if (d < 0 || d >= map[0].Length) continue;
                if (map[a][b] == '#' && map[c][d] == '#')
                {
                    count++;
                }
            }
        }

        return count.ToString();
    }
}