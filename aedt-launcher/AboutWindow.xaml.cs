using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Navigation;

namespace aedt_launcher
{
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();
            this.versionText.Text = $"Version: {GetBuildMetadata("Version")}";
            this.buildDateText.Text = $"Build date/time: {GetBuildMetadata("BuildDate")} UTC";
        }

        private static string GetBuildMetadata(string key)
        {
            string? value = typeof(AboutWindow).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(attribute => attribute.Key == key)?.Value;

            return value ?? throw new InvalidOperationException($"Build metadata '{key}' is missing.");
        }

        private void GitHubLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
    }
}
