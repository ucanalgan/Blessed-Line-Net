using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

public partial class MainWindow
{
    private void CounterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _syncingCounters) return;
        SetCounterFields();
        Save();
    }

    private void SetCounterFields()
    {
        if (Current is not { } counter) { UpdateQuota(); return; }
        WarningInput.Text = (counter.WarningBeforeBytes / 1_000_000m).ToString("0.######", TextCatalog.Culture);
        LimitInput.Text = counter.LimitBytes is long limit
            ? (limit / 1_000_000m).ToString("0.######", TextCatalog.Culture)
            : "";
        PeriodList.SelectedIndex = (int)counter.Period;
        ResetDayInput.Text = Math.Clamp(counter.ResetDay, 1, 31).ToString(TextCatalog.Culture);
        ResetDayPanel.Visibility = counter.Period == QuotaPeriod.Monthly ? Visibility.Visible : Visibility.Collapsed;
        ShowWifiHint();
        UpdateQuota();
    }

    private void PeriodSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ResetDayPanel is null) return;
        ResetDayPanel.Visibility = PeriodList.SelectedIndex == (int)QuotaPeriod.Monthly ? Visibility.Visible : Visibility.Collapsed;
    }

    private void CheckCounterPeriods()
    {
        var now = DateTimeOffset.Now;
        var advanced = false;
        foreach (var counter in _counters)
        {
            if (!counter.AdvancePeriod(now)) continue;
            advanced = true;
            if (_settings.WifiRecovery?.Counter == counter.Id) RestoreWifi();
        }
        if (!advanced) return;
        UpdateQuota();
        Save();
    }

    private void UpdateQuota()
    {
        var current = Current;
        EmptyCounterPanel.Visibility = current is null ? Visibility.Visible : Visibility.Collapsed;
        QuotaPanel.Visibility = current is null ? Visibility.Collapsed : Visibility.Visible;
        ManageCountersButton.Visibility = _counters.Count != 0 ? Visibility.Visible : Visibility.Collapsed;
        if (current is not { } counter)
        {
            QuotaHint.Text = T("NoLimit");
            UpdateQuotaPresentation(null);
            return;
        }
        _quotaFraction = QuotaProgress.Fraction(counter.UsedBytes, counter.LimitBytes);
        QuotaText.Text = counter.LimitBytes is long limit
            ? T("TotalUsage") + $" · {TextCatalog.Bytes(counter.UsedBytes)} / {TextCatalog.Bytes(limit)}"
            : T("TotalUsage") + $" · {TextCatalog.Bytes(counter.UsedBytes)}";
        QuotaPercent.Text = counter.LimitBytes is null ? "" : _quotaFraction.ToString("P0", TextCatalog.Culture);
        QuotaHint.Text = _settings.WifiRecovery is not null && !_mini ? T("WifiOff")
            : counter.State == CounterState.Paused ? T("CounterPaused")
            : counter.LimitBytes is null ? T("NoLimit")
            : counter.UsedBytes >= counter.LimitBytes ? T("LimitReached")
            : T("QuotaLeft", TextCatalog.Bytes(counter.LimitBytes.Value - counter.UsedBytes));
        if (_mini && counter.LimitBytes is long total)
            QuotaHint.Text = T("QuotaLeftOf", TextCatalog.Bytes(total), TextCatalog.Bytes(Math.Max(0, total - counter.UsedBytes)));
        if (!_mini && counter.Direction != TrafficDirection.Both)
            QuotaHint.Text += counter.Direction == TrafficDirection.Download ? T("DownloadSuffix") : T("UploadSuffix");
        if (!_mini && counter.Period != QuotaPeriod.Manual)
            QuotaHint.Text += counter.Period == QuotaPeriod.Daily ? T("DailySuffix") : T("MonthlySuffix");
        PauseButton.Content = counter.State == CounterState.Paused ? T("Resume") : T("Pause");
        ExtendButton.IsEnabled = counter.LimitBytes.HasValue;
        LowerButton.IsEnabled = counter.LimitBytes > QuotaStep;
        TrackFill.Background = _quotaFraction >= 1 ? FullBrush : AvailableBrush;
        QuotaPercent.Foreground = _quotaFraction >= 1 ? FullBrush : (Brush)FindResource("Accent");
        EditQuotaButton.Content = counter.LimitBytes.HasValue ? T("EditQuotaEllipsis") : T("SetQuota");
        RestoreButton.Visibility = _settings.WifiRecovery is not null ? Visibility.Visible : Visibility.Collapsed;
        _syncingWifi = true;
        BlockCheck.IsChecked = _wifiQuota?.Counter == counter.Id;
        _syncingWifi = false;
        Adapters.IsEnabled = _settings.WifiRecovery is null;
        UpdateMarker();
        UpdateQuotaPresentation(counter);
    }

    private void TrackResized(object sender, SizeChangedEventArgs e) => UpdateMarker();

    private void UpdateMarker()
    {
        TrackFill.Width = Track.ActualWidth * _quotaFraction;
    }

    private void NewCounter(object sender, RoutedEventArgs e)
    {
        var name = new TextBox { Text = T("CounterNumber", _counters.Count + 1), MaxLength = 40, Margin = new Thickness(0, 7, 0, 9) };
        var direction = new ComboBox { Margin = new Thickness(0, 4, 0, 9) };
        direction.ItemsSource = new[] { T("TotalTraffic"), T("DownloadOnly"), T("UploadOnly") };
        direction.SelectedIndex = 0;
        var add = new Button { Content = T("Start"), IsDefault = true };
        var panel = new StackPanel { Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock { Text = T("CounterName") });
        panel.Children.Add(name);
        panel.Children.Add(new TextBlock { Text = T("TrafficToMeasure") });
        panel.Children.Add(direction);
        panel.Children.Add(add);
        var dialog = new Window
        {
            Owner = this, Title = T("NewCounter"), Content = panel, Width = 280, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            FontFamily = FontFamily, Background = Background, FlowDirection = FlowDirection, Language = Language
        };
        add.Click += (_, _) => dialog.DialogResult = true;
        dialog.Loaded += (_, _) => { name.SelectAll(); name.Focus(); };
        if (dialog.ShowDialog() != true) return;

        var selectedName = string.IsNullOrWhiteSpace(name.Text) ? T("NewCounter") : name.Text.Trim();
        var selectedDirection = direction.SelectedIndex switch
        {
            1 => TrafficDirection.Download,
            2 => TrafficDirection.Upload,
            _ => TrafficDirection.Both
        };
        var counter = _usage.AddCounter(selectedName, selectedDirection);
        _counters.Add(counter);
        Counters.SelectedItem = counter;
    }

    private void DeleteCounter(object sender, RoutedEventArgs e)
    {
        if (Current is not { } counter) return;
        QuotaPopup.IsOpen = false;
        if (MessageBox.Show(this, T("DeleteCounter", counter.Name), "BlessedLine", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes ||
            (_settings.WifiRecovery?.Counter == counter.Id && !RestoreWifi())) return;
        _syncingCounters = true;
        _counters.Remove(counter);
        Counters.SelectedItem = _counters.FirstOrDefault(_usage.Covers);
        _syncingCounters = false;
        if (_wifiQuota?.Counter == counter.Id) ClearArming();
        SetCounterFields();
        Save();
    }

    private void PauseCounter(object sender, RoutedEventArgs e)
    {
        if (Current is not { } counter) return;
        counter.State = counter.State == CounterState.Paused ? CounterState.Running : CounterState.Paused;
        UpdateQuota();
        Save();
    }

    private void ResetCounter(object sender, RoutedEventArgs e)
    {
        if (Current is not { } counter) return;
        if (MessageBox.Show(this, T("ResetCounter", counter.Name), "BlessedLine", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes ||
            (_settings.WifiRecovery?.Counter == counter.Id && !RestoreWifi())) return;
        counter.Reset();
        UpdateQuota();
        Save();
    }

    private void SetLimit(object sender, RoutedEventArgs e)
    {
        if (Current is not { } counter) return;
        try
        {
            long? limit = string.IsNullOrWhiteSpace(LimitInput.Text) ? null : Units.ParseMegabytes(LimitInput.Text, TextCatalog.Culture);
            var warning = string.IsNullOrWhiteSpace(WarningInput.Text)
                ? 0 : Units.ParseMegabytes(WarningInput.Text, TextCatalog.Culture, allowZero: true);
            var period = PeriodList.SelectedIndex switch
            {
                1 => QuotaPeriod.Daily,
                2 => QuotaPeriod.Monthly,
                _ => QuotaPeriod.Manual
            };
            var resetDay = counter.ResetDay;
            if (period == QuotaPeriod.Monthly)
            {
                if (!int.TryParse(ResetDayInput.Text.Trim(), System.Globalization.NumberStyles.Integer, TextCatalog.Culture, out resetDay)
                    || resetDay < 1 || resetDay > 31)
                {
                    Feedback.Text = T("InvalidResetDay");
                    return;
                }
            }
            if (_settings.WifiRecovery?.Counter == counter.Id &&
                (limit is null || counter.UsedBytes < limit) && !RestoreWifi()) return;
            if (limit is null && _wifiQuota?.Counter == counter.Id) ClearArming();
            if (counter.LimitBytes != limit)
            {
                counter.LimitDelivered = false;
                counter.WarningDelivered = false;
            }
            else if (counter.WarningBeforeBytes != warning)
                counter.WarningDelivered = false;
            counter.LimitBytes = limit;
            counter.WarningBeforeBytes = warning;
            counter.SetPeriod(period, resetDay, DateTimeOffset.Now);
            UpdateQuota();
            if (!Save()) return;
            _notifications.PlayConfirmation();
            Feedback.Text = limit.HasValue ? T("LimitUpdated") : T("LimitRemoved");
            NotifyCurrentThreshold();
            UpdateQuota();
        }
        catch (Exception ex) when (ex is FormatException or OverflowException)
        {
            Feedback.Text = T("InvalidLimit");
        }
    }

    private void ExtendLimit(object sender, RoutedEventArgs e)
    {
        if (Current is not { } counter) return;
        try
        {
            if (counter.LimitBytes is not long currentLimit) return;
            var extended = checked(currentLimit + QuotaStep);
            if (extended <= counter.UsedBytes && _settings.WifiRecovery?.Counter == counter.Id)
            {
                Feedback.Text = T("QuotaNeedsLargerExtension");
                return;
            }
            if (counter.UsedBytes < extended && _settings.WifiRecovery?.Counter == counter.Id && !RestoreWifi()) return;
            counter.Extend(QuotaStep);
            SetCounterFields();
            if (Save()) _notifications.PlayConfirmation();
        }
        catch (OverflowException) { Feedback.Text = T("LimitOverflow"); }
    }

    private void LowerLimit(object sender, RoutedEventArgs e)
    {
        if (Current is not { } counter) return;
        if (counter.LimitBytes is not long limit || limit <= QuotaStep) return;
        counter.LimitBytes = limit - QuotaStep;
        counter.LimitDelivered = false;
        counter.WarningDelivered = false;
        SetCounterFields();
        if (!Save()) return;
        _notifications.PlayConfirmation();
        NotifyCurrentThreshold();
        UpdateQuota();
    }

    private void NotifyCurrentThreshold()
    {
        if (Current is not { } counter) return;
        if (counter.EvaluateThreshold() is not { } notification) return;
        Feedback.Text = _notifications.Notify(counter, notification);
        Save();
    }

    private void ArmBlock(object sender, RoutedEventArgs e)
    {
        if (!_ready || _syncingWifi || Current is not { } counter) return;
        if (_settings.WifiRecovery is not null) { RefuseArming(T("WifiOff")); return; }
        if (!_usage.Covers(counter)) { RefuseArming(T("WifiOtherNetwork")); return; }
        if (counter.LimitBytes is not > 0 ||
            _adapter?.Interface.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 ||
            !Guid.TryParse(_adapter.Id, out var adapter))
        {
            RefuseArming(T("NeedWifiQuota"));
            return;
        }

        var (needsAdmin, error) = WifiControl.CheckAccess(adapter);
        if (error is not null)
        {
            RefuseArming(error);
            if (!needsAdmin || _isAdmin) return;
            QuotaPopup.IsOpen = false;
            OfferElevation("--arm-wifi");
            return;
        }

        _wifiQuota = new(counter.Id, adapter);
        Save();
        ShowWifiHint();
        NotifyCurrentThreshold();
        UpdateQuota();
    }

    // Puts the tick back to the saved state and says why, next to the box the user just clicked.
    private void RefuseArming(string reason)
    {
        _syncingWifi = true;
        BlockCheck.IsChecked = _wifiQuota is not null && _wifiQuota.Counter == Current?.Id;
        _syncingWifi = false;
        Feedback.Text = reason;
        ShowWifiHint(reason);
    }

    private void ShowWifiHint(string? reason = null)
    {
        BlockHint.Text = reason ?? (Current is not { } counter || _wifiQuota?.Counter != counter.Id ? ""
            : counter.UsedBytes >= counter.LimitBytes ? T("WifiArmedFull") : T("WifiArmed"));
        BlockHint.Visibility = BlockHint.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void DisarmBlock(object sender, RoutedEventArgs e)
    {
        if (!_ready || _syncingWifi) return;
        _wifiQuota = null;
        Save();
        ShowWifiHint();
    }

    private void ClearArming()
    {
        _wifiQuota = null;
        BlockCheck.IsChecked = false;
    }

    private bool RestoreWifi()
    {
        var error = _wifi.Restore();
        if (error is null) return true;
        Feedback.Text = error;
        return false;
    }

    private void RestoreConnection(object sender, RoutedEventArgs e) => RestoreConnection();

    internal void RestoreConnection()
    {
        if (_settings.WifiRecovery is null) return;
        if (!RestoreWifi())
        {
            if (!_isAdmin) OfferElevation("--restore-wifi");
            return;
        }
        ShowWifiStatus(T("WifiRestored"));
    }

    internal void ShowWifiStatus(string status)
    {
        Feedback.Text = status;
        if (_settings.WifiRecovery is not null)
        {
            DownloadRate.Text = UploadRate.Text = "—";
            NetworkStatus.Text = T("WifiOff");
        }
        RefreshAdapters();
        UpdateQuota();
    }

    internal void RefreshQuotaAfterAction(Counter counter)
    {
        if (ReferenceEquals(Current, counter)) SetCounterFields();
        else UpdateQuota();
    }


    private void EditQuota(object sender, RoutedEventArgs e)
    {
        QuotaPopup.PlacementTarget = (UIElement)sender;
        if (Current is null && _counters.Count > 0) Counters.SelectedItem = _counters[0];
        ShowWifiHint();
        QuotaPopup.IsOpen = !QuotaPopup.IsOpen;
    }

    /// <summary>The island has no editor of its own; this opens the one here once the window has settled.</summary>
    internal void ShowQuotaEditor() => Dispatcher.BeginInvoke(() =>
    {
        if (IsVisible && !QuotaPopup.IsOpen && QuotaPanel.IsVisible) EditQuota(EditQuotaButton, new());
    }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
}
