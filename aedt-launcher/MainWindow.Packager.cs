using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace aedt_launcher
{
    public partial class MainWindow
    {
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
    }
}
