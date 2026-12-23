using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BlessedLine.Desktop.Island;

/// <summary>
/// Works out the glass dot by dot: the island's black at the top thins into clear glass towards the foot, the edge bends what is
/// behind it like a lens, and light gathers along the rim. Doing the whole picture in one pass is several times cheaper than
/// stacking shapes and gradients, and needs neither the graphics card nor its memory.
/// The look follows SiriGlass by haplollc, MIT License, https://github.com/haplollc/SiriGlass
/// </summary>
internal sealed class IslandGlass
{
    private const float LensWidth = 22, Bend = 0.8f;
    private const int InkRed = 9, InkGreen = 9, InkBlue = 12, Bands = 8;
    /// <summary>A few threads finish a frame in time; taking every core would be felt by whatever else is running.</summary>
    internal static readonly ParallelOptions Few = new() { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 3) };
    private readonly int _width, _height;
    private readonly float _scale, _lens;
    private readonly int[] _dots;
    private readonly WriteableBitmap _picture;
    private readonly float[] _band, _hair, _glint, _fresnel;
    private Int32Rect _before;

    internal ImageSource Picture => _picture;
    internal int PixelWidth => _width;
    internal int PixelHeight => _height;

    internal IslandGlass(double width, double height, double scale)
    {
        _scale = (float)scale;
        (_width, _height) = ((int)Math.Round(width * scale / 2) * 2, (int)Math.Round(height * scale));
        _dots = new int[_width * _height];
        _picture = new(_width, _height, 96 * scale, 96 * scale, PixelFormats.Pbgra32, null);
        _lens = LensWidth * _scale;
        // Light by depth under the surface, four steps to a dot.
        var steps = (int)(_lens * 4) + 8;
        (_band, _hair, _glint, _fresnel) = (new float[steps], new float[steps], new float[steps], new float[steps]);
        for (var i = 0; i < steps; i++)
        {
            var depth = i / 4f / _scale;
            _band[i] = MathF.Exp(-depth / 3.2f) * 0.5f;
            _hair[i] = MathF.Exp(-depth * depth / 0.5f);
            _glint[i] = MathF.Exp(-depth * depth / 1.7f) * 0.55f;
            _fresnel[i] = MathF.Exp(-depth / 7);
        }
    }

    /// <summary>One line of the panel's text while it moves: where it sits, how far it is shifted and how visible it is.</summary>
    internal readonly record struct Line(int Top, int Bottom, int Shift, int Shown);

    private struct Scene
    {
        internal float PillMiddle, PillHalfWidth, PillHalfHeight, PillRadius, BodyMiddle, BodyHalfWidth, BodyHalfHeight, BodyRadius, BodyTop, BodyHeight;
        internal float Neck, Grown, Shadow, Solid, Rest;
        internal IslandBackdrop? Behind;
        internal int[]? Words;
        internal Line[]? Lines;
        internal int From, Until, Reach;
    }

    internal void Draw(IslandShape shape, IslandBackdrop? behind, int[]? words, Line[]? lines)
    {
        var pill = shape.Pill(0);
        var body = shape.Body(0);
        var grown = (float)Math.Clamp(shape.Fill, 0, 1);
        var drip = (float)Math.Clamp(shape.Drip, 0, 1);
        var scene = new Scene
        {
            PillMiddle = (float)(pill.Top + pill.Height / 2) * _scale, PillHalfWidth = (float)pill.Width / 2 * _scale,
            PillHalfHeight = (float)pill.Height / 2 * _scale, PillRadius = (float)pill.Height / 2 * _scale,
            BodyMiddle = (float)(body.Top + body.Height / 2) * _scale, BodyHalfWidth = (float)body.Width / 2 * _scale,
            BodyHalfHeight = (float)body.Height / 2 * _scale, BodyTop = (float)body.Top * _scale, BodyHeight = (float)body.Height * _scale,
            BodyRadius = (float)shape.Radius(body) * _scale, Neck = (float)shape.Neck * _scale,
            Grown = grown, Shadow = (8 + 20 * grown) * _scale,
            // A drop still coming out is all ink; the glass clears as it reaches its size.
            Solid = Smooth(0.45f, 1, grown), Rest = 1 - Math.Clamp(drip * 5, 0, 1),
            Behind = behind, Words = words, Lines = lines
        };
        var spread = scene.Shadow + 2;
        var bottom = Math.Max(pill.Bottom, body.Bottom) * _scale + scene.Neck / 4 + spread;
        scene.From = Math.Max(0, (int)((float)pill.Top * _scale - spread));
        scene.Until = Math.Min(_height, (int)bottom + 1);
        scene.Reach = Math.Min(_width / 2, (int)(Math.Max(scene.PillHalfWidth, scene.BodyHalfWidth) + scene.Neck / 4 + spread) + 1);

        var now = new Int32Rect(_width / 2 - scene.Reach, scene.From, scene.Reach * 2, scene.Until - scene.From);
        var all = Join(_before, now);
        _before = now;
        // Small drops are done before other threads would even wake up.
        if (all.Height * all.Width < 60_000) Rows(scene, all, all.Y, all.Y + all.Height);
        else
        {
            var copy = scene;
            Parallel.For(0, Bands, Few, band => Rows(copy, all, all.Y + all.Height * band / Bands, all.Y + all.Height * (band + 1) / Bands));
        }
        _picture.WritePixels(all, _dots, _width * 4, all.X, all.Y);
    }

    /// <summary>Runs through a drop once out of sight, so the first real one does not wait for the compiler.</summary>
    internal static void WarmUp()
    {
        var glass = new IslandGlass(460, 560, 0.75);
        var behind = new IslandBackdrop(glass._width, glass._height);
        behind.Fill(new int[glass._width * glass._height]);
        var shape = new IslandShape();
        shape.Open();
        var lines = new[] { new Line(20, 200, 0, 128) };
        for (var i = 0; i < 12; i++)
        {
            shape.Step(0.05);
            glass.Draw(shape, i % 3 == 0 ? null : behind, glass._dots, lines);
        }
    }

    private static Int32Rect Join(Int32Rect a, Int32Rect b)
    {
        if (a.IsEmpty) return b;
        int left = Math.Min(a.X, b.X), top = Math.Min(a.Y, b.Y);
        return new(left, top, Math.Max(a.X + a.Width, b.X + b.Width) - left, Math.Max(a.Y + a.Height, b.Y + b.Height) - top);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void Rows(in Scene scene, Int32Rect clear, int from, int until)
    {
        var behind = scene.Behind;
        var middle = _width / 2;
        var bright = behind?.Brightness ?? 0.5f;
        var square = 0.5f * scene.Grown;
        var bend = _lens * Bend * scene.Solid;
        for (var y = from; y < until; y++)
        {
            var row = y * _width;
            _dots.AsSpan(row + clear.X, clear.Width).Clear();
            if (y < scene.From || y >= scene.Until) continue;
            var at = y + 0.5f;
            float pillY = at - scene.PillMiddle, bodyY = at - scene.BodyMiddle;
            float pillSide = pillY < 0 ? -1 : 1, bodySide = bodyY < 0 ? -1 : 1;
            var pillDown = Math.Abs(pillY) - scene.PillHalfHeight + scene.PillRadius;
            var bodyDown = Math.Abs(bodyY) - scene.BodyHalfHeight + scene.BodyRadius;

            // Ink: black at the head, enough for text in the middle, nearly gone at the foot.
            var down = Math.Clamp((at - scene.BodyTop) / scene.BodyHeight, 0, 1);
            var text = 0.6f + 0.17f * bright;
            // The buttons stand in the clear foot; text ends above it.
            var foot = Smooth(-118 * _scale, -8 * _scale, at - scene.BodyTop - scene.BodyHeight);
            var ink = Mix(Mix(1, text, Smooth(0.06f, 0.62f, down)), 0.1f + 0.1f * bright, foot);
            ink = Mix(Mix(1, 0.8f, scene.Rest), ink, scene.Solid);
            var frost = (int)(256 * (1 - 0.9f * foot * scene.Solid));
            var rise = Smooth(0.25f, 0.9f, down);
            var rim = Mix(3, 17, rise * rise) * _scale;
            var glow = 0.05f * Smooth(0.6f, 1, down) * scene.Solid;
            var edge = -1;

            for (var i = scene.Reach - 1; i >= 0; i--)
            {
                var x = i + 0.5f;
                var across = x - scene.PillHalfWidth + scene.PillRadius;
                float gapA, ax = 0, ay = 0;
                if (across > 0 && pillDown > 0) { gapA = MathF.Sqrt(across * across + pillDown * pillDown); ax = across / gapA; ay = pillDown / gapA; gapA -= scene.PillRadius; }
                else if (across > pillDown) { gapA = across - scene.PillRadius; ax = 1; }
                else { gapA = pillDown - scene.PillRadius; ay = 1; }

                across = x - scene.BodyHalfWidth + scene.BodyRadius;
                float gapB, bx = 0, by = 0;
                if (across > 0 && bodyDown > 0)
                {
                    // Between a circle and a squarer curve, as on Apple's corners.
                    float xx = across * across, yy = bodyDown * bodyDown;
                    var round = MathF.Sqrt(xx + yy);
                    gapB = round + (MathF.Sqrt(MathF.Sqrt(xx * xx + yy * yy)) - round) * square - scene.BodyRadius;
                    bx = across / round; by = bodyDown / round;
                }
                else if (across > bodyDown) { gapB = across - scene.BodyRadius; bx = 1; }
                else { gapB = bodyDown - scene.BodyRadius; by = 1; }

                var share = gapA < gapB ? 0f : 1f;
                var gap = Math.Min(gapA, gapB);
                if (scene.Neck > 0.05f)
                {
                    var near = Math.Max(scene.Neck - Math.Abs(gapA - gapB), 0) / scene.Neck;
                    gap -= near * near * scene.Neck / 4;
                    share = share == 0 ? near / 2 : 1 - near / 2;
                }
                if (gap >= scene.Shadow) continue;

                float shade = 0;
                if (gap > -0.5f)
                {
                    var far = 1 - Math.Max(gap, 0) / scene.Shadow;
                    shade = far * far * far * (0.2f + 0.26f * down);
                    if (gap >= 0.5f)
                    {
                        var dark = (int)(shade * 255) << 24;
                        _dots[row + middle + i] = dark;
                        _dots[row + middle - 1 - i] = dark;
                        continue;
                    }
                }
                if (edge < 0) edge = i;
                var depth = Math.Max(-gap, 0);
                if (depth >= _lens) { Inside(row, middle - 1 - i, middle + i, behind, ink, frost, glow); break; }

                float nx = ax + (bx - ax) * share, ny = ay * pillSide + (by * bodySide - ay * pillSide) * share;
                var step = (int)(depth * 4);
                var under = Smooth(-0.15f, 0.85f, ny) * scene.Solid;
                var cover = Math.Min(0.5f - gap, 1);
                // The very edge stays clear, so the glass reads as a shell round the ink.
                var here = ink * Mix(Mix(1, 0.3f, scene.Solid), 1, Smooth(0, rim, depth));
                var light = _band[step] * under + _hair[step] * (0.16f + 0.42f * under) + _fresnel[step] * 0.05f + glow;
                var close = 1 - depth / _lens;
                var shift = bend * close * close;
                Side(1, middle + i, Math.Max(0, -nx * 0.5f - ny * 0.86f), Math.Max(0, nx * 0.5f + ny * 0.86f));
                Side(-1, middle - 1 - i, Math.Max(0, nx * 0.5f - ny * 0.86f), Math.Max(0, -nx * 0.5f + ny * 0.86f));

                // The light comes from the upper left, so the two sides differ only in their glint.
                void Side(int way, int column, float facing, float away)
                {
                    var white = light + _glint[step] * (facing * facing + 0.5f * away * away * away);
                    float red, green, blue, opaque = 1;
                    if (behind is null)
                    {
                        opaque = here + (1 - here) * Math.Min(white, 1);
                        (red, green, blue) = (InkRed * here, InkGreen * here, InkBlue * here);
                    }
                    else
                    {
                        // Red bends a little more than blue, which gives the faint rainbow of thick glass.
                        int two = 0, one = 0, three = 0;
                        if (here < 0.98f) { two = Sample(shift); (one, three) = shift * (1 - here) > 2 ? (Sample(shift * 1.05f), Sample(shift * 0.95f)) : (two, two); }
                        var keep = (1 - here) * 0.96f;
                        red = (one >> 16 & 255) * keep + InkRed * here;
                        green = (two >> 8 & 255) * keep + InkGreen * here;
                        blue = (three & 255) * keep + InkBlue * here;
                    }
                    red = Math.Min(red + white * 255, 255); green = Math.Min(green + white * 255, 255); blue = Math.Min(blue + white * 255, 255);
                    var alpha = opaque * cover + shade * (1 - cover);
                    _dots[row + column] = (int)(alpha * 255 + 0.5f) << 24 | (int)(red * cover) << 16 | (int)(green * cover) << 8 | (int)(blue * cover);

                    int Sample(float by)
                    {
                        var sx = Math.Clamp(column - way * nx * by, 0, _width - 1.01f);
                        var sy = Math.Clamp(y - ny * by, 0, _height - 1.01f);
                        int left = (int)sx, top = (int)sy, spot = top * _width + left;
                        int right = (int)((sx - left) * 256), lower = (int)((sy - top) * 256);
                        var sharp = Blend(Blend(behind.Clear[spot], behind.Clear[spot + 1], right), Blend(behind.Clear[spot + _width], behind.Clear[spot + _width + 1], right), lower);
                        return Blend(sharp, behind.Frost[spot], Math.Max(frost, 70));
                    }
                }
            }
            if (scene.Words is { } words && scene.Lines is { } lines && edge > 6) Write(row, y, middle - edge + 3, middle + edge - 3, words, lines);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void Inside(int row, int left, int right, IslandBackdrop? behind, float ink, int frost, float glow)
    {
        var line = _dots.AsSpan(row + left, right - left + 1);
        if (behind is null)
        {
            line.Fill((int)(ink * 255) << 24 | (int)(InkRed * ink) << 16 | (int)(InkGreen * ink) << 8 | (int)(InkBlue * ink));
            return;
        }
        var clear = behind.Clear.AsSpan(row + left, line.Length);
        var soft = behind.Frost.AsSpan(row + left, line.Length);
        // Ink and the faint glow are the same along the line, so they become one added colour.
        var keep = (int)(256 * (1 - ink) * 0.96f);
        var white = glow * 255;
        var add = (int)(InkRed * ink + white) << 16 | (int)(InkGreen * ink + white) << 8 | (int)(InkBlue * ink + white);
        add = Math.Min(add >> 16, 255 - keep) << 16 | Math.Min(add >> 8 & 255, 255 - keep) << 8 | Math.Min(add & 255, 255 - keep);
        for (var x = 0; x < line.Length; x++)
        {
            var dot = frost >= 256 ? soft[x] : Blend(clear[x], soft[x], frost);
            line[x] = (int)(0xFF000000 | (uint)(((dot & 0xFF00FF) * keep >> 8 & 0xFF00FF) + ((dot & 0x00FF00) * keep >> 8 & 0x00FF00) + add));
        }
    }

    private void Write(int row, int y, int left, int right, int[] words, Line[] lines)
    {
        foreach (var line in lines)
        {
            var from = y - line.Shift;
            if (line.Shown <= 0 || from < line.Top || from >= line.Bottom || from < 0 || from >= _height) continue;
            var source = from * _width;
            for (var x = left; x <= right; x++)
            {
                var word = words[source + x];
                if (word == 0) continue;
                var alpha = (word >>> 24) * line.Shown >> 8;
                var under = _dots[row + x];
                var keep = 256 - alpha - (alpha >> 7);
                var red = ((word >> 16 & 255) * line.Shown >> 8) + ((under >> 16 & 255) * keep >> 8);
                var green = ((word >> 8 & 255) * line.Shown >> 8) + ((under >> 8 & 255) * keep >> 8);
                var blue = ((word & 255) * line.Shown >> 8) + ((under & 255) * keep >> 8);
                var opaque = alpha + ((under >>> 24) * keep >> 8);
                _dots[row + x] = Math.Min(opaque, 255) << 24 | Math.Min(red, 255) << 16 | Math.Min(green, 255) << 8 | Math.Min(blue, 255);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Blend(int from, int to, int share)
    {
        var rest = 256 - share;
        return (int)(((uint)(from & 0xFF00FF) * (uint)rest + (uint)(to & 0xFF00FF) * (uint)share >> 8 & 0xFF00FF) |
            ((uint)(from & 0xFF00) * (uint)rest + (uint)(to & 0xFF00) * (uint)share >> 8 & 0xFF00));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Mix(float from, float to, float t) => from + (to - from) * t;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Smooth(float from, float to, float value)
    {
        var t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
