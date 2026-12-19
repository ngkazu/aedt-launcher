using aedt_launcher;
using Xunit;

namespace aedt_launcher.Tests
{
    public class UpdateCheckerTests
    {
        private const string ReleaseUrl = "https://github.com/ngkazu/aedt-launcher/releases/tag/v0.2.5";

        [Theory]
        [InlineData("0.2.4", "v0.2.5", UpdateStatus.Available)]
        [InlineData("0.2.4", "v0.10.0", UpdateStatus.Available)]
        [InlineData("0.2.4", "v0.2.4", UpdateStatus.UpToDate)]
        [InlineData("0.2.4", "v0.2.3", UpdateStatus.UpToDate)]
        [InlineData("0.2.4", "not-a-version", UpdateStatus.Failed)]
        public void Evaluate_ComparesReleaseWithCurrentVersion(string currentVersion, string tagName, UpdateStatus expected)
        {
            UpdateCheckResult result = UpdateChecker.Evaluate(currentVersion, tagName, ReleaseUrl);

            Assert.Equal(expected, result.Status);
        }

        [Fact]
        public void Evaluate_AvailableRelease_ReturnsVersionAndUrl()
        {
            UpdateCheckResult result = UpdateChecker.Evaluate("0.2.4", "v0.2.5", ReleaseUrl);

            Assert.Equal("0.2.5", result.LatestVersion);
            Assert.Equal(ReleaseUrl, result.ReleaseUrl);
        }

        [Theory]
        [InlineData("http://github.com/ngkazu/aedt-launcher/releases/tag/v0.2.5")]
        [InlineData("https://github.com/someone/aedt-launcher/releases/tag/v0.2.5")]
        [InlineData("https://evil.example/ngkazu/aedt-launcher/releases/tag/v0.2.5")]
        [InlineData("javascript:alert(1)")]
        [InlineData("")]
        public void Evaluate_UntrustedReleaseUrl_DropsUrlButKeepsStatus(string releaseUrl)
        {
            UpdateCheckResult result = UpdateChecker.Evaluate("0.2.4", "v0.2.5", releaseUrl);

            Assert.Equal(UpdateStatus.Available, result.Status);
            Assert.Null(result.ReleaseUrl);
        }
    }
}
