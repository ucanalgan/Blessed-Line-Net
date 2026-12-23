using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

public partial class MainWindow
{
    private void AppViewportChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportWidthChange == 0 || e.ViewportWidth <= 0) return;

        // The viewport is measured after layout and excludes the vertical scrollbar.
        // Use its available space directly so WPF cannot shrink the numeric columns
        // while calculating the star-sized name column on the first layout pass.
        foreach (var column in new[] { AppColumn1, AppColumn2, AppColumn3, AppColumn4 })
            column.Width = new DataGridLength(64);
        AppColumn5.Width = new DataGridLength(29);
        AppColumn0.Width = new DataGridLength(Math.Max(AppColumn0.MinWidth, e.ViewportWidth - 4 * 64 - 29));
    }

    private void ToggleDetails(object sender, RoutedEventArgs e)
    {
        _details = !_details;
        ApplyLayout();
        UpdateDetailsStatus();
        if (_details) _ = DiscoverAsync();
    }

    private void UpdateDetailsStatus()
    {
        UpdateBusyPanel();
        var canStart = _measurement.CanStart;
        AuthorizeButton.Visibility = _details && canStart ? Visibility.Visible : Visibility.Collapsed;
        DetailStatus.Text = _details ? TextCatalog.Status(_discoveryStatus.Length > 0 ? _discoveryStatus : _measureStatus) : "";
        EmptyApps.Visibility = _details && _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyApps.Text = T("AwaitingConnections");
    }

    private void ToggleMini(object sender, RoutedEventArgs e) => ShowPanel(!_mini);

    /// <summary>Shows the island in place of the small bar.</summary>
    internal Action? ShowIsland { get; init; }

    /// <summary>Leaves the screen while the counters go on.</summary>
    internal void StepAside()
    {
        SettingsPopup.IsOpen = QuotaPopup.IsOpen = false;
        if (_pendingSave) Save();
        Hide();
    }

    /// <summary>Takes up the pace that whoever shows the numbers needs.</summary>
    internal void Pace() => _timer.Interval = IsVisible || _usage.Brisk ? TimeSpan.FromSeconds(1) : TrayMonitor.Interval;

    internal void ShowPanel(bool mini)
    {
        if (mini && _settings.MiniStyle == "Island" && ShowIsland is not null)
        {
            ShowIsland();
            return;
        }
        if (!_mini && mini)
        {
            _mainLeft = Left;
            _mainTop = Top;
            _mainWidth = Width;
            _mainHeight = Height;
        }
        var restore = _mini && !mini;
        SettingsPopup.IsOpen = QuotaPopup.IsOpen = false;
        _mini = mini;
        _timer.Interval = TimeSpan.FromSeconds(1);
        // The mini panel always opens as a small bar; its arrow shows the active downloads.
        _details = !mini && _settings.MainDetails;
        if (!IsVisible) ClearBusyApps();
        ApplyLayout(repositionMain: restore);
        Show();
        UpdateAppRows(_policies.TakeTrayTotals(), 0);
        Activate();
        UpdateDetailsStatus();
        if (_details) _ = DiscoverAsync();
    }

    private void DisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (!_quit && _ready) ApplyLayout(repositionMain: !_mini);
        });
    }

    private (List<WorkArea> Monitors, int PrimaryIndex) GetMonitors()
    {
        var source = PresentationSource.FromVisual(this);
        var fromPixels = source?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        var screens = System.Windows.Forms.Screen.AllScreens;
        var monitors = new List<WorkArea>(screens.Length);
        var primaryIndex = 0;
        for (var i = 0; i < screens.Length; i++)
        {
            var area = screens[i].WorkingArea;
            var topLeft = fromPixels.Transform(new Point(area.Left, area.Top));
            var bottomRight = fromPixels.Transform(new Point(area.Right, area.Bottom));
            monitors.Add(new(topLeft.X, topLeft.Y, bottomRight.X - topLeft.X, bottomRight.Y - topLeft.Y));
            if (screens[i].Primary) primaryIndex = i;
        }
        return (monitors, primaryIndex);
    }

    private void ApplyLayout(bool repositionMain = false)
    {
        var screen = System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle);
        var source = PresentationSource.FromVisual(this);
        var fromPixels = source?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        var area = screen.WorkingArea;
        var work = new Rect(fromPixels.Transform(new Point(area.Left, area.Top)), fromPixels.Transform(new Point(area.Right, area.Bottom)));
        var (monitors, primaryIndex) = GetMonitors();
        UpdateBusyPanel();
        Topmost = _mini;
        ShowInTaskbar = !_mini;
        var mainSize = Math.Min(MainDefaultSize, Math.Min(work.Width, work.Height) - 12);
        // The main window can be resized from its sides and bottom (the top edge stays free for the caption buttons); the mini bar keeps its fixed size.
        ResizeMode = _mini ? ResizeMode.NoResize : ResizeMode.CanResize;
        if (WindowChrome.GetWindowChrome(this) is { } chrome) chrome.ResizeBorderThickness = _mini ? new Thickness(0) : new Thickness(5, 0, 5, 5);
        _applyingLayout = true;
        try
        {
            if (_mini)
            {
                MinWidth = MinHeight = 0;
                // Details only extend the bar downwards; its width and place stay the same.
                Width = 336;
                Height = MiniHeight + (_details ? MiniBusyHeight : 0);
                Left = work.Right - Width - 8;
                Top = work.Top + 8;
            }
            else
            {
                var bounds = WindowPlacement.ResolveMain(
                    double.IsFinite(_mainLeft) ? _mainLeft : null,
                    double.IsFinite(_mainTop) ? _mainTop : null,
                    double.IsFinite(_mainWidth) ? _mainWidth : null,
                    double.IsFinite(_mainHeight) ? _mainHeight : null,
                    MainDefaultSize, MainMinimumSize, monitors, primaryIndex);
                // Work out the target size first: raising MinWidth/MinHeight resizes the window at once,
                // and SizeChanged would otherwise store that intermediate size as the user's choice.
                var minimum = Math.Min(MainMinimumSize, mainSize);
                MinWidth = MinHeight = minimum;
                Width = bounds.Width;
                Height = bounds.Height;
                if (repositionMain)
                {
                    Left = bounds.Left;
                    Top = bounds.Top;
                }
            }
        }
        finally { _applyingLayout = false; }
        NetworkPanel.Visibility = RatesPanel.Visibility = EditQuotaButton.Visibility = _mini ? Visibility.Collapsed : Visibility.Visible;
        MiniRates.Visibility = _mini ? Visibility.Visible : Visibility.Collapsed;
        AppsPanel.Visibility = _mini ? Visibility.Collapsed : Visibility.Visible;
        Feedback.Visibility = _mini ? Visibility.Collapsed : Visibility.Visible;
        Applications.Visibility = _details ? Visibility.Visible : Visibility.Collapsed;
        AppSearchPanel.Visibility = _details && !_mini ? Visibility.Visible : Visibility.Collapsed;
        QuotaText.Visibility = _mini ? Visibility.Collapsed : Visibility.Visible;
        QuotaPercent.Visibility = _mini ? Visibility.Collapsed : Visibility.Visible;
        DetailsLabel.Text = _details ? T("HideDetails") : T("ShowDetails");
        MiniChevron.Data = _details ? ChevronUp : ChevronDown;
        MiniExpandButton.ToolTip = DetailsLabel.Text;
        System.Windows.Automation.AutomationProperties.SetName(MiniExpandButton, DetailsLabel.Text);
        MiniButton.Content = _mini ? "□" : "–";
        MiniButton.ToolTip = _mini ? T("OpenMain") : T("MinimizeToMini");
        MiniQuotaButton.Visibility = _mini ? Visibility.Visible : Visibility.Collapsed;
        UpdateQuota();
        UpdateNetworkPresentation();
        UpdateMiniTraffic();
    }

    private void LanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || LanguageList.SelectedValue is not string code) return;
        _settings.Language = code;
        ApplyLanguage();
        _miniTrafficMask = -1;
        RefreshPalettes();
        SetCounterFields();
        _tray.Localize();
        foreach (var row in _rows) row.RefreshText();
        RefreshAdapters();
        ApplyLayout();
        UpdateDetailsStatus();
        Feedback.Text = "";
        Save();
    }

    private void ApplyLanguage()
    {
        TextCatalog.Select(_settings.Language);
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(TextCatalog.Culture.IetfLanguageTag);
        FlowDirection = TextCatalog.Culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var dictionary = TextCatalog.WindowResources();
        if (Resources.MergedDictionaries.Count == 1)
            Resources.MergedDictionaries.Add(dictionary);
        else
            Resources.MergedDictionaries[1] = dictionary;
        AppColumn0.Header = T("Application");
        AppColumn1.Header = T("DownRate");
        AppColumn2.Header = T("UpRate");
        AppColumn3.Header = T("DownTotal");
        AppColumn4.Header = T("UpTotal");
        var periodIndex = Math.Max(0, PeriodList.SelectedIndex);
        PeriodList.ItemsSource = new[] { T("PeriodManual"), T("PeriodDaily"), T("PeriodMonthly") };
        PeriodList.SelectedIndex = Math.Min(periodIndex, 2);
    }

    private static string T(string key, params object[] args) => TextCatalog.Format(key, args);

    private void ThemeChanged(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.Theme = sender == AeroThemeOption ? "Win7" : "XP";
        RefreshPalettes();
        SetTheme();
        UpdateQuota();
        Save();
    }

    private void MiniStyleChanged(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.MiniStyle = sender == IslandMiniOption ? "Island" : "Classic";
        Save();
    }

    private void SetTheme()
    {
        Resources.MergedDictionaries[0] = ThemeResources.Create(_settings);
        if (_appDetails is not null) _appDetails.Resources.MergedDictionaries[0] = ThemeResources.Create(_settings);
        if (_wifiInfo is not null) _wifiInfo.Resources.MergedDictionaries[0] = ThemeResources.Create(_settings);
        if (_insights is not null) _insights.Resources.MergedDictionaries[0] = ThemeResources.Create(_settings);
        _notifications.RefreshTheme();
    }

    private void OpenSettings(object sender, RoutedEventArgs e) => SettingsPopup.IsOpen = !SettingsPopup.IsOpen;
    private void RememberDetails(object sender, RoutedEventArgs e)
    {
        _settings.MainDetails = PinDetails.IsChecked == true;
        _details = _settings.MainDetails;
        ApplyLayout();
        UpdateDetailsStatus();
        Save();
    }

    private void AutoMeasureChanged(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.AutoMeasureApplications = AutoMeasureCheck.IsChecked == true;
        if (_settings.AutoMeasureApplications) _measurement.Start();
        else if (!_policies.HasByteBudgets)
        {
            _measurement.Stop();
            _measureStatus = "ConnectionsOnly";
            _lastAppSample = null;
        }
        UpdateDetailsStatus();
        Save();
    }

    private async void QuietStartChanged(object sender, RoutedEventArgs e)
    {
        var enable = QuietStartCheck.IsChecked == true;
        // Also skips the change made below when the box returns to the real state.
        if (!_ready || enable == QuietHelper.Enabled) return;
        QuietStartCheck.IsEnabled = false;
        Feedback.Text = T("AwaitingPermission");
        var done = await Task.Run(() => QuietHelper.Elevate(enable ? QuietHelper.InstallArgument : QuietHelper.RemoveArgument));
        QuietStartCheck.IsChecked = QuietHelper.Enabled;
        QuietStartCheck.IsEnabled = true;
        Feedback.Text = T(!done ? "QuietStartFailed" : enable ? "QuietStartOn" : "QuietStartOff");
    }

    private void StartupChanged(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        var enabled = StartupCheck.IsChecked == true;
        if (enabled == _settings.StartWithWindows) return;
        if (!WindowsStartup.SetEnabled(enabled))
        {
            StartupCheck.IsChecked = _settings.StartWithWindows;
            Feedback.Text = T("StartupWriteError");
            return;
        }
        _settings.StartWithWindows = enabled;
        Save();
    }

}
