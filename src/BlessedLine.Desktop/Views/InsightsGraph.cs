using System.Windows;
using System.Windows.Media;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

internal sealed class InsightsGraph : FrameworkElement
{
    private static readonly Brush Receive = Frozen(39, 108, 163);
    private static readonly Brush Send = Frozen(60, 137, 99);
    private static readonly Brush Missing = Frozen(171, 67, 50);
    private static readonly Pen PingPen = MakePen(Receive);
    private UsagePoint[] _traffic = [];
    private PingSample[] _ping = [];

    internal void ShowUsage(UsagePoint[] traffic) { _traffic = traffic; InvalidateVisual(); }
    internal void ShowPing(PingSample[] samples) { _ping = samples; InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        var bounds = new Rect(RenderSize);
        dc.DrawRectangle(Brushes.White, null, bounds);
        var width = bounds.Width - 8;
        var height = bounds.Height - 8;
        if (width <= 0 || height <= 0) return;

        if (_ping.Length != 0)
        {
            var step = width / Math.Max(1, _ping.Length - 1);
            var max = Math.Max(1, _ping.Max(sample => sample.Milliseconds ?? 0));
            for (var index = 0; index < _ping.Length; index++)
            {
                var x = 4 + step * index;
                if (_ping[index].Milliseconds is not long value)
                {
                    dc.DrawEllipse(Missing, null, new Point(x, height + 4), 2, 2);
                    continue;
                }
                var point = new Point(x, 4 + height * (1 - (double)value / max));
                if (index > 0 && _ping[index - 1].Milliseconds is long previous)
                    dc.DrawLine(PingPen, new Point(x - step, 4 + height * (1 - (double)previous / max)), point);
                else dc.DrawEllipse(Receive, null, point, 2, 2);
            }
            return;
        }
        if (_traffic.Length == 0) return;

        var bar = width / _traffic.Length;
        var largest = Math.Max(1d, _traffic.Max(point => (double)point.Download + point.Upload));
        for (var index = 0; index < _traffic.Length; index++)
        {
            var item = _traffic[index];
            var x = 4 + index * bar;
            var down = item.Download / largest * height;
            var up = item.Upload / largest * height;
            dc.DrawRectangle(Receive, null, new Rect(x, 4 + height - down, bar, down));
            dc.DrawRectangle(Send, null, new Rect(x, 4 + height - down - up, bar, up));
            if ((item.Quality & (UsageQuality.Unavailable | UsageQuality.Discontinuous | UsageQuality.EventsLost)) != 0)
                dc.DrawRectangle(Missing, null, new Rect(x, 4, Math.Max(1, bar), 2));
        }
    }

    private static Brush Frozen(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private static Pen MakePen(Brush brush)
    {
        var pen = new Pen(brush, 1);
        pen.Freeze();
        return pen;
    }
}
