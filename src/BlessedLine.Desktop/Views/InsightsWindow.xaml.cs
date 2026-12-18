using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using BlessedLine.Core;
using Microsoft.Win32;

namespace BlessedLine.Desktop;

public partial class InsightsWindow : Window
{
    public sealed record TimelineRow(UsagePoint Point, string Period, string Download, string Upload, string Quality);
    public sealed record RankRow(string Name, string Download, string Upload);
    private sealed record ViewOption(string Name, string Prefix) { public override string ToString() => Name; }
    private sealed record QuotaSample(int Generation, long PortalRemaining, long Received, long Sent);
    private readonly UsageMonitor _usage;
    private readonly WindowStateData _settings;
    private readonly Func<bool> _save;
    private readonly Action _group;
    private readonly InsightsGraph _historyGraph = new();
    private readonly InsightsGraph _pingGraph = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private bool _ready, _closed, _ignoreHistory;
    private int _historyRequest, _rankRequest;
    private QuotaSample? _baseline;

    internal InsightsWindow(UsageMonitor usage, WindowStateData settings, Func<bool> save, Action group)
    {
        _usage = usage;
        _settings = settings;
        _save = save;
        _group = group;
        InitializeComponent();
        Resources.MergedDictionaries.Add(ThemeResources.Create(settings));
        Resources.MergedDictionaries.Add(TextCatalog.WindowResources());
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(TextCatalog.Culture.IetfLanguageTag);
        FlowDirection = TextCatalog.Culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        MaxWidth = Math.Max(MinWidth, SystemParameters.WorkArea.Width - 16);
        MaxHeight = Math.Max(MinHeight, SystemParameters.WorkArea.Height - 16);
        FirstDay.SelectedDate = DateTime.Today.AddDays(-6);
        LastDay.SelectedDate = DateTime.Today;
        HistoryChart.Child = _historyGraph;
        PingChart.Child = _pingGraph;
        AppOrder.SelectedIndex = 0;
        GroupAppsBox.IsChecked = settings.GroupApplications;
        PingHost.Text = settings.PingHost ?? "";
        RefreshProfiles();
        _usage.ProfileChanged += RefreshProfiles;
        _timer.Tick += (_, _) => { if (Pages.SelectedItem == PingPage) ShowPing(); };
        Loaded += async (_, _) => { _ready = true; _timer.Start(); await LoadHistory(); };
        Closed += (_, _) => { _closed = true; _timer.Stop(); _usage.ProfileChanged -= RefreshProfiles; };
    }

    private static string T(string key, params object[] args) => TextCatalog.Format(key, args);
    private static string B(long bytes) => TextCatalog.Bytes(bytes);

    private void RefreshProfiles()
    {
        ActiveNetwork.Text = _usage.DisplayName ?? T("NoNetwork");
        if (ThemeResources.NetworkBrush(_usage.Profile?.Color ?? 0) is { } brush) ActiveNetwork.Foreground = brush;
        else ActiveNetwork.ClearValue(TextBlock.ForegroundProperty);
        NetworkPresentation.IsEnabled = _usage.Profile is not null;
        NetworkAlias.Text = _usage.Profile?.Alias ?? "";
        NetworkColor.SelectedIndex = Math.Clamp(_usage.Profile?.Color ?? 0, 0, NetworkColor.Items.Count - 1);
        NetworkPresentationStatus.Text = "";
        var profiles = _settings.NetworkProfiles.Where(item => item != _usage.Profile).ToArray();
        LinkProfile.ItemsSource = profiles;
        LinkProfile.SelectedIndex = profiles.Length > 0 ? 0 : -1;
        LinkNetworkButton.IsEnabled = profiles.Length > 0 && _usage.Profile is not null;
        var selected = (HistoryNetwork.SelectedItem as ViewOption)?.Prefix;
        var options = new List<ViewOption> { new(T("InsightsAllNetworks"), "n:") };
        options.AddRange(_settings.NetworkProfiles.Select(profile => new ViewOption(profile.DisplayName, "n:" + profile.Id.ToString("N"))));
        HistoryNetwork.ItemsSource = options;
        HistoryNetwork.SelectedItem = options.FirstOrDefault(option => option.Prefix == selected) ?? options[0];
    }

    private void SaveNetworkPresentation(object sender, RoutedEventArgs args)
    {
        if (_usage.Profile is not { } profile) return;
        var name = NetworkAlias.Text.Trim();
        if (name.Length > NetworkAlias.MaxLength || name.Any(char.IsControl))
        {
            NetworkPresentationStatus.Text = T("NetworkAliasInvalid");
            return;
        }
        var original = (profile.Alias, profile.Color);
        profile.Alias = name.Length == 0 ? null : name;
        profile.Color = Math.Max(0, NetworkColor.SelectedIndex);
        if (!_save())
        {
            (profile.Alias, profile.Color) = original;
            NetworkPresentationStatus.Text = T("SaveError");
            return;
        }
        _usage.RefreshProfilePresentation();
        NetworkPresentationStatus.Text = T("NetworkPresentationSaved");
    }

    private void LinkNetwork(object sender, RoutedEventArgs args)
    {
        if (LinkProfile.SelectedItem is not NetworkProfile profile || _usage.Profile is null) return;
        if (MessageBox.Show(this, T("InsightsLinkConfirm", _usage.DisplayName ?? "", profile.DisplayName),
            Title, MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
        _usage.Associate(profile);
        _save();
    }

    private (int From, int To)? Range()
    {
        if (FirstDay.SelectedDate is not DateTime first || LastDay.SelectedDate is not DateTime last ||
            first > last || (last - first).TotalDays > 366) return null;
        return (UsagePoint.LocalDay(new DateTimeOffset(first)), UsagePoint.LocalDay(new DateTimeOffset(last)));
    }

    private async void HistoryChanged(object sender, RoutedEventArgs args)
    {
        if (_ready && !_ignoreHistory && Pages.SelectedItem == HistoryPage) await LoadHistory();
    }

    private async void PageChanged(object sender, SelectionChangedEventArgs args)
    {
        if (!_ready || !ReferenceEquals(args.Source, Pages)) return;
        if (Pages.SelectedItem == HistoryPage) await LoadHistory();
        if (Pages.SelectedItem == AppsPage) await LoadRank();
        if (Pages.SelectedItem == PingPage) ShowPing();
    }

    private async Task LoadHistory()
    {
        var request = ++_historyRequest;
        if (Range() is not { } range) { HistoryStatus.Text = T("InsightsInvalidDates"); return; }
        var prefix = (HistoryNetwork.SelectedItem as ViewOption)?.Prefix ?? "n:";
        var hourly = Hours.IsChecked == true;
        _usage.Flush();
        try
        {
            var result = await Task.Run(() => (Data: _usage.History.Read(range.From, range.To, prefix, hourly),
                Quality: _usage.History.Read(range.From, range.To, "q:", hourly)));
            if (_closed || request != _historyRequest) return;
            var marks = result.Quality.ToDictionary(point => (point.Day, point.Minute), point => point.Quality);
            var points = result.Data.Select(point => point with
            {
                Quality = point.Quality | marks.GetValueOrDefault((point.Day, point.Minute))
            }).ToList();
            var used = points.Select(point => (point.Day, point.Minute)).ToHashSet();
            points.AddRange(result.Quality.Where(point => !used.Contains((point.Day, point.Minute))));
            var ordered = points.OrderBy(point => point.Day).ThenBy(point => point.Minute).ToArray();
            Timeline.ItemsSource = ordered.Select(point => new TimelineRow(point, FormatPeriod(point), B(point.Download),
                B(point.Upload), FormatQuality(point.Quality))).ToArray();
            _historyGraph.ShowUsage(ordered);
            var forecast = !hourly && !_usage.StorageFailed ? FormatForecast(QuotaForecast.Estimate(_settings.Counter, result.Data)) : null;
            HistoryStatus.Text = _usage.StorageFailed ? T("InsightsStorage")
                : points.Count == 0 ? T("InsightsNoData")
                : forecast ?? (hourly ? T("InsightsOldDates") : T("InsightsDayHint"));
        }
        catch (Exception ex) when (HistoryFailure(ex)) { if (!_closed && request == _historyRequest) HistoryStatus.Text = T("InsightsStorage"); }
    }

    private string? FormatForecast(QuotaEstimate? estimate)
    {
        if (estimate is not { } value) return null;
        var avg = B(value.DailyAverageBytes);
        if (value.RemainingTime is not { } remaining || remaining <= TimeSpan.Zero)
            return T("DailyAverage", avg);

        var eta = remaining.TotalHours < 1 ? T("ForecastUnderHour")
            : remaining.TotalDays < 1 ? T("ForecastHours", Math.Max(1, (int)Math.Round(remaining.TotalHours)).ToString(TextCatalog.Culture))
            : T("ForecastDays", remaining.TotalDays.ToString("0.#", TextCatalog.Culture));
        return T("ForecastSummary", avg, eta);
    }

    private static string FormatPeriod(UsagePoint point)
    {
        var date = DateTime.ParseExact(point.Day.ToString(CultureInfo.InvariantCulture), "yyyyMMdd", CultureInfo.InvariantCulture);
        if (point.Minute == 0) return date.ToString("d", TextCatalog.Culture);
        var clock = DateTimeOffset.FromUnixTimeSeconds(point.Minute * 60).ToLocalTime();
        return $"{date.ToString("d", TextCatalog.Culture)}  {clock.ToString("HH:mm", TextCatalog.Culture)}";
    }

    private static string FormatQuality(UsageQuality quality)
    {
        if (quality == UsageQuality.Complete) return "—";
        var values = new List<string>();
        if (quality.HasFlag(UsageQuality.EventsLost)) values.Add(T("InsightsLost"));
        if (quality.HasFlag(UsageQuality.Unavailable) || quality.HasFlag(UsageQuality.Discontinuous)) values.Add(T("InsightsGap"));
        if (quality.HasFlag(UsageQuality.Aggregated)) values.Add(T("InsightsAggregated"));
        return string.Join(", ", values);
    }

    private async void OpenDay(object sender, SelectionChangedEventArgs args)
    {
        if (!_ready || Hours.IsChecked == true || Timeline.SelectedItem is not TimelineRow row) return;
        var date = DateTime.ParseExact(row.Point.Day.ToString(CultureInfo.InvariantCulture), "yyyyMMdd", CultureInfo.InvariantCulture);
        _ignoreHistory = true;
        FirstDay.SelectedDate = LastDay.SelectedDate = date;
        Hours.IsChecked = true;
        _ignoreHistory = false;
        await LoadHistory();
    }

    private async void RankChanged(object sender, RoutedEventArgs args)
    {
        if (!_ready) return;
        if (ReferenceEquals(sender, GroupAppsBox))
        {
            _settings.GroupApplications = GroupAppsBox.IsChecked == true;
            _group();
            _save();
        }
        await LoadRank();
    }

    private async Task LoadRank()
    {
        var request = ++_rankRequest;
        var order = AppOrder.SelectedIndex;
        var grouped = GroupAppsBox.IsChecked == true;
        var now = DateTimeOffset.Now;
        var day = UsagePoint.LocalDay(now);
        var firstDay = order == 2 ? UsagePoint.LocalDay(now.AddHours(-1)) : day;
        long? since = order == 2 ? now.AddHours(-1).ToUnixTimeSeconds() / 60 : null;
        _usage.Flush();
        try
        {
            var data = await Task.Run(() => _usage.History.Read(firstDay, day, "a:", since: since, byCategory: true));
            if (_closed || request != _rankRequest) return;
            var ranks = data.GroupBy(point => grouped ? ApplicationName.GroupFromName(point.Category[2..]) : point.Category[2..])
                .Select(group => (Name: group.Key, Down: group.Sum(point => point.Download), Up: group.Sum(point => point.Upload)));
            Rankings.ItemsSource = (order == 0 ? ranks.OrderByDescending(rank => rank.Down)
                : order == 1 ? ranks.OrderByDescending(rank => rank.Up) : ranks.OrderByDescending(rank => rank.Down + rank.Up))
                .Take(100).Select(rank => new RankRow(rank.Name, B(rank.Down), B(rank.Up))).ToArray();
            RankingStatus.Text = data.Count == 0 ? T("InsightsNoData") : T("InsightsRankingHint");
        }
        catch (Exception ex) when (HistoryFailure(ex)) { if (!_closed && request == _rankRequest) RankingStatus.Text = T("InsightsStorage"); }
    }

    private async void Export(object sender, RoutedEventArgs args)
    {
        if (Range() is not { } range) { HistoryStatus.Text = T("InsightsInvalidDates"); return; }
        var dialog = new SaveFileDialog { FileName = "BlessedLine-usage", DefaultExt = ".csv", Filter = "CSV (*.csv)|*.csv" };
        if (dialog.ShowDialog(this) != true) return;
        var prefix = (HistoryNetwork.SelectedItem as ViewOption)?.Prefix ?? "n:";
        var output = dialog.FileName;
        _usage.Flush();
        try
        {
            await Task.Run(() =>
            {
                var network = _usage.History.Read(range.From, range.To, prefix, byCategory: true);
                var apps = _usage.History.Read(range.From, range.To, "a:", byCategory: true);
                var directory = Path.GetDirectoryName(output)!;
                var temporary = Path.Combine(directory, Path.GetRandomFileName());
                try
                {
                    using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                    using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(true)))
                        UsageCsv.Write(writer, network.Concat(apps));
                    File.Move(temporary, output, overwrite: true);
                }
                finally { File.Delete(temporary); }
            });
            if (!_closed) HistoryStatus.Text = T("InsightsExported");
        }
        catch (Exception ex) when (HistoryFailure(ex)) { if (!_closed) HistoryStatus.Text = T("InsightsStorage"); }
    }

    private (long Received, long Sent)? ReadConnection()
    {
        if (_usage.Selected is not { } adapter) return null;
        _usage.RefreshNetwork(adapter);
        if (_usage.Profile is null) return null;
        try
        {
            var stats = adapter.Interface.GetIPStatistics();
            return (stats.BytesReceived, stats.BytesSent);
        }
        catch (NetworkInformationException) { return null; }
    }

    private void StartGsb(object sender, RoutedEventArgs args)
    {
        try
        {
            var portal = Units.ParseMegabytes(GsbBefore.Text, TextCatalog.Culture, allowZero: true);
            if (ReadConnection() is not { } counters) { GsbResult.Text = T("NoNetwork"); return; }
            _baseline = new(_usage.Generation, portal, counters.Received, counters.Sent);
            GsbResult.Text = T("InsightsGsbStarted", _usage.NetworkName ?? "");
        }
        catch (Exception ex) when (ex is FormatException or OverflowException) { GsbResult.Text = T("InvalidLimit"); }
    }

    private void EndGsb(object sender, RoutedEventArgs args)
    {
        if (_baseline is not { } start || ReadConnection() is not { } counters || _usage.Generation != start.Generation ||
            counters.Received < start.Received || counters.Sent < start.Sent)
        { GsbResult.Text = T("InsightsGsbRestart"); return; }

        try
        {
            var remaining = Units.ParseMegabytes(GsbAfter.Text, TextCatalog.Culture, allowZero: true);
            if (remaining > start.PortalRemaining) { GsbResult.Text = T("InsightsGsbRestart"); return; }
            var download = counters.Received - start.Received;
            var upload = counters.Sent - start.Sent;
            var portal = start.PortalRemaining - remaining;
            GsbResult.Text = T("InsightsGsbResult", B(download), B(upload), B(portal), Difference(portal, download),
                Difference(portal, download + upload));
        }
        catch (Exception ex) when (ex is FormatException or OverflowException) { GsbResult.Text = T("InvalidLimit"); }
    }

    private static string Difference(long a, long b) => (a < b ? "−" : "+") + B(Math.Abs(a - b));

    private void ApplyTarget(object sender, RoutedEventArgs args)
    {
        var target = PingHost.Text.Trim();
        if (target.Length > 0 && !IPAddress.TryParse(target, out _)) { PingStats.Text = T("InsightsPingInvalid"); return; }
        _settings.PingHost = target.Length == 0 ? null : target;
        _usage.Pings.Clear();
        _save();
        ShowPing();
    }

    private void ShowPing()
    {
        var samples = _usage.Pings.Read();
        _pingGraph.ShowPing(samples);
        var summary = PingHistory.Summarize(samples);
        static string Ms(double? value) => value is double ms
            ? ms.ToString("N1", TextCatalog.Culture) + " ms" : "—";
        PingStats.Text = summary.Samples == 0 ? T("InsightsNoData") :
            T("InsightsPingStats", Ms(summary.Average), summary.Loss.ToString("P1", TextCatalog.Culture), Ms(summary.Jitter), summary.Samples);
        var loaded = samples.Where(sample => sample.Milliseconds.HasValue &&
            sample.DownloadRate + sample.UploadRate >= 256_000).ToArray();
        var rates = loaded.Length == 0 ? "—" :
            $"↓ {B((long)loaded.Average(sample => sample.DownloadRate))}{T("PerSecond")}   ↑ {B((long)loaded.Average(sample => sample.UploadRate))}{T("PerSecond")}";
        LoadStats.Text = T("InsightsPingLoad", Ms(summary.Idle), Ms(summary.Loaded), rates);
    }

    private static bool HistoryFailure(Exception error) =>
        error is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException;
}
