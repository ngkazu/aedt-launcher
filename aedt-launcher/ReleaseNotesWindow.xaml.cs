using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace aedt_launcher
{
    public partial class ReleaseNotesWindow : Window
    {
        private const string EnglishDocumentName = "RELEASE.md";

        public ReleaseNotesWindow()
        {
            InitializeComponent();
            ShowDocument(EnglishDocumentName);
        }

        private void ShowDocument(string documentName)
        {
            var document = new FlowDocument { PagePadding = new Thickness(4) };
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
                    1 => 20,
                    2 => 16,
                    _ => 14,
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
                    var hyperlink = new Hyperlink(new Run(inline.Text)) { Tag = inline.Url, Foreground = new SolidColorBrush(Color.FromRgb(0x07, 0x59, 0xD6)) };
                    hyperlink.Click += Hyperlink_Click;
                    return hyperlink;
                default:
                    return new Run(inline.Text);
            }
        }

        private void Hyperlink_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Hyperlink { Tag: string url })
            {
                return;
            }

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
