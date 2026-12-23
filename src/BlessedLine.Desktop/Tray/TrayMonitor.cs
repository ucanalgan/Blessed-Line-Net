using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Windows.Threading;

namespace BlessedLine.Desktop;

// Keeps aggregate counters running without creating the main window.
internal sealed class TrayMonitor : IDisposable
{
    internal static readonly TimeSpan Interval = TimeSpan.FromSeconds(3);
    private readonly DispatcherTimer _timer = new() { Interval = Interval };
    private readonly WindowStateData _settings;
    private readonly SettingsStore _store;
    private readonly AdapterMeter _meter;
    private readonly TrayMenu _tray;
    private readonly QuotaNotifications _notifications;
    private readonly WifiControl _wifi;
    private readonly AppPolicyController _policies;
    private readonly UsageMonitor _usage;
    private int _networkChanged;
    private bool _dirty;
    private int _ticks;

    internal TrayMonitor(WindowStateData settings, SettingsStore store, AdapterMeter meter, TrayMenu tray, QuotaNotifications notifications, WifiControl wifi, AppPolicyController policies, UsageMonitor usage)
    {
        _settings = settings;
        _store = store;
        _meter = meter;
        _tray = tray;
        _notifications = notifications;
        _wifi = wifi;
        _policies = policies;
        _usage = usage;
        NetworkChange.NetworkAddressChanged += NetworkChanged;
        _timer.Tick += Sample;
        Sample(this, EventArgs.Empty);
        _timer.Start();
    }

    private void Sample(object? sender, EventArgs args)
    {
        AdvancePeriods();
        _usage.RecordApps(_policies.MeasureInTray(), _settings.AutoMeasureApplications || _policies.HasByteBudgets);
        _usage.Flush(force: false);
        try
        {
            if (_settings.WifiRecovery is not null)
            {
                _tray.UpdateBadge(_usage.DisplayState(_settings.Counter), _settings.TrayStatus);
                _tray.Update("—", "—", TextCatalog.Format("WifiOff"));
                return;
            }

            // Every second is only for the numbers on the screen; networks and saving keep their slower pace.
            var pace = _usage.Watched ? 3 : 1;
            if (++_ticks % (3 * pace) == 0 || Interlocked.Exchange(ref _networkChanged, 0) != 0 || _meter.Selected is null)
            {
                var version = _usage.Generation;
                _meter.Select(AdapterMeter.Preferred(AdapterChoice.Connected(), _settings.AdapterId, pin: _settings.ArmedWifi is not null));
                if (_meter.Selected is { } adapter) _settings.AdapterId = adapter.Id;
                _usage.RefreshNetwork(_meter.Selected);
                _dirty |= version != _usage.Generation;
            }

            if (_meter.Read() is not { } sample)
            {
                _usage.Discontinuity();
                _tray.UpdateBadge(_usage.DisplayState(_settings.Counter), _settings.TrayStatus);
                _tray.Update("—", "—", TextCatalog.Format(_meter.Selected is null ? "NoNetwork" : "FindingNetworks"));
                return;
            }
            _usage.RecordNetwork(sample);
            var changed = sample.Received > 0 || sample.Sent > 0;
            var notify = false;
            foreach (var counter in _settings.SavedCounters!.Where(_usage.Covers))
            {
                var previous = counter.UsedBytes;
                var result = counter.Add(sample.Received, sample.Sent);
                _wifi.CheckLimit(counter, previous);
                if (result is not { } notification)
                {
                    notify |= EarlyQuotaWarning.Check(counter, _settings, _tray) is not null;
                    continue;
                }
                _notifications.Notify(counter, notification);
                notify = true;
            }

            var selected = _settings.Counter;
            _tray.UpdateBadge(_usage.DisplayState(selected), _settings.TrayStatus);
            var remaining = selected?.LimitBytes is { } limit
                ? TextCatalog.Format("QuotaLeft", TextCatalog.Bytes(Math.Max(0, limit - selected.UsedBytes)))
                : TextCatalog.Format("NoLimit");
            _tray.Update(
                TextCatalog.Bytes((long)(sample.Received / sample.Elapsed.TotalSeconds)) + TextCatalog.Format("PerSecond"),
                TextCatalog.Bytes((long)(sample.Sent / sample.Elapsed.TotalSeconds)) + TextCatalog.Format("PerSecond"),
                remaining);

            _timer.Interval = TimeSpan.FromSeconds(_usage.Brisk ? 1 : changed ? 3 : 6);
            _dirty |= changed || notify;
            if (notify || _ticks % (2 * pace) == 0) Flush();
        }
        catch (Exception ex) when (ex is NetworkInformationException or OverflowException)
        {
            _meter.Reset();
            _usage.Discontinuity();
            _tray.UpdateBadge(_usage.DisplayState(_settings.Counter), _settings.TrayStatus);
            Debug.WriteLine(ex);
        }
    }

    /// <summary>Takes up the pace that whoever shows the numbers needs.</summary>
    internal void Pace() => _timer.Interval = _usage.Brisk ? TimeSpan.FromSeconds(1) : Interval;

    // The main window does the same; without it nobody else would start a new daily or monthly quota.
    private void AdvancePeriods()
    {
        var now = DateTimeOffset.Now;
        var advanced = false;
        foreach (var counter in _settings.SavedCounters!)
        {
            if (!counter.AdvancePeriod(now)) continue;
            advanced = true;
            if (_settings.WifiRecovery?.Counter == counter.Id && _wifi.Restore() is { } error) _tray.Notify(error);
        }
        if (!advanced) return;
        _dirty = true;
        Flush();
    }

    private void Flush()
    {
        if (!_dirty) return;
        try
        {
            _store.Save(_settings);
            _dirty = false;
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(ex);
        }
    }

    private void NetworkChanged(object? sender, EventArgs args)
    {
        Interlocked.Exchange(ref _networkChanged, 1);
        _timer.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_timer.IsEnabled) return;
            _timer.Interval = TimeSpan.FromSeconds(1);
        }));
    }

    public void Dispose()
    {
        NetworkChange.NetworkAddressChanged -= NetworkChanged;
        _timer.Stop();
        Flush();
    }
}
