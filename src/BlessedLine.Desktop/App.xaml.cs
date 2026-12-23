using System.Diagnostics;
using System.Windows;
using BlessedLine.Core;
using BlessedLine.Desktop.Island;

namespace BlessedLine.Desktop;

public partial class App : Application
{
    private readonly SettingsStore _store = new();
    private readonly AdapterMeter _meter = new();
    private WindowStateData _settings = new();
    private string? _startupError;
    private Mutex? _instance;
    private bool _ownsInstance;
    private EventWaitHandle? _restore;
    private RegisteredWaitHandle? _listener;
    private TrayMenu? _tray;
    private TrayMonitor? _monitor;
    private QuotaNotifications? _notifications;
    private TrafficMeasurement? _traffic;
    private WifiControl? _wifi;
    private AppPolicyController? _policies;
    private UsageMonitor? _usage;
    private IslandWindow? _island;
    private bool _clearingPolicies;
    private readonly AppUpdater _updater = new();
    private System.Windows.Threading.DispatcherTimer? _updateTimer;

    protected override void OnStartup(StartupEventArgs e)
    {
        var startInTray = e.Args.Contains(WindowsStartup.TrayArgument);
        _instance = new Mutex(false, @"Local\BlessedLine.Desktop");
        try
        {
            var wait = e.Args.Contains("--handoff") ? TimeSpan.FromSeconds(8) : TimeSpan.Zero;
            _ownsInstance = _instance.WaitOne(wait);
        }
        catch (AbandonedMutexException) { _ownsInstance = true; }

        if (!_ownsInstance)
        {
            if (!startInTray) SignalExistingWindow();
            Shutdown();
            return;
        }

        base.OnStartup(e);
        try { _settings = _store.Load(); }
        catch (Exception ex) when (ex is System.IO.IOException or System.Text.Json.JsonException or UnauthorizedAccessException)
        {
            _startupError = "ReadStateError";
            Debug.WriteLine(ex);
        }

        if (_startupError is null && !WindowsStartup.SetEnabled(_settings.StartWithWindows))
            _startupError = "StartupWriteError";

        if (startInTray && !_settings.StartWithWindows)
        {
            Shutdown();
            return;
        }

        TextCatalog.Select(_settings.Language);
        _settings.SavedCounters?.RemoveAll(counter => counter is null);
        var firstCounter = _settings.SavedCounters is null && _settings.Counter is null;
        if (_settings.SavedCounters is null)
            _settings.SavedCounters = [_settings.Counter ?? new Counter
            {
                Name = TextCatalog.Format("TotalCounter"),
                LimitBytes = 1_000_000_000
            }];
        _settings.Counter = _settings.SavedCounters.FirstOrDefault(counter => counter.Id == _settings.Counter?.Id)
            ?? _settings.SavedCounters.FirstOrDefault();
        _settings.NetworkProfiles ??= [];
        if (firstCounter && _startupError is null)
        {
            try { _store.Save(_settings); }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { Debug.WriteLine(ex); }
        }

        _restore = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\BlessedLine.Restore");
        _listener = ThreadPool.RegisterWaitForSingleObject(_restore, (_, _) =>
            Dispatcher.BeginInvoke(() => ShowWindow(mini: false)), null, Timeout.Infinite, false);
        _tray = new TrayMenu(() => ShowWindow(mini: false), () => ShowWindow(mini: true), RestoreWifi, ClearAllPolicies, ExitApplication);
        _traffic = new TrafficMeasurement();
        _settings.FavoriteApps ??= [];
        _settings.AppRules = new(_settings.AppRules ?? [], StringComparer.OrdinalIgnoreCase);
        _policies = new AppPolicyController(_settings, _store, _traffic);
        _policies.Failed += message => _tray.Notify(message);
        _usage = new UsageMonitor(_settings, _meter);
        _usage.NetworkSwitched += NotifyNetworkSwitch;
        _wifi = new WifiControl(_settings, _store, _meter, ReportWifi);
        _notifications = new QuotaNotifications(_settings, _usage, () => _wifi.CanCut, ApplyQuotaAction);
        if (_settings.AutoMeasureApplications || _policies.HasByteBudgets)
            Dispatcher.BeginInvoke(_traffic.Start);
        if (startInTray)
            _monitor = new TrayMonitor(_settings, _store, _meter, _tray, _notifications, _wifi, _policies, _usage);
        else
            ShowWindow(mini: false);
        StartUpdates(e.Args);
    }

    private void StartUpdates(string[] args)
    {
        if (args.Contains(UpdateRestart.UpdatedArgument))
        {
            Dispatcher.BeginInvoke(UpdateRestart.ReportReady, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            _tray!.Notify(TextCatalog.Format("UpdateInstalled", AppUpdater.Version));
        }
        else if (args.Contains(UpdateRestart.FailedArgument)) _tray!.Notify(TextCatalog.Format("UpdateRolledBack"));

        // First look shortly after start, once the connection has settled, then hourly until a day has passed.
        _updateTimer = new() { Interval = TimeSpan.FromMinutes(1) };
        _updateTimer.Tick += async (_, _) =>
        {
            _updateTimer.Interval = TimeSpan.FromHours(1);
            if (!_updater.Busy) UpdateRestart.CleanUp();
            if (!_settings.CheckUpdates || _updater.Busy || _settings.WifiRecovery is not null ||
                DateTimeOffset.Now - _settings.LastUpdateCheck < TimeSpan.FromDays(1)) return;
            try
            {
                var offer = await _updater.CheckAsync();
                _settings.LastUpdateCheck = DateTimeOffset.Now;
                if (offer is not null)
                    _tray?.Notify(TextCatalog.Format("UpdateAvailable", offer.Manifest.Version, TextCatalog.Bytes(offer.Package.Size)));
            }
            catch (Exception ex) when (AppUpdater.IsExpected(ex)) { Debug.WriteLine(ex); }
        };
        _updateTimer.Start();
    }

    private void InstallUpdate(UpdateFile[] files)
    {
        UpdateRestart.Schedule(files);
        ExitApplication();
    }

    private static void SignalExistingWindow()
    {
        try
        {
            if (EventWaitHandle.TryOpenExisting(@"Local\BlessedLine.Restore", out var signal))
            {
                using (signal) signal.Set();
            }
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show(TextCatalog.Format("AlreadyOpen"), "BlessedLine");
        }
    }

    private void ShowWindow(bool mini)
    {
        if (mini && _settings.MiniStyle == "Island")
        {
            ShowIsland();
            return;
        }
        _island?.Close();
        if (MainWindow is MainWindow existing)
        {
            existing.ShowPanel(mini);
            return;
        }

        _monitor?.Dispose();
        _monitor = null;
        var window = new MainWindow(_settings, _store, _meter, _tray!, _notifications!, _traffic!, _wifi!, _policies!, _usage!, mini, _startupError)
            { Updater = _updater, InstallUpdate = InstallUpdate, ShowIsland = ShowIsland };
        MainWindow = window;
        window.Closed += (_, _) => Shutdown();
        window.Show();
    }

    // Works without the main window, so a computer that starts in the notification area never has to build one for it.
    private void ShowIsland()
    {
        (MainWindow as MainWindow)?.StepAside();
        if (_island is not null) return;
        var island = new IslandWindow(_settings, new IslandSource(_settings, _usage!), new()
        {
            OpenMain = () => ShowWindow(mini: false),
            EditQuota = () => { ShowWindow(mini: false); ((MainWindow)MainWindow).ShowQuotaEditor(); },
            RestoreWifi = RestoreWifi,
            Hide = () => { _island?.Close(); _tray!.Notify(TextCatalog.Format("TrayHidden")); },
            Exit = ExitApplication,
            Save = SaveSettings
        });
        // WPF takes the first window for the main one.
        if (MainWindow == island) MainWindow = null;
        island.IsVisibleChanged += (_, _) => Watch(island.IsVisible);
        island.Closed += (_, _) => { _island = null; Watch(false); };
        _island = island;
        island.Show();
    }

    private void Watch(bool watched)
    {
        if (_usage!.Watched == watched) return;
        _usage.Watched = watched;
        _monitor?.Pace();
        (MainWindow as MainWindow)?.Pace();
    }

    private void SaveSettings()
    {
        try { _store.Save(_settings); }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { Debug.WriteLine(ex); }
    }

    private string? ApplyQuotaAction(Counter counter, QuotaAction action, long bytes)
    {
        if (_settings.SavedCounters?.Contains(counter) != true) return null;
        if (action == QuotaAction.WifiOff)
        {
            var error = _wifi!.TurnOff(counter);
            if (error is null) ReportWifi(TextCatalog.Format("WifiOff"));
            return error;
        }

        if (action == QuotaAction.Extend)
        {
            if (counter.LimitBytes is not long limit) return TextCatalog.Format("InvalidLimit");
            if (limit > long.MaxValue - bytes) return TextCatalog.Format("LimitOverflow");
            if (limit + bytes <= counter.UsedBytes) return TextCatalog.Format("QuotaNeedsLargerExtension");
        }

        var restoring = _settings.WifiRecovery?.Counter == counter.Id;
        if (restoring && _wifi!.Restore() is { } restoreError) return restoreError;

        var original = (counter.LimitBytes, counter.LimitDelivered, counter.WarningDelivered);
        if (action == QuotaAction.Extend)
            counter.Extend(bytes);

        try { _store.Save(_settings); }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            (counter.LimitBytes, counter.LimitDelivered, counter.WarningDelivered) = original;
            Debug.WriteLine(ex);
            return TextCatalog.Format("SaveError");
        }

        if (restoring) ReportWifi(TextCatalog.Format("WifiRestored"));
        if (action == QuotaAction.Extend) _notifications!.PlayConfirmation();
        if (MainWindow is MainWindow main) main.RefreshQuotaAfterAction(counter);
        return null;
    }

    private void ReportWifi(string status)
    {
        _notifications?.RefreshWifi();
        _tray?.Notify(status);
        if (MainWindow is MainWindow main) main.ShowWifiStatus(status);
    }

    private void NotifyNetworkSwitch()
    {
        if (!_settings.NotifyNetworkChanges || _usage?.DisplayName is not { } name) return;
        var remaining = _settings.Counter is { LimitBytes: long limit } counter
            ? TextCatalog.Format("QuotaLeft", TextCatalog.Bytes(Math.Max(0, limit - counter.UsedBytes)))
            : TextCatalog.Format(_settings.Counter is null ? "NetworkNoCounter" : "NoLimit");
        _tray?.Notify(TextCatalog.Format("NetworkSwitchedMessage", name, remaining));
    }

    private void RestoreWifi()
    {
        if (_settings.WifiRecovery is null) return;
        ShowWindow(mini: false);
        ((MainWindow)MainWindow).RestoreConnection();
    }

    private async void ClearAllPolicies()
    {
        if (_policies is null || _clearingPolicies) return;
        _clearingPolicies = true;
        try
        {
            var message = AppPolicyController.Describe(await _policies.ClearAllAsync());
            _tray?.Notify(message);
        }
        finally { _clearingPolicies = false; }
    }

    private void ExitApplication()
    {
        if (MainWindow is MainWindow window) window.Quit();
        else Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _updateTimer?.Stop();
        _updater.Dispose();
        _listener?.Unregister(null);
        _restore?.Dispose();
        _monitor?.Dispose();
        _traffic?.Dispose();
        _usage?.Flush();
        _notifications?.Dispose();
        _tray?.Dispose();
        if (_ownsInstance) _instance?.ReleaseMutex();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
