using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using BlessedLine.Core;

namespace BlessedLine.Desktop.Island;

/// <summary>Turns what BlessedLine already measures into what the island shows. It measures nothing itself except the ping while the panel is open.</summary>
internal sealed class IslandSource(WindowStateData settings, UsageMonitor usage)
{
    private readonly Dictionary<string, ImageSource?> _icons = new(StringComparer.OrdinalIgnoreCase);

    internal IslandReading Read()
    {
        var counter = settings.Counter;
        var cut = settings.WifiRecovery is not null;
        var measured = usage.NetworkReady && !cut;
        var mood = QuotaDisplay.GetState(counter, measuring: true, cutAtLimit: cut) switch
        {
            QuotaDisplayState.Reached => IslandMood.Full,
            QuotaDisplayState.Warning => IslandMood.Warning,
            _ => IslandMood.Calm
        };
        var network = cut ? TextCatalog.Format("WifiOff") : usage.DisplayName ?? usage.Selected?.Label ?? TextCatalog.Format("NoNetwork");
        return new(measured ? usage.DownloadRate : null, measured ? usage.UploadRate : null, counter?.UsedBytes ?? 0, counter?.LimitBytes, mood, network, cut);
    }

    internal async Task<long?> PingAsync()
    {
        await usage.MeasurePingAsync();
        return PingHistory.Current(usage.Pings.Read());
    }

    internal Task<List<IslandApp>> TopAppsAsync()
    {
        usage.Flush(force: !usage.StorageFailed);
        return Task.Run(TopApps);
    }

    private List<IslandApp> TopApps()
    {
        try
        {
            var now = DateTimeOffset.Now;
            var since = now.AddHours(-1);
            var totals = usage.History.Read(UsagePoint.LocalDay(since), UsagePoint.LocalDay(now), "a:", since: since.ToUnixTimeSeconds() / 60, byCategory: true)
                .Where(point => point.Category is not ("a:" or "a:(unattributed)" or "a:(system)"))
                .Select(point => (File: point.Category[2..], Bytes: point.Download + point.Upload))
                .Where(app => app.Bytes > 0).GroupBy(app => ApplicationName.GroupFromName(app.File))
                .Select(group => (Name: group.Key, group.MaxBy(app => app.Bytes).File, Bytes: group.Sum(app => app.Bytes)))
                .OrderByDescending(app => app.Bytes).Take(3).ToArray();
            if (totals.Any(app => !_icons.ContainsKey(app.File)))
                foreach (var app in ConnectedApps.Read())
                {
                    var name = Path.GetFileNameWithoutExtension(app.Path);
                    if (!_icons.ContainsKey(name) && totals.Any(total => total.File.Equals(name, StringComparison.OrdinalIgnoreCase)))
                        _icons[name] = (app.AppId is null ? null : ApplicationIcon.Packaged(app.AppId)) ?? ApplicationIcon.Read(app.Path);
                }
            // A program that has already closed has no icon to find; do not look for it again.
            foreach (var app in totals) _icons.TryAdd(app.File, null);
            return totals.Select(app => new IslandApp(app.Name, TextCatalog.Bytes(app.Bytes), _icons.GetValueOrDefault(app.File) ?? Fallback.Value)).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException or
                                   System.ComponentModel.Win32Exception or System.Runtime.InteropServices.COMException)
        {
            Debug.WriteLine(ex);
            return [];
        }
    }

    private static readonly Lazy<ImageSource> Fallback = new(() =>
    {
        using var icon = ApplicationIcon.Stock(2);
        return ApplicationIcon.Image(icon);
    });
}
