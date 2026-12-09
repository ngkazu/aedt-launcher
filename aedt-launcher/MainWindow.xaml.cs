using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace aedt_launcher
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static readonly RoutedUICommand QuitCommand = new RoutedUICommand("Quit", "QuitCommand", typeof(MainWindow));

        public MainWindow()
        {
            InitializeComponent();
        }

        private FileClass? SelectedFile => this.comboBox_Filename.SelectedItem as FileClass;

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            string[] args = System.Environment.GetCommandLineArgs();

            this.AllowDrop = true;

            this.textBox_Type.IsReadOnly = true;
            this.textBox_Version.IsReadOnly = true;

            this.button_Extract.IsEnabled = false;
            this.button_Launch.IsEnabled = false;
            this.comboBox_Version.IsEnabled = false;

            if (args.Length > 1)
            {
                checkFile(args[1..]);
            }
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            string[]? files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null) return;

            checkFile(files);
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

            file.ExtractSAversion();
            ShowFile(file);
        }

        private void button_Launch_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedFile is FileClass file && this.comboBox_Version.SelectedItem is InstalledApp app)
            {
                string? error = file.launchApplication(app);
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

        private void app_Exit()
        {
            Application.Current.Shutdown();
        }

        private void checkFile(string[] files)
        {
            if (files != null)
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
        }

        private void titleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void clsButton_Click(object sender, RoutedEventArgs e)
        {
            this.app_Exit();
        }

        private void QuitCommand_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            this.app_Exit();
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/ngkazu/aedt-launcher") { UseShellExecute = true });
        }

        private void minButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }
    }
}
