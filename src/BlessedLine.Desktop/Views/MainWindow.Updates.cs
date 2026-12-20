using System.Diagnostics;
using System.IO;
using System.Windows;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

public partial class MainWindow
{
    internal AppUpdater? Updater { get; init; }
    internal Action<UpdateFile[]>? InstallUpdate { get; init; }

    private void UpdateCheckChanged(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.CheckUpdates = UpdateCheck.IsChecked == true;
        Save();
    }

    private async void CheckForUpdates(object sender, RoutedEventArgs e)
    {
        if (Updater is not { Busy: false } updater) return;
        UpdateButton.IsEnabled = false;
        try
        {
            ShowUpdateStatus(T("UpdateChecking"));
            var offer = await updater.CheckAsync();
            if (_quit) return;
            _settings.LastUpdateCheck = DateTimeOffset.Now;
            if (offer is null)
            {
                ShowUpdateStatus(T("UpdateNone", AppUpdater.Version));
                return;
            }

            SettingsPopup.IsOpen = false;
            ShowUpdateStatus("");
            if (MessageBox.Show(this, T("UpdateReady", offer.Manifest.Version, TextCatalog.Bytes(offer.Package.Size)), "BlessedLine",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            await updater.DownloadAsync(offer, done => ShowUpdateStatus(T("UpdateDownloading", offer.Manifest.Version, done.ToString("P0", TextCatalog.Culture))));
            if (!_quit) InstallUpdate?.Invoke(offer.Changed);
        }
        catch (UnauthorizedAccessException) { ShowUpdateStatus(T("UpdateReadOnly")); }
        catch (Exception ex) when (AppUpdater.IsExpected(ex))
        {
            Debug.WriteLine(ex);
            ShowUpdateStatus(T("UpdateError", ex.Message));
        }
        finally { UpdateButton.IsEnabled = true; }
    }

    private void ShowUpdateStatus(string text) => UpdateStatus.Text = Feedback.Text = text;
}
