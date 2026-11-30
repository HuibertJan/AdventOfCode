using AdventOfCode;

namespace AoC2016;

public class Day01 : DayBase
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

    public override string Input => "L4, R2, R4, L5, L3, L1, R4, R5, R1, R3, L3, L2, L2, R5, R1, L1, L2, R2, R2, L5, R5, R5, L2, R1, R2, L2, L4, L1, R5, R2, R1, R1, L2, L3, R2, L5, L186, L5, L3, R3, L5, R4, R2, L5, R1, R4, L1, L3, R3, R1, L1, R4, R2, L1, L4, R5, L1, R50, L4, R3, R78, R4, R2, L4, R3, L4, R4, L1, R5, L4, R1, L2, R3, L2, R5, R5, L4, L1, L2, R185, L5, R2, R1, L3, R4, L5, R2, R4, L3, R4, L2, L5, R1, R2, L2, L1, L2, R2, L2, R1, L5, L3, L4, L3, L4, L2, L5, L5, R2, L3, L4, R4, R4, R5, L4, L2, R4, L5, R3, R1, L1, R3, L2, R2, R1, R5, L4, R5, L3, R2, R3, R1, R4, L4, R1, R3, L5, L1, L3, R2, R1, R4, L4, R3, L3, R3, R2, L3, L3, R4, L2, R4, L3, L4, R5, R1, L1, R5, R3, R1, R3, R4, L1, R4, R3, R1, L5, L5, L4, R4, R3, L2, R1, R5, L3, R4, R5, L4, L5, R2";
}
