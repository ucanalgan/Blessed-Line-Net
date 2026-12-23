using System.Windows;

namespace BlessedLine.Desktop.Island;

/// <summary>
/// The shape of the island: a pill joined by a liquid neck to the drop that grows into the panel.
/// The motion (a drop that lengthens first and fills out a beat later, a small swell before it goes home)
/// follows SiriGlass by haplollc, MIT License, https://github.com/haplollc/SiriGlass
/// </summary>
internal sealed class IslandShape
{
    internal const double Top = 8, PillHeight = 36, PanelWidth = 380, PanelRadius = 42;
    private const double SeedWidth = 16, SeedHeight = 13;

    private Spring _drip = new(2.3, 0.8), _length = new(1.95, 0.72), _fill = new(1.7, 0.7);
    private Spring _content = new(2.4, 1), _hover = new(3, 0.62), _pill = new(2.6, 0.78, 150), _height = new(2.4, 0.86, 400);
    private double _sinceOpen;

    internal bool IsOpen { get; private set; }
    /// <summary>How far the panel has filled out: 0 is the resting pill, 1 the whole panel.</summary>
    internal double Fill => _fill.Value;
    internal double Content => Math.Clamp(_content.Value, 0, 1);
    internal double PanelHeight { get => _height.Target; set { _height.Target = value; if (!IsOpen) _height.Snap(); } }
    internal double PillWidth
    {
        get => _pill.Target;
        // Inside the open panel nobody sees the pill, so it takes its new size without moving anything.
        set { _pill.Target = value; if (IsOpen && _fill.Value > 0.9) _pill.Snap(); }
    }
    internal bool Hover { set => _hover.Target = value ? 1 : 0; }
    internal bool Moving => !_drip.Settled(0.0015) || !_length.Settled(0.0015) || !_fill.Settled(0.0015) ||
        !_content.Settled(0.004) || !_hover.Settled(0.02) || !_pill.Settled(0.2) || !_height.Settled(0.2) || IsOpen && _sinceOpen < 0.2;

    internal void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        _sinceOpen = 0;
        (_drip.Frequency, _drip.Damping) = (2.6, 0.82);
        (_length.Frequency, _length.Damping) = (2.3, 0.76);
        (_fill.Frequency, _fill.Damping) = (2.4, 0.74);
        _content.Frequency = 3;
        _drip.Target = 1;
    }

    internal void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _drip.Target = _length.Target = _fill.Target = _content.Target = 0;
        _drip.Frequency = _length.Frequency = 3.2;
        _fill.Frequency = 3;
        _drip.Damping = _length.Damping = _fill.Damping = 0.94;
        _content.Frequency = 6;
        // The small swell before it is pulled home.
        _length.Velocity += 0.7;
        _fill.Velocity += 0.9;
    }

    internal void Step(double seconds)
    {
        if (IsOpen)
        {
            _sinceOpen += seconds;
            if (_sinceOpen >= 0.02) _length.Target = 1;
            if (_sinceOpen >= 0.05) _fill.Target = 1;
            if (_sinceOpen >= 0.09) _content.Target = 1;
        }
        _drip.Step(seconds); _length.Step(seconds); _fill.Step(seconds); _content.Step(seconds);
        _hover.Step(seconds); _pill.Step(seconds); _height.Step(seconds);
    }

    /// <summary>For Windows with animations turned off.</summary>
    internal void Finish()
    {
        if (IsOpen) (_sinceOpen, _length.Target, _fill.Target, _content.Target) = (1, 1, 1, 1);
        _drip.Snap(); _length.Snap(); _fill.Snap(); _content.Snap(); _hover.Snap(); _pill.Snap(); _height.Snap();
    }

    internal Rect Pill(double middle)
    {
        var width = Math.Max(PillHeight, _pill.Value) + _hover.Value * 6;
        return new(middle - width / 2, Top, width, PillHeight + _hover.Value * 3);
    }

    internal Rect Body(double middle)
    {
        var pill = Pill(middle);
        var halfWidth = Mix(SeedWidth, PanelWidth / 2, Math.Max(0, _fill.Value));
        var halfHeight = Mix(SeedHeight, _height.Value / 2, Math.Max(0, _length.Value));
        var foot = pill.Top + pill.Height / 2 + 3;
        var y = Mix(foot, Top + _height.Value / 2, Math.Max(0, _drip.Value));
        // It hangs from the island, so an overshoot goes downwards and never above the top edge.
        var top = Math.Max(Top, y - halfHeight);
        return new(middle - halfWidth, top, halfWidth * 2, Math.Max(1, y + halfHeight - top));
    }

    internal double Drip => _drip.Value;
    /// <summary>Gooey while the drop still hangs from the pill, gone once the panel has swallowed it.</summary>
    internal double Neck => 40 * (1 - Ease(Math.Clamp((_fill.Value - 0.55) / 0.35, 0, 1))) * Math.Clamp(_drip.Value * 4, 0, 1);
    internal double Radius(Rect body) => Math.Min(Math.Min(body.Width, body.Height) / 2, Mix(SeedHeight * 3, PanelRadius, Math.Clamp(_fill.Value, 0, 1)));

    internal static double Ease(double t) => t * t * (3 - 2 * t);
    internal static double Mix(double from, double to, double t) => from + (to - from) * t;
}
