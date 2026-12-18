using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

internal enum QuotaAction { Continue, Extend, WifiOff }

public partial class QuotaAlertWindow : Window
{
    private readonly Func<Counter, QuotaAction, long, string?> _apply;
    private readonly Counter _counter;

    internal QuotaAlertWindow(Counter counter, Func<Counter, QuotaAction, long, string?> apply, WindowStateData settings)
    {
        _counter = counter;
        _apply = apply;
        InitializeComponent();
        ApplyTheme(settings);
        Resources.MergedDictionaries.Add(TextCatalog.WindowResources());
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(TextCatalog.Culture.IetfLanguageTag);
        FlowDirection = TextCatalog.Culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }

    internal void ApplyTheme(WindowStateData settings)
    {
        var theme = ThemeResources.Create(settings);
        if (Resources.MergedDictionaries.Count == 0) Resources.MergedDictionaries.Add(theme);
        else Resources.MergedDictionaries[0] = theme;
        SetResourceReference(FontFamilyProperty, "BodyFont");
    }

    internal void Update(CounterEvent notification, bool canCutWifi)
    {
        Heading.Text = TextCatalog.Format(notification == CounterEvent.Limit ? "LimitReached" : "QuotaLowTitle");
        var remaining = Math.Max(0, (_counter.LimitBytes ?? 0) - _counter.UsedBytes);
        Remaining.Text = $"{_counter.Name} · {TextCatalog.Format("QuotaLeft", TextCatalog.Bytes(remaining))}";
        SetWifiAvailable(canCutWifi);
    }

    internal void SetWifiAvailable(bool available) => WifiOffButton.IsEnabled = available;

    internal void ShowDownloadInsight(string name)
    {
        DownloadInsight.Text = TextCatalog.Format("QuotaDownloadInsight", ApplicationName.GroupFromName(name));
        DownloadInsight.Visibility = Visibility.Visible;
    }

    private void Continue(object sender, RoutedEventArgs e) => Apply(QuotaAction.Continue);

    private void WifiOff(object sender, RoutedEventArgs e) => Apply(QuotaAction.WifiOff);

    private void Extend(object sender, RoutedEventArgs e)
    {
        var amount = long.Parse((string)((Button)sender).Tag, CultureInfo.InvariantCulture) * 1_000_000;
        Apply(QuotaAction.Extend, amount);
    }

    private void Apply(QuotaAction action, long bytes = 0)
    {
        var error = _apply(_counter, action, bytes);
        if (error is null) Close();
        else Error.Text = error;
    }
}
