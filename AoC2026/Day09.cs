using AdventOfCode;

namespace AoC2026;

public partial class Day09 : DayBase
{
    public override string Part1()
    {
        var input = Input;
        var top = "F" + new string('-', ReadLines(input).First().Length) + "7";

        var m = ReadLines(input).Select(line => "|" + line + "|");
        var bottom = "L" + new string('-', ReadLines(input).First().Length) + "J";

        char[][] map = [top.ToArray(), ..m.Select(s => s.ToArray()), bottom.ToArray()];

        var traces = new HashSet<(int x, int y)>(20_000);

        for (int i = 1; i < map.Length-1; i++)
        {
            for(int j=1;j<top.Length-1; j++)
            {
                //Console.Write(map[i][j]);
                if (map[i][j] == '.')
                    traces.Add((i, j));
            }
            //Console.WriteLine();
        }

        var count = 1;
        while (count == 1)
        {
            count = 0;
            foreach (var p in traces.ToList())
            {
                var (x, y) = p;
                var old = map[x][y];
                var next = GetTrace(ref map, x, y);
                if (old != next)
                {
                    count = 1;
                    map[x][y] = next;
                    traces.Remove(p);
                }
            }
        }
        return CalculateMap(ref map).ToString();
    }

    static long CalculateMap(ref char[][]map)
    {
        var countEmpty = 0;
        var debug = new List<string>();
        long total = 0;
        for (int i = 1; i < map.Length-1; i++)
        {
            for (int j = 1; j < map[0].Length-1; j++)
            {
                if (map[i][j] == '.')
                    countEmpty++;
                //Console.Write(map[i][j]);
                var factor = ((j-1)* 1000) + i;
                if (map[i][j] == '|')
                {
                    total += 2 * factor;
                    debug.Add($"{map[i][j]}:2 * {factor}");
                }
                else if (map[i][j] == '-')
                {
                    total += 3 * factor;
                    debug.Add($"{map[i][j]}:3 * {factor}");
                }
                else if (map[i][j] == 'F')
                {
                    total += 5 * factor;
                    debug.Add($"{map[i][j]}:5 * {factor}");
                }
                else if (map[i][j] == '7')
                {
                    total += 7 * factor;
                    debug.Add($"{map[i][j]}:7 * {factor}");
                }
                else if (map[i][j] == 'L')
                {
                    total += 11 * factor;
                    debug.Add($"{map[i][j]}:11 * {factor}");
                }
                else if (map[i][j] == 'J')
                {
                    total += 13 * factor;
                    debug.Add($"{map[i][j]}:13 * {factor}");
                }
            }
            //Console.WriteLine();
        }

        //Console.WriteLine(string.Join('|', debug));

        //Console.WriteLine($"Empty: {countEmpty}");
        //Console.WriteLine((map.Length-2) * (map[0].Length-2));
        return total;
    }

    static char GetTrace(ref char[][] map,int x, int y)
    {
        var n = map[x-1][y];
        var e = map[x][y+1];
        var s = map[x+1][y];
        var w = map[x][y-1];

        var exitUnforced = 0;
        if (new char[] { 'J', 'L', '|', '.' }.Contains(s))
            exitUnforced += 1;
        if (new char[] { 'F', 'L', '-', '.' }.Contains(w))
            exitUnforced += 2;
        if (new char[] { 'F', '7', '|', '.' }.Contains(n))
            exitUnforced += 4;
        if (new char[] { 'J', '7', '-', '.' }.Contains(e))
            exitUnforced += 8;

        var exitForced = 0;
        if (new char[] { 'J', 'L', '|'}.Contains(s))
            exitForced += 1;
        if (new char[] { 'F', 'L', '-'}.Contains(w))
            exitForced += 2;
        if (new char[] { 'F', '7', '|'}.Contains(n))
            exitForced += 4;
        if (new char[] { 'J', '7', '-'}.Contains(e))
            exitForced += 8;

        if (exitForced == 3)
            return '7';
        if (exitForced == 5)
            return '|';
        if (exitForced == 9)
            return 'F';
        if (exitForced == 6)
            return 'J';
        if (exitForced == 10)
            return '-';
        if (exitForced == 12)
            return 'L';

        if (exitUnforced == 3)
            return '7';
        if (exitUnforced == 5)
            return '|';
        if (exitUnforced == 9)
            return 'F';
        if (exitUnforced == 6)
            return 'J';
        if (exitUnforced == 10)
            return '-';
        if (exitUnforced == 12)
            return 'L';

        return map[x][y];
    }

    //public override string Part2()
    //{
    //    var input = Test2;
    //    var rowLength = ReadLines(input).First().Length;
    //    var top = new string('#', rowLength+2);
    //    var m = ReadLines(input).Select(line => "#" + line + "#");
    //    char[][] map = [top.ToArray(), .. m.Select(s => s.ToArray()), top.ToArray()];

    //    var horizontals = new EdgeState[map.Length][];
    //    var verticals = new EdgeState[map.Length-1][];

    //    for (int i=0;i<map.Length-1;i++)
    //    {
    //        horizontals[i] = new EdgeState[top.Length-1];
    //        verticals[i] = new EdgeState[top.Length];
    //    }
    //    horizontals[map.Length-1] = new EdgeState[top.Length-1];

    //    var traces = new HashSet<(int x, int y)>(20_000);
    //    for(int i=1;i<map.Length-2;i++)
    //    {
    //        for (int j=1;j<top.Length-2;j++)
    //        {
    //            if (map[i][j] == '.')
    //                traces.Add((i, j));
    //            else if (map[i][j] == '#')
    //            {
    //                horizontals[i][j] = EdgeState.Off;
    //                horizontals[i][j - 1] = EdgeState.Off;
    //                verticals[i][j] = EdgeState.Off;
    //                verticals[i - 1][j] = EdgeState.Off;
    //            }
    //            else if (map[i][j] == 'F')
    //            {
    //                horizontals[i][j] = EdgeState.On;
    //                horizontals[i][j - 1] = EdgeState.Off;
    //                verticals[i][j] = EdgeState.On;
    //                verticals[i - 1][j] = EdgeState.Off;
    //            }
    //            else if (map[i][j] == 'L')
    //            {
    //                horizontals[i][j] = EdgeState.Off;
    //                horizontals[i][j - 1] = EdgeState.Off;
    //                verticals[i][j] = EdgeState.On;
    //                verticals[i - 1][j] = EdgeState.On;
    //            }
    //            else if (map[i][j] == '7')
    //            {
    //                horizontals[i][j] = EdgeState.Off;
    //                horizontals[i][j - 1] = EdgeState.On;
    //                verticals[i][j] = EdgeState.On;
    //                verticals[i - 1][j] = EdgeState.Off;
    //            }
    //            else if (map[i][j] == 'J')
    //            {
    //                horizontals[i][j] = EdgeState.Off;
    //                horizontals[i][j - 1] = EdgeState.On;
    //                verticals[i][j] = EdgeState.Off;
    //                verticals[i - 1][j] = EdgeState.On;
    //            }
    //            else if (map[i][j] == '|')
    //            {
    //                horizontals[i][j] = EdgeState.Off;
    //                horizontals[i][j - 1] = EdgeState.Off;
    //                verticals[i][j] = EdgeState.On;
    //                verticals[i - 1][j] = EdgeState.On;
    //            }
    //            else if (map[i][j] == '-')
    //            {
    //                horizontals[i][j] = EdgeState.On;
    //                horizontals[i][j - 1] = EdgeState.On;
    //                verticals[i][j] = EdgeState.Off;
    //                verticals[i - 1][j] = EdgeState.Off;
    //            }
    //        }
    //    }

    //    for (int i=0;i<horizontals.Length;i++)
    //    {
    //        horizontals[i][0] = EdgeState.Off;
    //        horizontals[i][top.Length-2] = EdgeState.Off;
    //    }

    //    for (int i=0;i<verticals[0].Length;i++)
    //    {
    //        verticals[0][i] = EdgeState.Off;
    //        verticals[verticals.Length - 1][i] = EdgeState.Off;
    //    }

    //    Console.WriteLine("Let's go.");
    //    var iterationCounter = 0;
    //    var count = 1;
    //    while (count == 1 && iterationCounter < 20_000)
    //    {
    //        iterationCounter++;
    //        count = 0;
    //        foreach (var p in traces.ToList())
    //        {
    //            var (x, y) = p;
    //            var old = map[x][y];

    //            var edges = new EdgeState[] { horizontals[x][y], horizontals[x][y-1], verticals[x][y], verticals[x-1][y] };
    //            if (edges.Count(e => e == EdgeState.On) == 2)
    //            {
    //                if (horizontals[x][y] == EdgeState.Unknown)
    //                    horizontals[x][y] = EdgeState.Off;
    //                if (horizontals[x][y-1] == EdgeState.Unknown)
    //                    horizontals[x][y-1] = EdgeState.Off;
    //                if (verticals[x][y] == EdgeState.Unknown)
    //                    verticals[x][y] = EdgeState.Off;
    //                if (verticals[x-1][y] == EdgeState.Unknown)
    //                    verticals[x-1][y] = EdgeState.Off;
    //                count = 1;
    //            }
    //            else if (edges.Count(e => e == EdgeState.Off) == 2)
    //            {
    //                if (horizontals[x][y] == EdgeState.Unknown)
    //                    horizontals[x][y] = EdgeState.On;
    //                if (horizontals[x][y - 1] == EdgeState.Unknown)
    //                    horizontals[x][y - 1] = EdgeState.On;
    //                if (verticals[x][y] == EdgeState.Unknown)
    //                    verticals[x][y] = EdgeState.On;
    //                if (verticals[x - 1][y] == EdgeState.Unknown)
    //                    verticals[x - 1][y] = EdgeState.On;
    //                count = 1;
    //            }
    //            else
    //            {
    //                continue;
    //            }

    //            if (horizontals[x][y] == EdgeState.On
    //                && verticals[x][y] == EdgeState.On)
    //                map[x][y] = 'F';
    //            else if (horizontals[x][y] == EdgeState.On
    //                && horizontals[x][y-1] == EdgeState.On)
    //                map[x][y] = '-';
    //            else if (horizontals[x][y] == EdgeState.On
    //                && verticals[x-1][y] == EdgeState.On)
    //                map[x][y] = 'L';
    //            else if (horizontals[x][y-1] == EdgeState.On
    //                && verticals[x - 1][y] == EdgeState.On)
    //                map[x][y] = 'J';
    //            else if (verticals[x][y] == EdgeState.On
    //                && verticals[x - 1][y] == EdgeState.On)
    //                map[x][y] = '|';
    //            else if (horizontals[x][y-1] == EdgeState.On
    //                && verticals[x][y] == EdgeState.On)
    //                map[x][y] = '7';
    //        }
    //    }
    //    return CalculateMap(ref map).ToString();
    //}

    public override string Part2()
    {
        var input = Input;
        var lines = ReadLines(input).ToList();
        var pad = new string('#', lines[0].Length + 2);
        char[][] map = [pad.ToCharArray(), .. lines.Select(l => ("#" + l + "#").ToCharArray()), pad.ToCharArray()];

        var solved = Solve(new Board(map)) ?? throw new InvalidOperationException("No solution");
        solved.WriteShapes(map);
        return CalculateMap(ref map).ToString();
    }

    static Board? Solve(Board b)
    {
        if (!b.Propagate()) return null;
        var e = b.PickUnknownEdge();
        if (e < 0) return b.IsComplete ? b : null;

        var copy = b.Clone();
        if (copy.Set(e, EdgeState.On) && Solve(copy) is { } result) return result;
        return b.Set(e, EdgeState.Off) ? Solve(b) : null;
    }

    sealed class Board
    {
        // Directions: 0 = right, 1 = left, 2 = down, 3 = up
        readonly int C, RC, traceCount;
        readonly bool[] isTrace;
        EdgeState[] edges; // [0..RC) = right edge of cell, [RC..2RC) = down edge of cell
        int[] parent;
        int onCount;
        Queue<int> queue = new();

        public Board(char[][] map)
        {
            C = map[0].Length;
            RC = map.Length * C;
            isTrace = new bool[RC];
            for (int r = 0; r < map.Length; r++)
                for (int c = 0; c < C; c++)
                    if (map[r][c] != '#') { isTrace[r * C + c] = true; traceCount++; }

            edges = new EdgeState[2 * RC];
            parent = Enumerable.Range(0, RC).ToArray();

            // Edges touching an obstruction or the border are Off
            for (int e = 0; e < edges.Length; e++)
            {
                var (a, b) = Ends(e);
                if (b >= RC || !isTrace[a] || !isTrace[b]) edges[e] = EdgeState.Off;
            }

            // Known shapes fix all four of their edges
            for (int id = 0; id < RC; id++)
            {
                var ch = map[id / C][id % C];
                if (ch is '#' or '.') continue;
                var mask = ToMask(ch);
                for (int d = 0; d < 4; d++)
                    if (!Set(CellEdge(id, d), (mask >> d & 1) == 1 ? EdgeState.On : EdgeState.Off))
                        throw new InvalidOperationException($"Inconsistent input at {id / C},{id % C}");
            }
        }

        public bool IsComplete => onCount == traceCount;

        (int a, int b) Ends(int e) => e < RC ? (e, e + 1) : (e - RC, e - RC + C);

        int CellEdge(int id, int d) => d switch
        {
            0 => id,
            1 => id - 1,
            2 => RC + id,
            _ => RC + id - C,
        };

        int Find(int x)
        {
            while (parent[x] != x) x = parent[x] = parent[parent[x]];
            return x;
        }

        public bool Set(int e, EdgeState s)
        {
            if (edges[e] == s) return true;
            if (edges[e] != EdgeState.Unknown) return false;

            var (a, b) = Ends(e);
            if (s == EdgeState.On)
            {
                int ra = Find(a), rb = Find(b);
                if (ra == rb && onCount + 1 != traceCount) return false; // premature loop
                parent[ra] = rb;
                onCount++;
            }
            edges[e] = s;
            queue.Enqueue(a);
            queue.Enqueue(b);
            return true;
        }

        public bool Propagate()
        {
            while (true)
            {
                while (queue.TryDequeue(out var id))
                    if (!CheckCell(id)) return false;

                // Loop rule: an edge joining a fragment to itself must be Off
                bool changed = false;
                for (int e = 0; e < edges.Length; e++)
                {
                    if (edges[e] != EdgeState.Unknown) continue;
                    var (a, b) = Ends(e);
                    if (Find(a) == Find(b) && onCount + 1 < traceCount)
                    {
                        edges[e] = EdgeState.Off;
                        queue.Enqueue(a);
                        queue.Enqueue(b);
                        changed = true;
                    }
                }
                if (!changed) return true;
            }
        }

        bool CheckCell(int id)
        {
            if (!isTrace[id]) return true;
            int on = 0, unk = 0;
            for (int d = 0; d < 4; d++)
            {
                var s = edges[CellEdge(id, d)];
                if (s == EdgeState.On) on++;
                else if (s == EdgeState.Unknown) unk++;
            }
            if (on > 2 || on + unk < 2) return false; // contradiction
            if (unk == 0) return true;

            EdgeState fill = on == 2 ? EdgeState.Off
                           : on + unk == 2 ? EdgeState.On
                           : EdgeState.Unknown;
            if (fill == EdgeState.Unknown) return true;

            for (int d = 0; d < 4; d++)
            {
                var e = CellEdge(id, d);
                if (edges[e] == EdgeState.Unknown && !Set(e, fill)) return false;
            }
            return true;
        }

        // Prefer extending a path end (cell with exactly one On edge)
        public int PickUnknownEdge()
        {
            int fallback = -1;
            for (int id = 0; id < RC; id++)
            {
                if (!isTrace[id]) continue;
                int on = 0, unknownEdge = -1;
                for (int d = 0; d < 4; d++)
                {
                    var e = CellEdge(id, d);
                    if (edges[e] == EdgeState.On) on++;
                    else if (edges[e] == EdgeState.Unknown) unknownEdge = e;
                }
                if (unknownEdge < 0) continue;
                if (on == 1) return unknownEdge;
                fallback = unknownEdge;
            }
            return fallback;
        }

        public Board Clone()
        {
            var b = (Board)MemberwiseClone();
            b.edges = (EdgeState[])edges.Clone();
            b.parent = (int[])parent.Clone();
            b.queue = new();
            return b;
        }

        public void WriteShapes(char[][] map)
        {
            for (int id = 0; id < RC; id++)
            {
                if (!isTrace[id]) continue;
                int mask = 0;
                for (int d = 0; d < 4; d++)
                    if (edges[CellEdge(id, d)] == EdgeState.On) mask |= 1 << d;
                map[id / C][id % C] = FromMask(mask);
            }
        }

        static int ToMask(char ch) => ch switch
        {
            '-' => 0b0011, // right + left
            'F' => 0b0101, // right + down
            '7' => 0b0110, // left + down
            '|' => 0b1100, // down + up
            'L' => 0b1001, // right + up
            'J' => 0b1010, // left + up
            _ => throw new ArgumentException($"Unknown tile {ch}"),
        };

        static char FromMask(int mask) => mask switch
        {
            0b0011 => '-',
            0b0101 => 'F',
            0b0110 => '7',
            0b1100 => '|',
            0b1001 => 'L',
            0b1010 => 'J',
            _ => '.',
        };
    }

    enum EdgeState : byte { Unknown, Off, On }
}
