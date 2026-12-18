namespace BlessedLine.Core;

public readonly record struct WorkArea(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;
}

public readonly record struct WindowBounds(double Left, double Top, double Width, double Height);

public static class WindowPlacement
{
    public static WindowBounds ResolveMain(
        double? savedLeft, double? savedTop, double? savedWidth, double? savedHeight,
        double defaultSize, double minimumSize,
        IReadOnlyList<WorkArea> monitors, int primaryIndex = 0)
    {
        if (monitors.Count == 0)
        {
            var fallback = Math.Max(minimumSize, defaultSize);
            return new(0, 0, fallback, fallback);
        }

        var primary = monitors[Math.Clamp(primaryIndex, 0, monitors.Count - 1)];
        var hasSize = savedWidth is double sw && double.IsFinite(sw) && sw > 0
            && savedHeight is double sh && double.IsFinite(sh) && sh > 0;
        var hasPosition = savedLeft is double sl && double.IsFinite(sl)
            && savedTop is double st && double.IsFinite(st);

        var target = primary;
        var keepPosition = false;
        if (hasPosition)
        {
            var probeWidth = hasSize ? savedWidth!.Value : defaultSize;
            var probeHeight = hasSize ? savedHeight!.Value : defaultSize;
            var bestArea = 0d;
            foreach (var monitor in monitors)
            {
                var overlapWidth = Math.Min(savedLeft!.Value + probeWidth, monitor.Right) - Math.Max(savedLeft.Value, monitor.Left);
                var overlapHeight = Math.Min(savedTop!.Value + probeHeight, monitor.Bottom) - Math.Max(savedTop.Value, monitor.Top);
                if (overlapWidth <= 0 || overlapHeight <= 0) continue;
                var area = overlapWidth * overlapHeight;
                if (area > bestArea)
                {
                    bestArea = area;
                    target = monitor;
                }
            }
            keepPosition = bestArea > 0;
        }

        var maxDefault = Math.Max(1, Math.Min(defaultSize, Math.Min(target.Width, target.Height) - 12));
        var minimum = Math.Min(minimumSize, maxDefault);
        var width = hasSize ? Math.Clamp(savedWidth!.Value, minimum, Math.Max(minimum, target.Width)) : maxDefault;
        var height = hasSize ? Math.Clamp(savedHeight!.Value, minimum, Math.Max(minimum, target.Height)) : maxDefault;

        var left = keepPosition
            ? Math.Clamp(savedLeft!.Value, target.Left, Math.Max(target.Left, target.Right - width))
            : target.Left + Math.Max(0, (target.Width - width) / 2);
        var top = keepPosition
            ? Math.Clamp(savedTop!.Value, target.Top, Math.Max(target.Top, target.Bottom - height))
            : target.Top + Math.Max(0, (target.Height - height) / 2);

        return new(left, top, width, height);
    }
}
