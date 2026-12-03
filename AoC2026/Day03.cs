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
        var span = input.AsSpan();
        var newline = span.IndexOf('\n');
        var cols = newline > 0 && span[newline - 1] == '\r' ? newline - 1 : newline;
        var stride = newline + 1;
        if (newline < 0) { cols = span.Length; stride = cols + 1; }
        // Works with or without a trailing newline.
        var rows = (span.Length + stride - cols) / stride;

        for (int i = 0; i < rows - 1; i++)
        {
            var line = span.Slice(i * stride, cols);
            for (int j = line.IndexOf('#'); j >= 0 && j < cols - 1; j = NextHash(line, j))
            {
                var toBottom = rows - i;
                var toRight = cols - j;
                var toSearch = Math.Min(toBottom, toRight);
                var candidates = line.Slice(j + 1, toSearch - 1);
                for (int k = candidates.IndexOf('#') + 1; k > 0; k = NextHash(candidates, k - 1) + 1)
                {
                    if (span[(i + k) * stride + j] == '#'
                        && span[(i + k) * stride + j + k] == '#')
                    {
                        count++;
                    }
                }
            }
        }

        return count.ToString();

        static int NextHash(ReadOnlySpan<char> s, int from)
        {
            var next = s[(from + 1)..].IndexOf('#');
            return next < 0 ? -1 : from + 1 + next;
        }
    }

    public override string Part2()
    {
        var count = 0;
        var input = Input;
        var span = input.AsSpan();
        var newline = span.IndexOf('\n');
        var cols = newline > 0 && span[newline - 1] == '\r' ? newline - 1 : newline;
        var stride = newline + 1;
        if (newline < 0) { cols = span.Length; stride = cols + 1; }
        // Works with or without a trailing newline.
        var rows = (span.Length + stride - cols) / stride;

        // Flat list of '#' columns in row-major order, rowStart[r]..rowStart[r+1] is row r.
        Span<int> rowStart = rows + 1 <= 512 ? stackalloc int[rows + 1] : new int[rows + 1];
        var positionCols = new List<int>(2_048);
        for (int r = 0; r < rows; r++)
        {
            rowStart[r] = positionCols.Count;
            var line = span.Slice(r * stride, cols);
            for (int c = line.IndexOf('#'); c >= 0; )
            {
                positionCols.Add(c);
                var next = line[(c + 1)..].IndexOf('#');
                c = next < 0 ? -1 : c + 1 + next;
            }
        }
        rowStart[rows] = positionCols.Count;
        var posCols = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(positionCols);

        // nextIdx[r * (cols + 1) + c] = index of first '#' in row r with column >= c.
        var tableSize = rows * (cols + 1);
        Span<int> nextIdx = tableSize <= 20_000 ? stackalloc int[tableSize] : new int[tableSize];
        for (int r = 0; r < rows; r++)
        {
            var baseIdx = r * (cols + 1);
            var k = rowStart[r + 1];
            nextIdx[baseIdx + cols] = k;
            for (int c = cols - 1; c >= 0; c--)
            {
                if (k > rowStart[r] && posCols[k - 1] == c) k--;
                nextIdx[baseIdx + c] = k;
            }
        }

        for (int x = 0; x < rows; x++)
        {
            for (int p = rowStart[x]; p < rowStart[x + 1]; p++)
            {
                var y = posCols[p];
                // d = y - xdiff >= 0  =>  x2 <= x + y
                var maxX2 = Math.Min(x + y, rows - 1);
                for (int x2 = x; x2 <= maxX2; x2++)
                {
                    var xdiff = x2 - x;
                    // y2 > y, b = y2 - xdiff >= 0, a = x2 + (y2 - y) < rows
                    var minY2 = Math.Max(y + 1, xdiff);
                    if (minY2 >= cols) continue;
                    var maxY2 = y + (rows - 1 - x2);
                    var end = rowStart[x2 + 1];
                    for (int k = nextIdx[x2 * (cols + 1) + minY2]; k < end; k++)
                    {
                        var y2 = posCols[k];
                        if (y2 > maxY2) break;
                        var ydiff = y2 - y;
                        if (span[(x + ydiff) * stride + (y - xdiff)] == '#'
                            && span[(x2 + ydiff) * stride + (y2 - xdiff)] == '#')
                        {
                            count++;
                        }
                    }
                }
            }
        }

        return count.ToString();
    }
}