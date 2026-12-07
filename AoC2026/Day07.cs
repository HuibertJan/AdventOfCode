using AdventOfCode;
using System.Numerics;

namespace AoC2026;

public partial class Day07 : DayBase
{
    public override string Part1()
    {
        var (x, y) = Locate(Input, "SHOVEL");
        return $"{x},{y}";
    }

    static (int X, int Y) Locate(ReadOnlySpan<char> instructions, ReadOnlySpan<char> location)
    {
        // One slot per instruction, at most half full.
        var lines = instructions.Count('\n') + 1;
        var capacity = (int)BitOperations.RoundUpToPowerOf2((uint)lines * 2);
        Span<Slot> slots = capacity <= 4096 ? stackalloc Slot[capacity] : new Slot[capacity];
        slots.Clear();

        var map = new Map(instructions, slots);
        var start = 0;
        if (!map.Resolve(ReadName(location, ref start), out var x, out var y))
        {
            throw new InvalidDataException($"The instructions do not lead to {location}.");
        }

        return (x, y);
    }

    enum State : byte { Unknown, Busy, Known }

    struct Slot
    {
        public ulong Name;  // 0 marks an empty slot
        public int Rest;    // where the instruction continues after "NAME is "
        public int X, Y;    // valid once State is Known
        public State State;
    }

    // Indexes every instruction by the location it describes, and only reads
    // the rest of an instruction once that location is actually asked for.
    //
    // A location described more than once takes several slots along the same
    // probe sequence; the first of them carries the State and coordinates.
    readonly ref struct Map
    {
        readonly ReadOnlySpan<char> text;
        readonly Span<Slot> slots;
        readonly int shift;

        public Map(ReadOnlySpan<char> text, Span<Slot> slots)
        {
            this.text = text;
            this.slots = slots;
            shift = 64 - BitOperations.Log2((uint)slots.Length);

            for (int pos = 0; pos < text.Length;)
            {
                var name = ReadName(text, ref pos);
                if (name != 0)
                {
                    var i = Home(name);
                    while (slots[i].Name != 0) i = Next(i);
                    slots[i].Name = name;
                    slots[i].Rest = pos + " is ".Length;
                }

                var newline = text[pos..].IndexOf('\n');
                if (newline < 0) break;
                pos += newline + 1;
            }
        }

        int Home(ulong name) => (int)((name * 0x9E3779B97F4A7C15UL) >> shift);

        int Next(int i) => (i + 1) & (slots.Length - 1);

        public bool Resolve(ulong name, out int x, out int y)
        {
            x = y = 0;
            var first = -1;
            for (var i = Home(name); slots[i].Name != 0; i = Next(i))
            {
                if (slots[i].Name != name) continue;

                if (first < 0)
                {
                    first = i;
                    if (slots[i].State == State.Known)
                    {
                        (x, y) = (slots[i].X, slots[i].Y);
                        return true;
                    }

                    // Already being worked out further up: the instructions loop.
                    if (slots[i].State == State.Busy) return false;
                    slots[i].State = State.Busy;
                }

                if (Follow(slots[i].Rest, out x, out y))
                {
                    slots[first].X = x;
                    slots[first].Y = y;
                    slots[first].State = State.Known;
                    return true;
                }
            }

            if (first >= 0) slots[first].State = State.Unknown;
            return false;
        }

        bool Follow(int pos, out int x, out int y)
        {
            if (text[pos] == 'a')
            {
                pos += "at ".Length;
                x = ReadNumber(text, ref pos);
                pos++;
                y = ReadNumber(text, ref pos);
                return true;
            }

            if (text[pos] == 'b')
            {
                pos += "between ".Length;
                var one = ReadName(text, ref pos);
                pos += " and ".Length;
                var other = ReadName(text, ref pos);
                if (!Resolve(one, out x, out y) || !Resolve(other, out var otherX, out var otherY)) return false;

                x = (x + otherX) / 2;
                y = (y + otherY) / 2;
                return true;
            }

            var dx = ReadNumber(text, ref pos);
            pos++;
            var dy = ReadNumber(text, ref pos);
            pos += " from ".Length;
            if (!Resolve(ReadName(text, ref pos), out x, out y)) return false;

            x += dx;
            y += dy;
            return true;
        }
    }

    // Packs a name of capital letters into five bits per letter.
    static ulong ReadName(ReadOnlySpan<char> text, ref int pos)
    {
        var start = pos;
        ulong name = 0;
        while (pos < text.Length && char.IsAsciiLetterUpper(text[pos]))
        {
            name = name << 5 | (uint)(text[pos++] - '@');
        }

        if (pos - start > 12) throw new NotSupportedException("Names longer than 12 letters do not fit the lookup key.");
        return name;
    }

    static int ReadNumber(ReadOnlySpan<char> text, ref int pos)
    {
        var negative = text[pos] == '-';
        if (negative || text[pos] == '+') pos++;

        var value = 0;
        while (pos < text.Length && char.IsAsciiDigit(text[pos]))
        {
            value = value * 10 + (text[pos++] - '0');
        }

        return negative ? -value : value;
    }

    public override string Part2()
    {
        var (x, y) = Solve(Input, "X");
        return $"{x},{y}";
    }

    // Nothing says where X is, only how other locations relate to it, and no
    // chain of single steps gets there. So treat every instruction as a linear
    // equation over the locations it names and solve them together:
    //
    //   N is at x,y          N         = x,y
    //   N is dx,dy from A    N - A     = dx,dy
    //   N is between A and B 2N - A - B = 0,0
    //
    // Both coordinates share the same coefficients, so one elimination carries
    // two right-hand sides.
    //
    // The arithmetic is modulo the prime P rather than in fractions: values stay
    // small, "is this zero" is exact, and a coordinate comes out right as long
    // as it lies within P / 2 of zero.
    const uint P = 2147483647;

    static (int X, int Y) Solve(ReadOnlySpan<char> instructions, ReadOnlySpan<char> location)
    {
        // At most three locations per instruction, plus the one asked for.
        var lines = instructions.Count('\n') + 1;
        var locations = lines * 3 + 1;
        var capacity = (int)BitOperations.RoundUpToPowerOf2((uint)(lines + 1) * 4);
        var small = lines <= 1024;
        Span<ulong> names = small ? stackalloc ulong[capacity] : new ulong[capacity];
        Span<int> ids = small ? stackalloc int[capacity] : new int[capacity];
        Span<uint> row = small ? stackalloc uint[locations] : new uint[locations];
        Span<int> pivotStart = small ? stackalloc int[locations] : new int[locations];
        Span<int> pivotEnd = small ? stackalloc int[locations] : new int[locations];
        Span<uint> pivotX = small ? stackalloc uint[locations] : new uint[locations];
        Span<uint> pivotY = small ? stackalloc uint[locations] : new uint[locations];
        names.Clear();
        row.Clear();
        pivotStart.Fill(-1);
        var equations = new Equations(names, ids, row, pivotStart, pivotEnd, pivotX, pivotY);

        for (int pos = 0; pos < instructions.Length;)
        {
            var name = ReadName(instructions, ref pos);
            if (name != 0)
            {
                pos += " is ".Length;
                var subject = equations.Index(name);
                int x = 0, y = 0;
                if (instructions[pos] == 'a')
                {
                    pos += "at ".Length;
                    x = ReadNumber(instructions, ref pos);
                    pos++;
                    y = ReadNumber(instructions, ref pos);
                    equations.Term(subject, 1);
                }
                else if (instructions[pos] == 'b')
                {
                    pos += "between ".Length;
                    var one = equations.Index(ReadName(instructions, ref pos));
                    pos += " and ".Length;
                    var other = equations.Index(ReadName(instructions, ref pos));
                    equations.Term(subject, 2);
                    equations.Term(one, P - 1);
                    equations.Term(other, P - 1);
                }
                else
                {
                    x = ReadNumber(instructions, ref pos);
                    pos++;
                    y = ReadNumber(instructions, ref pos);
                    pos += " from ".Length;
                    equations.Term(subject, 1);
                    equations.Term(equations.Index(ReadName(instructions, ref pos)), P - 1);
                }

                equations.Commit(x, y);
            }

            var newline = instructions[pos..].IndexOf('\n');
            if (newline < 0) break;
            pos += newline + 1;
        }

        var start = 0;
        return equations.Value(equations.Index(ReadName(location, ref start)));
    }

    // Gaussian elimination, one equation at a time. Each equation that says
    // something new is kept as a pivot:
    //
    //   pivot location + sum(coefficient * other location) = pivotX, pivotY
    //
    // A pivot never mentions a location that already had a pivot when it was
    // made, so substituting pivots into an equation always terminates.
    ref struct Equations
    {
        readonly Span<ulong> names;      // hash table: packed name -> ids
        readonly Span<int> ids;
        readonly int shift;
        int count;

        readonly Span<uint> row;         // the equation being built, one coefficient per location
        readonly List<int> touched;      // every location whose coefficient left zero; may repeat

        readonly Span<int> pivotStart;   // per location: its pivot's terms in `terms`, -1 if none
        readonly Span<int> pivotEnd;
        readonly Span<uint> pivotX;
        readonly Span<uint> pivotY;
        readonly List<(int Location, uint Coefficient)> terms;

        public Equations(Span<ulong> names, Span<int> ids, Span<uint> row,
            Span<int> pivotStart, Span<int> pivotEnd, Span<uint> pivotX, Span<uint> pivotY)
        {
            this.names = names;
            this.ids = ids;
            this.row = row;
            this.pivotStart = pivotStart;
            this.pivotEnd = pivotEnd;
            this.pivotX = pivotX;
            this.pivotY = pivotY;
            shift = 64 - BitOperations.Log2((uint)names.Length);
            touched = new List<int>(16);
            terms = new List<(int, uint)>(row.Length);
        }

        public int Index(ulong name)
        {
            var i = (int)((name * 0x9E3779B97F4A7C15UL) >> shift);
            for (; names[i] != 0; i = (i + 1) & (names.Length - 1))
            {
                if (names[i] == name) return ids[i];
            }

            names[i] = name;
            return ids[i] = count++;
        }

        // Adds coefficient * location to the left-hand side of the equation being built.
        public void Term(int location, uint coefficient)
        {
            var before = row[location];
            var after = before + coefficient;
            row[location] = after >= P ? after - P : after;
            if (before == 0) touched.Add(location);
        }

        // Finishes the equation being built with right-hand side x,y.
        public void Commit(int x, int y)
        {
            var rx = (uint)(x < 0 ? x + P : x);
            var ry = (uint)(y < 0 ? y + P : y);
            Substitute(ref rx, ref ry);

            // Whatever is left has no pivot yet: the first such location gets this one.
            var pivot = -1;
            uint scale = 0;
            foreach (var location in touched)
            {
                var coefficient = row[location];
                if (coefficient == 0) continue;

                row[location] = 0;
                if (pivot < 0)
                {
                    pivot = location;
                    scale = Inverse(coefficient);
                    pivotStart[pivot] = terms.Count;
                }
                else
                {
                    terms.Add((location, Multiply(coefficient, scale)));
                }
            }

            touched.Clear();
            if (pivot < 0)
            {
                // Nothing left: the equation only repeats what was already known.
                if (rx != 0 || ry != 0) throw new InvalidDataException("The instructions contradict each other.");
                return;
            }

            pivotEnd[pivot] = terms.Count;
            pivotX[pivot] = Multiply(rx, scale);
            pivotY[pivot] = Multiply(ry, scale);
        }

        public (int X, int Y) Value(int location)
        {
            // Reduce "location - 0,0": once only a constant is left, that is where it is.
            Term(location, 1);
            uint x = 0, y = 0;
            Substitute(ref x, ref y);
            foreach (var other in touched)
            {
                if (row[other] != 0) throw new InvalidDataException("The instructions do not pin that location down.");
            }

            touched.Clear();
            return (Signed(P - x), Signed(P - y));

            static int Signed(uint value) => value > P / 2 ? (int)value - (int)P : (int)value;
        }

        // Replaces every location in the row that has a pivot by that pivot's other side.
        void Substitute(ref uint x, ref uint y)
        {
            // A substitution can touch further locations, which join the end of the list.
            for (int i = 0; i < touched.Count; i++)
            {
                var location = touched[i];
                var factor = row[location];
                if (factor == 0 || pivotStart[location] < 0) continue;

                row[location] = 0;
                x = Subtract(x, Multiply(factor, pivotX[location]));
                y = Subtract(y, Multiply(factor, pivotY[location]));
                for (int k = pivotStart[location]; k < pivotEnd[location]; k++)
                {
                    var (other, coefficient) = terms[k];
                    var before = row[other];
                    row[other] = Subtract(before, Multiply(factor, coefficient));
                    if (before == 0) touched.Add(other);
                }
            }
        }

        static uint Subtract(uint a, uint b) => a >= b ? a - b : a + P - b;

        static uint Multiply(uint a, uint b) => (uint)((ulong)a * b % P);

        // a^(P-2), which is 1/a modulo a prime.
        static uint Inverse(uint a)
        {
            // 1 and -1 are their own inverses, and common enough as pivots to be worth skipping.
            if (a is 1 or P - 1) return a;

            uint result = 1;
            for (var exponent = P - 2; exponent > 0; exponent >>= 1)
            {
                if ((exponent & 1) != 0) result = Multiply(result, a);
                a = Multiply(a, a);
            }

            return result;
        }
    }
}
