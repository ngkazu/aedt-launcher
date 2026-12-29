using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace aedt_launcher
{
    public enum ReleaseNoteBlockKind
    {
        Heading,
        Paragraph,
        Bullet,
        ThematicBreak,
    }

    public enum ReleaseNoteInlineKind
    {
        Text,
        Code,
        Link,
    }

    public sealed record ReleaseNoteInline(ReleaseNoteInlineKind Kind, string Text, string? Url = null);

    public sealed record ReleaseNoteBlock(ReleaseNoteBlockKind Kind, IReadOnlyList<ReleaseNoteInline> Inlines, int Level = 0);

    public enum ReleaseNoteLinkAction
    {
        None,
        SwitchDocument,
        OpenExternal,
    }

    public sealed record ReleaseNoteLink(ReleaseNoteLinkAction Action, string? Target = null);

    // Supports only the Markdown subset used by RELEASE.md: headings (#-###), bullets (-), inline code and links.
    public static class ReleaseNotesParser
    {
        private static readonly Regex HeadingPattern = new(@"^(#{1,3})\s+(.*)$");
        private static readonly Regex BulletPattern = new(@"^-\s+(.*)$");
        private static readonly Regex ThematicBreakPattern = new(@"^-{3,}$");
        private static readonly Regex InlinePattern = new(@"\[(?<linkText>[^\]]+)\]\((?<url>[^)\s]+)\)|`(?<code>[^`]+)`");

        public static IReadOnlyList<ReleaseNoteBlock> Parse(string markdown)
        {
            var blocks = new List<ReleaseNoteBlock>();
            foreach (string rawLine in markdown.Split('\n'))
            {
                string line = rawLine.TrimEnd('\r', ' ', '\t');
                if (line.Length == 0)
                {
                    continue;
                }

                Match heading = HeadingPattern.Match(line);
                if (heading.Success)
                {
                    blocks.Add(new ReleaseNoteBlock(ReleaseNoteBlockKind.Heading, ParseInlines(heading.Groups[2].Value), heading.Groups[1].Length));
                    continue;
                }

                if (ThematicBreakPattern.IsMatch(line))
                {
                    blocks.Add(new ReleaseNoteBlock(ReleaseNoteBlockKind.ThematicBreak, []));
                    continue;
                }

                Match bullet = BulletPattern.Match(line);
                if (bullet.Success)
                {
                    blocks.Add(new ReleaseNoteBlock(ReleaseNoteBlockKind.Bullet, ParseInlines(bullet.Groups[1].Value)));
                    continue;
                }

                blocks.Add(new ReleaseNoteBlock(ReleaseNoteBlockKind.Paragraph, ParseInlines(line)));
            }

            return blocks;
        }

        private static List<ReleaseNoteInline> ParseInlines(string text)
        {
            var inlines = new List<ReleaseNoteInline>();
            int position = 0;
            foreach (Match match in InlinePattern.Matches(text))
            {
                if (match.Index > position)
                {
                    inlines.Add(new ReleaseNoteInline(ReleaseNoteInlineKind.Text, text[position..match.Index]));
                }

                if (match.Groups["code"].Success)
                {
                    inlines.Add(new ReleaseNoteInline(ReleaseNoteInlineKind.Code, match.Groups["code"].Value));
                }
                else
                {
                    inlines.Add(new ReleaseNoteInline(ReleaseNoteInlineKind.Link, match.Groups["linkText"].Value, match.Groups["url"].Value));
                }

                position = match.Index + match.Length;
            }

            if (position < text.Length)
            {
                inlines.Add(new ReleaseNoteInline(ReleaseNoteInlineKind.Text, text[position..]));
            }

            return inlines;
        }
    }

    public static class ReleaseNotesLinks
    {
        // Links are opened with ShellExecute, so only this project's GitHub pages are accepted (same policy as UpdateChecker).
        private const string TrustedUrlPrefix = "https://github.com/ngkazu/aedt-launcher/";

        private static readonly string[] LocalDocumentLinks = ["./RELEASE.md", "./RELEASE.ja.md", "RELEASE.md", "RELEASE.ja.md"];

        public static ReleaseNoteLink Resolve(string url)
        {
            if (url.StartsWith(TrustedUrlPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return new ReleaseNoteLink(ReleaseNoteLinkAction.OpenExternal, url);
            }

            if (Array.IndexOf(LocalDocumentLinks, url) >= 0)
            {
                return new ReleaseNoteLink(ReleaseNoteLinkAction.SwitchDocument, url.TrimStart('.', '/'));
            }

            return new ReleaseNoteLink(ReleaseNoteLinkAction.None);
        }
    }
}
