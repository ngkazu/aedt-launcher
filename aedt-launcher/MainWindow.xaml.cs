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

        aedt_launcher.FileClass icepak = new FileClass();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            string[] args = System.Environment.GetCommandLineArgs();

            this.AllowDrop = true;

            this.textBox_Filename.IsReadOnly = true;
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
            icepak.ExtractSAversion();
            this.textBox_Type.Text = FileClass.GetTypeName(icepak.FileType);
            this.textBox_Version.Text = icepak.FileVersion;

            if (icepak.FileType == FileKind.Error)
            {
                this.button_Extract.IsEnabled = false;
            }
            RefreshLaunchChoices();
        }

        private void button_Launch_Click(object sender, RoutedEventArgs e)
        {
            if (this.comboBox_Version.SelectedItem is InstalledApp app)
            {
                string? error = icepak.launchApplication(app);
                this.textBlock_Status.Text = error == null
                    ? $"Launched: {System.IO.Path.GetFileName(icepak.FileName)} ({app.Display})"
                    : $"Failed to launch: {error}";
            }
        }

        private void RefreshLaunchChoices()
        {
            IReadOnlyList<InstalledApp> candidates = icepak.LaunchCandidates;
            this.comboBox_Version.ItemsSource = candidates;
            this.comboBox_Version.SelectedItem = InstalledApps.SelectDefault(icepak.FileReleaseVersion, candidates);
            this.comboBox_Version.IsEnabled = candidates.Count > 0;
            this.comboBox_Version.ToolTip = candidates.Count == 0 && icepak.FileReleaseVersion != null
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
                foreach (var path in files)
                {
                    this.button_Extract.IsEnabled = false;
                    icepak.CheckFile(path);
                    this.textBox_Filename.Text = icepak.FileName;
                    this.textBox_Type.Text = FileClass.GetTypeName(icepak.FileType);
                    this.textBox_Version.Text = icepak.FileVersion;
                    this.button_Extract.IsEnabled = icepak.FileType == FileKind.IcepakPackfile;
                    RefreshLaunchChoices();
                }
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
