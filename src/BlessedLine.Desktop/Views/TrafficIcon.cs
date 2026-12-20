using System.Windows;
using System.Windows.Media;

namespace BlessedLine.Desktop;

/// <summary>Arrow going into or coming out of a disk drive, in the style of Windows XP icons. Gray while idle.</summary>
internal static class TrafficIcon
{
    private static readonly Dictionary<(bool Upload, bool Active, bool HighContrast), ImageSource> Cache = new();

    internal static ImageSource Get(bool upload, bool active)
    {
        var key = (upload, active, SystemParameters.HighContrast);
        if (!Cache.TryGetValue(key, out var image)) Cache[key] = image = Draw(upload, active, key.HighContrast);
        return image;
    }

    private static DrawingImage Draw(bool upload, bool active, bool contrast)
    {
        Brush arrow = contrast ? (active ? SystemColors.HighlightBrush : SystemColors.GrayTextBrush)
            : !active ? Shade("#D6D6CE", "#9A9A90")
            : upload ? Shade("#C3F0A0", "#5DBB3A", "#2C8420") : Shade("#A9D2FA", "#4A90DC", "#1E5CAE");
        Brush edge = contrast ? SystemColors.WindowTextBrush : Solid(!active ? "#85867A" : upload ? "#1F5E16" : "#163F7A");
        Brush body = contrast ? SystemColors.WindowBrush : Shade("#F7F7F2", "#A9A99C");
        Brush rim = contrast ? SystemColors.WindowTextBrush : Solid(active ? "#55584C" : "#85867A");
        Brush light = contrast ? edge : Solid(!active ? "#85867A" : upload ? "#4FC02E" : "#2E8BE6");

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            // The transparent square keeps both directions the same size.
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 20, 20));
            dc.DrawGeometry(body, Line(rim), Geometry.Parse("M 2,12.5 L 4.5,9.5 H 15.5 L 18,12.5 V 17.5 H 2 Z"));
            dc.DrawLine(Line(rim), new Point(2, 12.8), new Point(18, 12.8));
            dc.DrawEllipse(light, null, new Point(15.4, 15.3), 1.1, 1.1);
            dc.DrawGeometry(arrow, Line(edge), Geometry.Parse(upload
                ? "M 8,11 H 12 V 6 H 15 L 10,1 5,6 H 8 Z" : "M 8,1 H 12 V 6 H 15 L 10,11.2 5,6 H 8 Z"));
        }
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static Pen Line(Brush brush) => new(brush, 1) { LineJoin = PenLineJoin.Round };
    private static SolidColorBrush Solid(string color) => new((Color)ColorConverter.ConvertFromString(color));

    private static LinearGradientBrush Shade(params string[] colors)
    {
        var stops = new GradientStopCollection(colors.Select((color, index) =>
            new GradientStop((Color)ColorConverter.ConvertFromString(color), (double)index / (colors.Length - 1))));
        return new(stops, 90);
    }
}
