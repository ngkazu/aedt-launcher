using aedt_launcher;
using Xunit;

namespace aedt_launcher.Tests
{
    public class ReleaseNotesTests
    {
        [Fact]
        public void Parse_HeadingsAndBullets_ProducesBlocksInOrder()
        {
            IReadOnlyList<ReleaseNoteBlock> blocks = ReleaseNotesParser.Parse("# Title\n\n## v1\n### Features\n- First\n- Second\nPlain text");

            Assert.Collection(blocks,
                block => Assert.Equal((ReleaseNoteBlockKind.Heading, 1), (block.Kind, block.Level)),
                block => Assert.Equal((ReleaseNoteBlockKind.Heading, 2), (block.Kind, block.Level)),
                block => Assert.Equal((ReleaseNoteBlockKind.Heading, 3), (block.Kind, block.Level)),
                block => Assert.Equal(ReleaseNoteBlockKind.Bullet, block.Kind),
                block => Assert.Equal(ReleaseNoteBlockKind.Bullet, block.Kind),
                block => Assert.Equal(ReleaseNoteBlockKind.Paragraph, block.Kind));
        }

        [Fact]
        public void Parse_ThematicBreak_IsSeparateFromBullets()
        {
            IReadOnlyList<ReleaseNoteBlock> blocks = ReleaseNotesParser.Parse("# Title\n---\n- Item");

            Assert.Collection(blocks,
                block => Assert.Equal(ReleaseNoteBlockKind.Heading, block.Kind),
                block => Assert.Equal(ReleaseNoteBlockKind.ThematicBreak, block.Kind),
                block => Assert.Equal(ReleaseNoteBlockKind.Bullet, block.Kind));
        }

        [Fact]
        public void Parse_InlineCodeAndLinks_SplitsIntoInlines()
        {
            IReadOnlyList<ReleaseNoteBlock> blocks = ReleaseNotesParser.Parse("- Use `code` see [docs](https://github.com/ngkazu/aedt-launcher/blob/main/README.md) (#105).");

            Assert.Collection(blocks[0].Inlines,
                inline => Assert.Equal((ReleaseNoteInlineKind.Text, "Use "), (inline.Kind, inline.Text)),
                inline => Assert.Equal((ReleaseNoteInlineKind.Code, "code"), (inline.Kind, inline.Text)),
                inline => Assert.Equal((ReleaseNoteInlineKind.Text, " see "), (inline.Kind, inline.Text)),
                inline =>
                {
                    Assert.Equal(ReleaseNoteInlineKind.Link, inline.Kind);
                    Assert.Equal("docs", inline.Text);
                    Assert.Equal("https://github.com/ngkazu/aedt-launcher/blob/main/README.md", inline.Url);
                },
                inline => Assert.Equal((ReleaseNoteInlineKind.Text, " (#105)."), (inline.Kind, inline.Text)));
        }

        [Theory]
        [InlineData("./RELEASE.ja.md", ReleaseNoteLinkAction.SwitchDocument, "RELEASE.ja.md")]
        [InlineData("./RELEASE.md", ReleaseNoteLinkAction.SwitchDocument, "RELEASE.md")]
        [InlineData("https://github.com/ngkazu/aedt-launcher/releases/tag/v0.3.2", ReleaseNoteLinkAction.OpenExternal, "https://github.com/ngkazu/aedt-launcher/releases/tag/v0.3.2")]
        [InlineData("https://evil.example/ngkazu/aedt-launcher/", ReleaseNoteLinkAction.None, null)]
        [InlineData("javascript:alert(1)", ReleaseNoteLinkAction.None, null)]
        public void Resolve_LinkTarget_ReturnsExpectedAction(string url, ReleaseNoteLinkAction expectedAction, string? expectedTarget)
        {
            ReleaseNoteLink link = ReleaseNotesLinks.Resolve(url);

            Assert.Equal((expectedAction, expectedTarget), (link.Action, link.Target));
        }

        [Theory]
        [InlineData("RELEASE.md")]
        [InlineData("RELEASE.ja.md")]
        public void ReleaseNotesFiles_AreEmbeddedInAssembly(string resourceName)
        {
            using Stream? stream = typeof(ReleaseNotesParser).Assembly.GetManifestResourceStream(resourceName);

            Assert.NotNull(stream);
        }
    }
}
