using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Shell;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

public partial class MainWindow : Window
{
    private const long QuotaStep = 100_000_000;
    private const string UnknownApplication = "<unknown>";
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly ObservableCollection<ApplicationRow> _rows = new();
    private readonly Dictionary<string, ApplicationRow> _byApplication = new(StringComparer.OrdinalIgnoreCase);
    private readonly ObservableCollection<Counter> _counters = new();
    private readonly SettingsStore _store;
    private readonly AdapterMeter _meter;
    private readonly QuotaNotifications _notifications;
    private readonly string? _startupError;
    private readonly ImageSource _fallbackIcon;
    private readonly TrayMenu _tray;
    private readonly TrafficMeasurement _measurement;
    private readonly WifiControl _wifi;
    private readonly AppPolicyController _policies;
    private readonly UsageMonitor _usage;
    private int _networkChanged;
    private bool _syncingCounters;
    private bool _syncingWifi;
    private bool _quit, _discoveryPending, _sessionEnding;
    private string _measureStatus = "ConnectionsOnly";
    private string _discoveryStatus = "";
    private readonly HashSet<string> _connected = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _updated = new(StringComparer.OrdinalIgnoreCase);
    private static readonly SolidColorBrush AvailableBrush = new(Color.FromRgb(62, 146, 64));
    private static readonly SolidColorBrush FullBrush = new(Color.FromRgb(193, 55, 45));
    private bool _isAdmin => _measurement.Elevated;
    private readonly WindowStateData _settings;
    private AdapterChoice? _adapter => _meter.Selected;
    private WifiQuota? _wifiQuota { get => _settings.ArmedWifi; set => _settings.ArmedWifi = value; }
    private bool _ready, _refreshing, _mini, _details, _pendingSave, _applyingLayout;
    private int _ticks;
    private double _mainLeft = double.NaN, _mainTop = double.NaN;
    private double _mainWidth = double.NaN, _mainHeight = double.NaN;
    private const double MainDefaultSize = 550;
    private const double MainMinimumSize = 420;
    private double _quotaFraction;
    private TimeSpan? _lastAppSample;
    private TimeSpan _lastSave;
    private Counter? Current => (Counter?)Counters.SelectedItem;

    internal MainWindow(WindowStateData settings, SettingsStore store, AdapterMeter meter, TrayMenu tray,
        QuotaNotifications notifications, TrafficMeasurement measurement, WifiControl wifi, AppPolicyController policies, UsageMonitor usage, bool mini, string? startupError)
    {
        _settings = settings;
        _store = store;
        _meter = meter;
        _tray = tray;
        _notifications = notifications;
        _measurement = measurement;
        _wifi = wifi;
        _policies = policies;
        _usage = usage;
        _mini = mini;
        _startupError = startupError;
        _mainLeft = settings.MainWindowLeft ?? double.NaN;
        _mainTop = settings.MainWindowTop ?? double.NaN;
        _mainWidth = settings.MainWindowWidth ?? double.NaN;
        _mainHeight = settings.MainWindowHeight ?? double.NaN;
        using var fallback = ApplicationIcon.Stock(2);
        _fallbackIcon = ApplicationIcon.Image(fallback);
        InitializeComponent();
        System.Windows.Application.Current.SessionEnding += (_, _) => _sessionEnding = true;
        StateChanged += (_, _) =>
        {
            if (_ready && WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
                ShowPanel(true);
            }
        };
        Applications.ItemsSource = _rows;
        BusyItems.ItemsSource = _busyRows;
        Counters.ItemsSource = _counters;
        SizeChanged += (_, _) =>
        {
            // Remember the size the user chose for the main window so restarts and mini/tray round trips keep it.
            if (_ready && !_applyingLayout && !_mini && IsVisible && WindowState == WindowState.Normal)
            {
                _mainWidth = Width;
                _mainHeight = Height;
                _pendingSave = true;
            }
        };
        LocationChanged += (_, _) =>
        {
            if (_ready && !_applyingLayout && !_mini && IsVisible && WindowState == WindowState.Normal)
            {
                _mainLeft = Left;
                _mainTop = Top;
                _pendingSave = true;
            }
        };
        _timer.Tick += (_, _) => Sample();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_ready) return;
        if (_startupError is not null) Feedback.Text = T(_startupError);
        LanguageList.ItemsSource = TextCatalog.Languages;
        LanguageList.SelectedValue = TextCatalog.GetLanguage(_settings.Language).Code;
        ApplyLanguage();
        foreach (var counter in _settings.SavedCounters!)
            _counters.Add(counter);
        Counters.SelectedItem = _counters.FirstOrDefault(item => item.Id == _settings.Counter?.Id) ?? _counters.FirstOrDefault();
        PinDetails.IsChecked = _settings.MainDetails;
        InitializePresentation();
        StartupCheck.IsChecked = _settings.StartWithWindows;
        AutoMeasureCheck.IsChecked = _settings.AutoMeasureApplications;
        QuietStartCheck.IsChecked = QuietHelper.Enabled;
        UpdateCheck.IsChecked = _settings.CheckUpdates;

        (_settings.Theme == "Win7" ? AeroThemeOption : XpThemeOption).IsChecked = true;
        SetTheme();
        _details = !_mini && _settings.MainDetails || Environment.GetCommandLineArgs().Contains("--handoff");
        SetupAppControls();
        _ready = true;
        _usage.ProfileChanged += SyncNetworkCounters;
        NetworkChange.NetworkAddressChanged += NetworkChanged;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += DisplaySettingsChanged;
        ApplyLayout(repositionMain: !_mini);
        CheckCounterPeriods();
        SetCounterFields();
        RefreshAdapters();
        UpdatePing();
        UpdateDetailsStatus();
        _timer.Start();
        if (_details) _ = DiscoverAsync();
        if (_isAdmin && Environment.GetCommandLineArgs().Contains("--arm-wifi"))
            Dispatcher.BeginInvoke(() => BlockCheck.IsChecked = true);
        if (_isAdmin && Environment.GetCommandLineArgs().Contains("--restore-wifi"))
            RestoreConnection();
    }

    private void RefreshAdapters()
    {
        try
        {
            var list = AdapterChoice.Connected();
            var pin = _settings.WifiRecovery is not null || _wifiQuota is not null;
            var selected = AdapterMeter.Preferred(list, pin ? _settings.AdapterId : _adapter?.Id ?? _settings.AdapterId, pin);

            var current = Adapters.ItemsSource as IReadOnlyList<AdapterChoice>;
            if (current is null || !current.Select(item => (item.Id, item.Label)).SequenceEqual(list.Select(item => (item.Id, item.Label))) ||
                ((AdapterChoice?)Adapters.SelectedItem)?.Id != selected?.Id)
            {
                _refreshing = true;
                try
                {
                    Adapters.ItemsSource = list;
                    Adapters.SelectedItem = selected;
                }
                finally { _refreshing = false; }
            }

            if (_adapter?.Id != selected?.Id)
                ChangeAdapter(selected);
            else
                _meter.Select(selected);

            _usage.RefreshNetwork(selected);
            if (selected is not null)
                _settings.AdapterId = selected.Id;
            else
                NetworkStatus.Text = _settings.WifiRecovery is null ? T("NoNetwork") : T("WifiOff");
        }
        catch (NetworkInformationException ex)
        {
            _meter.Reset();
            NetworkStatus.Text = T("ReadNetworkError");
            Debug.WriteLine(ex);
        }
    }

    private void NetworkChanged(object? sender, EventArgs args)
    {
        if (Interlocked.Exchange(ref _networkChanged, 1) != 0) return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_quit) _timer.Interval = TimeSpan.FromSeconds(1);
        }));
    }

    private void SyncNetworkCounters()
    {
        _syncingCounters = true;
        foreach (var counter in _settings.SavedCounters!)
            if (!_counters.Contains(counter)) _counters.Add(counter);
        Counters.SelectedItem = _settings.Counter;
        _syncingCounters = false;
        _pendingSave = true;
        SetCounterFields();
        UpdateNetworkPresentation();
    }

    private void AdapterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _refreshing)
            return;
        ClearArming();
        ChangeAdapter(Adapters.SelectedItem as AdapterChoice);
        _usage.RefreshNetwork(_adapter);
        Save();
    }

    private void ChangeAdapter(AdapterChoice? adapter)
    {
        _meter.Select(adapter);
        _settings.AdapterId = adapter?.Id ?? _settings.AdapterId;
        NetworkStatus.Text = adapter is null ? T("NoNetwork") : T("AdapterPreparing", adapter.Label);
        DownloadRate.Text = UploadRate.Text = PingValue.Text = "—";
    }

    private void Sample()
    {
        CheckCounterPeriods();
        if (++_ticks % 5 == 0 || Interlocked.Exchange(ref _networkChanged, 0) != 0 || _adapter is null)
            RefreshAdapters();
        if (_settings.WifiRecovery is null && _adapter is { } adapter)
            SampleAdapter(adapter);

        if (_ticks % 3 == 0 && IsVisible)
        {
            UpdatePing();
            if (_details) _ = DiscoverAsync();
        }

        var visible = IsVisible;
        var reading = visible ? _measurement.Drain() : _policies.MeasureInTray();
        _usage.RecordApps(reading, _settings.AutoMeasureApplications || _policies.HasByteBudgets);
        _usage.Flush(force: false);
        _timer.Interval = TimeSpan.FromSeconds(IsVisible || _usage.NearQuota ? 1 : _usage.DownloadRate + _usage.UploadRate > 5000 ? 3 : 6);
        if (!visible) _lastAppSample = null;
        if (visible && reading is { } measurement)
        {
            var elapsed = _lastAppSample is { } last ? (_clock.Elapsed - last).TotalSeconds : 0;
            _lastAppSample = _clock.Elapsed;
            _policies.Observe(measurement.Traffic);
            UpdateAppRows(measurement.Traffic, elapsed > 0 && elapsed < 10 ? elapsed : 0);
            _appDetails?.Sample();
            _measureStatus = measurement.Status;
        }
        UpdateDetailsStatus();
        UpdateMiniTraffic();
        _tray.UpdateBadge(_usage.DisplayState(Current), _settings.TrayStatus);
        _tray.Update(DownloadRate.Text, UploadRate.Text, QuotaHint.Text);
        if (_pendingSave && _clock.Elapsed - _lastSave >= TimeSpan.FromSeconds(5))
            Save();
    }

    private void SampleAdapter(AdapterChoice adapter)
    {
        try
        {
            if (_meter.Read() is not { } sample)
            {
                DownloadRate.Text = UploadRate.Text = "—";
                NetworkStatus.Text = T("AdapterPreparing", _usage.DisplayName ?? adapter.Label);
                _usage.Discontinuity();
                UpdateQuotaPresentation(Current);
                return;
            }

            _usage.RecordNetwork(sample);
            NetworkStatus.Text = T("AdapterMeasuring", _usage.DisplayName ?? adapter.Label);
            DownloadRate.Text = TextCatalog.Bytes((long)(sample.Received / sample.Elapsed.TotalSeconds)) + T("PerSecond");
            UploadRate.Text = TextCatalog.Bytes((long)(sample.Sent / sample.Elapsed.TotalSeconds)) + T("PerSecond");

            foreach (var counter in _counters.Where(_usage.Covers))
            {
                var previous = counter.UsedBytes;
                var notification = counter.Add(sample.Received, sample.Sent);
                _wifi.CheckLimit(counter, previous);
                if (notification is null)
                {
                    if (EarlyQuotaWarning.Check(counter, _settings, _tray) is not { } forecast) continue;
                    Feedback.Text = forecast;
                    Save();
                    continue;
                }

                Feedback.Text = _notifications.Notify(counter, notification.Value);
                Save();
            }

            _pendingSave |= sample.Received > 0 || sample.Sent > 0;
            UpdateQuota();
        }
        catch (Exception ex) when (ex is NetworkInformationException or OverflowException)
        {
            _meter.Reset();
            _usage.Discontinuity();
            UpdateQuotaPresentation(Current);
            NetworkStatus.Text = T("MeasurementInterrupted");
            DownloadRate.Text = UploadRate.Text = "—";
            Debug.WriteLine(ex);
        }
    }

    private void UpdateAppRows(AppTraffic[] batch, double seconds)
    {
        _updated.Clear();
        foreach (var item in batch)
        {
            var key = item.Path ?? UnknownApplication;
            if (!_byApplication.TryGetValue(key, out var row))
            {
                if (_rows.Count >= 2048 && key != UnknownApplication)
                    continue;
                row = AddAppRow(item.Path, item.Service);
            }
            row.Update(item, seconds);
            _updated.Add(key);
        }

        foreach (var (key, row) in _byApplication)
            if (!_updated.Contains(key))
                row.Update(null, seconds);
        SampleBusyApps(batch, seconds);
    }

    private async Task DiscoverAsync()
    {
        if (_discoveryPending || _quit) return;
        _discoveryPending = true;
        try
        {
            var found = await Task.Run(ConnectedApps.Read);
            if (_quit) return;
            _connected.Clear();
            foreach (var app in found)
            {
                _connected.Add(app.Path);
                if (!_byApplication.TryGetValue(app.Path, out var row))
                {
                    if (_rows.Count >= 2048) continue;
                    row = AddAppRow(app.Path);
                }
                row.MarkUserOwned();
                row.SetAppId(app.AppId);
            }
            foreach (var row in _rows.Where(row => row.Total == 0 && !row.Favorite && !row.HasControls && row.Path is not null && !_connected.Contains(row.Path)).ToArray())
            {
                _rows.Remove(row);
                _byApplication.Remove(row.Path!);
            }
            _discoveryStatus = "";
        }
        catch (Exception ex) when (ex is Win32Exception or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            _discoveryStatus = "ReadConnectionsError";
            Debug.WriteLine(ex);
        }
        finally
        {
            _discoveryPending = false;
            if (!_quit) UpdateDetailsStatus();
        }
    }

    private void Authorize(object sender, RoutedEventArgs e)
    {
        _measurement.Start();
        UpdateDetailsStatus();
    }

    private void OfferElevation(string action)
    {
        if (MessageBox.Show(this, T("ElevateWifi"),
            "BlessedLine", MessageBoxButton.OKCancel, MessageBoxImage.Information) != MessageBoxResult.OK) return;
        Save();
        try
        {
            var executable = Environment.ProcessPath ?? throw new InvalidOperationException();
            using var process = Process.Start(new ProcessStartInfo(executable, $"--handoff {action}") { UseShellExecute = true, Verb = "runas" });
            if (process is not null) Quit();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            Feedback.Text = T("ElevationDenied");
        }
    }

    private bool Save()
    {
        _settings.Counter = Current;
        _settings.SavedCounters = _counters.ToList();
        _settings.MainWindowLeft = double.IsFinite(_mainLeft) ? _mainLeft : null;
        _settings.MainWindowTop = double.IsFinite(_mainTop) ? _mainTop : null;
        _settings.MainWindowWidth = double.IsFinite(_mainWidth) ? _mainWidth : null;
        _settings.MainWindowHeight = double.IsFinite(_mainHeight) ? _mainHeight : null;
        _lastSave = _clock.Elapsed;
        try
        {
            _store.Save(_settings);
            _pendingSave = false;
            return true;
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            _pendingSave = true;
            Feedback.Text = T("SaveError");
            Debug.WriteLine(ex);
            return false;
        }
    }

    internal void Quit()
    {
        _quit = true;
        Close();
    }

    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_ready && !_quit && !_sessionEnding && !Dispatcher.HasShutdownStarted)
        {
            e.Cancel = true;
            SettingsPopup.IsOpen = QuotaPopup.IsOpen = false;
            if (_pendingSave) Save();
            Hide();
            if (_wifiQuota is null) _timer.Interval = TrayMonitor.Interval;
            _tray.Notify(T("TrayHidden"));
            return;
        }
        _quit = true;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= DisplaySettingsChanged;
        NetworkChange.NetworkAddressChanged -= NetworkChanged;
        _usage.ProfileChanged -= SyncNetworkCounters;
        _timer.Stop();
        _policies.Changed -= RefreshPolicyRows;
        _policies.Failed -= ReportPolicyError;
        if (_ready) _wifi.Restore(reconnect: false);
        if (_ready) Save();
    }
}
