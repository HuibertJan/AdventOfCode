using AdventOfCode;

namespace AoC2026;

public partial class Day04 : DayBase
{
    public override string Part1()
    {
        var total = 0;
        foreach (var line in Input.AsSpan().EnumerateLines())
        {
            if (line.Length > 0) total += MinPeriod(line);
        }

        return total.ToString();
    }

    // Smallest p such that all known colours at positions with the same index mod p agree.
    static int MinPeriod(ReadOnlySpan<char> barcode)
    {
        var n = barcode.Length;
        if (n > 64) return MinPeriodWide(barcode);

        // One bitmask of positions per colour; '?' sets nothing.
        Span<ulong> masks = stackalloc ulong[6];
        masks.Clear();
        for (int i = 0; i < n; i++)
        {
            var colour = "roygbv".IndexOf(barcode[i]);
            if (colour >= 0) masks[colour] |= 1UL << i;
        }

        for (int p = 1; p < n; p++)
        {
            // Fold each colour onto the first p positions. The period works
            // when no two colours claim the same position.
            var window = (1UL << p) - 1;
            ulong taken = 0;
            var fits = true;
            foreach (var mask in masks)
            {
                ulong folded = 0;
                for (var m = mask; m != 0; m >>= p) folded |= m;
                folded &= window;
                if ((taken & folded) != 0) { fits = false; break; }
                taken |= folded;
            }

            if (fits) return p;
        }

        return n;
    }

    // Same question for a barcode of any length. Line breaks are skipped, so
    // the whole input can be passed in as the single barcode of part 2.
    //
    // A period p works exactly when no two different known colours sit a
    // multiple of p apart, so the search only ever asks "does distance d clash?".
    static int MinPeriodWide(ReadOnlySpan<char> barcode)
    {
        const int Colours = 6;

        // Per 64 positions: one word per colour. The spare zero word at the end
        // lets a shifted read straddle the last real word.
        var words = barcode.Length / 64 + 2;
        var size = words * Colours;
        Span<ulong> own = size <= 4096 ? stackalloc ulong[size] : new ulong[size];
        Span<ulong> other = size <= 4096 ? stackalloc ulong[size] : new ulong[size];
        own.Clear();

        var n = 0;
        foreach (var c in barcode)
        {
            if (c is '\r' or '\n') continue;
            var colour = "roygbv".IndexOf(c);
            if (colour >= 0) own[(n >> 6) * Colours + colour] |= 1UL << (n & 63);
            n++;
        }

        // other[colour] = positions holding a known colour that is not this one.
        for (int i = 0; i < size; i += Colours)
        {
            var row = own.Slice(i, Colours);
            ulong known = 0;
            foreach (var mask in row) known |= mask;
            for (int c = 0; c < Colours; c++) other[i + c] = known & ~row[c];
        }

        for (int p = 1; p < n; p++)
        {
            var fits = true;
            for (int d = p; d < n && fits; d += p) fits = !Clashes(own, other, d, n);
            if (fits) return p;
        }

        return n;

        // True when two different known colours sit exactly d positions apart:
        // shift each colour down by d and see if it lands on another colour.
        static bool Clashes(ReadOnlySpan<ulong> own, ReadOnlySpan<ulong> other, int d, int n)
        {
            var wordShift = (d >> 6) * Colours;
            var bitShift = d & 63;
            var end = ((n - d + 63) >> 6) * Colours;
            for (int i = 0; i < end; i++)
            {
                var shifted = own[i + wordShift] >> bitShift
                    | own[i + wordShift + Colours] << 1 << (63 - bitShift);
                if ((shifted & other[i]) != 0) return true;
            }

            return false;
        }
    }

    public override string Part2()
    {
        return MinPeriodWide(Input).ToString();
    }
}