using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using aedt_launcher;
using Xunit;

namespace aedt_launcher.Tests
{
    public class InstalledAppsTests
    {
        [Fact]
        public void InstalledApps_Detect_ReadsRootVariablesAndSkipsMissingExecutables()
        {
            string aemRoot242 = @"C:\AnsysEM\v242\Win64";
            string awpRoot242 = @"C:\ANSYS Inc\v242";
            var variables = new[]
            {
                ("ANSYSEM_ROOT242", aemRoot242),
                ("ANSYSEM_ROOT251", @"C:\ANSYS Inc\v251\AnsysEM"),
                ("AWP_ROOT242", awpRoot242),
                ("PATH", @"C:\bin"),
            };
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                Path.Combine(aemRoot242, "ansysedt.exe"),
                Path.Combine(aemRoot242, "siwave.exe"),
                Path.Combine(awpRoot242, "Icepak", "bin", "icepak24.2win64.bat"),
            };

            var apps = InstalledApps.Detect(variables, existing.Contains);

            Assert.Equal(new[]
            {
                new InstalledApp(AppKind.Aedt, new ReleaseVersion(2024, 2), Path.Combine(aemRoot242, "ansysedt.exe")),
                new InstalledApp(AppKind.SIwave, new ReleaseVersion(2024, 2), Path.Combine(aemRoot242, "siwave.exe")),
                new InstalledApp(AppKind.Icepak, new ReleaseVersion(2024, 2), Path.Combine(awpRoot242, "Icepak", "bin", "icepak24.2win64.bat")),
            }, apps);
        }

        [Fact]
        public void InstalledApps_Detect_SkipsEmptyRootVariables()
        {
            var variables = new[]
            {
                ("ANSYSEM_ROOT242", string.Empty),
                ("AWP_ROOT242", "   "),
            };

            var apps = InstalledApps.Detect(variables, _ => true);

            Assert.Empty(apps);
        }

        [Theory]
        [InlineData("Aedt", "2023.1", new[] { "2024.2" })]
        [InlineData("Aedt", "2024.1", new[] { "2025.1", "2024.2" })]
        [InlineData("Aedt", "2025.1", new[] { "2025.1" })]
        [InlineData("Icepak", "24.2", new[] { "2024.2" })]
        public void InstalledApps_GetCandidates_FiltersByFileVersionRules(string kind, string fileVersion, string[] expected)
        {
            var candidates = InstalledApps.GetCandidates(Enum.Parse<FileKind>(kind), ReleaseVersion.Parse(fileVersion), InstalledForRuleTests());

            Assert.Equal(expected, candidates.Select(a => a.Display));
        }

        [Theory]
        [InlineData("2025.1", "2025.1")]
        [InlineData("2024.1", "2024.2")]
        [InlineData("2026.1", "2025.1")]
        public void InstalledApps_SelectDefault_PrefersSameVersionThenLatestUpTo2024_2(string fileVersion, string expected)
        {
            var file = ReleaseVersion.Parse(fileVersion);
            var candidates = InstalledApps.GetCandidates(FileKind.SIwave, file, InstalledForRuleTests());

            Assert.Equal(expected, InstalledApps.SelectDefault(file, candidates)?.Display);
        }

        private static IReadOnlyList<InstalledApp> InstalledForRuleTests() => new[]
        {
            new InstalledApp(AppKind.Aedt, new ReleaseVersion(2024, 2), "aedt-2024.2"),
            new InstalledApp(AppKind.Aedt, new ReleaseVersion(2025, 1), "aedt-2025.1"),
            new InstalledApp(AppKind.SIwave, new ReleaseVersion(2024, 2), "siwave-2024.2"),
            new InstalledApp(AppKind.SIwave, new ReleaseVersion(2025, 1), "siwave-2025.1"),
            new InstalledApp(AppKind.Icepak, new ReleaseVersion(2024, 2), "icepak-2024.2"),
            new InstalledApp(AppKind.Icepak, new ReleaseVersion(2025, 1), "icepak-2025.1"),
        };
    }
}
