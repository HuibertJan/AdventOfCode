using AdventOfCode;

namespace AoC2015;

public partial class Day02 : DayBase
{
    public override string Part1()
    {
        long total = 0;
        foreach (var (d, e, f) in ParseInput())
        {
            int a = d * e, b = e * f, c = f * d;
            total += 2 * (a + b + c) + Math.Min(a, Math.Min(b, c));
        }

        return total.ToString();
    }

    private IEnumerable<(int A, int B, int C)> ParseInput()
    {
        int i = 0;
        while (i < Input.Length)
        {
            int a = Input[i++] - '0';
            if (Input[i] != 'x') a = a * 10 + (Input[i++] - '0');
            i++;

            int b = Input[i++] - '0';
            if (Input[i] != 'x') b = b * 10 + (Input[i++] - '0');
            i++;

            int c = Input[i++] - '0';
            if (i < Input.Length && Input[i] != 'x' && Input[i] != '\r') c = c * 10 + (Input[i++] - '0');

            i+= 2;
            yield return (a, b, c);
        }
    }

    public override string Part2()
    {
        long total = 0;
        foreach (var (d, e, f) in ParseInput())
        {
            if (d < e || d < f)
            {
                if (e < f)
                {
                    total += 2 * (d + e) + d * e * f;
                }
                else
                {
                    total += 2 * (d + f) + d * e * f;
                }
            }
            else
            {
                total += 2 * (e + f) + d * e * f;
            }
        }

        return total.ToString();
    }
}
