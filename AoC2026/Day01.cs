using AdventOfCode;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace AoC2026;

public partial class Day01 : DayBase
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Count(ReadOnlySpan<char> input, Span<int> numbers)
    {
        // Every line is exactly 3 digits followed by "\n".
        if (Avx2.IsSupported)
        {
            // 16 chars = 4 lines "ddd\n". '\n' gets weight 0.
            var weights = Vector256.Create((short)100, 10, 1, 0, 100, 10, 1, 0, 100, 10, 1, 0, 100, 10, 1, 0);
            var zero = Vector256.Create((short)'0');
            ref var src = ref Unsafe.As<char, short>(ref MemoryMarshal.GetReference(input));

            ref var hist = ref MemoryMarshal.GetReference(numbers);
            Vector256<long> tmp = default;
            ref var t = ref Unsafe.As<Vector256<long>, int>(ref tmp);

            int i = 0;
            for (; i + 16 <= input.Length; i += 16)
            {
                var p = Avx2.MultiplyAddAdjacent(Vector256.LoadUnsafe(ref src, (nuint)i) - zero, weights).AsInt64();
                // Low 32 bits of each 64-bit lane = (100a + 10b) + c.
                tmp = p + Vector256.ShiftRightLogical(p, 32);
                Unsafe.Add(ref hist, Unsafe.Add(ref t, 0))++;
                Unsafe.Add(ref hist, Unsafe.Add(ref t, 2))++;
                Unsafe.Add(ref hist, Unsafe.Add(ref t, 4))++;
                Unsafe.Add(ref hist, Unsafe.Add(ref t, 6))++;
            }
            input = input[i..];
        }

        while (input.Length >= 4)
        {
            numbers[input[0] * 100 + input[1] * 10 + input[2] - '0' * 111]++;
            input = input[4..];
        }

        if (input.Length >= 3)
            numbers[input[0] * 100 + input[1] * 10 + input[2] - '0' * 111]++;
    }

    public override string Part1()
    {
        // numbers all have 3 digits.
        Span<int> numbers = stackalloc int[1000];
        Count(Input, numbers);

        var first = (0, 0);
        var second = (0, 0);
        var third = (0, 0);
        ref var r = ref MemoryMarshal.GetReference(numbers);

        int i = 100;
        for (; i + 8 <= numbers.Length; i += 8)
        {
            // Skip block if nothing beats the current 3rd place.
            if (!Vector256.GreaterThanAny(Vector256.LoadUnsafe(ref r, (nuint)i), Vector256.Create(third.Item1)))
                continue;

            for (int j = i; j < i + 8; j++)
                InsertMax(numbers[j], j, ref first, ref second, ref third);
        }

        for (; i < numbers.Length; i++)
            InsertMax(numbers[i], i, ref first, ref second, ref third);

        return (first.Item2 * second.Item2 * third.Item2).ToString();
    }

    public override string Part2()
    {
        // numbers all have 3 digits.
        Span<int> numbers = stackalloc int[1000];
        Count(Input, numbers);

        var first = (int.MaxValue, 0);
        var second = (int.MaxValue, 0);
        var third = (int.MaxValue, 0);
        ref var r = ref Unsafe.As<int, uint>(ref MemoryMarshal.GetReference(numbers));

        int i = 100;
        for (; i + 8 <= numbers.Length; i += 8)
        {
            // (v - 1) as unsigned: zero wraps to uint.MaxValue, so it is ignored.
            var v = Vector256.LoadUnsafe(ref r, (nuint)i) - Vector256<uint>.One;
            if (!Vector256.LessThanAny(v, Vector256.Create((uint)third.Item1 - 1)))
                continue;

            for (int j = i; j < i + 8; j++)
                InsertMin(numbers[j], j, ref first, ref second, ref third);
        }

        for (; i < numbers.Length; i++)
            InsertMin(numbers[i], i, ref first, ref second, ref third);

        return (first.Item2 * second.Item2 * third.Item2).ToString();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void InsertMax(int n, int i, ref (int, int) first, ref (int, int) second, ref (int, int) third)
    {
        if (n > first.Item1)
        {
            third = second;
            second = first;
            first = (n, i);
        }
        else if (n > second.Item1)
        {
            third = second;
            second = (n, i);
        }
        else if (n > third.Item1)
        {
            third = (n, i);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void InsertMin(int n, int i, ref (int, int) first, ref (int, int) second, ref (int, int) third)
    {
        if (n == 0)
            return;

        if (n < first.Item1)
        {
            third = second;
            second = first;
            first = (n, i);
        }
        else if (n < second.Item1)
        {
            third = second;
            second = (n, i);
        }
        else if (n < third.Item1)
        {
            third = (n, i);
        }
    }
}