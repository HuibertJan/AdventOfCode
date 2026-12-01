using AdventOfCode;

namespace AoC2015;

public partial class Day06 : DayBase
{
    private const byte Off = 0, On = 1, Toggle = 2;

    private struct Instruction
    {
        public byte Op;
        public int X1, Y1, X2, Y2; // X2/Y2 exclusive; after compression these are segment indices
    }

    public override string Part1() => Solve(brightness: false).ToString();

    public override string Part2() => Solve(brightness: true).ToString();

    private long Solve(bool brightness)
    {
        var input = Input.AsSpan();
        var maxLines = input.Count('\n') + 1;

        Span<Instruction> instructions = maxLines <= 1024 ? stackalloc Instruction[maxLines] : new Instruction[maxLines];
        var count = 0;
        foreach (var raw in input.EnumerateLines())
        {
            var line = raw.Trim();
            if (!line.IsEmpty)
                instructions[count++] = Parse(line);
        }
        instructions = instructions[..count];

        // Coordinate compression: only rectangle edges matter.
        Span<int> xs = count <= 1024 ? stackalloc int[count * 2 + 2] : new int[count * 2 + 2];
        Span<int> ys = count <= 1024 ? stackalloc int[count * 2 + 2] : new int[count * 2 + 2];
        for (var i = 0; i < count; i++)
        {
            xs[i * 2] = instructions[i].X1;
            xs[i * 2 + 1] = instructions[i].X2;
            ys[i * 2] = instructions[i].Y1;
            ys[i * 2 + 1] = instructions[i].Y2;
        }
        xs[^2] = ys[^2] = 0;
        xs[^1] = ys[^1] = 1000;
        xs = SortDistinct(xs);
        ys = SortDistinct(ys);

        foreach (ref var ins in instructions)
        {
            ins.X1 = xs.BinarySearch(ins.X1);
            ins.X2 = xs.BinarySearch(ins.X2);
            ins.Y1 = ys.BinarySearch(ins.Y1);
            ins.Y2 = ys.BinarySearch(ins.Y2);
        }

        var nx = xs.Length - 1;
        Span<int> row = nx <= 4096 ? stackalloc int[nx] : new int[nx];
        long total = 0;

        for (var yi = 0; yi < ys.Length - 1; yi++)
        {
            row.Clear();
            foreach (ref readonly var ins in instructions)
            {
                if (yi < ins.Y1 || yi >= ins.Y2)
                    continue;

                var cells = row[ins.X1..ins.X2];
                if (brightness)
                {
                    switch (ins.Op)
                    {
                        case On:
                            for (var i = 0; i < cells.Length; i++) cells[i]++;
                            break;
                        case Off:
                            for (var i = 0; i < cells.Length; i++) if (cells[i] > 0) cells[i]--;
                            break;
                        default:
                            for (var i = 0; i < cells.Length; i++) cells[i] += 2;
                            break;
                    }
                }
                else
                {
                    switch (ins.Op)
                    {
                        case On: cells.Fill(1); break;
                        case Off: cells.Clear(); break;
                        default:
                            for (var i = 0; i < cells.Length; i++) cells[i] ^= 1;
                            break;
                    }
                }
            }

            long rowSum = 0;
            for (var xi = 0; xi < nx; xi++)
                rowSum += (long)row[xi] * (xs[xi + 1] - xs[xi]);
            total += rowSum * (ys[yi + 1] - ys[yi]);
        }

        return total;
    }

    private static Span<int> SortDistinct(Span<int> values)
    {
        values.Sort();
        var n = 1;
        for (var i = 1; i < values.Length; i++)
        {
            if (values[i] != values[n - 1])
                values[n++] = values[i];
        }
        return values[..n];
    }

    private static Instruction Parse(ReadOnlySpan<char> line)
    {
        Instruction ins;
        if (line.StartsWith("toggle"))
        {
            ins.Op = Toggle;
            line = line[7..];
        }
        else if (line.StartsWith("turn on"))
        {
            ins.Op = On;
            line = line[8..];
        }
        else
        {
            ins.Op = Off;
            line = line[9..];
        }

        // "x1,y1 through x2,y2"
        var pos = 0;
        ins.X1 = ReadInt(line, ref pos);
        ins.Y1 = ReadInt(line, ref pos);
        ins.X2 = ReadInt(line, ref pos) + 1;
        ins.Y2 = ReadInt(line, ref pos) + 1;
        return ins;
    }

    private static int ReadInt(ReadOnlySpan<char> s, ref int pos)
    {
        while (!char.IsAsciiDigit(s[pos])) pos++;
        var value = 0;
        while (pos < s.Length && char.IsAsciiDigit(s[pos]))
            value = value * 10 + (s[pos++] - '0');
        return value;
    }
}