using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

internal sealed class NetworkProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string? Alias { get; set; }
    public int Color { get; set; }
    public List<string> Networks { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(Alias) ? Name : Alias;
    public override string ToString() => DisplayName;
}

internal sealed class UsageMonitor(WindowStateData settings, AdapterMeter meter)
{
    private const int PendingLimit = 384;
    private readonly Dictionary<(int Day, long Minute, string Key), UsagePoint> _pending = [];
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private TimeSpan _flushed;
    private string? _networkKey;
    private Guid? _lastConnectedProfile;
    private bool _seenUsage;
    private bool _measurementUnavailable;
    private long _eventsLost;
    internal UsageHistory History { get; } = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlessedLine", "usage.db"));
    internal NetworkProfile? Profile { get; private set; }
    internal AdapterChoice? Selected => meter.Selected;
    internal string? NetworkName { get; private set; }
    internal string? DisplayName => Profile?.Alias is { Length: > 0 } alias && !string.IsNullOrWhiteSpace(alias) ? alias : NetworkName;
    internal int Generation { get; private set; }
    internal bool StorageFailed { get; private set; }
    internal bool NearQuota => settings.SavedCounters!.Any(CoversNearQuota);
    internal long DownloadRate { get; private set; }
    internal long UploadRate { get; private set; }
    internal PingHistory Pings { get; } = new();
    internal string PingDetail { get; set; } = "";
    internal event Action? ProfileChanged;
    internal event Action? NetworkSwitched;
    internal bool NetworkReady => Selected is not null && _seenUsage;
    internal QuotaDisplayState DisplayState(Counter? counter) => QuotaDisplay.GetState(counter,
        counter is not null && NetworkReady && Covers(counter),
        settings.WifiRecovery is { } recovery && recovery.Counter == counter?.Id);

    internal bool Covers(Counter counter) => counter.NetworkProfileId is null || counter.NetworkProfileId == Profile?.Id;

    internal Counter AddCounter(string name, TrafficDirection direction, long? limit = null)
    {
        var counter = new Counter { Name = name, Direction = direction, LimitBytes = limit, NetworkProfileId = Profile?.Id };
        settings.SavedCounters!.Add(counter);
        settings.Counter = counter;
        return counter;
    }

    internal void RefreshNetwork(AdapterChoice? adapter)
    {
        var identity = Identify(adapter);
        if (identity?.Key == _networkKey) return;
        if (_seenUsage) Add("q:network", 0, 0, UsageQuality.Discontinuous);
        _seenUsage = false;
        _networkKey = identity?.Key;
        NetworkName = identity?.Name;
        Generation++;
        Pings.Clear();
        DownloadRate = UploadRate = 0;
        meter.Reset();
        Profile = null;
        if (identity is not null)
        {
            var counters = settings.SavedCounters!;
            var waitingForNetwork = counters.Where(counter => counter.NetworkProfileId is null).ToArray();
            Profile = settings.NetworkProfiles.FirstOrDefault(profile => profile.Networks.Contains(identity.Key));
            if (Profile is null)
            {
                var first = settings.NetworkProfiles.Count == 0;
                Profile = new NetworkProfile { Name = identity.Name, Networks = [identity.Key] };
                settings.NetworkProfiles.Add(Profile);
                if (!first && waitingForNetwork.Length == 0 && counters.Count != 0)
                    AddCounter(identity.Name, TrafficDirection.Both, 1_000_000_000);
            }
            foreach (var counter in waitingForNetwork)
                counter.NetworkProfileId = Profile.Id;
        }
        SelectCounter();
        ProfileChanged?.Invoke();
        if (Profile is not { } active) return;
        var switched = _lastConnectedProfile is Guid previous && previous != active.Id;
        _lastConnectedProfile = active.Id;
        if (switched) NetworkSwitched?.Invoke();
    }

    internal void Associate(NetworkProfile profile)
    {
        if (Profile == profile || _networkKey is not string key || !settings.NetworkProfiles.Contains(profile)) return;
        Profile?.Networks.Remove(key);
        if (!profile.Networks.Contains(key)) profile.Networks.Add(key);
        Profile = profile;
        _lastConnectedProfile = profile.Id;
        Generation++;
        Pings.Clear();
        meter.Reset();
        SelectCounter();
        ProfileChanged?.Invoke();
    }

    internal void RefreshProfilePresentation() => ProfileChanged?.Invoke();

    internal async Task<string?> RecentDownloadLeaderAsync()
    {
        if (_measurementUnavailable) return null;
        Flush(force: !StorageFailed);
        if (StorageFailed) return null;
        try
        {
            var now = DateTimeOffset.Now;
            return await Task.Run(() => History.TopDownloader(now));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException)
        {
            Debug.WriteLine(ex);
            return null;
        }
    }

    private void SelectCounter()
    {
        var counters = settings.SavedCounters!;
        if (settings.Counter is { } current && counters.Contains(current) && (Profile is null || Covers(current))) return;
        settings.Counter = counters.FirstOrDefault(counter => counter.NetworkProfileId == Profile?.Id)
            ?? counters.FirstOrDefault(Covers);
    }

    internal void RecordNetwork(TrafficDelta delta)
    {
        _seenUsage = true;
        DownloadRate = (long)(delta.Received / delta.Elapsed.TotalSeconds);
        UploadRate = (long)(delta.Sent / delta.Elapsed.TotalSeconds);
        if (delta.Received != 0 || delta.Sent != 0)
            Add("n:" + (Profile?.Id.ToString("N") ?? "unknown"), delta.Received, delta.Sent, UsageQuality.Complete);
    }

    internal void Discontinuity()
    {
        if (!_seenUsage) return;
        Add("q:network", 0, 0, UsageQuality.Discontinuous);
        Generation++;
        Pings.Clear();
        DownloadRate = UploadRate = 0;
        _seenUsage = false;
    }

    internal void RecordApps((string Status, AppTraffic[] Traffic)? reading, bool expected)
    {
        if (!expected)
        {
            if (!_measurementUnavailable) Add("q:apps", 0, 0, UsageQuality.Unavailable);
            _measurementUnavailable = true;
            return;
        }
        if (reading is null || (!reading.Value.Status.StartsWith("EventsLost", StringComparison.Ordinal) &&
                                reading.Value.Status != "MeasurementActive"))
        {
            if (!_measurementUnavailable) Add("q:apps", 0, 0, UsageQuality.Unavailable);
            _measurementUnavailable = true;
        }
        else
        {
            _measurementUnavailable = false;
            if (reading.Value.Status.StartsWith("EventsLost\t", StringComparison.Ordinal))
            {
                var count = reading.Value.Status["EventsLost\t".Length..];
                if (long.TryParse(count, out var lost) && lost != _eventsLost)
                {
                    Add("q:apps", 0, 0, UsageQuality.EventsLost);
                    _eventsLost = lost;
                }
            }
            else _eventsLost = 0;
        }
        if (reading is not { } sample) return;
        foreach (var app in sample.Traffic)
        {
            if (app.Received == 0 && app.Sent == 0) continue;
            var name = app.Path switch
            {
                null => "(unattributed)",
                ApplicationName.SystemPath => "(system)",
                _ => Path.GetFileNameWithoutExtension(app.Path).ToLowerInvariant()
            };
            Add("a:" + name[..Math.Min(80, name.Length)], app.Received, app.Sent, UsageQuality.Complete);
        }
    }

    private void Add(string key, long received, long sent, UsageQuality quality)
    {
        var now = DateTimeOffset.Now;
        var index = (UsagePoint.LocalDay(now), now.ToUnixTimeSeconds() / 60, key);
        if (_pending.Count >= PendingLimit && !_pending.ContainsKey(index))
        {
            Flush(force: !StorageFailed);
            if (_pending.Count >= PendingLimit && !_pending.ContainsKey(index)) return;
        }
        _pending.TryGetValue(index, out var previous);
        _pending[index] = new(index.Item1, index.Item2, key, previous.Download + received, previous.Upload + sent, previous.Quality | quality);
    }

    internal void Flush(bool force = true)
    {
        if (_pending.Count == 0 || (!force && _clock.Elapsed - _flushed < TimeSpan.FromSeconds(30))) return;
        _flushed = _clock.Elapsed;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlessedLine", "usage.db"))!);
            History.Write(_pending.Values, DateTimeOffset.Now);
            _pending.Clear();
            StorageFailed = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException)
        {
            Debug.WriteLine(ex);
            StorageFailed = true;
        }
    }

    private bool CoversNearQuota(Counter counter) => Covers(counter) && counter.State == CounterState.Running &&
        counter.LimitBytes is long limit && counter.UsedBytes < limit && limit - counter.UsedBytes <= Math.Max(25_000_000, counter.WarningBeforeBytes);

    private sealed record Identity(string Key, string Name);

    private static Identity? Identify(AdapterChoice? adapter)
    {
        if (adapter is null) return null;
        string? profileName = null;
        if (adapter.Interface.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 && Guid.TryParse(adapter.Id, out var id))
        {
            try { using var wlan = WifiRadio.Open(); profileName = wlan.GetConnection(id)?.Network; }
            catch (System.ComponentModel.Win32Exception) { }
        }
        var nlm = FindWindowsNetwork(adapter.Id);
        if (adapter.Interface.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 &&
            nlm.Id is null && string.IsNullOrWhiteSpace(profileName)) return null;
        var name = profileName is { Length: > 0 } ? profileName : nlm.Name ?? adapter.Label;
        var rawKey = profileName is { Length: > 0 } ? "wifi:" + profileName : nlm.Id ?? adapter.Id;
        return new(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey))), name);
    }

    private static (string? Id, string? Name) FindWindowsNetwork(string adapter)
    {
        if (!Guid.TryParse(adapter, out var adapterId)) return default;
        try
        {
            var managerType = Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"))!;
            dynamic manager = Activator.CreateInstance(managerType)!;
            object? connections = null;
            try
            {
                connections = manager.GetNetworkConnections();
                foreach (dynamic connection in (System.Collections.IEnumerable)connections!)
                {
                    try
                    {
                        if ((Guid)connection.GetAdapterId() != adapterId) continue;
                        dynamic network = connection.GetNetwork();
                        try { return (((Guid)network.GetNetworkId()).ToString("N"), (string)network.GetName()); }
                        finally { Marshal.ReleaseComObject(network); }
                    }
                    finally { Marshal.ReleaseComObject(connection); }
                }
            }
            finally
            {
                if (connections is not null) Marshal.ReleaseComObject(connections);
                Marshal.ReleaseComObject(manager);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Network List Manager is optional. Keep the meter available if its COM provider fails.
            Debug.WriteLine(ex);
        }
        return default;
    }
}
