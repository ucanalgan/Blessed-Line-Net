using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

/// <summary>One line in the busy applications section.</summary>
public sealed class BusyRow(ApplicationRow app) : INotifyPropertyChanged
{
    public ApplicationRow App { get; } = app;
    public string RateText { get; private set; } = "";
    /// <summary>Bar length relative to the fastest application shown.</summary>
    public double Share { get; private set; }
    public event PropertyChangedEventHandler? PropertyChanged;

    internal void Update(double rate, double fastest)
    {
        RateText = TextCatalog.Bytes((long)rate) + TextCatalog.Format("PerSecond");
        Share = fastest > 0 ? Math.Clamp(rate / fastest, 0.02, 1) : 0;
        PropertyChanged?.Invoke(this, new(null));
    }
}

public partial class MainWindow
{
    private static readonly Geometry ChevronDown = Geometry.Parse("M 0,0 L 4,4 8,0");
    private static readonly Geometry ChevronUp = Geometry.Parse("M 0,4 L 4,0 8,4");
    private const double MiniHeight = 138;
    private const double MiniBusyHeight = 101;
    private readonly BusyApps _busyApps = new();
    private readonly ObservableCollection<BusyRow> _busyRows = new();

    private void SampleBusyApps(AppTraffic[] batch, double seconds)
    {
        if (seconds <= 0) return;
        _busyApps.Sample(batch.ToDictionary(item => item.Path ?? UnknownApplication, item => item.Received, StringComparer.OrdinalIgnoreCase), seconds);

        var rows = _busyApps.Order.Where(_byApplication.ContainsKey).Select(key => _byApplication[key]).ToArray();
        if (!rows.SequenceEqual(_busyRows.Select(row => row.App)))
        {
            var known = _busyRows.ToDictionary(row => row.App);
            _busyRows.Clear();
            foreach (var row in rows) _busyRows.Add(known.GetValueOrDefault(row) ?? new BusyRow(row));
        }
        double RateOf(BusyRow row) => _busyApps.Rate(row.App.Path ?? UnknownApplication);
        var fastest = _busyRows.Count == 0 ? 0 : _busyRows.Max(RateOf);
        foreach (var row in _busyRows) row.Update(RateOf(row), fastest);
        UpdateBusySummary();
    }

    private void UpdateBusySummary()
    {
        BusyEmpty.Text = _measurement.CanStart ? TextCatalog.Status(_measureStatus) : T("BusyNone");
        BusyEmpty.Visibility = _busyRows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        // While folded, the header still names the leader.
        BusySummary.Text = !_mini && !_settings.BusyAppsOpen && _busyRows.Count > 0 ? $"{_busyRows[0].App.Name} · {_busyRows[0].RateText}" : "";
    }

    private void ClearBusyApps()
    {
        _busyApps.Clear();
        _busyRows.Clear();
        UpdateBusySummary();
    }

    /// <summary>The main window can fold the section. In the mini panel it is the whole of the details, so it has no switch of its own.</summary>
    private void UpdateBusyPanel()
    {
        BusyPanel.Visibility = (_mini ? _details : !_measurement.CanStart) ? Visibility.Visible : Visibility.Collapsed;
        BusyToggle.Visibility = _mini ? Visibility.Collapsed : Visibility.Visible;
        BusyList.Visibility = _mini || _settings.BusyAppsOpen ? Visibility.Visible : Visibility.Collapsed;
        BusyChevron.Data = _settings.BusyAppsOpen ? ChevronUp : ChevronDown;
        BusyToggle.ToolTip = T(_settings.BusyAppsOpen ? "HideDetails" : "ShowDetails");
        UpdateBusySummary();
    }

    private void ToggleBusyApps(object sender, RoutedEventArgs e)
    {
        _settings.BusyAppsOpen = !_settings.BusyAppsOpen;
        UpdateBusyPanel();
        Save();
    }

    private void OpenBusyApp(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is BusyRow row) ShowApplication(row.App);
    }
}
