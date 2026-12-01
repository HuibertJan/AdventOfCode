using AdventOfCode;

namespace AoC2015;

public partial class Day07 : DayBase
{
    public override string Part1()
    {
        var wires = ParseWires();
        var cache = new Dictionary<string, ushort>();
        return Evaluate("a", wires, cache).ToString();
    }

    private Dictionary<string, string[]> ParseWires()
    {
        var wires = new Dictionary<string, string[]>();
        foreach (var line in Input.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(" -> ");
            wires[parts[1]] = parts[0].Split(' ');
        }
        return wires;
    }

    private static ushort Evaluate(string wire, Dictionary<string, string[]> wires, Dictionary<string, ushort> cache)
    {
        if (ushort.TryParse(wire, out var value))
            return value;
        if (cache.TryGetValue(wire, out value))
            return value;

        var expr = wires[wire];
        value = expr.Length switch
        {
            1 => Evaluate(expr[0], wires, cache),
            2 => (ushort)~Evaluate(expr[1], wires, cache),
            _ => expr[1] switch
            {
                "AND" => (ushort)(Evaluate(expr[0], wires, cache) & Evaluate(expr[2], wires, cache)),
                "OR" => (ushort)(Evaluate(expr[0], wires, cache) | Evaluate(expr[2], wires, cache)),
                "LSHIFT" => (ushort)(Evaluate(expr[0], wires, cache) << int.Parse(expr[2])),
                "RSHIFT" => (ushort)(Evaluate(expr[0], wires, cache) >> int.Parse(expr[2])),
                _ => throw new InvalidOperationException($"Unknown gate: {expr[1]}")
            }
        };
        cache[wire] = value;
        return value;
    }

    public override string Part2()
    {
        var wires = ParseWires();
        var a = Evaluate("a", wires, new Dictionary<string, ushort>());
        var cache = new Dictionary<string, ushort> { ["b"] = a };
        return Evaluate("a", wires, cache).ToString();
    }
}
