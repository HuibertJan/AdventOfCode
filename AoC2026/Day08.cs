using AdventOfCode;

namespace AoC2026;

public partial class Day08 : DayBase
{
    public override string Part1()
    {
        var lines = Input.AsSpan().EnumerateLines();
        lines.MoveNext(); var seed = lines.Current[6..];
        lines.MoveNext(); var start = int.Parse(lines.Current[16..]);
        lines.MoveNext(); var length = int.Parse(lines.Current[17..]);

        Span<char> result = stackalloc char[length];
        for (int i = 0; i < length; i++)
        {
            result[i] = GetChar(seed, start + i);
        }

        return new string(result);
    }

    public override string Part2()
    {
        var lines = Input.AsSpan().EnumerateLines();
        lines.MoveNext(); var seed = lines.Current[6..];
        lines.MoveNext(); var start = int.Parse(lines.Current[16..]);
        lines.MoveNext(); var length = int.Parse(lines.Current[17..]);
        var start_offset = 100_000_000_000_000;

        Span<char> result = stackalloc char[length];
        for (int i = 0;i<length; i++)
        {
            result[i] = GetChar(seed, start_offset + start + i);
        }

        return new string(result);
    }

    private static char GetChar(ReadOnlySpan<char> seed, long pos)
    {
        // Step N appends N letters, so after step N the length is L + N(N+1)/2.
        // The block appended by step N occupies positions L + N(N-1)/2 + 1 through L + N(N+1)/2
        // That block is positions N .. 2N-1 reversed, so the k-th letter of the block (k from 1 to N) is a copy of position 2N - k
        if (pos <= seed.Length)
            return seed[(int)pos-1]; // arithmetic is 1-based, but indexing is 0-based

        // Find the previous step.
        var x = pos - seed.Length;
        var n = (long)Math.Ceiling((Math.Sqrt(1 + 8 * x) - 1) / 2);
        var offset = x - n * (n - 1) / 2;

        return GetChar(seed, 2 * n - offset);
    }
}
