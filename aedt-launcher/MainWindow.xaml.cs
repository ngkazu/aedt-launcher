using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace aedt_launcher
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static readonly RoutedUICommand AboutCommand = new RoutedUICommand("About", "AboutCommand", typeof(MainWindow));

        public MainWindow()
        {
            InitializeComponent();
        }

        private FileClass? SelectedFile => this.comboBox_Filename.SelectedItem as FileClass;

        private string? latestReleaseUrl;

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            string[] args = System.Environment.GetCommandLineArgs();

            if (args.Length > 1)
            {
                CheckFiles(args[1..]);
            }

            _ = CheckForUpdatesAsync(manual: false);
        }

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

        private void Window_Drop(object sender, DragEventArgs e)
        {
            string[]? files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null) return;

            CheckFiles(files);
        }

        private void Window_PreviewDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop, true))
                e.Effects = DragDropEffects.Copy;
            else
                e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private void button_Extract_Click(object sender, RoutedEventArgs e)
        {
            FileClass? file = SelectedFile;
            if (file == null) return;

            file.Extract();
            ShowFile(file);
        }

        private void button_Launch_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedFile is FileClass file && this.comboBox_Version.SelectedItem is InstalledApp app)
            {
                string? error = file.LaunchApplication(app);
                this.textBlock_Status.Text = error == null
                    ? $"Launched: {System.IO.Path.GetFileName(file.FileName)} ({app.Display})"
                    : $"Failed to launch: {error}";
            }
        }

        private void comboBox_Filename_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            this.textBlock_Status.Text = string.Empty;
            ShowFile(SelectedFile);
        }

        private void ShowFile(FileClass? file)
        {
            this.comboBox_Filename.ToolTip = file?.FileName;

            if (file == null)
            {
                this.textBox_Type.Text = string.Empty;
                this.textBox_Version.Text = string.Empty;
                this.button_Extract.IsEnabled = false;
                this.comboBox_Version.ItemsSource = null;
                this.comboBox_Version.IsEnabled = false;
                this.comboBox_Version.ToolTip = null;
                this.button_Launch.IsEnabled = false;
                return;
            }

            this.textBox_Type.Text = FileClass.GetTypeName(file.FileType);
            this.textBox_Version.Text = file.FileVersion;
            this.button_Extract.IsEnabled = file.FileType == FileKind.IcepakPackfile;

            IReadOnlyList<InstalledApp> candidates = file.LaunchCandidates;
            this.comboBox_Version.ItemsSource = candidates;
            this.comboBox_Version.SelectedItem = InstalledApps.SelectDefault(file.FileReleaseVersion, candidates);
            this.comboBox_Version.IsEnabled = candidates.Count > 0;
            this.comboBox_Version.ToolTip = candidates.Count == 0 && file.FileReleaseVersion != null
                ? "No matching ANSYS version is installed"
                : null;
            this.button_Launch.IsEnabled = this.comboBox_Version.SelectedItem != null;
        }

        private void CheckFiles(string[] files)
        {
            this.textBlock_Status.Text = string.Empty;

            List<FileClass> detected = files.Select(path =>
            {
                var file = new FileClass();
                file.CheckFile(path);
                return file;
            }).ToList();

            this.comboBox_Filename.ItemsSource = detected;
            this.comboBox_Filename.SelectedIndex = detected.Count > 0 ? 0 : -1;
            ShowFile(SelectedFile);
        }

#pragma warning disable WPF0001 // ThemeMode is marked as evaluation-only in .NET 10.
        private void button_Settings_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            var menu = button.ContextMenu;
            if (menu is null)
            {
                return;
            }

            var themeMenu = menu.Items.OfType<MenuItem>().FirstOrDefault(m => m.Header as string == "Theme");
            if (themeMenu is not null)
            {
                foreach (MenuItem item in themeMenu.Items.OfType<MenuItem>())
                {
                    item.IsChecked = ParseTheme(item.Tag as string) == Application.Current.ThemeMode;
                }
            }

            menu.PlacementTarget = button;
            menu.IsOpen = true;
        }

        private void themeMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.ThemeMode = ParseTheme((sender as MenuItem)?.Tag as string);
        }

        private static ThemeMode ParseTheme(string? tag) => tag switch
        {
            "Light" => ThemeMode.Light,
            "Dark" => ThemeMode.Dark,
            _ => ThemeMode.System,
        };
#pragma warning restore WPF0001

        private void AboutCommand_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            new AboutWindow { Owner = this }.ShowDialog();
        }
    }
}
