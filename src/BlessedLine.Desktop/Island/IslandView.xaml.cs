using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BlessedLine.Desktop.Island;

internal sealed record IslandApp(string Name, string Amount, ImageSource? Icon);

internal enum IslandMood { Calm, Warning, Full }

/// <summary>What the island shows while it rests.</summary>
[Flags]
internal enum CompactView { Quota = 1, Speed = 2, Both = 3 }

internal sealed record IslandReading(long? Down, long? Up, long Used, long? Limit, IslandMood Mood, string Network, bool WifiCut);

public partial class IslandView : UserControl
{
    /// <summary>Resting, the window covers little more than the pill; only the open panel needs the whole height.</summary>
    private const double RestHeight = 60, OpenHeight = 560;
    private static readonly Brush[] MoodBrushes =
    [
        Gradient(Color.FromRgb(56, 169, 255), Color.FromRgb(140, 110, 255)),
        Gradient(Color.FromRgb(255, 196, 84), Color.FromRgb(255, 132, 67)),
        Gradient(Color.FromRgb(255, 98, 98), Color.FromRgb(255, 45, 110))
    ];
    private readonly FrameworkElement[] _rows;
    private readonly IslandGlass.Line[] _lines;
    private IslandGlass _glass = null!;
    private RenderTargetBitmap? _page;
    private int[]? _words;
    private double _scale;
    private readonly TranslateTransform _rowPlace = new(), _moreSlide = new();
    private double _restText, _allText, _restWidth, _allWidth;
    private bool _hover, _wordsOld = true, _limited, _details = true, _sorted;
    private CompactView _compact = CompactView.Quota;
    private IslandReading? _shown;
    private readonly bool _rightToLeft = TextCatalog.Culture.TextInfo.IsRightToLeft;

    internal IslandShape Shape { get; } = new();
    internal IslandBackdrop? Backdrop { get; set; }

    public IslandView()
    {
        InitializeComponent();
        _rows = Panel.Children.Cast<FrameworkElement>().ToArray();
        _lines = new IslandGlass.Line[_rows.Length];
        CompactRow.RenderTransform = _rowPlace;
        CompactMore.RenderTransform = _moreSlide;
        // The glass itself never turns round, only what is written on it.
        if (_rightToLeft) CompactRow.FlowDirection = PanelClip.FlowDirection = FlowDirection.RightToLeft;
        DownLabel.Text = T("Download");
        UpLabel.Text = T("Upload");
        AppsTitle.Text = T("InsightsHour");
        FoldButton.ToolTip = T("HideDetails");
        AutomationProperties.SetName(FoldButton, T("HideDetails"));
        QuotaButton.ToolTip = T("EditQuota");
        AutomationProperties.SetName(QuotaButton, T("EditQuota"));
        PingText.Text = "";
        Show(new(null, null, 0, null, IslandMood.Calm, "", false));
        ShowApps([]);
        Fit(1);
    }

    /// <summary>Matches the glass to the dots of the screen it is on.</summary>
    internal void Fit(double scale)
    {
        if (_scale == scale) return;
        _scale = scale;
        (_page, _words, _wordsOld) = (null, null, true);
        Pour();
    }

    /// <summary>Makes room for the panel. Only the foot moves, so the pill stays where it is on the screen.</summary>
    internal void Unfold()
    {
        PanelHost.Visibility = Visibility.Visible;
        if (Height != OpenHeight) { Height = OpenHeight; Pour(); }
        Shape.Open();
    }

    private void Pour()
    {
        _glass = new(Width, Height, _scale);
        Glass.Source = _glass.Picture;
    }

    /// <summary>The whole panel in dots of the screen, whether or not it is open.</summary>
    internal (int Width, int Height) Dots => (_glass.PixelWidth, (int)Math.Round(OpenHeight * _scale));

    internal CompactView Compactness
    {
        get => _compact;
        set { _compact = value; SortPill(); }
    }

    /// <summary>Whether the pointer brings out what the chosen view leaves out.</summary>
    internal bool Details
    {
        get => _details;
        set { _details = value; SortPill(); }
    }

    internal void Show(IslandReading reading)
    {
        if (reading == _shown) return;
        _shown = reading;
        var mood = MoodBrushes[(int)reading.Mood];

        MainButton.Content = T(reading.WifiCut ? "RestoreWifi" : "OpenMain");
        CompactDown.Text = "↓ " + Rate(reading.Down);
        CompactUp.Text = "↑ " + Rate(reading.Up);
        DownText.Text = Rate(reading.Down);
        UpText.Text = Rate(reading.Up);
        NetworkName.Text = reading.Network;

        var share = reading.Limit is > 0 and var limit ? (double)reading.Used / limit : 0;
        var limited = reading.Limit is > 0;
        CompactFill.Background = mood;
        CompactFill.Width = CompactBar.Width * Math.Clamp(share, 0.1, 1);
        CompactShare.Text = share.ToString("P0", TextCatalog.Culture);
        QuotaFill.Width = 332 * Math.Clamp(share, 0, 1);
        QuotaFill.Background = mood;
        QuotaPercent.Text = reading.Limit is > 0 ? share.ToString("P0", TextCatalog.Culture) : "";
        QuotaLine.Text = reading.Limit is > 0 and var total
            ? $"{T("TotalUsage")} · {TextCatalog.Bytes(reading.Used)} / {TextCatalog.Bytes(total)}" : T("NoLimit");

        var full = reading.Limit is > 0 && reading.Used >= reading.Limit;
        var left = reading.Limit is > 0 and var most && !full ? most - reading.Used : reading.Used;
        var amount = TextCatalog.Bytes(left).Split(' ');
        HeroNumber.Text = amount[0];
        HeroUnit.Text = " " + amount[^1];
        HeroNote.Text = "  " + (full ? T("LimitReached") : reading.Limit is > 0 ? T("QuotaLeft", "").Trim() : "");
        HeroNote.Foreground = full ? mood : (Brush)FindResource("Quiet");
        _wordsOld = true;
        if (limited != _limited || !_sorted) { _limited = limited; SortPill(); }
        else FitPill();
    }

    internal void ShowPing(long? milliseconds)
    {
        PingText.Text = milliseconds is { } time ? $"Ping {time} ms" : "Ping —";
        _wordsOld = true;
    }

    internal void ShowApps(IReadOnlyList<IslandApp> apps)
    {
        Apps.ItemsSource = apps;
        AppSection.Visibility = apps.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        MeasureAgain(Panel, 332);
        _wordsOld = true;
        Shape.PanelHeight = Panel.DesiredSize.Height - Panel.Margin.Top;
    }

    internal bool Hovering
    {
        get => _hover;
        set
        {
            if (_hover == value) return;
            _hover = value;
            Shape.Hover = value;
            FitPill();
        }
    }

    // The chosen parts stay; the others wait behind them until the pointer comes.
    private void SortPill()
    {
        _sorted = true;
        _restWidth = _allWidth = 0;
        CompactRest.Children.Clear();
        CompactMore.Children.Clear();
        var quota = _limited && _compact.HasFlag(CompactView.Quota);
        var speed = !_limited || _compact.HasFlag(CompactView.Speed);
        Put(CompactQuota, quota, _limited);
        Put(CompactDown, speed, true);
        Put(CompactUp, speed && !quota, true);
        FitPill();

        void Put(FrameworkElement part, bool rest, bool available)
        {
            part.Margin = new(rest && CompactRest.Children.Count == 0 ? 0 : 14, 0, 0, 0);
            if (rest) CompactRest.Children.Add(part);
            else if (_details && available) CompactMore.Children.Add(part);
        }
    }

    private void FitPill()
    {
        MeasureAgain(CompactRow, double.PositiveInfinity);
        _restText = CompactRest.DesiredSize.Width;
        _allText = _restText + CompactMore.DesiredSize.Width;
        Fit(ref _restWidth, _restText);
        Fit(ref _allWidth, _allText);
        Shape.PillWidth = _hover ? _allWidth : _restWidth;
        // Resting, no frame follows that would move the words to where their new width belongs.
        PlacePill();

        // Grows as soon as the text needs it, shrinks only when clearly too wide, so it does not twitch with every number.
        static void Fit(ref double width, double text)
        {
            var wanted = Math.Ceiling((text + 28) / 12) * 12;
            if (wanted > width || wanted < width - 30) width = wanted;
        }
    }

    /// <summary>The words follow the glass: they are placed from its real edge, come out as it widens and are cut off by it.</summary>
    private void PlacePill()
    {
        Compact.Opacity = Math.Clamp(1 - Shape.Drip * 6, 0, 1);
        if (Compact.Opacity == 0) return;
        var pill = Shape.Pill(Width / 2);
        var wide = _allWidth > _restWidth + 1 ? Math.Clamp((Shape.Pill(0).Width - _restWidth) / (_allWidth - _restWidth), 0, 1) : 0;
        var text = IslandShape.Mix(_restText, _allText, wide);
        var margin = Math.Max(14, (pill.Width - text) / 2);
        _rowPlace.X = _rightToLeft ? pill.Right - margin - CompactRow.DesiredSize.Width : pill.Left + margin;
        _rowPlace.Y = pill.Top + (pill.Height - IslandShape.PillHeight) / 2;
        CompactMore.Opacity = IslandShape.Ease(Math.Clamp((wide - 0.3) / 0.65, 0, 1));
        _moreSlide.X = (1 - wide) * -18;
        pill.Inflate(-2, -2);
        Compact.Clip = new RectangleGeometry(pill, pill.Height / 2, pill.Height / 2);
    }

    // Changed text only marks itself; a direct Measure would otherwise answer with the old size.
    private static void MeasureAgain(FrameworkElement part, double width)
    {
        Mark(part);
        part.Measure(new(width, double.PositiveInfinity));
        static void Mark(DependencyObject item)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(item); i++) Mark(VisualTreeHelper.GetChild(item, i));
            (item as UIElement)?.InvalidateMeasure();
        }
    }

    /// <summary>Moves everything on by one frame and draws it.</summary>
    internal void Advance(double seconds)
    {
        Shape.Step(seconds);
        Draw();
    }

    internal void Draw()
    {
        PlacePill();
        var content = Shape.Content;
        // Words wait until the glass is nearly as wide as they are.
        var room = IslandShape.Ease(Math.Clamp((Shape.Fill - 0.8) / 0.17, 0, 1));
        if (content * room <= 0.01) { PanelHost.Opacity = 0; _glass.Draw(Shape, Backdrop, null, null); return; }
        if (_wordsOld || _words is null) Photograph();
        PanelHost.Opacity = 0;
        for (var i = 0; i < _rows.Length; i++)
        {
            // Each line follows the one above it.
            var shown = room * IslandShape.Ease(Math.Clamp((content * (1 + 0.08 * _rows.Length) - i * 0.08) / 1, 0, 1));
            _lines[i] = _lines[i] with { Shown = (int)(256 * shown), Shift = (int)Math.Round((1 - shown) * -14 * _scale) };
        }
        _glass.Draw(Shape, Backdrop, _words, _lines);
    }

    /// <summary>Called when nothing moves any more: the real controls take the place of their picture.</summary>
    internal void Rest()
    {
        Shape.Finish();
        if (!Shape.IsOpen)
        {
            PanelHost.Visibility = Visibility.Collapsed;
            if (Height != RestHeight) { Height = RestHeight; Pour(); }
        }
        PlacePill();
        _glass.Draw(Shape, Backdrop, null, null);
        PanelHost.Opacity = Shape.IsOpen ? 1 : 0;
        PanelHost.IsEnabled = Shape.IsOpen;
        if (!Shape.IsOpen) (_page, _words) = (null, null);
    }

    /// <summary>The same for the picture of the text.</summary>
    internal void WarmUp()
    {
        if (Shape.IsOpen) return;
        IslandGlass.WarmUp();
        PanelHost.Visibility = Visibility.Visible;
        Photograph();
        PanelHost.Visibility = Visibility.Collapsed;
        (_page, _words, _wordsOld) = (null, null, true);
    }

    // The text as one picture, so moving it costs nothing but copying dots.
    private void Photograph()
    {
        _wordsOld = false;
        PanelClip.UpdateLayout();
        var (width, height) = Dots;
        _page ??= new RenderTargetBitmap(width, height, 96 * _scale, 96 * _scale, PixelFormats.Pbgra32);
        _page.Clear();
        _page.Render(PanelClip);
        _words ??= new int[width * height];
        _page.CopyPixels(_words, width * 4, 0);
        for (var i = 0; i < _rows.Length; i++)
        {
            var top = _rows[i].TranslatePoint(new(), PanelClip).Y * _scale;
            _lines[i] = new((int)Math.Floor(top) - 1, (int)Math.Ceiling(top + _rows[i].ActualHeight * _scale) + 1, 0, 0);
        }
    }

    private static string Rate(long? rate) => rate is { } bytes ? TextCatalog.Bytes(bytes) + T("PerSecond") : "—";
    private static string T(string key, params object[] args) => TextCatalog.Format(key, args);

    private static Brush Gradient(Color from, Color to)
    {
        var brush = new LinearGradientBrush(from, to, 0);
        brush.Freeze();
        return brush;
    }
}
