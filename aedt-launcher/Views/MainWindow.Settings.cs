using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace aedt_launcher
{
    public partial class MainWindow
    {
        public static readonly RoutedUICommand AboutCommand = new RoutedUICommand("About", "AboutCommand", typeof(MainWindow));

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
