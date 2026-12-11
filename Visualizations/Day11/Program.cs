// Renders an animated gif that explains the 2026 day 11 part 2 solution (AoC2026/Day11.cs)
// using the example input from the puzzle text.
//
//   dotnet run -c Release --project Visualizations/Day11 -- [output.gif] [folder-for-png-frames]

using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;

internal readonly record struct Seg(long Lo, long Hi)
{
    public long Size => Hi - Lo + 1;
}

/// <summary>One program line: acc = acc + Operand, or acc = Operand - acc (Mirror), optionally "if acc &lt;/&gt; Threshold".</summary>
internal sealed record Instr(string Text, long Operand, bool Mirror, char? Cond, long Threshold)
{
    public static Instr Parse(string line)
    {
        var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var mirror = p[2] != "acc";
        var operand = long.Parse(mirror ? p[2] : p[4]);
        char? cond = p.Length > 5 ? p[7][0] : null;
        var threshold = p.Length > 5 ? long.Parse(p[8]) : 0;
        return new Instr(line, operand, mirror, cond, threshold);
    }

    public bool Met(long acc) => Cond switch
    {
        null => true,
        '<' => acc < Threshold,
        '>' => acc > Threshold,
        _ => throw new InvalidOperationException($"Unknown condition {Cond}")
    };

    public long Apply(long acc) => Mirror ? Operand - acc : acc + Operand;
    public long Forward(long acc) => Met(acc) ? Apply(acc) : acc;
    public long Undo(long output) => Mirror ? Operand - output : output - Operand;

    public string NotCond => Cond == '<' ? $"≥ {Threshold}" : $"≤ {Threshold}";
    public string CondText => $"{Cond} {Threshold}";

    public string UndoText => Mirror
        ? $"{Operand} − acc after"
        : Operand >= 0 ? $"acc after − {Operand}" : $"acc after + {-Operand}";
}

/// <summary>One predecessor candidate of an output range: Raw before the condition check, Kept after.</summary>
internal sealed record Cand(Seg From, Seg Raw, Seg? Kept, bool Executed);

internal sealed record Link(Seg Kept, bool Executed);

internal enum Align { Left, Center, Right }

internal enum Phase { None, Highlight, Travel, Arrived, Settled }

internal sealed class Scene
{
    public string Caption = "";
    public int Notes;        // opener
    public bool Final;
    public int Revealed;     // rows >= Revealed are drawn
    public int Step = -1;    // the line being undone
    public Phase Phase;
    public double T;         // travel progress
    public double Px;        // pixels per integer: the view zooms out as the ranges spread
}

internal static class Program
{
    // The example from the puzzle text.
    private const string Example = """
        acc = acc + 48 if acc < 460
        acc = 1538 - acc
        acc = 2109 - acc if acc > 1055
        acc = acc + 513
        acc = acc + -8 if acc > 1554
        acc = 3937 - acc
        acc = 4773 - acc if acc > 2385
        acc = acc + 1 if acc > 2380
        acc = 4765 - acc if acc < 2382
        acc = acc + -1 if acc < 2384
        acc = 4769 - acc if acc < 2385
        acc = acc + -359
        """;

    private const long Target = 2026;
    private const long Expected = 40;

    private static Instr[] _program = [];
    private static int N => _program.Length;
    private static List<Seg>[] _rows = [];         // _rows[r]: values of acc before line r (r = N: the end)
    private static List<Cand>[] _cands = [];       // _cands[i]: candidates while undoing line i
    private static List<Link>[] _links = [];       // _links[i]: kept ranges of row i, with how line i maps them
    private static double[] _center = [];
    private static double[] _zoom = [];            // _zoom[i]: pixels per integer once line i is undone
    private static double _px;

    // Canvas and layout.
    private const int W = 800, H = 440;
    private const float ColX = 24, RowY0 = 80, RowPitch = 20.5f, LX0 = 280, LX1 = 700, BarH = 7;
    private const float PanelY = 352, RightX = 476;

    private static readonly Color Bg = Color.FromArgb(0x0f, 0x11, 0x22);
    private static readonly Color Panel = Color.FromArgb(0x1b, 0x1f, 0x3a);
    private static readonly Color Line = Color.FromArgb(0x4a, 0x52, 0x7a);
    private static readonly Color Fg = Color.FromArgb(0xd5, 0xd9, 0xee);
    private static readonly Color Dim = Color.FromArgb(0x8a, 0x91, 0xb4);
    private static readonly Color Green = Color.FromArgb(0x3d, 0xdc, 0x84);
    private static readonly Color DimGreen = Color.FromArgb(0x23, 0x6b, 0x4b);
    private static readonly Color Gold = Color.FromArgb(0xff, 0xd7, 0x5e);
    private static readonly Color Red = Color.FromArgb(0xff, 0x6b, 0x6b);
    private static readonly Color Blue = Color.FromArgb(0x6c, 0xb6, 0xff);
    private static readonly Color DimBlue = Color.FromArgb(0x2c, 0x50, 0x80);

    private static readonly Font TitleFont = new("Segoe UI Semibold", 17, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font UiFont = new("Segoe UI", 14, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font SmallFont = new("Segoe UI", 12, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font TinyFont = new("Segoe UI", 10, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font Mono = new("Consolas", 13, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font MonoSmall = new("Consolas", 12, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font MonoTiny = new("Consolas", 10, FontStyle.Regular, GraphicsUnit.Pixel);

    private static readonly StringFormat Format = new(StringFormat.GenericTypographic)
    {
        FormatFlags = StringFormat.GenericTypographic.FormatFlags | StringFormatFlags.MeasureTrailingSpaces
    };

    private static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var outPath = args.Length > 0 ? args[0] : "day11.gif";
        var dumpDir = args.Length > 1 ? args[1] : null;

        _program = Example.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(Instr.Parse).ToArray();
        Solve();
        Verify();

        var frames = BuildFrames();
        if (dumpDir != null)
        {
            Directory.CreateDirectory(dumpDir);
            for (var i = 0; i < frames.Count; i++)
                frames[i].Image.Save(Path.Combine(dumpDir, $"frame{i:000}.png"), ImageFormat.Png);
        }

        GifWriter.Write(outPath, W, H, frames, [Bg, Panel, Line, Fg, Dim, Green, DimGreen, Gold, Red, Blue, DimBlue]);
        var seconds = frames.Sum(f => f.DelayCs) / 100.0;
        Console.WriteLine($"{outPath}: {frames.Count} frames, {seconds:F1} s, {new FileInfo(outPath).Length / 1024.0:F0} KB, answer {Count(_rows[0])}");
    }

    // ---------------------------------------------------------------- the algorithm (same as Day11.Part2)

    private static void Solve()
    {
        _rows = new List<Seg>[N + 1];
        _cands = new List<Cand>[N];
        _links = new List<Link>[N];
        _rows[N] = [new Seg(Target, Target)];

        for (var i = N - 1; i >= 0; i--)
        {
            var ins = _program[i];
            var cands = new List<Cand>();
            foreach (var r in _rows[i + 1])
            {
                // Skipped: acc did not change, and the condition must have been false.
                if (ins.Cond != null)
                {
                    var kept = ins.Cond == '<' ? Clip(r, min: ins.Threshold) : Clip(r, max: ins.Threshold);
                    cands.Add(new Cand(r, r, kept, Executed: false));
                }

                // Executed: undo the arithmetic, and the condition must have been true.
                var a = ins.Undo(r.Lo);
                var b = ins.Undo(r.Hi);
                var raw = new Seg(Math.Min(a, b), Math.Max(a, b));
                var keptExec = ins.Cond switch
                {
                    null => raw,
                    '<' => Clip(raw, max: ins.Threshold - 1),
                    _ => Clip(raw, min: ins.Threshold + 1)
                };
                cands.Add(new Cand(r, raw, keptExec, Executed: true));
            }

            _cands[i] = cands;
            _links[i] = cands.Where(c => c.Kept != null).Select(c => new Link(c.Kept!.Value, c.Executed)).ToList();
            _rows[i] = Merge(cands.Where(c => c.Kept != null).Select(c => c.Kept!.Value).ToList());
        }

        // Every row gets its own window, centred on its values; one scale for all rows,
        // so a shifted range keeps its shape and a mirrored one is visibly flipped.
        _center = _rows.Select(r => (r[0].Lo + r[^1].Hi) / 2.0).ToArray();
        // The view zooms out just enough to show every row revealed so far, cut-off candidates included.
        _zoom = new double[N + 1];
        double reach = 8; // half the visible width, in integers
        _zoom[N] = Fit(reach);
        for (var i = N - 1; i >= 0; i--)
        {
            foreach (var c in _cands[i])
                reach = Math.Max(reach, Math.Max(Math.Abs(c.Raw.Lo - _center[i]), Math.Abs(c.Raw.Hi - _center[i])) + 1);
            _zoom[i] = Fit(reach);
        }
    }

    private static double Fit(double reach) => (LX1 - LX0 - 16) / (2 * reach);

    private static Seg? Clip(Seg r, long? min = null, long? max = null)
    {
        var lo = min is { } m ? Math.Max(r.Lo, m) : r.Lo;
        var hi = max is { } x ? Math.Min(r.Hi, x) : r.Hi;
        return lo <= hi ? new Seg(lo, hi) : null;
    }

    private static List<Seg> Merge(List<Seg> ranges)
    {
        ranges.Sort((a, b) => a.Lo.CompareTo(b.Lo));
        var result = new List<Seg>();
        foreach (var next in ranges)
        {
            if (result.Count > 0 && next.Lo <= result[^1].Hi + 1)
                result[^1] = new Seg(result[^1].Lo, Math.Max(result[^1].Hi, next.Hi));
            else
                result.Add(next);
        }

        return result;
    }

    private static long Count(List<Seg> ranges) => ranges.Sum(r => r.Size);

    private static long Run(long acc)
    {
        foreach (var ins in _program) acc = ins.Forward(acc);
        return acc;
    }

    private static void Verify()
    {
        var count = Count(_rows[0]);
        if (count != Expected)
            throw new InvalidOperationException($"Found {count} start values, expected {Expected}.");

        foreach (var r in _rows[0])
            for (var v = r.Lo; v <= r.Hi; v++)
                if (Run(v) != Target)
                    throw new InvalidOperationException($"Start value {v} does not end at {Target}.");

        var brute = 0;
        for (var v = -100_000; v <= 100_000; v++)
            if (Run(v) == Target) brute++;
        if (brute != count)
            throw new InvalidOperationException($"Brute force found {brute} start values, ranges found {count}.");
    }

    // ---------------------------------------------------------------- storyboard

    private static List<(Bitmap Image, int DelayCs)> BuildFrames()
    {
        var frames = new List<(Bitmap, int)>();
        void Add(Scene scene, int delayCs) => frames.Add((Render(scene), delayCs));

        // 1. Why not just try every start value?
        for (var notes = 0; notes <= 3; notes++)
        {
            Add(new Scene
            {
                Caption = $"Part 2: which start values of acc end at {Target}?",
                Revealed = N, Notes = notes, Px = _zoom[N]
            }, notes switch { 0 => 120, 3 => 260, _ => 170 });
        }

        // 2. Undo the program one line at a time, from the bottom up.
        for (var i = N - 1; i >= 0; i--)
        {
            var slow = i >= N - 5;
            var caption = $"Backwards, line {i + 1}: which values of acc lead to the row below?";
            Scene At(Phase phase, double t = 0) => new()
            {
                Caption = caption, Revealed = phase == Phase.Settled ? i : i + 1, Step = i, Phase = phase, T = t,
                Px = _zoom[i + 1] + (_zoom[i] - _zoom[i + 1]) * Ease(phase == Phase.Highlight ? 0 : t == 0 ? 1 : t)
            };

            Add(At(Phase.Highlight), slow ? (i == N - 1 ? 200 : 120) : 45);
            var travelFrames = slow ? 6 : 4;
            for (var t = 1; t <= travelFrames; t++)
                Add(At(Phase.Travel, t / (double)travelFrames), 6);

            var rejects = _cands[i].Any(c => c.Kept != c.Raw);
            if (rejects)
                Add(At(Phase.Arrived, 1), slow ? 170 : 70);
            Add(At(Phase.Settled), slow ? 110 : 40);
        }

        // 3. Hold on the result.
        Add(new Scene
        {
            Final = true, Revealed = 0, Px = _zoom[0], Caption = $"Answer: {Count(_rows[0])} start values end at {Target}"
        }, 450);

        return frames;
    }

    // ---------------------------------------------------------------- drawing

    private static float RowY(double row) => RowY0 + (float)row * RowPitch;

    private static float X(int row, double value) => (LX0 + LX1) / 2f + (float)((value - _center[row]) * _px);

    private static double Ease(double t) => t * t * (3 - 2 * t);

    private static Bitmap Render(Scene s)
    {
        _px = s.Px;
        var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.Clear(Bg);

        Text(g, "Day 11 part 2: running backwards", TitleFont, Fg, ColX, 11);
        Text(g, $"example input: {N} lines, end value {Target}", SmallFont, Dim, W - 24, 16, Align.Right);
        Text(g, s.Caption, UiFont, s.Final ? Gold : Fg, ColX, 42);

        DrawProgram(g, s);
        DrawRows(g, s);
        if (s.Phase is Phase.Travel or Phase.Arrived) DrawCandidates(g, s);

        if (s.Final) DrawSummary(g);
        else if (s.Step >= 0) DrawStep(g, s);
        else DrawOpener(g, s);
        return bmp;
    }

    private static void DrawProgram(Graphics g, Scene s)
    {
        for (var i = 0; i < N; i++)
        {
            var y = RowY(i + 0.5) - 7;
            var colour = i == s.Step ? Gold : s.Final || i < s.Revealed ? Fg : Dim;
            Text(g, (i + 1).ToString(), TinyFont, Dim, ColX + 12, y + 1, Align.Right);
            Text(g, _program[i].Text, MonoSmall, colour, ColX + 20, y);
        }
    }

    private static void DrawRows(Graphics g, Scene s)
    {
        g.SetClip(new RectangleF(LX0 - 6, 60, LX1 - LX0 + 12, PanelY - 66));

        using (var baseline = new Pen(Panel, 1))
            for (var r = 0; r <= N; r++)
                g.DrawLine(baseline, LX0, RowY(r), LX1, RowY(r));

        // How each kept range maps onto the row below it.
        for (var i = Math.Max(s.Revealed, 0); i < N; i++)
        {
            var bright = s.Final;
            foreach (var link in _links[i])
            {
                var ins = _program[i];
                var colour = link.Executed ? (bright ? Green : DimGreen) : (bright ? Blue : DimBlue);
                using var pen = new Pen(colour, bright ? 1.3f : 1.1f);
                foreach (var v in link.Kept.Lo == link.Kept.Hi ? [link.Kept.Lo] : new[] { link.Kept.Lo, link.Kept.Hi })
                {
                    var after = link.Executed ? ins.Apply(v) : v;
                    g.DrawLine(pen, X(i, v), RowY(i) + BarH / 2 + 1, X(i + 1, after), RowY(i + 1) - BarH / 2 - 1);
                }
            }
        }

        // The threshold of the line being undone: it is tested on the value before the line.
        if (s.Step >= 0 && _program[s.Step].Cond is { } cond && s.Phase != Phase.Settled)
        {
            var ins = _program[s.Step];
            var boundary = cond == '<' ? ins.Threshold - 0.5 : ins.Threshold + 0.5;
            var x = X(s.Step, boundary);
            var y = RowY(s.Step);
            using var pen = new Pen(Red, 1.5f) { DashStyle = DashStyle.Dash };
            g.DrawLine(pen, x, y - 9, x, y + 9);
            var label = $"acc {ins.CondText}";
            var toTheLeft = cond == '<';
            Text(g, label, TinyFont, Red, toTheLeft ? x - 4 : x + 4, y - 22, toTheLeft ? Align.Right : Align.Left);
        }

        for (var r = Math.Max(s.Revealed, 0); r <= N; r++)
        {
            var colour = s.Final && r == 0 ? Gold : r == N ? Gold : Fg;
            foreach (var seg in _rows[r])
                Bar(g, colour, X(r, seg.Lo), X(r, seg.Hi), RowY(r));
        }

        g.ResetClip();

        for (var r = Math.Max(s.Revealed, 0); r <= N; r++)
        {
            var row = _rows[r];
            var y = RowY(r) - 6;
            Text(g, row[0].Lo.ToString(), MonoTiny, Dim, LX0 - 8, y, Align.Right);
            Text(g, row[^1].Hi.ToString(), MonoTiny, Dim, LX1 + 8, y);
            Text(g, r < N ? $"{Count(row)}" : "end", r < N ? MonoTiny : TinyFont, s.Final && r == 0 ? Gold : Dim, W - 24, y, Align.Right);
        }

        Text(g, "values", TinyFont, Dim, W - 24, RowY0 - 22, Align.Right);
    }

    private static void DrawCandidates(Graphics g, Scene s)
    {
        var i = s.Step;
        var ins = _program[i];
        var t = s.Phase == Phase.Travel ? s.T : 1;
        var eased = Ease(t);
        var y = RowY(i + 1) + (RowY(i) - RowY(i + 1)) * (float)eased;
        var lane = ins.Cond == null ? 0 : 4.5f * (float)Math.Min(1, eased * 3); // skipped above, executed below

        g.SetClip(new RectangleF(LX0 - 6, 60, LX1 - LX0 + 12, PanelY - 66));
        foreach (var c in _cands[i])
        {
            var colour = c.Executed ? Green : Blue;
            var cy = c.Executed ? y + lane : y - lane;
            if (s.Phase == Phase.Travel)
            {
                // Move each end of the output range to where it came from; a mirror swaps the ends over.
                float Lerp(long output)
                {
                    var before = c.Executed ? ins.Undo(output) : output;
                    return X(i + 1, output) + (X(i, before) - X(i + 1, output)) * (float)eased;
                }

                Bar(g, colour, Lerp(c.From.Lo), Lerp(c.From.Hi), cy);
            }
            else
            {
                Bar(g, Red, X(i, c.Raw.Lo), X(i, c.Raw.Hi), cy);
                if (c.Kept is { } k) Bar(g, colour, X(i, k.Lo), X(i, k.Hi), cy);
            }
        }

        g.ResetClip();
    }

    private static void Bar(Graphics g, Color colour, float xa, float xb, float y)
    {
        float x0 = Math.Min(xa, xb) - BarH / 2, x1 = Math.Max(xa, xb) + BarH / 2, top = y - BarH / 2;
        using var brush = new SolidBrush(colour);
        using var path = new GraphicsPath();
        path.AddArc(x0, top, BarH, BarH, 90, 180);
        path.AddArc(x1 - BarH, top, BarH, BarH, 270, 180);
        path.CloseFigure();
        g.FillPath(brush, path);
    }

    private static void DrawOpener(Graphics g, Scene s)
    {
        var y = PanelY;
        Text(g, $"Each line changes acc; the program must end with acc = {Target}.", UiFont, Fg, ColX, y);
        if (s.Notes >= 1)
            Text(g, "Brute force: run the whole program once for every possible start value.", UiFont, Fg, ColX, y + 22);
        if (s.Notes >= 2)
            Text(g, "The real input works with numbers in the tens of trillions: far too many to try.", UiFont, Red, ColX, y + 44);
        if (s.Notes >= 3)
            Text(g, $"So start from {Target} and undo the lines from the bottom up, keeping ranges of values.", UiFont, Gold, ColX, y + 66);
    }

    private static void DrawStep(Graphics g, Scene s)
    {
        var i = s.Step;
        var ins = _program[i];
        var y = PanelY;
        const float lineHeight = 20;

        Text(g, $"line {i + 1}: {ins.Text}", Mono, Gold, ColX, y);
        if (ins.Cond == null)
        {
            Text(g, $"always runs:  acc before = {ins.UndoText}", Mono, Green, ColX, y + lineHeight);
            Text(g, ins.Mirror ? "subtracting acc mirrors the ranges" : "adding a constant shifts the ranges",
                SmallFont, Dim, ColX, y + 2 * lineHeight + 1);
        }
        else
        {
            Text(g, $"skipped  if acc {ins.NotCond}: acc before = acc after", Mono, Blue, ColX, y + lineHeight);
            Text(g, $"executed if acc {ins.CondText}: acc before = {ins.UndoText}", Mono, Green, ColX, y + 2 * lineHeight);
            Text(g, "each range tries both; the part that breaks its condition is cut off",
                SmallFont, Dim, ColX, y + 3 * lineHeight + 1);
        }

        if (s.Phase is Phase.Arrived or Phase.Settled)
        {
            var before = _rows[i + 1];
            var after = _rows[i];
            var rejected = _cands[i].Sum(c => c.Raw.Size - (c.Kept?.Size ?? 0));
            Text(g, $"ranges  {before.Count,2} → {after.Count,2}", Mono, Fg, W - 24, y + lineHeight, Align.Right);
            Text(g, $"values  {Count(before),2} → {Count(after),2}", Mono, Fg, W - 24, y + 2 * lineHeight, Align.Right);
            if (rejected > 0)
                Text(g, $"cut off {rejected,2}", Mono, Red, W - 24, y + 3 * lineHeight, Align.Right);
        }
    }

    private static void DrawSummary(Graphics g)
    {
        var y = PanelY;
        var start = _rows[0];
        Text(g, $"start values = {Count(start)}", Mono, Gold, ColX, y);
        Text(g, $"ranges       = {start.Count}", Mono, Fg, ColX, y + 20);
        Text(g, $"lines undone = {N}", Mono, Fg, ColX, y + 40);

        Text(g, "Every condition can split a range in two, so the list of ranges", UiFont, Fg, RightX - 150, y - 1);
        Text(g, "grows with the branches, never with the number of values.", UiFont, Fg, RightX - 150, y + 19);
        Text(g, $"Checked: all {Count(start)} run forwards to {Target}, matching brute force.", UiFont, Dim, RightX - 150, y + 45);
    }

    private static float Measure(Graphics g, string text, Font font) =>
        g.MeasureString(text, font, PointF.Empty, Format).Width;

    private static void Text(Graphics g, string text, Font font, Color color, float x, float y, Align align = Align.Left)
    {
        if (align != Align.Left)
        {
            var w = Measure(g, text, font);
            x -= align == Align.Center ? w / 2 : w;
        }

        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, x, y, Format);
    }
}

/// <summary>Minimal GIF89a writer: one shared palette, changed-rectangle frames, LZW.</summary>
internal static class GifWriter
{
    public static void Write(string path, int width, int height, List<(Bitmap Image, int DelayCs)> frames, Color[] keyColours)
    {
        var pixels = frames.Select(f => Pixels(f.Image, width, height)).ToList();

        // Palette: the design colours first, then whatever anti-aliasing shades are most common.
        var counts = new Dictionary<int, long>();
        foreach (var frame in pixels)
        {
            int run = 0, last = frame[0];
            foreach (var p in frame)
            {
                if (p == last) { run++; continue; }
                counts[last] = counts.GetValueOrDefault(last) + run;
                last = p;
                run = 1;
            }

            counts[last] = counts.GetValueOrDefault(last) + run;
        }

        var palette = keyColours.Select(c => c.ToArgb() & 0xFFFFFF).Distinct().ToList();
        foreach (var colour in counts.OrderByDescending(kv => kv.Value).Select(kv => kv.Key))
        {
            if (palette.Count == 256) break;
            if (!palette.Contains(colour)) palette.Add(colour);
        }

        var lookup = new Dictionary<int, byte>();
        foreach (var colour in counts.Keys)
        {
            var exact = palette.IndexOf(colour);
            lookup[colour] = (byte)(exact >= 0 ? exact : Nearest(palette, colour));
        }

        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream);
        writer.Write("GIF89a"u8);
        writer.Write((ushort)width);
        writer.Write((ushort)height);
        writer.Write((byte)0xF7); // global colour table, 256 entries
        writer.Write((byte)0);
        writer.Write((byte)0);
        for (var i = 0; i < 256; i++)
        {
            var c = i < palette.Count ? palette[i] : 0;
            writer.Write((byte)(c >> 16));
            writer.Write((byte)(c >> 8));
            writer.Write((byte)c);
        }

        writer.Write([0x21, 0xFF, 0x0B]);
        writer.Write("NETSCAPE2.0"u8);
        writer.Write([0x03, 0x01, 0x00, 0x00, 0x00]); // loop forever

        // Reduce each frame to the rectangle that changed; fold unchanged frames into the previous delay.
        var blocks = new List<(int X, int Y, int W, int H, byte[] Data, int Delay)>();
        byte[]? previous = null;
        for (var f = 0; f < pixels.Count; f++)
        {
            var indexed = new byte[width * height];
            for (var i = 0; i < indexed.Length; i++) indexed[i] = lookup[pixels[f][i]];

            int x0 = 0, y0 = 0, x1 = width - 1, y1 = height - 1;
            if (previous != null)
            {
                x0 = width; y0 = height; x1 = -1; y1 = -1;
                for (var y = 0; y < height; y++)
                    for (var x = 0; x < width; x++)
                    {
                        if (indexed[y * width + x] == previous[y * width + x]) continue;
                        if (x < x0) x0 = x;
                        if (x > x1) x1 = x;
                        if (y < y0) y0 = y;
                        if (y > y1) y1 = y;
                    }

                if (x1 < 0)
                {
                    var b = blocks[^1];
                    blocks[^1] = (b.X, b.Y, b.W, b.H, b.Data, b.Delay + frames[f].DelayCs);
                    continue;
                }
            }

            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            var data = new byte[w * h];
            for (var y = 0; y < h; y++)
                Array.Copy(indexed, (y0 + y) * width + x0, data, y * w, w);
            blocks.Add((x0, y0, w, h, data, frames[f].DelayCs));
            previous = indexed;
        }

        foreach (var b in blocks)
        {
            writer.Write([0x21, 0xF9, 0x04, 0x04]); // graphic control: leave the frame in place
            writer.Write((ushort)b.Delay);
            writer.Write([0x00, 0x00]);
            writer.Write((byte)0x2C);
            writer.Write((ushort)b.X);
            writer.Write((ushort)b.Y);
            writer.Write((ushort)b.W);
            writer.Write((ushort)b.H);
            writer.Write((byte)0);
            WriteLzw(stream, b.Data);
        }

        writer.Write((byte)0x3B);
    }

    private static int[] Pixels(Bitmap bmp, int width, int height)
    {
        var data = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var px = new int[width * height];
        Marshal.Copy(data.Scan0, px, 0, px.Length);
        bmp.UnlockBits(data);
        for (var i = 0; i < px.Length; i++) px[i] &= 0xFFFFFF;
        return px;
    }

    private static int Nearest(List<int> palette, int colour)
    {
        int r = colour >> 16 & 255, g = colour >> 8 & 255, b = colour & 255;
        int best = 0, bestDistance = int.MaxValue;
        for (var i = 0; i < palette.Count; i++)
        {
            int dr = (palette[i] >> 16 & 255) - r, dg = (palette[i] >> 8 & 255) - g, db = (palette[i] & 255) - b;
            var distance = dr * dr + dg * dg + db * db;
            if (distance >= bestDistance) continue;
            best = i;
            bestDistance = distance;
        }

        return best;
    }

    private static void WriteLzw(Stream stream, byte[] data)
    {
        const int minCodeSize = 8, clear = 1 << minCodeSize, end = clear + 1;
        stream.WriteByte(minCodeSize);

        var block = new byte[255];
        int blockLength = 0, bits = 0, bitCount = 0;
        int codeSize = minCodeSize + 1, next = end + 1;
        var table = new Dictionary<int, int>();

        void Emit(int code)
        {
            bits |= code << bitCount;
            bitCount += codeSize;
            while (bitCount >= 8)
            {
                block[blockLength++] = (byte)bits;
                bits >>= 8;
                bitCount -= 8;
                if (blockLength < 255) continue;
                stream.WriteByte(255);
                stream.Write(block, 0, 255);
                blockLength = 0;
            }
        }

        Emit(clear);
        int prefix = data[0];
        for (var i = 1; i < data.Length; i++)
        {
            var key = prefix << 8 | data[i];
            if (table.TryGetValue(key, out var code))
            {
                prefix = code;
                continue;
            }

            Emit(prefix);
            if (next < 4096)
            {
                table[key] = next++;
                if (next > 1 << codeSize && codeSize < 12) codeSize++;
            }
            else
            {
                Emit(clear);
                table.Clear();
                next = end + 1;
                codeSize = minCodeSize + 1;
            }

            prefix = data[i];
        }

        Emit(prefix);
        Emit(end);
        if (bitCount > 0) block[blockLength++] = (byte)bits;
        if (blockLength > 0)
        {
            stream.WriteByte((byte)blockLength);
            stream.Write(block, 0, blockLength);
        }

        stream.WriteByte(0);
    }
}
