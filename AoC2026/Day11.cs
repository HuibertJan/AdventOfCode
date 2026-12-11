using AdventOfCode;
using System.Buffers;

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

        public void AddPredecessors(
            ReadOnlySpan<Range> outputs,
            Span<Range> skipped,
            Span<Range> executed,
            out int skippedCount,
            out int executedCount)
        {
            int s = 0, e = 0;

            switch (Condition)
            {
                case null:
                    foreach (var output in outputs)
                        executed[e++] = Reverse(output);
                    break;

                case '<':
                    // Skipped: acc >= Threshold. Executed: the input must be < Threshold.
                    var below = Threshold - 1;
                    var canExecute = Threshold != long.MinValue;
                    foreach (var output in outputs)
                    {
                        if (output.Max >= Threshold)
                            skipped[s++] = new Range(Math.Max(output.Min, Threshold), output.Max);

                        if (!canExecute) continue;
                        var input = Reverse(output);
                        if (input.Min <= below)
                            executed[e++] = new Range(input.Min, Math.Min(input.Max, below));
                    }
                    break;

                case '>':
                    // Skipped: acc <= Threshold. Executed: the input must be > Threshold.
                    var above = Threshold + 1;
                    var canExecuteAbove = Threshold != long.MaxValue;
                    foreach (var output in outputs)
                    {
                        if (output.Min <= Threshold)
                            skipped[s++] = new Range(output.Min, Math.Min(output.Max, Threshold));

                        if (!canExecuteAbove) continue;
                        var input = Reverse(output);
                        if (input.Max >= above)
                            executed[e++] = new Range(Math.Max(input.Min, above), input.Max);
                    }
                    break;
            }

            skippedCount = s;
            executedCount = e;
        }

        private Range Reverse(Range output) =>
            SubtractFromOperand
                ? new Range(Operand - output.Max, Operand - output.Min)
                : new Range(output.Min - Operand, output.Max - Operand);
    }

    // Linear time: no sort needed, because both runs are already ordered.
    private static int MergeRuns(
        ReadOnlySpan<Range> first,
        ReadOnlySpan<Range> second,
        bool secondDescending,
        Span<Range> destination)
    {
        int i = 0, j = 0, count = 0;

        while (i < first.Length || j < second.Length)
        {
            Range next;
            if (j == second.Length)
            {
                next = first[i++];
            }
            else
            {
                var candidate = secondDescending ? second[second.Length - 1 - j] : second[j];
                if (i < first.Length && first[i].Min <= candidate.Min)
                {
                    next = first[i++];
                }
                else
                {
                    next = candidate;
                    j++;
                }
            }

            if (count > 0)
            {
                ref var current = ref destination[count - 1];
                if (next.Min <= current.Max ||
                    (current.Max != long.MaxValue && next.Min == current.Max + 1))
                {
                    if (next.Max > current.Max)
                        current = new Range(current.Min, next.Max);
                    continue;
                }
            }

            destination[count++] = next;
        }

        return count;
    }

    private static Instruction ParseInstruction(ReadOnlySpan<char> line)
    {
        var parts = line.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var subtractFromOperand = parts[2] != "acc";
        var operand = long.Parse(subtractFromOperand ? parts[2] : parts[4]);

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

        var pool = ArrayPool<Range>.Shared;
        var current = pool.Rent(100_000);
        var skipped = pool.Rent(100_000);
        var executed = pool.Rent(100_000);

        try
        {
            current[0] = new Range(2026, 2026);
            var count = 1;

            for (var i = instructions.Count - 1; i >= 0; i--)
            {
                var instruction = instructions[i];
                instruction.AddPredecessors(
                    current.AsSpan(0, count), skipped, executed, out var s, out var e);

                count = MergeRuns(
                    skipped.AsSpan(0, s),
                    executed.AsSpan(0, e),
                    secondDescending: instruction.SubtractFromOperand,
                    current);
            }

            long total = 0;
            foreach (var range in current.AsSpan(0, count))
                total += range.Max - range.Min + 1;

            return total.ToString();
        }
        finally
        {
            pool.Return(current);
            pool.Return(skipped);
            pool.Return(executed);
        }
    }

    private readonly record struct Range(long Min, long Max);
}
