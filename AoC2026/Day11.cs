using AdventOfCode;

namespace AoC2026;

public partial class Day11 : DayBase
{
    public override string Part1()
    {
        var input = Input;
        long acc = 2026;
        foreach (var line in input.AsSpan().EnumerateLines())
        {
            //Console.WriteLine(line);
            // acc = acc + 48 if acc < 460
            // acc = 1538 - acc
            // acc = acc + -8 if acc > 1554
            var execution = line[6..];
            //Console.WriteLine($"Executing: '{execution}'");
            var execution_parts = execution.Split(' ');
            execution_parts.MoveNext();
            var left = execution[execution_parts.Current].SequenceEqual("acc") ? acc : long.Parse(execution[execution_parts.Current]);
            execution_parts.MoveNext();
            var op = execution[execution_parts.Current];
            execution_parts.MoveNext();
            var right = execution[execution_parts.Current].SequenceEqual("acc") ? acc : long.Parse(execution[execution_parts.Current]);

            var result = (left, right) switch
            {
                (var l, var r) when op.SequenceEqual("+") => l + r,
                (var l, var r) when op.SequenceEqual("-") => l - r,
                _ => throw new InvalidOperationException($"Unknown operation {op}")
            };

            // if there is another part, there is a condition to check
            // and the enumerator will be at the "if" part, which we skip.
            if (execution_parts.MoveNext())
            {
                // if acc < 460
                execution_parts.MoveNext();
                var conditionLeft = execution[execution_parts.Current].SequenceEqual("acc") ? acc : long.Parse(execution[execution_parts.Current]); ;
                execution_parts.MoveNext();
                var condition_op = execution[execution_parts.Current];
                execution_parts.MoveNext();
                var conditionRight = execution[execution_parts.Current].SequenceEqual("acc") ? acc : long.Parse(execution[execution_parts.Current]);
                var condition_met = (conditionLeft, conditionRight) switch
                {
                    (var l, var r) when condition_op.SequenceEqual("<") => l < r,
                    (var l, var r) when condition_op.SequenceEqual(">") => l > r,
                    _ => throw new InvalidOperationException($"Unknown condition {conditionLeft} {condition_op}")
                };
                if (condition_met)
                {
                    acc = result;
                }
            }
            else
            {
                acc = result;
            }
        }
        return acc.ToString();
    }

    private readonly record struct Instruction(
        long Operand,
        bool SubtractFromOperand,
        char? Condition,
        long Threshold)
    {
        public void AddPredecessors(long output, HashSet<long> predecessors)
        {
            if (Condition is null)
            {
                predecessors.Add(Reverse(output));
                return;
            }

            // The instruction was skipped.
            if (!IsConditionMet(output))
            {
                predecessors.Add(output);
            }

            // The instruction was executed.
            var input = Reverse(output);
            if (IsConditionMet(input))
            {
                predecessors.Add(input);
            }
        }

        private long Reverse(long output) =>
            SubtractFromOperand
                ? Operand - output
                : output - Operand;

        private bool IsConditionMet(long acc) => Condition switch
        {
            '<' => acc < Threshold,
            '>' => acc > Threshold,
            _ => throw new InvalidOperationException(
                $"Unknown condition {Condition}")
        };

        public void AddPredecessors(Range output, List<Range> result)
        {
            if (Condition is null)
            {
                result.Add(Reverse(output));
                return;
            }

            // Skipped instruction: condition must be false.
            if (Condition == '<')
                AddClipped(result, output, min: Threshold);

            if (Condition == '>')
                AddClipped(result, output, max: Threshold);

            // Executed instruction: condition must be true.
            var input = Reverse(output);

            if (Condition == '<' && Threshold != long.MinValue)
                AddClipped(result, input, max: Threshold - 1);

            if (Condition == '>' && Threshold != long.MaxValue)
                AddClipped(result, input, min: Threshold + 1);
        }

        private Range Reverse(Range output) =>
            SubtractFromOperand
                ? new Range(Operand - output.Max, Operand - output.Min)
                : new Range(output.Min - Operand, output.Max - Operand);

        private static void AddClipped(
            List<Range> result,
            Range range,
            long? min = null,
            long? max = null)
        {
            var lower = min is { } lo ? Math.Max(range.Min, lo) : range.Min;
            var upper = max is { } hi ? Math.Min(range.Max, hi) : range.Max;

            if (lower <= upper)
                result.Add(new Range(lower, upper));
        }
    }

    private static List<Range> Merge(List<Range> ranges)
    {
        if (ranges.Count == 0)
            return ranges;

        ranges.Sort((a, b) => a.Min.CompareTo(b.Min));

        var result = new List<Range>();
        var current = ranges[0];

        foreach (var next in ranges.Skip(1))
        {
            if (next.Min <= current.Max ||
                (current.Max != long.MaxValue && next.Min == current.Max + 1))
            {
                current = new Range(
                    current.Min,
                    Math.Max(current.Max, next.Max));
            }
            else
            {
                result.Add(current);
                current = next;
            }
        }

        result.Add(current);
        return result;
    }

    private static Instruction ParseInstruction(ReadOnlySpan<char> line)
    {
        var parts = line.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var subtractFromOperand = parts[2] != "acc";
        var operand = long.Parse(subtractFromOperand ? parts[2] : parts[4]);

        if (subtractFromOperand && (parts[3] != "-" || parts[4] != "acc"))
            throw new InvalidOperationException("Unexpected instruction");

        if (!subtractFromOperand && parts[3] != "+")
            throw new InvalidOperationException("Unexpected instruction");

        char? condition = null;
        long threshold = 0;

        if (parts.Length > 5)
        {
            condition = parts[7][0];
            threshold = long.Parse(parts[8]);
        }

        return new Instruction(operand, subtractFromOperand, condition, threshold);
    }


    public override string Part2()
    {
        var instructions = new List<Instruction>();

        foreach (var line in Input.AsSpan().EnumerateLines())
            instructions.Add(ParseInstruction(line));

        var possible = new List<Range> { new(2026, 2026) };

        for (var i = instructions.Count - 1; i >= 0; i--)
        {
            var previous = new List<Range>();

            foreach (var range in possible)
                instructions[i].AddPredecessors(range, previous);

            possible = Merge(previous);

            // Console.WriteLine($"{i}: {possible.Count} ranges");
        }

        return possible.Sum(r => r.Max - r.Min + 1).ToString();
    }

    private readonly record struct Range(long Min, long Max);
}
