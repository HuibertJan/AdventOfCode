using AdventOfCode;

namespace AoC2026;

public partial class Day06 : DayBase
{
    public override string Part1()
    {
        return Middle(Input).ToString();
    }

    // Peel the grid like an onion: start from every light on the edge (fewer
    // than four wires) and work inwards. The light reached last is the middle.
    static int Middle(ReadOnlySpan<char> manual)
    {
        const byte Reached = 0x80;
        var (neighbours, wires) = ReadWiring(manual);

        Span<int> queue = wires.Length <= 4096 ? stackalloc int[wires.Length] : new int[wires.Length];
        var tail = 0;
        for (int id = 0; id < wires.Length; id++)
        {
            if (wires[id] is > 0 and < 4)
            {
                wires[id] |= Reached;
                queue[tail++] = id;
            }
        }

        if (tail == 0) throw new InvalidDataException("The manual describes no wires.");

        for (int head = 0; head < tail; head++)
        {
            var id = queue[head];
            var count = wires[id] & ~Reached;
            for (int k = 0; k < count; k++)
            {
                var next = neighbours[id * 4 + k];
                if ((wires[next] & Reached) != 0) continue;

                wires[next] |= Reached;
                queue[tail++] = next;
            }
        }

        return queue[tail - 1];
    }

    // Light `id` is wired to neighbours[id * 4 .. id * 4 + wires[id]]. Each wire
    // is stored at both ends, whichever end (or both) the manual lists it under.
    static (int[] Neighbours, byte[] Wires) ReadWiring(ReadOnlySpan<char> manual)
    {
        // Room for IDs up to 2047 (the puzzle asks about light 2026); larger IDs grow the tables.
        var neighbours = new int[4 * 2048];
        var wires = new byte[2048];

        var light = -1;
        var number = 0;
        var digits = false;
        foreach (var c in manual)
        {
            if (char.IsAsciiDigit(c))
            {
                number = number * 10 + (c - '0');
                digits = true;
                continue;
            }

            if (digits)
            {
                if (c == '-') light = number;
                else if (light >= 0) Connect(ref neighbours, ref wires, light, number);
            }

            if (c == '\n') light = -1;
            number = 0;
            digits = false;
        }

        if (digits && light >= 0) Connect(ref neighbours, ref wires, light, number);

        return (neighbours, wires);

        static void Connect(ref int[] neighbours, ref byte[] wires, int a, int b)
        {
            var needed = Math.Max(a, b) + 1;
            if (needed > wires.Length)
            {
                var size = Math.Max(needed, wires.Length * 2);
                Array.Resize(ref wires, size);
                Array.Resize(ref neighbours, size * 4);
            }

            Add(neighbours, wires, a, b);
            Add(neighbours, wires, b, a);
        }

        static void Add(int[] neighbours, byte[] wires, int from, int to)
        {
            var count = wires[from];
            var own = neighbours.AsSpan(from * 4, 4);
            for (int k = 0; k < count; k++)
            {
                if (own[k] == to) return;
            }

            if (count == 4) throw new InvalidDataException($"Light {from} has more than four wires.");

            own[count] = to;
            wires[from] = (byte)(count + 1);
        }
    }

    public override string Part2()
    {
        var (x, y) = Locate(Input, 2026, (47, 30), (29, 59), (56, 35));
        return $"{x},{y}";
    }

    // Where `light` ends up once lights 1, 2 and 3 sit at the given coordinates.
    static (int X, int Y) Locate(ReadOnlySpan<char> manual, int light,
        (int X, int Y) one, (int X, int Y) two, (int X, int Y) three)
    {
        var (neighbours, wires) = ReadWiring(manual);
        var size = wires.Length;
        Span<int> fromA = size <= 4096 ? stackalloc int[size] : new int[size];
        Span<int> fromB = size <= 4096 ? stackalloc int[size] : new int[size];
        Span<int> queue = size <= 4096 ? stackalloc int[size] : new int[size];

        // Two corners on the same side of the grid pin down every light: with a
        // at (0, 0) and b at (0, side), a light at (row, col) is row + col steps
        // from a and row + side - col steps from b.
        var a = wires.AsSpan().IndexOf((byte)2);
        if (a < 0) throw new InvalidDataException("The manual describes no grid.");
        Steps(neighbours, wires, a, fromA, queue);

        // Of the other three corners, the nearest ones share a side with a.
        var b = -1;
        for (int id = 0; id < size; id++)
        {
            if (wires[id] == 2 && id != a && (b < 0 || fromA[id] < fromA[b])) b = id;
        }

        Steps(neighbours, wires, b, fromB, queue);
        var side = fromA[b];

        var origin = Cell(1, fromA, fromB, side);
        var toTwo = Offset(Cell(2, fromA, fromB, side), origin);
        var toThree = Offset(Cell(3, fromA, fromB, side), origin);
        var toLight = Offset(Cell(light, fromA, fromB, side), origin);

        // The four rotations, each with and without a flip.
        for (int orientation = 0; orientation < 8; orientation++)
        {
            if (Turn(toTwo, orientation) == (two.X - one.X, two.Y - one.Y)
                && Turn(toThree, orientation) == (three.X - one.X, three.Y - one.Y))
            {
                var (dx, dy) = Turn(toLight, orientation);
                return (one.X + dx, one.Y + dy);
            }
        }

        throw new InvalidDataException("No orientation puts lights 1, 2 and 3 at those coordinates.");

        static (int Row, int Col) Cell(int id, ReadOnlySpan<int> fromA, ReadOnlySpan<int> fromB, int side) =>
            ((fromA[id] + fromB[id] - side) / 2, (fromA[id] - fromB[id] + side) / 2);

        static (int Row, int Col) Offset((int Row, int Col) cell, (int Row, int Col) origin) =>
            (cell.Row - origin.Row, cell.Col - origin.Col);

        static (int X, int Y) Turn((int Row, int Col) offset, int orientation)
        {
            var (x, y) = (orientation & 4) != 0 ? (offset.Col, offset.Row) : (offset.Row, offset.Col);
            return ((orientation & 1) != 0 ? -x : x, (orientation & 2) != 0 ? -y : y);
        }
    }

    // Fills steps[id] with the number of wires between start and light id.
    static void Steps(int[] neighbours, byte[] wires, int start, Span<int> steps, Span<int> queue)
    {
        steps.Fill(-1);
        steps[start] = 0;
        queue[0] = start;
        var tail = 1;
        for (int head = 0; head < tail; head++)
        {
            var id = queue[head];
            for (int k = 0; k < wires[id]; k++)
            {
                var next = neighbours[id * 4 + k];
                if (steps[next] >= 0) continue;

                steps[next] = steps[id] + 1;
                queue[tail++] = next;
            }
        }
    }
}
