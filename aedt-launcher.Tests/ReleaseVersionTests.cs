using aedt_launcher;
using Xunit;

namespace aedt_launcher.Tests
{
    public class ReleaseVersionTests
    {
        [Theory]
        [InlineData("2024.2", 2024, 2)]
        [InlineData("24.2", 2024, 2)]
        [InlineData("19.0", 2019, 0)]
        public void ReleaseVersion_Parse_NormalizesTwoDigitYear(string text, int year, int release)
        {
            Assert.Equal(new ReleaseVersion(year, release), ReleaseVersion.Parse(text));
        }

        [Theory]
        [InlineData("None")]
        [InlineData("")]
        public void ReleaseVersion_Parse_ReturnsNullForNonVersionText(string text)
        {
            Assert.Null(ReleaseVersion.Parse(text));
        }
    }
}
