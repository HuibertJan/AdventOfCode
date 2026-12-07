using AdventOfCode;

namespace AoC2026;

public partial class Day05 : DayBase
{
    const string Test = "[9] [*9] [/2] [1->9] [oct] [bksp]";

    public override string Part1()
    {
        return SumReachable(Input, presses: 3).ToString();
    }

    // Sum of every distinct value the screen can show after at most `presses` presses.
    static long SumReachable(string input, int presses)
    {
        var buttons = ParseButtons(input);

        // A value only needs expanding the first time it shows up: that is when
        // it has the most presses left.
        var seen = new HashSet<long> { 0 };
        var frontier = new List<long> { 0 };
        var next = new List<long>();
        long sum = 0;

        for (int press = 0; press < presses && frontier.Count > 0; press++)
        {
            foreach (var value in frontier)
            {
                foreach (var button in buttons)
                {
                    var result = button.Press(value);
                    if (seen.Add(result))
                    {
                        next.Add(result);
                        sum += result;
                    }
                }
            }

            (frontier, next) = (next, frontier);
            next.Clear();
        }

        return sum;
    }

    // Sum of every distinct value reachable with any number of presses, on a
    // screen where a press that would need more than four digits does nothing.
    static long SumReachableOnScreen(string input)
    {
        const int Limit = 10_000;
        var buttons = ParseButtons(input);

        // Every value is pushed at most once, so the stack never outgrows Limit.
        Span<bool> seen = stackalloc bool[Limit];
        Span<short> pending = stackalloc short[Limit];
        seen.Clear();
        seen[0] = true;
        pending[0] = 0;
        var count = 1;
        long sum = 0;

        while (count > 0)
        {
            var value = pending[--count];
            foreach (ref readonly var button in buttons.AsSpan())
            {
                // A press that overflows leaves the value as it was, which is already seen.
                var result = button.Press(value);
                if ((ulong)result >= Limit || seen[(int)result]) continue;

                seen[(int)result] = true;
                pending[count++] = (short)result;
                sum += result;
            }
        }

        return sum;
    }

    static Button[] ParseButtons(string input)
    {
        var labels = input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var buttons = new Button[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            var label = labels[i].AsSpan().Trim("[]");
            var arrow = label.IndexOf("->");
            buttons[i] = label switch
            {
                "oct" => new Button(Op.Octal),
                "bksp" => new Button(Op.Backspace),
                ['*', .. var factor] => new Button(Op.Multiply, long.Parse(factor)),
                ['/', .. var divisor] => new Button(Op.Divide, long.Parse(divisor)),
                [var from, '-', '>', var to] => new Button(Op.ReplaceDigit, from - '0', to - '0'),
                _ when arrow >= 0 => new Button(Op.Replace, From: label[..arrow].ToString(), To: label[(arrow + 2)..].ToString()),
                // B is the power of ten that makes room for the appended digits.
                _ => new Button(Op.Append, long.Parse(label), (long)Math.Pow(10, label.Length)),
            };
        }

        return buttons;
    }

    enum Op { Append, Multiply, Divide, ReplaceDigit, Replace, Octal, Backspace }

    readonly record struct Button(Op Op, long A = 0, long B = 0, string From = "", string To = "")
    {
        public long Press(long value) => Op switch
        {
            Op.Append => value * B + A,
            Op.Multiply => value * A,
            Op.Divide => value / A,
            Op.ReplaceDigit => ReplaceDigit(value, A, B),
            // Only for patterns longer than one digit; allocates.
            Op.Replace => long.Parse(value.ToString().Replace(From, To)),
            Op.Octal => Octal(value),
            _ => value / 10,
        };

        static long ReplaceDigit(long value, long from, long to)
        {
            // A lone 0 is still a digit on the screen.
            if (value == 0) return from == 0 ? to : 0;

            long result = 0;
            for (long place = 1; value > 0; value /= 10, place *= 10)
            {
                var digit = value % 10;
                result += (digit == from ? to : digit) * place;
            }

            return result;
        }

        // The octal digits of value, read back as a decimal number.
        static long Octal(long value)
        {
            long result = 0;
            for (long place = 1; value > 0; value >>= 3, place *= 10)
            {
                result += (value & 7) * place;
            }

            return result;
        }
    }

    public override string Part2()
    {
        return SumReachableOnScreen(Input).ToString();
    }
}
