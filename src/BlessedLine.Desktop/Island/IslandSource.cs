using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Windows.Media;
using BlessedLine.Core;

namespace BlessedLine.Desktop.Island;

/// <summary>
/// Everything the trial island shows. It only reads: quotas come from the settings file and application totals
/// from the usage history that the normal BlessedLine writes, speeds from its own look at the network adapter.
/// </summary>
internal sealed class IslandSource
{
    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlessedLine");
    private readonly SettingsStore _store = new();
    private readonly AdapterMeter _meter = new();
    private readonly LatencyProbe _latency = new();
    private readonly UsageHistory _history = new(Path.Combine(Folder, "usage.db"));
    private readonly Dictionary<string, ImageSource?> _icons = new(StringComparer.OrdinalIgnoreCase);
    private DateTime _stateTime;
    private int _ticks;

    internal WindowStateData Settings { get; private set; } = new();

    internal IslandReading Read()
    {
        if (_ticks % 3 == 0) RefreshSettings();
        long? down = null, up = null;
        try
        {
            if (_ticks % 5 == 0 || _meter.Selected is null) _meter.Select(AdapterMeter.Preferred(AdapterChoice.Connected(), _meter.Selected?.Id ?? Settings.AdapterId, pin: false));
            if (_meter.Read() is { } sample)
            {
                down = (long)(sample.Received / sample.Elapsed.TotalSeconds);
                up = (long)(sample.Sent / sample.Elapsed.TotalSeconds);
            }
        }
        catch (NetworkInformationException ex) { _meter.Reset(); Debug.WriteLine(ex); }
        _ticks++;

        var counter = Settings.Counter;
        var state = QuotaDisplay.GetState(counter, measuring: true, cutAtLimit: false);
        var mood = state switch { QuotaDisplayState.Reached => IslandMood.Full, QuotaDisplayState.Warning => IslandMood.Warning, _ => IslandMood.Calm };
        var network = Settings.NetworkProfiles.FirstOrDefault(profile => profile.Id == counter?.NetworkProfileId)?.DisplayName
            ?? _meter.Selected?.Label ?? TextCatalog.Format("NoNetwork");
        return new(down, up, counter?.UsedBytes ?? 0, counter?.LimitBytes, mood, network);
    }

    internal async Task<long?> PingAsync()
    {
        var custom = System.Net.IPAddress.TryParse(Settings.PingHost, out var host) ? host : null;
        return (await _latency.MeasureAsync(custom, gateway: null, generation: 0)).Milliseconds;
    }

    internal Task<List<IslandApp>> TopAppsAsync() => Task.Run(() =>
    {
        try
        {
            var now = DateTimeOffset.Now;
            var since = now.AddHours(-1);
            var totals = _history.Read(UsagePoint.LocalDay(since), UsagePoint.LocalDay(now), "a:", since: since.ToUnixTimeSeconds() / 60, byCategory: true)
                .Where(point => point.Category is not ("a:" or "a:(unattributed)" or "a:(system)"))
                .Select(point => (Name: point.Category[2..], Bytes: point.Download + point.Upload))
                .Where(app => app.Bytes > 0).OrderByDescending(app => app.Bytes).Take(3).ToArray();
            if (totals.Any(app => !_icons.ContainsKey(app.Name)))
                foreach (var app in ConnectedApps.Read())
                {
                    var name = ApplicationName.FromPath(app.Path);
                    if (!_icons.ContainsKey(name) && totals.Any(total => total.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                        _icons[name] = (app.AppId is null ? null : ApplicationIcon.Packaged(app.AppId)) ?? ApplicationIcon.Read(app.Path);
                }
            // A program that has already closed has no icon to find; do not look for it again.
            foreach (var app in totals) _icons.TryAdd(app.Name, null);
            return totals.Select(app => new IslandApp(ApplicationName.GroupFromName(app.Name), TextCatalog.Bytes(app.Bytes), _icons.GetValueOrDefault(app.Name) ?? Fallback.Value)).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Debug.WriteLine(ex); return []; }
    });

    private static readonly Lazy<ImageSource> Fallback = new(() =>
    {
        using var icon = ApplicationIcon.Stock(2);
        return ApplicationIcon.Image(icon);
    });

    private void RefreshSettings()
    {
        try
        {
            var time = File.GetLastWriteTimeUtc(Path.Combine(Folder, "state.json"));
            if (time == _stateTime) return;
            Settings = _store.Load();
            _stateTime = time;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { Debug.WriteLine(ex); }
    }
}
