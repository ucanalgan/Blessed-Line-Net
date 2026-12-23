using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace BlessedLine.Desktop.Island;

/// <summary>Rests at the top edge of the screen, out of the way of the caption buttons, and pours open into a panel.</summary>
internal sealed class IslandWindow : Window
{
    private readonly IslandSource _source;
    private readonly IslandView _view = new();
    private readonly IslandPreferences _choices = IslandPreferences.Load();
    private readonly DispatcherTimer _behind = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly DispatcherTimer _hover = new() { Interval = TimeSpan.FromMilliseconds(90) };
    private readonly DispatcherTimer _sample = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private Spring _left = new(2.2, 0.72);
    private TimeSpan _last;
    private bool _animating, _pressed, _dragging, _refreshing;
    private Point _grip;
    private double _dragLeft, _dragSpeed;
    private int _place, _ticks, _rested;
    private IslandBackdrop? _spare;
    private bool _looking;

    /// <summary>Seconds since the previous frame and seconds spent preparing this one; only the measuring run listens.</summary>
    internal event Action<double, double>? FrameDrawn;
    /// <summary>Lets the measuring run replace the traffic with a steady one.</summary>
    internal Func<IslandReading, IslandReading> Adjust { get; init; } = reading => reading;

    internal IslandWindow(IslandSource source)
    {
        _source = source;
        Title = "BlessedLine";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        (Width, Height) = (_view.Width, _view.Height);
        Content = _view;
        FlowDirection = TextCatalog.Culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        AutomationProperties.SetName(this, "BlessedLine");

        _place = Math.Clamp(_choices.Place, 0, 2);
        _view.Compactness = _choices.Compact;
        _view.Details = _choices.Details;
        // Passing over it on the way elsewhere should not stir it.
        _hover.Tick += (_, _) => { _hover.Stop(); if (_view.Shape.IsOpen) return; _view.Hovering = true; Animate(); };
        _view.FoldButton.Click += (_, _) => Fold();
        _view.MainButton.Click += (_, _) => { Fold(); OpenMain(); };
        _sample.Tick += (_, _) => Sample();
        _behind.Tick += (_, _) => Look();
        Deactivated += (_, _) => Fold();
        SourceInitialized += (_, _) => HideFromSwitcher();
        Loaded += (_, _) =>
        {
            Place(snap: true);
            Sample();
            _view.Fit(Scale());
            _view.Rest();
            _sample.Start();
            Dispatcher.BeginInvoke(_view.WarmUp, DispatcherPriority.ApplicationIdle);
        };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += ScreenChanged;
        Closed += (_, _) => Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= ScreenChanged;

        var menu = new ContextMenu();
        menu.Items.Add(Item("OpenMain", OpenMain));
        menu.Items.Add(new Separator());
        // Trial texts; they move to the language files if the island stays.
        var turkish = TextCatalog.Culture.TwoLetterISOLanguageName == "tr";
        foreach (var (choice, text) in new[]
        {
            (CompactView.Quota, turkish ? "Kota çubuğunu göster" : "Show the quota bar"),
            (CompactView.Speed, turkish ? "Hızı göster" : "Show the speed"),
            (CompactView.Both, turkish ? "İkisini de göster" : "Show both")
        })
        {
            var item = new MenuItem { Header = text, IsCheckable = true };
            item.Click += (_, _) => { _view.Compactness = _choices.Compact = choice; _choices.Save(); Animate(); };
            menu.Opened += (_, _) => item.IsChecked = _view.Compactness == choice;
            menu.Items.Add(item);
        }
        menu.Items.Add(new Separator());
        var more = new MenuItem { Header = turkish ? "Üzerine gelince tümünü göster" : "Show everything under the pointer", IsCheckable = true };
        more.Click += (_, _) => { _view.Details = _choices.Details = !_choices.Details; _choices.Save(); Animate(); };
        menu.Opened += (_, _) => more.IsChecked = _choices.Details;
        menu.Items.Add(more);
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Exit", Close));
        ContextMenu = menu;
    }

    private static MenuItem Item(string text, Action action)
    {
        var item = new MenuItem { Header = TextCatalog.Format(text) };
        item.Click += (_, _) => action();
        return item;
    }

    internal void Unfold()
    {
        if (_view.Shape.IsOpen) return;
        _hover.Stop();
        _view.Hovering = false;
if (_view.Backdrop is null)
        {
            // Opened without the pointer resting on it first, from the keyboard for example.
            var fresh = NewBackdrop();
            var (left, top) = Corner();
            if (fresh.Capture(left, top, Handle())) _view.Backdrop = fresh;
        }
        else Look();
        _behind.Start();
        _view.Shape.Open();
        _ticks = 0;
        Refresh(apps: true, ping: true);
        Activate();
        Animate();
    }

    internal void Fold()
    {
        if (!_view.Shape.IsOpen) return;
        _view.Shape.Close();
        _behind.Stop();
        Animate();
    }

    private void Sample()
    {
        // Stay out of films, games and presentations.
        var busy = SHQueryUserNotificationState(out var state) == 0 && state is 2 or 3 or 4;
        var show = busy && !_view.Shape.IsOpen ? Visibility.Hidden : Visibility.Visible;
        if (_view.Visibility != show) _view.Visibility = show;
        _view.Show(Adjust(_source.Read()));
        // The pictures of the last opening are a few megabytes; hand them back once it has rested a while.
        if (_view.Shape.IsOpen) _rested = 0;
        else if (++_rested == 4) GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        if (_view.Shape.IsOpen) Refresh(apps: ++_ticks % 15 == 0, ping: _ticks % 4 == 0);
        if (_view.Shape.Moving) Animate();
    }

    private async void Refresh(bool apps, bool ping)
    {
        if (_refreshing || !apps && !ping) return;
        _refreshing = true;
        try
        {
            var list = apps ? _source.TopAppsAsync() : null;
            var answer = ping ? _source.PingAsync() : null;
            if (list is not null)
            {
                _view.ShowApps(await list);
                if (_view.Shape.Moving) Animate();
            }
            if (answer is not null) _view.ShowPing(await answer);
        }
        finally { _refreshing = false; }
    }

    private IslandBackdrop NewBackdrop()
    {
        var (width, height) = _view.Dots;
        return new(width, height);
    }

    /// <summary>Looks behind the glass on another thread and shows it when something there has changed.</summary>
    private async void Look()
    {
        if (_looking) return;
        _looking = true;
        try
        {
            var next = _spare is { } spare && (spare.Width, spare.Height) == _view.Dots ? spare : NewBackdrop();
            var (left, top) = Corner();
            var window = Handle();
            var current = _view.Backdrop;
            var changed = await Task.Run(() => next.Capture(left, top, window) && (current is null || !next.Clear.AsSpan().SequenceEqual(current.Clear)));
            if (!changed || (left, top) != Corner()) { _spare = next; return; }
            (_view.Backdrop, _spare) = (next, current);
            if (!_animating && _view.Shape.IsOpen) _view.Rest();
        }
        finally { _looking = false; }
    }

    // Follows the screen while something moves and stops at rest.
    private void Animate()
    {
        if (!SystemParameters.ClientAreaAnimation) { _view.Rest(); return; }
        if (_animating) return;
        _animating = true;
        _last = _clock.Elapsed;
        CompositionTarget.Rendering += Frame;
    }

    private void Frame(object? sender, EventArgs e)
    {
        var seconds = Elapsed();
        if (seconds <= 0) return;
        var began = _clock.Elapsed;
        _view.Advance(seconds);
        FrameDrawn?.Invoke(seconds, (_clock.Elapsed - began).TotalSeconds);
        if (!_dragging && !_left.Settled(0.2))
        {
            _left.Step(seconds);
            Left = _left.Value;
        }
        if (_view.Shape.Moving || _dragging || !_left.Settled(0.2)) return;
        CompositionTarget.Rendering -= Frame;
        _animating = false;
        if (!_view.Shape.IsOpen && !IsMouseOver) (_view.Backdrop, _spare) = (null, null);
        _view.Rest();
    }

    private double Elapsed()
    {
        var now = _clock.Elapsed;
        var seconds = Math.Min((now - _last).TotalSeconds, 0.05);
        _last = now;
        return seconds;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_pressed)
        {
            // Windows repeats this message whenever something is drawn under the pointer; only the first one counts.
            if (_view.Shape.IsOpen || _view.Hovering || _hover.IsEnabled) return;
            _hover.Start();
            // A click will probably follow; have the background ready by then.
            Look();
            return;
        }
        var at = PointToScreen(e.GetPosition(this)).X / Scale();
        if (!_dragging && Math.Abs(at - _grip.X) < 6) return;
        if (!_dragging) { _dragging = true; Animate(); }
        var target = Math.Clamp(_dragLeft + at - _grip.X, PlaceLeft(0) - 24, PlaceLeft(2) + 24);
        _dragSpeed = _dragSpeed * 0.6 + (target - Left) * 60 * 0.4;
        Left = target;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_pressed) return;
        _hover.Stop();
        if (!_view.Hovering) return;
        _view.Hovering = false;
        Animate();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (_view.Shape.IsOpen) return;
        _pressed = CaptureMouse();
        _grip = new(PointToScreen(e.GetPosition(this)).X / Scale(), 0);
        (_dragLeft, _dragSpeed) = (Left, 0);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!_pressed) return;
        var dragged = _dragging;
        _pressed = _dragging = false;
        ReleaseMouseCapture();
        if (!dragged) { Unfold(); return; }
        // Thrown towards a side, it lands there: left, middle or right.
        var landing = Left + _dragSpeed * 0.18;
        _place = Enumerable.Range(0, 3).MinBy(place => Math.Abs(PlaceLeft(place) - landing));
        _choices.Place = _place;
        _choices.Save();
        _view.Backdrop = null;
        _left = new(2.2, 0.72, Left) { Velocity = _dragSpeed, Target = PlaceLeft(_place) };
        _view.Hovering = false;
        Animate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && _view.Shape.IsOpen) { Fold(); e.Handled = true; }
        else if (e.Key is Key.Enter or Key.Space && !_view.Shape.IsOpen) { Unfold(); e.Handled = true; }
    }

    private void ScreenChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() => Place(snap: true));

    private void Place(bool snap)
    {
        Top = SystemParameters.WorkArea.Top;
        _left.Target = PlaceLeft(_place);
        if (snap) { _left.Snap(); Left = _left.Value; }
    }

    private double PlaceLeft(int place)
    {
        var area = SystemParameters.WorkArea;
        var edge = (Width - IslandShape.PanelWidth) / 2 - 12;
        // On the right it stays clear of the minimize, maximize and close buttons of a full-size window.
        return place switch { 0 => area.Left - edge, 2 => area.Right - Width + edge - 44, _ => area.Left + (area.Width - Width) / 2 };
    }

    private double Scale() => PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1;

    private (int Left, int Top) Corner()
    {
        var scale = Scale();
        return ((int)Math.Round(Left * scale), (int)Math.Round(Top * scale));
    }

    private nint Handle() => new WindowInteropHelper(this).Handle;

    protected override void OnDpiChanged(DpiScale before, DpiScale now)
    {
        base.OnDpiChanged(before, now);
        (_view.Backdrop, _spare) = (null, null);
        _view.Fit(now.DpiScaleX);
        Place(snap: true);
        _view.Rest();
    }

    // Shows the window of the BlessedLine that is already running.
    private static void OpenMain()
    {
        if (EventWaitHandle.TryOpenExisting(@"Local\BlessedLine.Restore", out var signal)) using (signal) signal.Set();
    }

    private void HideFromSwitcher()
    {
        var handle = Handle();
        SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x80); // WS_EX_TOOLWINDOW
    }

    [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(nint window, int index, int value);
}
