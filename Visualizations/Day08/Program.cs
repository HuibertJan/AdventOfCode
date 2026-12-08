// Renders an animated gif that explains the 2026 day 8 solution (AoC2026/Day08.cs)
// using the example input from the puzzle text.
//
//   dotnet run -c Release --project Visualizations/Day08 -- [output.gif] [folder-for-png-frames]

using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

internal sealed record Hop(long Pos, long X, long N, long Offset, long Next);

internal enum Align { Left, Center, Right }

internal sealed class Scene
{
    public string Caption = "";
    public bool Final;

    // Brute-force opener.
    public bool Opener;
    public long Step, BuiltLength;
    public int Notes;

    // Backwards trace.
    public int Letter;
    public List<List<Hop>> Finished = new();
    public List<Hop> Current = new();
    public int HopsDone;
    public double ArcProgress;
    public Hop? Detail;
    public long MarkerPos;
    public int LandedSeedPos;
    public string Password = "";
    public int FreshSlot = -1;
    public int TotalHops;
}

internal static class Program
{
    // The example from the puzzle text.
    private const string Seed = "abcde";
    private const long Start = 60;
    private const int Length = 8;
    private const long Shift = 100_000_000_000_000;
    private const string Expected = "edebcaac";
    private const long MaxStringLength = 0x3FFFFFDF; // longest string .NET can allocate

    private static readonly int L = Seed.Length;
    private static string _prefix = Seed;

    // Canvas and layout.
    private const int W = 800, H = 440;
    private const float AxisX0 = 50, AxisX1 = 770, AxisY = 172, Decades = 14.3f;
    private const float ColX = 24, DiagX = 340, DiagW = 430, BlockY = 254, SourceY = 316, StripH = 22;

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

    private static readonly Font TitleFont = new("Segoe UI Semibold", 17, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font UiFont = new("Segoe UI", 14, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font SmallFont = new("Segoe UI", 12, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font TinyFont = new("Segoe UI", 10, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font Mono = new("Consolas", 13, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font MonoSmall = new("Consolas", 12, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font MonoTiny = new("Consolas", 10, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly Font CellFont = new("Consolas", 15, FontStyle.Bold, GraphicsUnit.Pixel);

    private static readonly StringFormat Format = new(StringFormat.GenericTypographic)
    {
        FormatFlags = StringFormat.GenericTypographic.FormatFlags | StringFormatFlags.MeasureTrailingSpaces
    };

    private static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var outPath = args.Length > 0 ? args[0] : "day08.gif";
        var dumpDir = args.Length > 1 ? args[1] : null;

        // The first few hundred letters, only so the close-up can show real letters for small steps.
        var sb = new StringBuilder(Seed);
        for (var n = 1; sb.Length < 400; n++)
        {
            var part = sb.ToString(n - 1, n).ToCharArray();
            Array.Reverse(part);
            sb.Append(part);
        }
        _prefix = sb.ToString();

        var frames = BuildFrames(out var password);
        if (password != Expected)
            throw new InvalidOperationException($"Traced '{password}', expected '{Expected}'.");

        if (dumpDir != null)
        {
            Directory.CreateDirectory(dumpDir);
            for (var i = 0; i < frames.Count; i++)
                frames[i].Image.Save(Path.Combine(dumpDir, $"frame{i:000}.png"), ImageFormat.Png);
        }

        GifWriter.Write(outPath, W, H, frames, [Bg, Panel, Line, Fg, Dim, Green, DimGreen, Gold, Red, Blue]);
        var seconds = frames.Sum(f => f.DelayCs) / 100.0;
        Console.WriteLine($"{outPath}: {frames.Count} frames, {seconds:F1} s, {new FileInfo(outPath).Length / 1024.0:F0} KB, password {password}");
    }

    // ---------------------------------------------------------------- the algorithm (same as Day08.GetChar)

    private static List<Hop> Trace(long pos, out long seedPos)
    {
        var hops = new List<Hop>();
        while (pos > L)
        {
            var x = pos - L;
            var n = (long)Math.Ceiling((Math.Sqrt(1 + 8 * x) - 1) / 2);
            var offset = x - n * (n - 1) / 2;
            var next = 2 * n - offset;
            hops.Add(new Hop(pos, x, n, offset, next));
            pos = next;
        }

        seedPos = pos;
        return hops;
    }

    // ---------------------------------------------------------------- storyboard

    private static List<(Bitmap Image, int DelayCs)> BuildFrames(out string password)
    {
        var frames = new List<(Bitmap, int)>();
        void Add(Scene scene, int delayCs) => frames.Add((Render(scene), delayCs));

        // 1. Brute force: grow the string forwards until .NET cannot hold it any more.
        long[] steps = [0, 1, 2, 3, 4, 6, 10, 20, 50, 100, 300, 1_000, 3_000, 10_000, 30_000];
        foreach (var n in steps)
        {
            Add(new Scene
            {
                Opener = true, Caption = "Brute force: build the string forwards",
                Step = n, BuiltLength = L + n * (n + 1) / 2
            }, n == 0 ? 70 : 13);
        }

        var lastStep = steps[^1];
        while (L + (lastStep + 1) * (lastStep + 2) / 2 <= MaxStringLength) lastStep++;
        for (var notes = 1; notes <= 3; notes++)
        {
            Add(new Scene
            {
                Opener = true, Caption = "Brute force: build the string forwards",
                Step = lastStep, BuiltLength = L + lastStep * (lastStep + 1) / 2, Notes = notes
            }, notes == 3 ? 220 : 150);
        }

        // 2. Trace every letter of the password backwards.
        var finished = new List<List<Hop>>();
        var pw = "";
        var totalHops = 0;
        for (var i = 0; i < Length; i++)
        {
            var pos0 = Shift + Start + i;
            var hops = Trace(pos0, out var seedPos);
            totalHops += hops.Count;
            var caption = $"Trace backwards: letter {i + 1} of {Length}, position {pos0:N0}";

            Scene At(int hopsDone, double progress, Hop? detail, long marker) => new()
            {
                Caption = caption, Letter = i, Finished = finished, Current = hops, HopsDone = hopsDone,
                ArcProgress = progress, Detail = detail, MarkerPos = marker, Password = pw
            };

            if (i == 0)
            {
                // The first letter goes slowly: show the arithmetic, then animate the hop.
                for (var h = 0; h < hops.Count; h++)
                {
                    Add(At(h, 0, hops[h], hops[h].Pos), h == 0 ? 130 : 85);
                    for (var t = 1; t <= 5; t++)
                        Add(At(h, t / 5.0, hops[h], hops[h].Pos), 6);
                }
            }
            else
            {
                var perHop = i < 3 ? 9 : 6;
                Add(At(0, 0, hops[0], pos0), 16);
                for (var h = 0; h < hops.Count; h++)
                    Add(At(h + 1, 0, hops[h], hops[h].Next), perHop);
            }

            pw += Seed[(int)seedPos - 1];
            var landed = At(hops.Count, 0, null, seedPos);
            landed.LandedSeedPos = (int)seedPos;
            landed.Password = pw;
            landed.FreshSlot = i;
            Add(landed, i == 0 ? 140 : i < 3 ? 40 : 28);

            finished = [.. finished, hops];
        }

        // 3. Hold on the result.
        Add(new Scene
        {
            Final = true, Caption = $"Password: {pw}", Finished = finished, Password = pw, TotalHops = totalHops
        }, 380);

        password = pw;
        return frames;
    }

    // ---------------------------------------------------------------- drawing

    private static Bitmap Render(Scene s)
    {
        var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.Clear(Bg);

        Text(g, "Day 8: Word Pass", TitleFont, Fg, ColX, 11);
        Text(g, $"example input: seed {Seed}, start {Start} + {Shift:N0}, length {Length}", SmallFont, Dim, W - 24, 16, Align.Right);
        Text(g, s.Caption, UiFont, s.Final ? Gold : Fg, ColX, 42);

        DrawAxis(g);
        if (s.Opener)
        {
            DrawOpener(g, s);
        }
        else
        {
            DrawArcs(g, s);
            if (s.Final) DrawSummary(g, s);
            else if (s.LandedSeedPos > 0) DrawLanding(g, s);
            else if (s.Detail != null) DrawDetail(g, s.Detail);
        }

        DrawSeedAndPassword(g, s);
        return bmp;
    }

    private static float AxisX(double position) =>
        AxisX0 + (float)Math.Log10(position) * (AxisX1 - AxisX0) / Decades;

    private static void DrawAxis(Graphics g)
    {
        using var pen = new Pen(Line, 1);
        g.DrawLine(pen, AxisX0 - 6, AxisY, AxisX1 + 6, AxisY);
        for (var e = 0; e <= 14; e++)
        {
            var x = (float)Math.Round(AxisX(Math.Pow(10, e)));
            g.DrawLine(pen, x, AxisY, x, AxisY + (e % 2 == 0 ? 6 : 3));
            if (e % 2 != 0) continue;
            if (e == 0)
            {
                Text(g, "1", SmallFont, Dim, x, AxisY + 8, Align.Center);
                continue;
            }

            // "10" with a raised exponent.
            var baseWidth = Measure(g, "10", SmallFont);
            var expText = e.ToString();
            var left = x - (baseWidth + Measure(g, expText, TinyFont)) / 2;
            Text(g, "10", SmallFont, Dim, left, AxisY + 8);
            Text(g, expText, TinyFont, Dim, left + baseWidth + 1, AxisY + 4);
        }

        Text(g, "position in the string (log scale)", TinyFont, Dim, AxisX1 + 6, AxisY + 26, Align.Right);

        // The seed is the only part of the string that really exists.
        using var seedPen = new Pen(Blue, 5);
        g.DrawLine(seedPen, AxisX(1), AxisY, AxisX(L), AxisY);
        Text(g, "seed", SmallFont, Blue, AxisX0 - 9, AxisY - 8, Align.Right);
    }

    private static void DrawOpener(Graphics g, Scene s)
    {
        var target = Shift + Start;

        using (var bar = new Pen(Green, 5))
            g.DrawLine(bar, AxisX(1), AxisY, AxisX(s.BuiltLength), AxisY);

        using (var goldPen = new Pen(Gold, 2))
            g.DrawLine(goldPen, AxisX(target), AxisY - 34, AxisX(target), AxisY);
        Text(g, "password", SmallFont, Gold, W - 24, AxisY - 52, Align.Right);

        if (s.Notes >= 1)
        {
            var x = AxisX(MaxStringLength);
            using var redPen = new Pen(Red, 2) { DashStyle = DashStyle.Dash };
            g.DrawLine(redPen, x, AxisY - 34, x, AxisY + 6);
            Text(g, "longest .NET string", SmallFont, Red, x, AxisY - 52, Align.Center);
        }

        var y = 240f;
        Text(g, $"step   = {s.Step:N0}", Mono, Fg, ColX, y);
        Text(g, $"length = {s.BuiltLength:N0}", Mono, Fg, ColX, y + 19);
        Text(g, $"memory = {Bytes(s.BuiltLength * 2)}", Mono, Fg, ColX, y + 38);

        var ratio = Math.Round((double)target / MaxStringLength / 1000) * 1000;
        Text(g, "Step N copies N letters, reversed, onto the end.", UiFont, Fg, DiagX, y - 2);
        if (s.Notes >= 1)
            Text(g, $"Stuck: a .NET string holds at most {MaxStringLength:N0} chars.", UiFont, Red, DiagX, y + 24);
        if (s.Notes >= 2)
            Text(g, $"The password starts about {ratio:N0} times further out.", UiFont, Gold, DiagX, y + 50);
        if (s.Notes >= 3)
            Text(g, "So skip the string and trace each letter backwards.", UiFont, Fg, DiagX, y + 76);
    }

    private static string Bytes(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} bytes",
        < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
        < 1024 * 1024 * 1024 => $"{bytes / 1024.0 / 1024:F1} MB",
        _ => $"{bytes / 1024.0 / 1024 / 1024:F1} GB"
    };

    private static PointF[] Arc(long from, long to, double progress)
    {
        float xa = AxisX(from), xb = AxisX(to);
        var control = Math.Clamp((xa - xb) * 0.42f, 5f, 92f) * 4f / 3f;
        var count = Math.Max(2, (int)Math.Ceiling(48 * progress) + 1);
        var points = new PointF[count];
        for (var i = 0; i < count; i++)
        {
            var t = (float)(progress * i / (count - 1));
            var u = 1 - t;
            var x = u * u * u * xa + 3 * u * u * t * xa + 3 * u * t * t * xb + t * t * t * xb;
            var y = AxisY - 3 * u * t * control; // both control points sit at the same height
            points[i] = new PointF(x, y);
        }

        return points;
    }

    private static void DrawArcs(Graphics g, Scene s)
    {
        using (var old = new Pen(s.Final ? Green : DimGreen, s.Final ? 1.4f : 1.2f))
        {
            foreach (var trace in s.Finished)
                foreach (var hop in trace)
                    g.DrawLines(old, Arc(hop.Pos, hop.Next, 1));
        }

        var marker = s.MarkerPos > 0 ? new PointF(AxisX(s.MarkerPos), AxisY) : (PointF?)null;
        using (var pen = new Pen(Green, 2.2f))
        {
            for (var h = 0; h < s.HopsDone && h < s.Current.Count; h++)
                g.DrawLines(pen, Arc(s.Current[h].Pos, s.Current[h].Next, 1));

            if (s.ArcProgress > 0 && s.HopsDone < s.Current.Count)
            {
                var partial = Arc(s.Current[s.HopsDone].Pos, s.Current[s.HopsDone].Next, s.ArcProgress);
                g.DrawLines(pen, partial);
                marker = partial[^1];
            }
        }

        if (marker is not { } m) return;
        using var gold = new SolidBrush(Gold);
        g.FillEllipse(gold, m.X - 5, m.Y - 5, 10, 10);

        var label = s.MarkerPos.ToString("N0");
        var half = Measure(g, label, MonoSmall) / 2;
        var cx = Math.Clamp(AxisX(s.MarkerPos), AxisX0 - 20 + half, W - 16 - half);
        Text(g, label, MonoSmall, Gold, cx, AxisY + 40, Align.Center);
    }

    private static void DrawDetail(Graphics g, Hop h)
    {
        // Left: the variables of Day08.GetChar for this hop.
        float y = 236;
        const float lineHeight = 19;
        Text(g, $"pos    = {h.Pos:N0}", Mono, Fg, ColX, y); y += lineHeight;
        Text(g, $"x      = pos − {L} = {h.X:N0}", Mono, Fg, ColX, y); y += lineHeight;
        Text(g, "n      = ceil((√(8x+1) − 1) / 2)", Mono, Dim, ColX, y); y += lineHeight;
        Text(g, $"       = {h.N:N0}", Mono, Fg, ColX, y); y += lineHeight;
        Text(g, $"offset = x − n(n−1)/2 = {h.Offset:N0}", Mono, Fg, ColX, y); y += lineHeight;
        Text(g, $"next   = 2n − offset = {h.Next:N0}", Mono, Gold, ColX, y);

        // Right: the block that step n appended, above the letters it was copied from.
        long first = L + h.N * (h.N - 1) / 2 + 1, last = L + h.N * (h.N + 1) / 2;
        var cells = h.N <= 16;
        float width, blockX, sourceX, inset;

        if (cells)
        {
            const float cw = 26;
            width = h.N * cw - 2;
            inset = (cw - 2) / 2;
            for (var j = 0; j < h.N; j++)
            {
                DrawCell(g, DiagX + j * cw, BlockY, cw - 2, StripH, _prefix[(int)(first - 1 + j)], j == h.Offset - 1);
                DrawCell(g, DiagX + j * cw, SourceY, cw - 2, StripH, _prefix[(int)(h.N - 1 + j)], j == h.N - h.Offset);
            }

            blockX = DiagX + (h.Offset - 1) * cw + inset;
            sourceX = DiagX + (h.N - h.Offset) * cw + inset;
            Text(g, $"appended by step n = {h.N}: positions {first} … {last}", SmallFont, Dim, DiagX, BlockY - 19);
        }
        else
        {
            width = DiagW;
            inset = 0;
            var fraction = (float)((h.Offset - 1) / (double)(h.N - 1));
            blockX = DiagX + fraction * width;
            sourceX = DiagX + (1 - fraction) * width;

            DrawStrip(g, BlockY);
            DrawStrip(g, SourceY);
            g.SmoothingMode = SmoothingMode.None;
            using var gold = new SolidBrush(Gold);
            g.FillRectangle(gold, (float)Math.Round(blockX) - 1, BlockY, 3, StripH);
            g.FillRectangle(gold, (float)Math.Round(sourceX) - 1, SourceY, 3, StripH);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Text(g, $"appended by step n = {h.N:N0}", SmallFont, Dim, DiagX, BlockY - 19);
            Text(g, $"{first:N0} … {last:N0}", MonoTiny, Dim, DiagX + DiagW, BlockY - 15, Align.Right);
        }

        Text(g, $"copied from positions {h.N:N0} … {2 * h.N - 1:N0}, in reverse", SmallFont, Dim, DiagX, SourceY + StripH + 5);

        // First and last letter swap places; the gold line is the letter being traced.
        float top = BlockY + StripH + 1, bottom = SourceY - 1;
        using (var guide = new Pen(Line, 1) { DashStyle = DashStyle.Dot })
        {
            g.DrawLine(guide, DiagX + inset, top, DiagX + width - inset, bottom);
            g.DrawLine(guide, DiagX + width - inset, top, DiagX + inset, bottom);
        }

        using (var trace = new Pen(Gold, 2))
            g.DrawLine(trace, blockX, top, sourceX, bottom);

        // Each label goes on the side its end of the line is not heading towards.
        var headsRight = sourceX > blockX;
        SideLabel(g, "pos", blockX, top + 1, toTheRight: !headsRight);
        SideLabel(g, "next", sourceX, bottom - 14, toTheRight: headsRight || sourceX == blockX);
    }

    private static void SideLabel(Graphics g, string text, float x, float y, bool toTheRight)
    {
        var left = toTheRight ? x + 8 : x - 8 - Measure(g, text, SmallFont);
        Text(g, text, SmallFont, Gold, left, y);
    }

    private static void DrawStrip(Graphics g, float y)
    {
        g.SmoothingMode = SmoothingMode.None;
        using (var fill = new SolidBrush(Panel)) g.FillRectangle(fill, DiagX, y, DiagW, StripH);
        using (var border = new Pen(Line, 1)) g.DrawRectangle(border, DiagX, y, DiagW, StripH);
        g.SmoothingMode = SmoothingMode.AntiAlias;
    }

    private static void DrawCell(Graphics g, float x, float y, float w, float h, char letter, bool highlight)
    {
        g.SmoothingMode = SmoothingMode.None;
        using (var fill = new SolidBrush(Panel)) g.FillRectangle(fill, x, y, w, h);
        using (var border = new Pen(highlight ? Gold : Line, highlight ? 2 : 1)) g.DrawRectangle(border, x, y, w, h);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (letter != ' ')
            Text(g, letter.ToString(), CellFont, highlight ? Gold : Fg, x + w / 2 + 0.5f, y + (h - 15) / 2 - 1, Align.Center);
    }

    private static void DrawLanding(Graphics g, Scene s)
    {
        var letter = Seed[s.LandedSeedPos - 1];
        float y = 236;
        Text(g, $"pos    = {s.LandedSeedPos}", Mono, Fg, ColX, y);
        Text(g, $"pos <= seed length ({L})", Mono, Dim, ColX, y + 19);
        Text(g, $"return seed[{s.LandedSeedPos}] = '{letter}'", Mono, Gold, ColX, y + 38);

        Text(g, "Inside the seed: the letter can be read directly.", UiFont, Fg, DiagX, y - 2);
        Text(g, $"Letter {s.Letter + 1} of the password is '{letter}', after {s.Current.Count} hops.", UiFont, Gold, DiagX, y + 24);
    }

    private static void DrawSummary(Graphics g, Scene s)
    {
        float y = 236;
        Text(g, $"letters      = {Length}", Mono, Fg, ColX, y);
        Text(g, $"hops         = {s.TotalHops}", Mono, Fg, ColX, y + 19);
        Text(g, "string built = none", Mono, Fg, ColX, y + 38);

        Text(g, $"{s.TotalHops} square roots found all {Length} letters.", UiFont, Gold, DiagX, y - 2);
        Text(g, "Every hop lands near the square root of where it started,", UiFont, Fg, DiagX, y + 24);
        Text(g, "so on a log scale each jump is about half the one before.", UiFont, Fg, DiagX, y + 44);
        Text(g, "The traces share their first hops and only split near the seed.", UiFont, Dim, DiagX, y + 70);
    }

    private static void DrawSeedAndPassword(Graphics g, Scene s)
    {
        const float y = 376, size = 30, pitch = 32;

        Text(g, "seed", UiFont, Dim, ColX, y + 6);
        for (var j = 0; j < L; j++)
        {
            var x = 70 + j * pitch;
            DrawCell(g, x, y, size, size, Seed[j], s.LandedSeedPos == j + 1);
            Text(g, (j + 1).ToString(), TinyFont, Dim, x + size / 2, y + size + 4, Align.Center);
        }

        const float slotsX = 520;
        Text(g, "password", UiFont, Dim, slotsX - 12, y + 6, Align.Right);
        for (var j = 0; j < Length; j++)
        {
            var letter = j < s.Password.Length ? s.Password[j] : ' ';
            DrawCell(g, slotsX + j * pitch, y, size, size, letter, j == s.FreshSlot || s.Final);
        }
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
