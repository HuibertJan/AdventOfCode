using AdventOfCode;

namespace AoC2026;

public partial class Day10 : DayBase
{
    public override string Part1()
    {
        var input = Input;

        var map = new Node[1_000][];
        var x = 1;
        var y = 1;
        var robots = new List<Node>();
        var results = new List<long>();
        var openNodes = new List<Node>();
        foreach (var line in input.AsSpan().EnumerateLines())
        {
            //Console.WriteLine(line.ToString());
            y = 1;
            if (line.IsEmpty)
            {
                results.Add(Solve(map, openNodes, robots));
                x = 1;
                map = new Node[1_000][];
                robots.Clear();
                openNodes.Clear();
                continue;
            }

            map[x] = new Node[line.Length+4];

            for (int i=0;i < line.Length; i++)
            {
                var node = new Node
                {
                    X = x,
                    Y = y,
                    Symbol = line[i],
                };

                if (node.Symbol == '@')
                {
                    robots.Add(node);
                    openNodes.Add(node);
                }
                else if (!node.IsBlocked)
                {
                    openNodes.Add(node);
                }
                map[x][y] = node;
                y++;
            }

            x++;
        }
        results.Add(Solve(map, openNodes, robots));

        return results.Aggregate((long)1, (a, b) => a * b).ToString();
    }

    static long Solve(Node[][] map, List<Node> openNodes, List<Node> robots)
    {
        foreach (var node in openNodes)
        {
            if (!map[node.X-1][node.Y].IsBlocked)
                node.North = map[node.X-1][node.Y];
            if (!map[node.X+1][node.Y].IsBlocked)
                node.South = map[node.X + 1][node.Y];
            if (!map[node.X][node.Y-1].IsBlocked)
                node.West = map[node.X][node.Y-1];
            if (!map[node.X][node.Y+1].IsBlocked)
                node.East = map[node.X][node.Y+1];
        }

        long result = 0;

        foreach (var robot in robots)
        {
            //Console.WriteLine($"Starting BFS from {robot.X},{robot.Y}");
            var queue = new Queue<Node>();
            queue.Enqueue(robot);
            robot.HasVisited = true;
            robot.MoveCounter = 0;
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                //Console.WriteLine($"Examining {node.X},{node.Y}, MoveCounter: {node.MoveCounter}, Symbol: {node.Symbol}");
                if (node.IsExit && !node.IsTaken)
                {
                    node.IsTaken = true;
                    //Console.WriteLine($"Found exit at {node.X},{node.Y} in {node.MoveCounter} moves");
                    result += node.MoveCounter;
                    break;
                }
                foreach (var next in new[] { node.North, node.South, node.East, node.West })
                {
                    //Console.WriteLine($"{node.North?.Symbol} {node.South?.Symbol} {node.East?.Symbol} {node.West?.Symbol}");
                    if (next is not null && !next.HasVisited && !next.IsBlocked)
                    {
                        next.HasVisited = true;
                        next.MoveCounter = node.MoveCounter + 1;
                        queue.Enqueue(next);
                    }
                }
            }
        }
        //Console.WriteLine($"Result: {result}");
        return result;
    }

    public override string Part2()
    {
        return null;
    }
}

class Node
{
    public int X;
    public int Y;

    public Node? North;
    public Node? South;
    public Node? East;
    public Node? West;

    public bool HasVisited;
    public int MoveCounter;
    public char Symbol;
    public bool IsPassable => Symbol == '.' || Symbol == 'S' || Symbol == '@';
    public bool IsBlocked => Symbol == '#';
    public bool IsExit => Symbol == 'S';
    public bool IsTaken;
}
