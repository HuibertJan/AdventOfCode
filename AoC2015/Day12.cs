using AdventOfCode;

namespace AoC2015;

public partial class Day12 : DayBase
{
    public override string Part1()
    {
        var input = Input;
        var sum = 0;
        for (var i = 0; i < input.Length; i++)
        {
            var negative = input[i] == '-';
            if (negative)
                i++;
            if (i >= input.Length || !char.IsAsciiDigit(input[i]))
                continue;

            var value = 0;
            while (i < input.Length && char.IsAsciiDigit(input[i]))
                value = value * 10 + (input[i++] - '0');
            sum += negative ? -value : value;
        }
        return sum.ToString();
    }

    public override string Part2()
    {
        var input = Input.AsSpan();
        var sums = new Stack<(int Sum, bool Red)>();
        var sum = 0;
        var red = false;

        for (var i = 0; i < input.Length; i++)
        {
            var c = input[i];
            switch (c)
            {
                case '{' or '[':
                    sums.Push((sum, red));
                    sum = 0;
                    red = false;
                    break;
                case '}' or ']':
                    var inner = red ? 0 : sum;
                    (sum, red) = sums.Pop();
                    sum += inner;
                    break;
                case ':':
                    if (input[(i + 1)..].StartsWith("\"red\""))
                        red = true;
                    break;
                case '-' or (>= '0' and <= '9'):
                    var negative = c == '-';
                    if (negative)
                        i++;
                    var value = 0;
                    while (i < input.Length && char.IsAsciiDigit(input[i]))
                        value = value * 10 + (input[i++] - '0');
                    i--;
                    sum += negative ? -value : value;
                    break;
            }
        }
        return sum.ToString();
    }
}
