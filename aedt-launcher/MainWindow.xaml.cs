using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace aedt_launcher
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static readonly RoutedUICommand AboutCommand = new RoutedUICommand("About", "AboutCommand", typeof(MainWindow));

        private readonly FileHistory history = new();
        private readonly CompositeCollection comboItems = new();
        private FileClass? selectedFile;
        private bool synchronizingSelection;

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

        private string? latestReleaseUrl;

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

        private void comboBox_Filename_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.OfType<ClearHistoryEntry>().Any())
            {
                synchronizingSelection = true;
                comboBox_Filename.SelectedItem = selectedFile;
                comboBox_Filename.Text = selectedFile?.HistoryPath ?? string.Empty;
                synchronizingSelection = false;
                return;
            }

            FileClass? file = e.AddedItems.OfType<FileClass>().FirstOrDefault();
            if (file is null) return;

            selectedFile = file;
            RefreshHistoryView(false, string.Empty);
            this.textBlock_Status.Text = string.Empty;
            ShowFile(file);
        }

        private void comboBox_Filename_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (synchronizingSelection || selectedFile is null) return;
            if (comboBox_Filename.SelectedItem is ClearHistoryEntry) return;
            TextBox? editor = comboBox_Filename.Template.FindName("PART_EditableTextBox", comboBox_Filename) as TextBox;
            if (editor is null || !editor.IsKeyboardFocused) return;
            if (comboBox_Filename.SelectedItem is FileClass chosen
                && string.Equals(editor.Text, chosen.HistoryPath, System.StringComparison.Ordinal))
            {
                return;
            }

            string typed = editor.Text;
            int caret = editor.CaretIndex;
            RefreshHistoryView(true, typed);
            if (editor.Text != typed)
            {
                Dispatcher.BeginInvoke(new System.Action(() => RestoreSearchText(editor, typed, caret)),
                    System.Windows.Threading.DispatcherPriority.Background);
            }
            if (history.HasVisibleItems)
            {
                comboBox_Filename.IsDropDownOpen = true;
            }
        }

        // Deferred so that WPF finishes applying the keystroke before the text is rewritten.
        private void RestoreSearchText(TextBox editor, string typed, int caret)
        {
            synchronizingSelection = true;
            editor.Text = typed;
            editor.CaretIndex = System.Math.Min(caret, typed.Length);
            synchronizingSelection = false;
        }

        // Typing over a displayed selected path starts a fresh search instead of inserting into the path.
        // The typed text is written directly so WPF's own insertion (which can leave the text selected) is skipped.
        private void comboBox_Filename_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            TextBox? editor = comboBox_Filename.Template.FindName("PART_EditableTextBox", comboBox_Filename) as TextBox;
            if (editor is null || !editor.IsKeyboardFocused) return;
            if (comboBox_Filename.SelectedItem is not FileClass chosen
                || !string.Equals(editor.Text, chosen.HistoryPath, System.StringComparison.Ordinal)) return;

            e.Handled = true;
            synchronizingSelection = true;
            comboBox_Filename.SelectedItem = null;
            editor.Text = e.Text;
            editor.CaretIndex = editor.Text.Length;
            synchronizingSelection = false;
            RefreshHistoryView(true, editor.Text);
            if (history.HasVisibleItems)
            {
                comboBox_Filename.IsDropDownOpen = true;
            }
            Dispatcher.BeginInvoke(new System.Action(() => editor.Select(editor.Text.Length, 0)),
                System.Windows.Threading.DispatcherPriority.Background);
        }

        private void comboBox_Filename_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;

            string typed = comboBox_Filename.Text;
            FileClass? match = comboBox_Filename.SelectedItem is FileClass chosen
                && string.Equals(typed, chosen.HistoryPath, System.StringComparison.Ordinal)
                ? chosen
                : history.FindFirstMatch(typed);
            if (match is null)
            {
                match = selectedFile;
            }
            if (match is not null)
            {
                SelectFile(match);
            }
            comboBox_Filename.IsDropDownOpen = false;
            e.Handled = true;
        }

        private void clearHistoryBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            ClearHistory();
        }

        private void ClearHistory()
        {
            synchronizingSelection = true;
            history.Clear();
            comboBox_Filename.SelectedItem = null;
            comboBox_Filename.Text = string.Empty;
            selectedFile = null;
            RefreshHistoryView(false, string.Empty);
            synchronizingSelection = false;
            comboBox_Filename.IsDropDownOpen = false;
            ShowFile(null);

            if (comboBox_Filename.Template.FindName("PART_EditableTextBox", comboBox_Filename) is TextBox editor)
            {
                editor.Focus();
                editor.CaretIndex = 0;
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

            List<FileClass> detected = files.Distinct(System.StringComparer.OrdinalIgnoreCase).Select(path =>
            {
                var file = new FileClass();
                file.CheckFile(path);
                return file;
            }).ToList();

            history.AddRecent(detected);

            if (detected.Count > 0)
            {
                SelectFile(detected[0]);
            }
        }

        private void RefreshHistoryView(bool isFiltering, string search)
        {
            bool previous = synchronizingSelection;
            synchronizingSelection = true;
            history.Refresh(isFiltering, search);
            synchronizingSelection = previous;
        }
        private void SelectFile(FileClass file)
        {
            selectedFile = file;
            synchronizingSelection = true;
            RefreshHistoryView(false, string.Empty);
            comboBox_Filename.SelectedItem = file;
            comboBox_Filename.Text = file.HistoryPath;
            synchronizingSelection = false;
            this.textBlock_Status.Text = string.Empty;
            ShowFile(file);
        }

        private void AttachSearchEditorHandlers()
        {
            comboBox_Filename.ApplyTemplate();
            if (comboBox_Filename.Template.FindName("PART_EditableTextBox", comboBox_Filename) is not TextBox editor)
            {
                return;
            }

            editor.PreviewMouseLeftButtonDown += (_, _) =>
            {
                Dispatcher.BeginInvoke(() => editor.SelectAll());
            };
            editor.GotKeyboardFocus += (_, _) =>
            {
                Dispatcher.BeginInvoke(() => editor.SelectAll());
            };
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

        private void ShowPackager(FileClass file)
        {
            bool isIcepak = file.FileType == FileKind.Icepak;
            bool isGeneric = file.FileType is FileKind.File or FileKind.Folder;
            bool visible = isIcepak || isGeneric;
            this.expander_PackTzr.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (!visible) return;

            this.expander_PackTzr.Header = isIcepak ? "Pack tzr" : "Compression";
            this.textBlock_SolutionLabel.Text = isIcepak ? "Solution ID" : "Compression Format";
            this.button_PackTzr.ToolTip = isIcepak ? "Pack" : "Compress";

            if (isIcepak)
            {
                IReadOnlyList<string> ids = IcepakPackager.GetSolutionIds(file.FileName);
                this.comboBox_SolutionId.ItemsSource = new[] { IcepakPackager.Main, IcepakPackager.All }.Concat(ids).ToList();
            }
            else
            {
                this.comboBox_SolutionId.ItemsSource = GenericCompressor.GetFormats(isFolder: file.FileType == FileKind.Folder);
            }

            this.comboBox_SolutionId.SelectedIndex = 0;
            UpdatePackagerOutput();
        }

        private void comboBox_SolutionId_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePackagerOutput();
        }

        private void UpdatePackagerOutput()
        {
            if (SelectedFile is not { } file || this.comboBox_SolutionId.SelectedItem is not string selection)
            {
                this.textBlock_Output.Text = string.Empty;
                return;
            }

            if (file.FileType == FileKind.Icepak)
            {
                if (selection == IcepakPackager.All)
                {
                    int count = IcepakPackager.GetSolutionIds(file.FileName).Count + 1;
                    this.textBlock_Output.Text = $"Output: {Path.GetFileName(IcepakPackager.GetOutputPath(file.FileName, IcepakPackager.Main))} (+{count - 1} files)";
                    this.textBlock_Output.ToolTip = string.Join(
                        System.Environment.NewLine,
                        new[] { IcepakPackager.Main }.Concat(IcepakPackager.GetSolutionIds(file.FileName))
                            .Select(id => IcepakPackager.GetOutputPath(file.FileName, id)));
                    return;
                }

                string icepakOutput = IcepakPackager.GetOutputPath(file.FileName, selection);
                this.textBlock_Output.Text = $"Output: {Path.GetFileName(icepakOutput)}";
                this.textBlock_Output.ToolTip = icepakOutput;
                return;
            }

            if (file.FileType is FileKind.File or FileKind.Folder)
            {
                string output = GenericCompressor.GetOutputPath(file.FileName, selection);
                this.textBlock_Output.Text = $"Output: {Path.GetFileName(output)}";
                this.textBlock_Output.ToolTip = output;
                return;
            }

            this.textBlock_Output.Text = string.Empty;
        }

        private void button_PackTzr_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedFile is not { } file || this.comboBox_SolutionId.SelectedItem is not string selection)
            {
                return;
            }

            try
            {
                if (file.FileType == FileKind.Icepak)
                {
                    IReadOnlyList<string> outputs = IcepakPackager.Pack(file.FileName, selection);
                    this.textBlock_Status.Text = outputs.Count == 1
                        ? $"Packed: {Path.GetFileName(outputs[0])}"
                        : $"Packed {outputs.Count} tzr files.";
                }
                else if (file.FileType is FileKind.File or FileKind.Folder)
                {
                    string output = GenericCompressor.Compress(file.FileName, selection);
                    this.textBlock_Status.Text = $"Compressed: {Path.GetFileName(output)}";
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                this.textBlock_Status.Text = $"Failed to pack: {ex.Message}";
            }
        }

        private void expander_PackTzr_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateExpanderChevron();
        }

        private void expander_PackTzr_Expanded(object sender, RoutedEventArgs e)
        {
            UpdateExpanderChevron();
        }

        private void expander_PackTzr_Collapsed(object sender, RoutedEventArgs e)
        {
            UpdateExpanderChevron();
        }

        private void UpdateExpanderChevron()
        {
            if (FindNamedVisualChild<System.Windows.Shapes.Path>(expander_PackTzr, "arrow") is not { } arrow)
            {
                return;
            }

            arrow.RenderTransform = new RotateTransform(expander_PackTzr.IsExpanded ? 180 : 0, 4, 4);
        }

        private static T? FindNamedVisualChild<T>(DependencyObject parent, string name) where T : FrameworkElement
        {
            int childCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int index = 0; index < childCount; index++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, index);
                if (child is T { Name: var childName } element && childName == name)
                {
                    return element;
                }

                T? descendant = FindNamedVisualChild<T>(child, name);
                if (descendant is not null)
                {
                    return descendant;
                }
            }
            return null;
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

            foreach (MenuItem item in this.menuItem_Theme.Items.OfType<MenuItem>())
            {
                item.IsChecked = ParseTheme(item.Tag as string) == Application.Current.ThemeMode;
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

        private void releaseNotesMenuItem_Click(object sender, RoutedEventArgs e)
        {
            new ReleaseNotesWindow { Owner = this }.ShowDialog();
        }

        private void AboutCommand_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            new AboutWindow { Owner = this }.ShowDialog();
        }
    }
}
