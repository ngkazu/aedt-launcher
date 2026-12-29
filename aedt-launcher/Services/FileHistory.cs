using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;

namespace aedt_launcher
{
    /// <summary>
    /// Recently opened files, with the search filter applied to the view used by the history ComboBox.
    /// </summary>
    internal sealed class FileHistory
    {
        private const int MaximumItems = 50;

        private readonly ObservableCollection<FileClass> items = new();
        private bool filtering;
        private string searchText = string.Empty;

        public FileHistory()
        {
            View = CollectionViewSource.GetDefaultView(items);
            View.Filter = FilterItem;
        }

        public ICollectionView View { get; }

        public bool HasVisibleItems => View.Cast<FileClass>().Any();

        /// <summary>
        /// Moves the given files to the top of the history, replacing entries with the same path.
        /// </summary>
        public void AddRecent(IReadOnlyList<FileClass> files)
        {
            foreach (FileClass file in files)
            {
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(items[i].HistoryPath, file.HistoryPath, StringComparison.OrdinalIgnoreCase))
                    {
                        items.RemoveAt(i);
                    }
                }
            }
            for (int i = 0; i < files.Count && i < MaximumItems; i++)
            {
                items.Insert(i, files[i]);
            }
            while (items.Count > MaximumItems)
            {
                items.RemoveAt(items.Count - 1);
            }
        }

        public void Clear()
        {
            items.Clear();
        }

        /// <summary>
        /// Returns the first history entry whose path contains <paramref name="text"/>, ignoring case.
        /// </summary>
        public FileClass? FindFirstMatch(string text)
        {
            return items.FirstOrDefault(file => file.HistoryPath.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Applies or clears the search filter. Callers must guard selection changes that this triggers.
        /// </summary>
        public void Refresh(bool isFiltering, string search)
        {
            filtering = isFiltering;
            searchText = search;
            View.Refresh();
        }

        private bool FilterItem(object item)
        {
            if (!filtering || string.IsNullOrEmpty(searchText)) return true;
            return item is FileClass file
                && file.HistoryPath.Contains(searchText, StringComparison.OrdinalIgnoreCase);
        }
    }
}
