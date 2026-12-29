using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace aedt_launcher
{
    public partial class ReleaseNotesWindow : Window
    {
        private const string EnglishDocumentName = "RELEASE.md";
        private const double BodyFontSize = 11;

        public ReleaseNotesWindow()
        {
            InitializeComponent();
            ShowDocument(EnglishDocumentName);
        }

        private void ShowDocument(string documentName)
        {
            var document = new FlowDocument { PagePadding = new Thickness(4), FontSize = BodyFontSize };
            List? currentList = null;

            foreach (ReleaseNoteBlock block in ReleaseNotesParser.Parse(LoadEmbeddedText(documentName)))
            {
                if (block.Kind == ReleaseNoteBlockKind.Bullet)
                {
                    if (currentList is null)
                    {
                        currentList = new List { MarkerStyle = TextMarkerStyle.Disc, Margin = new Thickness(0, 2, 0, 2) };
                        document.Blocks.Add(currentList);
                    }

                    currentList.ListItems.Add(new ListItem(CreateParagraph(block)));
                    continue;
                }

                currentList = null;
                if (block.Kind == ReleaseNoteBlockKind.ThematicBreak)
                {
                    document.Blocks.Add(new BlockUIContainer(new Separator { Margin = new Thickness(0, 6, 0, 6) }));
                    continue;
                }

                document.Blocks.Add(CreateParagraph(block));
            }

            this.releaseNotesRichTextBox.Document = document;
        }

        private Paragraph CreateParagraph(ReleaseNoteBlock block)
        {
            var paragraph = new Paragraph { Margin = new Thickness(0, 2, 0, 2) };
            if (block.Kind == ReleaseNoteBlockKind.Heading)
            {
                paragraph.FontWeight = FontWeights.Bold;
                paragraph.FontSize = block.Level switch
                {
                    1 => 18,
                    2 => 14,
                    _ => 12,
                };
                paragraph.Margin = new Thickness(0, block.Level == 1 ? 4 : 12, 0, 4);
            }

            foreach (ReleaseNoteInline inline in block.Inlines)
            {
                paragraph.Inlines.Add(CreateInline(inline));
            }

            return paragraph;
        }

        private Inline CreateInline(ReleaseNoteInline inline)
        {
            switch (inline.Kind)
            {
                case ReleaseNoteInlineKind.Code:
                    return new Run(inline.Text) { FontFamily = new FontFamily("Consolas") };
                case ReleaseNoteInlineKind.Link:
                    return new Hyperlink(new Run(inline.Text)) { Tag = inline.Url, Foreground = new SolidColorBrush(Color.FromRgb(0x07, 0x59, 0xD6)) };
                default:
                    return new Run(inline.Text);
            }
        }

        private void releaseNotesRichTextBox_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            // The RichTextBox resets the cursor on every move, so the hand cursor is applied globally instead.
            Mouse.OverrideCursor = FindHyperlinkAt(e.GetPosition(releaseNotesRichTextBox)) is null ? null : Cursors.Hand;
        }

        private void releaseNotesRichTextBox_MouseLeave(object sender, MouseEventArgs e)
        {
            Mouse.OverrideCursor = null;
        }

        // Hit-testing on mouse up instead of Hyperlink.Click, because Click is not raised reliably for
        // hyperlinks without NavigateUri inside a RichTextBox.
        private void releaseNotesRichTextBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            Hyperlink? hyperlink = FindHyperlinkAt(e.GetPosition(releaseNotesRichTextBox));
            if (hyperlink is not { Tag: string url })
            {
                return;
            }

            OpenLink(url);
            e.Handled = true;
        }

        // Nearest-position hit testing also matches points beyond the end of a line, so the point must lie
        // between the link's start and end on its line. GetCharacterRect has zero width, so only X and Y are used.
        private Hyperlink? FindHyperlinkAt(Point point)
        {
            TextPointer? position = releaseNotesRichTextBox.GetPositionFromPoint(point, true);
            Hyperlink? hyperlink = FindHyperlink(position?.Parent);
            if (hyperlink is null)
            {
                return null;
            }

            Rect startRect = hyperlink.ElementStart.GetInsertionPosition(LogicalDirection.Forward).GetCharacterRect(LogicalDirection.Forward);
            Rect endRect = hyperlink.ElementEnd.GetInsertionPosition(LogicalDirection.Backward).GetCharacterRect(LogicalDirection.Backward);
            bool withinLine = point.Y >= startRect.Top && point.Y <= startRect.Bottom;
            bool withinText = point.X >= startRect.Left && point.X <= endRect.Left;
            return withinLine && withinText ? hyperlink : null;
        }

        private static Hyperlink? FindHyperlink(DependencyObject? element)
        {
            while (element is not null)
            {
                if (element is Hyperlink hyperlink)
                {
                    return hyperlink;
                }

                element = (element as FrameworkContentElement)?.Parent;
            }

            return null;
        }

        private void OpenLink(string url)
        {
            ReleaseNoteLink link = ReleaseNotesLinks.Resolve(url);
            switch (link.Action)
            {
                case ReleaseNoteLinkAction.SwitchDocument:
                    ShowDocument(link.Target!);
                    break;
                case ReleaseNoteLinkAction.OpenExternal:
                    Process.Start(new ProcessStartInfo(link.Target!) { UseShellExecute = true });
                    break;
            }
        }

        private static string LoadEmbeddedText(string documentName)
        {
            using Stream stream = typeof(ReleaseNotesWindow).Assembly.GetManifestResourceStream(documentName)
                ?? throw new InvalidOperationException($"Release notes resource '{documentName}' is missing.");
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }
    }
}
