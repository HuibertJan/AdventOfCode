using AdventOfCode;
using System.Runtime.CompilerServices;

namespace AoC2026;

public partial class Day01 : DayBase
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Count(ReadOnlySpan<char> input, Span<int> numbers)
    {
        // Every line is exactly 3 digits followed by "\r\n" or "\n".
        var stride = input[3] == '\r' ? 5 : 4;
        while (input.Length >= stride)
        {
            numbers[input[0] * 100 + input[1] * 10 + input[2] - '0' * 111]++;
            input = input[stride..];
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

        for (int i = 100; i < numbers.Length; i++)
        {
            if (numbers[i] > first.Item1)
            {
                third = second;
                second = first;
                first = (numbers[i], i);
            }
            else if (numbers[i] > second.Item1)
            {
                third = second;
                second = (numbers[i], i);
            }
            else if (numbers[i] > third.Item1)
            {
                third = (numbers[i], i);
            }
        }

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

        for (int i = 100; i < numbers.Length; i++)
        {
            if (numbers[i] == 0)
                continue;

            if (numbers[i] < first.Item1)
            {
                third = second;
                second = first;
                first = (numbers[i], i);
            }
            else if (numbers[i] < second.Item1)
            {
                third = second;
                second = (numbers[i], i);
            }
            else if (numbers[i] < third.Item1)
            {
                third = (numbers[i], i);
            }
        }

        return (first.Item2 * second.Item2 * third.Item2).ToString();
    }
}