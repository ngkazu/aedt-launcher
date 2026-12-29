using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace aedt_launcher
{
    public partial class MainWindow
    {
        private readonly FileHistory history = new();
        private readonly CompositeCollection comboItems = new();
        private bool synchronizingSelection;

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
    }
}
