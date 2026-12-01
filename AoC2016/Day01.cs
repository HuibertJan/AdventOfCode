using AdventOfCode;

namespace AoC2016;

public partial class Day01 : DayBase
{
    public override string Part1()
    {
        int x = 0, y = 0;
        int direction = 0; // 0 = North, 1 = East, 2 = South, 3 = West

        string[] instructions = Input.Split(',');

        foreach (string instruction in instructions)
        {
            string step = instruction;
            char turn = step[0];
            int blocks = int.Parse(step.Substring(1));

            // Turn left or right
            if (turn == 'R')
                direction = (direction + 1) % 4;
            else if (turn == 'L')
                direction = (direction + 3) % 4;

            // Move forward
            switch (direction)
            {
                case 0: y += blocks; break; // North
                case 1: x += blocks; break; // East
                case 2: y -= blocks; break; // South
                case 3: x -= blocks; break; // West
            }
        }

        int distance = Math.Abs(x) + Math.Abs(y);
        return distance.ToString();
    }

    public override string Part2()
    {
        throw new NotImplementedException();
    }
}
