using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace aedt_launcher
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private FileClass? selectedFile;

        public MainWindow()
        {
            InitializeComponent();
            comboItems.Add(new ClearHistoryEntry());
            comboItems.Add(new CollectionContainer { Collection = history.View });
            comboBox_Filename.ItemsSource = comboItems;
            comboBox_Filename.AddHandler(
                TextBoxBase.TextChangedEvent,
                new TextChangedEventHandler(comboBox_Filename_TextChanged));
        }

        private FileClass? SelectedFile => selectedFile;

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            AttachSearchEditorHandlers();
            string[] args = System.Environment.GetCommandLineArgs();

            if (args.Length > 1)
            {
                CheckFiles(args[1..]);
            }

            _ = CheckForUpdatesAsync(manual: false);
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

        private void button_Unpack_Click(object sender, RoutedEventArgs e)
        {
            FileClass? file = SelectedFile;
            if (file == null) return;

            file.Unpack();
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

        private void ShowFile(FileClass? file)
        {
            this.comboBox_Filename.ToolTip = file?.HistoryPath;

            if (file == null)
            {
                ShowEmptyState();
                return;
            }

            ShowFileDetails(file);
            ShowPackager(file);
        }

        private void ShowEmptyState()
        {
            this.grid_EmptyHint.Visibility = Visibility.Visible;
            this.grid_Actions.Visibility = Visibility.Collapsed;
            this.expander_PackTzr.Visibility = Visibility.Collapsed;
            this.comboBox_Version.ItemsSource = null;
            this.comboBox_Version.IsEnabled = false;
            this.comboBox_Version.ToolTip = null;
            this.button_Launch.IsEnabled = false;
        }

        private void ShowFileDetails(FileClass file)
        {
            this.grid_EmptyHint.Visibility = Visibility.Collapsed;
            this.grid_Actions.Visibility = Visibility.Visible;
            this.textBlock_Status.Text = file.FileType switch
            {
                FileKind.Error => $"Could not read file: {file.FileVersion}",
                FileKind.None => "Unsupported file or folder",
                _ => string.Empty,
            };
            this.button_Unpack.Visibility = file.FileType is FileKind.IcepakPackfile or FileKind.Archive
                ? Visibility.Visible
                : Visibility.Collapsed;
            UpdateFileBadge(file);
            UpdateVersionChoices(file);
        }

        private void UpdateVersionChoices(FileClass file)
        {
            IReadOnlyList<InstalledApp> candidates = file.LaunchCandidates;
            this.comboBox_Version.ItemsSource = candidates;
            this.comboBox_Version.SelectedItem = InstalledApps.SelectDefault(file.FileReleaseVersion, candidates);
            this.comboBox_Version.IsEnabled = candidates.Count > 0;
            this.comboBox_Version.ToolTip = candidates.Count == 0 && file.FileReleaseVersion != null
                ? "No matching ANSYS version is installed"
                : null;
            this.button_Launch.IsEnabled = this.comboBox_Version.SelectedItem != null;
        }

        public void ReceiveFiles(string[] files)
        {
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            Activate();

            if (files.Length > 0)
            {
                CheckFiles(files);
            }
        }

        private void CheckFiles(string[] files)
        {
            this.textBlock_Status.Text = string.Empty;

            IReadOnlyList<InstalledApp> installed = InstalledApps.FromEnvironment();
            List<FileClass> detected = files.Distinct(System.StringComparer.OrdinalIgnoreCase).Select(path =>
            {
                var file = new FileClass(installed);
                file.CheckFile(path);
                return file;
            }).ToList();

            history.AddRecent(detected);

            if (detected.Count > 0)
            {
                SelectFile(detected[0]);
            }
        }

        private void UpdateFileBadge(FileClass file)
        {
            string typeName = FileClass.GetTypeName(file.FileType);
            bool hasKnownType = typeName is "Classic Icepak" or "AEDT" or "SIwave" or "3D Component" or "Encrypted 3D Component" or "Layout Component" or "ECAD Database" or "Archive" or "Folder" or "File";
            this.border_FileBadge.Visibility = hasKnownType ? Visibility.Visible : Visibility.Collapsed;
            if (!hasKnownType) return;

            this.textBlock_FileBadge.Text = file.FileType is FileKind.Folder or FileKind.File
                ? typeName
                : $"{typeName}  ·  {file.DisplayVersion}";
            this.border_FileBadge.Background = new SolidColorBrush(file.HasKnownDisplayVersion
                ? System.Windows.Media.Color.FromRgb(218, 235, 255)
                : System.Windows.Media.Color.FromRgb(92, 98, 108));
            this.border_FileBadge.BorderBrush = new SolidColorBrush(file.HasKnownDisplayVersion
                ? System.Windows.Media.Color.FromRgb(59, 130, 246)
                : System.Windows.Media.Color.FromRgb(110, 116, 126));
            this.textBlock_FileBadge.Foreground = new SolidColorBrush(file.HasKnownDisplayVersion
                ? System.Windows.Media.Color.FromRgb(26, 50, 82)
                : Colors.White);
        }
    }
}
