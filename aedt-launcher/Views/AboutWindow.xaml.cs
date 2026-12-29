using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows;

namespace aedt_launcher
{
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();
            this.versionText.Text = $"Version {GetBuildMetadata("Version")}";
            this.buildDateText.Text = $"{GetBuildMetadata("BuildDate")} UTC";
            this.repositoryUrlText.Text = ProjectLinks.Repository;
        }

        internal static string GetBuildMetadata(string key)
        {
            string? value = typeof(AboutWindow).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(attribute => attribute.Key == key)?.Value;

            return value ?? throw new InvalidOperationException($"Build metadata '{key}' is missing.");
        }

        private void GitHubButton_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo(ProjectLinks.Repository) { UseShellExecute = true });
        }

        private void developerLink_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/ngkazu") { UseShellExecute = true });
        }
    }
}
