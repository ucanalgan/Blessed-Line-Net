using BlessedLine.Core;
using System.ComponentModel;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace BlessedLine.Desktop;

public partial class MainWindow
{
    private AppDetailsWindow? _appDetails;
    private WifiInfoWindow? _wifiInfo;
    private InsightsWindow? _insights;
    private readonly LatencyProbe _latency = new();
    private bool _pingPending, _quickPolicyPending;
    private string _sortProperty = nameof(ApplicationRow.Name);
    private ListSortDirection _sortDirection = ListSortDirection.Ascending;

    private void SetupAppControls()
    {
        UsageColors.IsChecked = _settings.ColorizeUsage;
        _policies.Changed += RefreshPolicyRows;
        _policies.Failed += ReportPolicyError;
        foreach (var path in _settings.FavoriteApps.Concat(_settings.AppRules.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Take(2048))
        {
            if (!ApplicationPolicy.IsControllable(path)) continue;
            AddAppRow(path);
        }
        SortApps();
        GroupApps();
        UpdateAppRows(_policies.TakeTrayTotals(), 0);
    }

    private void ReportPolicyError(string message) => Feedback.Text = message;

    private ApplicationRow AddAppRow(string? path, bool service = false)
    {
        var row = new ApplicationRow(path, _fallbackIcon, service);
        SyncRow(row);
        _byApplication.Add(path ?? UnknownApplication, row);
        _rows.Add(row);
        return row;
    }

    private void SyncRow(ApplicationRow row) =>
        row.Sync(row.Path is not null && _settings.FavoriteApps.Contains(row.Path, StringComparer.OrdinalIgnoreCase),
            _settings.ColorizeUsage, _policies.Find(row.Path));

    private void RefreshPolicyRows()
    {
        foreach (var row in _rows) SyncRow(row);
        if (RuleFilterCheck.IsChecked == true) ApplyAppFilter();
    }

    private void SortApps()
    {
        if (CollectionViewSource.GetDefaultView(_rows) is not ListCollectionView view) return;
        using (view.DeferRefresh())
        {
            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new SortDescription(nameof(ApplicationRow.Favorite), ListSortDirection.Descending));
            view.SortDescriptions.Add(new SortDescription(_sortProperty, _sortDirection));
            if (_sortProperty != nameof(ApplicationRow.Name))
                view.SortDescriptions.Add(new SortDescription(nameof(ApplicationRow.Name), ListSortDirection.Ascending));
        }
    }

    private void FilterApps(object sender, TextChangedEventArgs e) => ApplyAppFilter();

    private void RuleFilterChanged(object sender, RoutedEventArgs e) => ApplyAppFilter();

    private void ApplyAppFilter()
    {
        var query = AppSearch.Text.Trim();
        var onlyRestricted = RuleFilterCheck.IsChecked == true;
        AppSearchHint.Visibility = AppSearch.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (CollectionViewSource.GetDefaultView(_rows) is not ListCollectionView view) return;
        if (query.Length == 0 && !onlyRestricted) { view.Filter = null; return; }
        view.Filter = item => item is ApplicationRow row
            && (!onlyRestricted || row.HasControls)
            && (query.Length == 0 || row.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase));
    }

    private void GroupApps()
    {
        if (CollectionViewSource.GetDefaultView(_rows) is not ListCollectionView view) return;
        using (view.DeferRefresh())
        {
            view.GroupDescriptions.Clear();
            if (_settings.GroupApplications) view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ApplicationRow.GroupName)));
        }
    }

    private void OpenInsights(object sender, RoutedEventArgs e)
    {
        if (_insights is not null) { _insights.Activate(); return; }
        var window = new InsightsWindow(_usage, _settings, Save, GroupApps) { Owner = this };
        _insights = window;
        window.Closed += (_, _) => _insights = null;
        window.Show();
    }

    private void SortApplicationColumn(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        if (string.IsNullOrWhiteSpace(e.Column.SortMemberPath)) return;
        _sortProperty = e.Column.SortMemberPath;
        _sortDirection = e.Column.SortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending : ListSortDirection.Ascending;
        foreach (var column in Applications.Columns) column.SortDirection = null;
        e.Column.SortDirection = _sortDirection;
        SortApps();
    }

    private void ToggleFavorite(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not ApplicationRow { Path: { } path } row || !row.CanControl) return;
        if (row.Favorite)
            _settings.FavoriteApps.RemoveAll(value => value.Equals(path, StringComparison.OrdinalIgnoreCase));
        else
            _settings.FavoriteApps.Add(path);
        SyncRow(row);
        SortApps();
        Save();
    }

    private void UsageColorsChanged(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.ColorizeUsage = UsageColors.IsChecked == true;
        RefreshPolicyRows();
        Save();
    }

    private void OpenRowDetails(object sender, MouseButtonEventArgs e)
    {
        for (var child = e.OriginalSource as Visual; child is not null; child = VisualTreeHelper.GetParent(child) as Visual)
        {
            if (child is Button) return;
            if (child is DataGridRow) break;
        }
        if (((FrameworkElement)sender).DataContext is ApplicationRow row) ShowApplication(row);
    }

    private void OpenRowMenuDetails(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is ApplicationRow row) ShowApplication(row);
    }

    private void AppListKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.OriginalSource is not Button && Applications.SelectedItem is ApplicationRow row)
        {
            e.Handled = true;
            ShowApplication(row);
        }
    }

    private void WindowKeyDown(object sender, KeyEventArgs e)
    {
        if (!_ready) return;
        if (_mini)
        {
            if (e.Key != (_details ? Key.Up : Key.Down) || QuotaPopup.IsOpen) return;
            ToggleDetails(this, e);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (!_details)
            {
                _details = true;
                ApplyLayout();
                UpdateDetailsStatus();
                _ = DiscoverAsync();
            }
            AppSearch.Focus();
            AppSearch.SelectAll();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            if (SettingsPopup.IsOpen || QuotaPopup.IsOpen)
            {
                SettingsPopup.IsOpen = QuotaPopup.IsOpen = false;
                e.Handled = true;
                return;
            }
            if (!string.IsNullOrEmpty(AppSearch.Text))
            {
                AppSearch.Clear();
                e.Handled = true;
                return;
            }
            if (RuleFilterCheck.IsChecked == true)
            {
                RuleFilterCheck.IsChecked = false;
                e.Handled = true;
                return;
            }
            if (AppSearch.IsKeyboardFocusWithin && _details)
            {
                Applications.Focus();
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Down && AppSearch.IsKeyboardFocusWithin && _details && Applications.Items.Count > 0)
        {
            if (Applications.SelectedIndex < 0) Applications.SelectedIndex = 0;
            Applications.Focus();
            e.Handled = true;
        }
    }

    private void ShowApplication(ApplicationRow row)
    {
        if (_appDetails?.Row == row)
        {
            _appDetails.Activate();
            return;
        }
        _appDetails?.Close();
        var detail = new AppDetailsWindow(row, _policies, _settings) { Owner = this };
        detail.Closed += (_, _) => _appDetails = null;
        _appDetails = detail;
        detail.Show();
    }

    private async void QuickAppPolicy(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not ApplicationRow { Path: { } path, CanControl: true } || _quickPolicyPending)
            return;
        e.Handled = true;
        await ShowPolicyResultAsync(() => _policies.ToggleAsync(path));
    }

    private async void ClearAllPolicies(object sender, RoutedEventArgs e)
    {
        if (_quickPolicyPending) return;
        await ShowPolicyResultAsync(_policies.ClearAllAsync);
    }

    private async Task ShowPolicyResultAsync(Func<Task<PolicyResult>> action)
    {
        _quickPolicyPending = true;
        ClearPoliciesButton.IsEnabled = false;
        Feedback.Text = T("PolicyPending");
        try { Feedback.Text = AppPolicyController.Describe(await action()); }
        finally
        {
            _quickPolicyPending = false;
            ClearPoliciesButton.IsEnabled = true;
        }
    }

    private async void UpdatePing()
    {
        if (_quit || _pingPending || !IsVisible || _adapter is null) return;
        _pingPending = true;
        var generation = _usage.Generation;
        var host = _settings.PingHost;
        var (down, up) = (_usage.DownloadRate, _usage.UploadRate);
        LatencyProbe.Reading? reading = null;
        try
        {
            var gateway = _adapter.Interface.GetIPProperties().GatewayAddresses.Select(entry => entry.Address)
                .FirstOrDefault(address => !address.Equals(System.Net.IPAddress.Any) && !address.Equals(System.Net.IPAddress.IPv6Any));
            reading = await _latency.MeasureAsync(System.Net.IPAddress.TryParse(host, out var custom) ? custom : null, gateway, generation);
        }
        catch (NetworkInformationException ex) { System.Diagnostics.Debug.WriteLine(ex); }
        finally { _pingPending = false; }

        // The network or target may have changed while the answer was on its way.
        if (reading is null || _quit || _usage.Generation != generation || _settings.PingHost != host) return;
        _usage.Pings.Add(new(DateTimeOffset.Now, reading.Milliseconds, down, up));
        PingValue.Text = PingHistory.Current(_usage.Pings.Read()) is long ms ? $"{ms:N0} ms" : "—";
        _usage.PingDetail = T("PingDetail", reading.Target, reading.Tcp ? "TCP 443" : "ICMP",
            reading.Gateway is long local ? $"{local:N0} ms" : "—");
        PingPanel.ToolTip = MiniPing.ToolTip = T("PingTarget") + "\n" + _usage.PingDetail;
    }

    private void OpenWifiInfo(object sender, RoutedEventArgs e)
    {
        if (_wifiInfo is not null)
        {
            _wifiInfo.Activate();
            return;
        }
        var info = new WifiInfoWindow(_adapter?.Id, _settings) { Owner = this };
        info.Closed += (_, _) => _wifiInfo = null;
        _wifiInfo = info;
        info.Show();
    }
}
