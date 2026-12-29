using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;

namespace aedt_launcher
{
    public partial class MainWindow
    {
        private string? latestReleaseUrl;

        private async void checkUpdatesMenuItem_Click(object sender, RoutedEventArgs e)
        {
            await CheckForUpdatesAsync(manual: true);
        }

        private void updateLink_Click(object sender, RoutedEventArgs e)
        {
            if (latestReleaseUrl is null) return;

            Process.Start(new ProcessStartInfo(latestReleaseUrl) { UseShellExecute = true });
        }

        private async Task CheckForUpdatesAsync(bool manual)
        {
            if (manual)
            {
                this.textBlock_Status.Text = "Checking for updates...";
            }

            string currentVersion = AboutWindow.GetBuildMetadata("Version");
            UpdateCheckResult result = await UpdateChecker.CheckAsync(currentVersion);

            switch (result.Status)
            {
                case UpdateStatus.Available:
                    latestReleaseUrl = result.ReleaseUrl;
                    this.run_Update.Text = $"Update available: v{result.LatestVersion}";
                    this.textBlock_Update.Visibility = Visibility.Visible;
                    if (manual) this.textBlock_Status.Text = string.Empty;
                    break;
                case UpdateStatus.UpToDate:
                    if (manual) this.textBlock_Status.Text = $"This is the latest version (v{currentVersion}).";
                    break;
                case UpdateStatus.Failed:
                    if (manual) this.textBlock_Status.Text = "Could not check for updates.";
                    break;
            }
        }
    }
}
