using System.Windows;
using System.Windows.Controls;
using System.Windows.Shell;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

public partial class MainWindow
{
    private bool _selectingPresentation;
    private int _miniTrafficMask = -1;

    private void InitializePresentation()
    {
        (_settings.MiniStyle == "Island" ? IslandMiniOption : ClassicMiniOption).IsChecked = true;
        MiniTrafficCheck.IsChecked = _settings.MiniTrafficIndicators;
        TaskbarQuotaCheck.IsChecked = _settings.TaskbarQuota;
        TrayStatusCheck.IsChecked = _settings.TrayStatus;
        NetworkNotifyCheck.IsChecked = _settings.NotifyNetworkChanges;
        ForecastWarningCheck.IsChecked = _settings.ForecastWarnings;
        SoundEventList.SelectedIndex = 0;
        SelectSound();
        RefreshPalettes();
    }

    private void RefreshPalettes()
    {
        _selectingPresentation = true;
        var aero = _settings.Theme == "Win7";
        PaletteList.ItemsSource = aero
            ? new[] { T("PaletteDefault"), T("PaletteMidnight") }
            : new[] { T("PaletteDefault"), T("PaletteOlive"), T("PaletteSilver") };
        PaletteList.SelectedIndex = Math.Clamp(aero ? _settings.AeroPalette : _settings.XpPalette, 0, PaletteList.Items.Count - 1);
        _selectingPresentation = false;
    }

    private void PaletteChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _selectingPresentation || PaletteList.SelectedIndex < 0) return;
        if (_settings.Theme == "Win7") _settings.AeroPalette = PaletteList.SelectedIndex;
        else _settings.XpPalette = PaletteList.SelectedIndex;
        SetTheme();
        UpdateQuota();
        Save();
    }

    private void PresentationChanged(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.MiniTrafficIndicators = MiniTrafficCheck.IsChecked == true;
        _settings.TaskbarQuota = TaskbarQuotaCheck.IsChecked == true;
        _settings.TrayStatus = TrayStatusCheck.IsChecked == true;
        _settings.NotifyNetworkChanges = NetworkNotifyCheck.IsChecked == true;
        _settings.ForecastWarnings = ForecastWarningCheck.IsChecked == true;
        UpdateMiniTraffic();
        UpdateQuota();
        Save();
    }

    private void SoundEventChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_ready) SelectSound();
    }

    private void SelectSound()
    {
        _selectingPresentation = true;
        var sound = SoundEventList.SelectedIndex switch
        {
            1 => _notifications.LimitSound,
            2 => _settings.ConfirmationSound,
            _ => _notifications.WarningSound
        };
        Sounds.SelectedIndex = Math.Clamp(sound, -1, 2) + 1;
        PreviewSoundButton.IsEnabled = Sounds.SelectedIndex > 0;
        _selectingPresentation = false;
    }

    private void SoundChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _selectingPresentation || Sounds.SelectedIndex < 0) return;
        var sound = Sounds.SelectedIndex - 1;
        if (SoundEventList.SelectedIndex == 0) _settings.WarningSound = sound;
        else if (SoundEventList.SelectedIndex == 1) _settings.LimitSound = sound;
        else _settings.ConfirmationSound = sound;
        PreviewSoundButton.IsEnabled = sound >= 0;
        Save();
    }

    private void PreviewSound(object sender, RoutedEventArgs e) => _notifications.Play(Sounds.SelectedIndex - 1);

    private void UpdateNetworkPresentation()
    {
        var name = _usage.DisplayName;
        MiniNetworkLabel.Text = name ?? "";
        MiniNetworkLabel.Visibility = _mini && name is not null ? Visibility.Visible : Visibility.Collapsed;
        var brush = ThemeResources.NetworkBrush(_usage.Profile?.Color ?? 0);
        if (brush is null) NetworkStatus.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        else NetworkStatus.Foreground = brush;
        if (_adapter is { } adapter)
            NetworkStatus.Text = T(_usage.NetworkReady ? "AdapterMeasuring" : "AdapterPreparing", name ?? adapter.Label);
    }

    private void UpdateMiniTraffic()
    {
        if (!_mini || !IsVisible) return;
        var active = _settings.MiniTrafficIndicators && _usage.NetworkReady;
        var download = active && _usage.DownloadRate > 0;
        var upload = active && _usage.UploadRate > 0;
        var mask = (download ? 1 : 0) + (upload ? 2 : 0) + (SystemParameters.HighContrast ? 4 : 0);
        if (_miniTrafficMask == mask) return;
        _miniTrafficMask = mask;
        SetTrafficIcon(MiniDownloadLabel, MiniDownloadIcon, upload: false, download, "MiniDownloading", "Download");
        SetTrafficIcon(MiniUploadLabel, MiniUploadIcon, upload: true, upload, "MiniUploading", "Upload");
    }

    private static void SetTrafficIcon(TextBlock label, Image icon, bool upload, bool activeNow, string active, string idle)
    {
        icon.Source = TrafficIcon.Get(upload, activeNow);
        var text = T(activeNow ? active : idle);
        label.ToolTip = text;
        System.Windows.Automation.AutomationProperties.SetHelpText(label, text);
    }

    private void UpdateQuotaPresentation(Counter? counter)
    {
        var state = _usage.DisplayState(counter);
        _tray.UpdateBadge(state, _settings.TrayStatus);
        var show = _settings.TaskbarQuota && !_mini && IsVisible && counter?.LimitBytes is > 0 && state != QuotaDisplayState.Inactive;
        if (show) TaskbarItemInfo ??= new TaskbarItemInfo();
        if (TaskbarItemInfo is not { } taskbar) return;

        var display = !show ? TaskbarItemProgressState.None : state switch
        {
            QuotaDisplayState.Warning => TaskbarItemProgressState.Paused,
            QuotaDisplayState.Reached => TaskbarItemProgressState.Error,
            _ => TaskbarItemProgressState.Normal
        };
        if (taskbar.ProgressState != display) taskbar.ProgressState = display;
        if (!show) return;
        var fraction = Math.Floor(_quotaFraction * 100) / 100;
        if (taskbar.ProgressValue != fraction) taskbar.ProgressValue = fraction;
    }
}
