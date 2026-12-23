using System.Runtime.InteropServices;

namespace BlessedLine.Desktop.Island;

/// <summary>
/// What lies behind the island: once as it is, for the clear glass and the bending at its edge, and once frosted, for the part
/// that carries text. It stays in memory, is refilled in place and is dropped when the island rests.
/// </summary>
internal sealed class IslandBackdrop(int width, int height)
{
    private const int Coarse = 8;
    private readonly int _smallWidth = (width + Coarse - 1) / Coarse, _smallHeight = (height + Coarse - 1) / Coarse;
    private float[] _small = [], _spare = [];

    internal int Width => width;
    internal int Height => height;
    internal int[] Clear { get; } = new int[width * height];
    internal int[] Frost { get; } = new int[width * height];
    /// <summary>How bright it is where text will sit, 0–1.</summary>
    internal float Brightness { get; private set; }

    /// <param name="window">Left out of the picture, or the glass would show itself.</param>
    internal bool Capture(int left, int top, nint window)
    {
        var hidden = window != 0 && SetWindowDisplayAffinity(window, 0x11); // WDA_EXCLUDEFROMCAPTURE, Windows 10 2004 and later
        nint screen = 0, memory = 0, picture = 0, before = 0;
        try
        {
            if (hidden) DwmFlush();
            screen = GetDC(0);
            memory = CreateCompatibleDC(screen);
            var format = new Header { Size = 40, Width = width, Height = -height, Planes = 1, Bits = 32 };
            picture = CreateDIBSection(screen, ref format, 0, out var dots, 0, 0);
            if (picture == 0) return false;
            before = SelectObject(memory, picture);
            if (!BitBlt(memory, 0, 0, width, height, screen, left, top, 0x00CC0020)) return false;
            GdiFlush();
            Marshal.Copy(dots, Clear, 0, Clear.Length);
        }
        finally
        {
            if (before != 0) SelectObject(memory, before);
            if (picture != 0) DeleteObject(picture);
            if (memory != 0) DeleteDC(memory);
            if (screen != 0) ReleaseDC(0, screen);
            if (hidden) SetWindowDisplayAffinity(window, 0);
        }
        Soften();
        return true;
    }

    internal void Fill(int[] picture)
    {
        picture.CopyTo(Clear, 0);
        Soften();
    }

    private void Soften()
    {
        var count = _smallWidth * _smallHeight * 3;
        if (_small.Length != count) (_small, _spare) = (new float[count], new float[count]);
        Parallel.For(0, _smallHeight, IslandGlass.Few, row =>
        {
            for (var column = 0; column < _smallWidth; column++)
            {
                int blue = 0, green = 0, red = 0, dots = 0;
                for (var y = row * Coarse; y < Math.Min(height, (row + 1) * Coarse); y += 2)
                    for (var x = column * Coarse; x < Math.Min(width, (column + 1) * Coarse); x += 2)
                    {
                        var dot = Clear[y * width + x];
                        blue += dot & 255; green += dot >> 8 & 255; red += dot >> 16 & 255; dots++;
                    }
                var at = (row * _smallWidth + column) * 3;
                (_small[at], _small[at + 1], _small[at + 2]) = ((float)blue / dots, (float)green / dots, (float)red / dots);
            }
        });
        // Three box blurs come close to a round one.
        for (var pass = 0; pass < 3; pass++) { Spread(_small, _spare, 3, _smallWidth, _smallWidth * 3, _smallHeight); Spread(_spare, _small, _smallWidth * 3, _smallHeight, 3, _smallWidth); }

        double light = 0;
        for (var i = 0; i < count; i += 3)
        {
            // Glass shows colours a little stronger than they are.
            var grey = 0.114f * _small[i] + 0.587f * _small[i + 1] + 0.299f * _small[i + 2];
            light += grey;
            for (var channel = 0; channel < 3; channel++) _small[i + channel] = Math.Clamp(grey + (_small[i + channel] - grey) * 1.4f, 0, 255);
        }
        Brightness = (float)(light / (count / 3) / 255);

        Parallel.For(0, height, IslandGlass.Few, y =>
        {
            var down = Math.Clamp((y + 0.5f) / Coarse - 0.5f, 0, _smallHeight - 1.001f);
            var top = (int)down;
            var lower = down - top;
            int above = top * _smallWidth * 3, below = above + _smallWidth * 3;
            for (var x = 0; x < width; x++)
            {
                var across = Math.Clamp((x + 0.5f) / Coarse - 0.5f, 0, _smallWidth - 1.001f);
                var left = (int)across;
                var right = across - left;
                left *= 3;
                float Mix(int channel)
                {
                    var upper = _small[above + left + channel] + (_small[above + left + 3 + channel] - _small[above + left + channel]) * right;
                    var under = _small[below + left + channel] + (_small[below + left + 3 + channel] - _small[below + left + channel]) * right;
                    return upper + (under - upper) * lower;
                }
                Frost[y * width + x] = (int)Mix(0) | (int)Mix(1) << 8 | (int)Mix(2) << 16;
            }
        });
    }

    private static void Spread(float[] from, float[] to, int step, int length, int next, int lines)
    {
        const int reach = 2;
        for (var line = 0; line < lines; line++)
            for (var channel = 0; channel < 3; channel++)
            {
                var start = line * next + channel;
                for (var i = 0; i < length; i++)
                {
                    float sum = 0;
                    for (var j = -reach; j <= reach; j++) sum += from[start + Math.Clamp(i + j, 0, length - 1) * step];
                    to[start + i * step] = sum / (2 * reach + 1);
                }
            }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Header { public int Size, Width, Height; public short Planes, Bits; public int Compression, ImageSize, XPerMeter, YPerMeter, Used, Important; }

    [DllImport("user32.dll")] private static extern bool SetWindowDisplayAffinity(nint window, uint affinity);
    [DllImport("dwmapi.dll")] private static extern int DwmFlush();
    [DllImport("user32.dll")] private static extern nint GetDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint context);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint context);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint context);
    [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint context, ref Header format, uint usage, out nint dots, nint section, uint offset);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint context, nint item);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint item);
    [DllImport("gdi32.dll")] private static extern bool GdiFlush();
    [DllImport("gdi32.dll")] private static extern bool BitBlt(nint to, int x, int y, int width, int height, nint from, int left, int top, uint operation);
}
