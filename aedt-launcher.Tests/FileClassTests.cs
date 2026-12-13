using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using aedt_launcher;
using SharpCompress.Common;
using SharpCompress.Readers.Tar;
using SharpCompress.Writers;
using SharpCompress.Writers.Tar;
using Xunit;

namespace aedt_launcher.Tests
{
    public class FileClassTests : IDisposable
    {
        private readonly string tempDir = Path.Combine(Path.GetTempPath(), "aedt-launcher-tests-" + Guid.NewGuid().ToString("N"));

        public FileClassTests()
        {
            Directory.CreateDirectory(tempDir);
        }

        public void Dispose()
        {
            Directory.Delete(tempDir, recursive: true);
        }

        [Theory]
        [InlineData(new[] { "ICEPAK", "2019", "Icepak", "19.0" }, "19.0")]
        [InlineData(new[] { "a", "b", "19.1" }, "19.1")]
        [InlineData(new[] { "a", "b" }, null)]
        [InlineData(new[] { "a", "b", "Icepak" }, null)]
        public void ParseIcepakVersion_ReturnsExpectedVersion(string[] input, string? expected)
        {
            Assert.Equal(expected, FileDetector.ParseIcepakVersion(input));
        }

        [Fact]
        public void CheckFile_SIwaveFile_ReadsDbVersion()
        {
            string path = Path.Combine(tempDir, "board.siw");
            File.WriteAllText(path, "DB_VERSION 2019.1\n");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.SIwave, file.FileType);
            Assert.Equal("2019.1", file.FileVersion);
        }

        [Fact]
        public void LaunchApplication_MissingExecutable_ReturnsErrorMessage()
        {
            string path = Path.Combine(tempDir, "project.aedt");
            File.WriteAllText(path, "begin 'Desktop'\n\t2019,1\n");

            var file = new FileClass();
            file.CheckFile(path);
            var app = new InstalledApp(AppKind.Aedt, new ReleaseVersion(2019, 1), Path.Combine(tempDir, "missing.exe"));

            Assert.NotNull(file.LaunchApplication(app));
        }

        [Fact]
        public void CheckFile_AedtFile_ReadsVersionAfterDesktopLine()
        {
            string path = Path.Combine(tempDir, "project.aedt");
            File.WriteAllText(path, "begin 'Desktop'\n\t2019,1\n");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.Aedt, file.FileType);
            Assert.Equal("2019.1", file.FileVersion);
        }

        [Fact]
        public void CheckFile_AedtzWithProjectAedt_ReadsVersionInMemory()
        {
            string path = Path.Combine(tempDir, "project.aedtz");
            CreateZip(path, ("metadata.txt", "x"), ("$PROJECTDIR/project.aedt", "begin 'Desktop'\n\t2019,1\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.AedtArchive, file.FileType);
            Assert.Equal("2019.1", file.FileVersion);
            Assert.Equal(path, file.FileName);
        }

        [Fact]
        public void CheckFile_AedtzWithoutProjectAedt_LeavesTypeNone()
        {
            string path = Path.Combine(tempDir, "project.aedtz");
            CreateZip(path, ("other/project.aedt", "begin 'Desktop'\n\t2019,1\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.None, file.FileType);
        }

        [Fact]
        public void CheckFile_NonZipAedtz_LeavesTypeNone()
        {
            string path = Path.Combine(tempDir, "broken.aedtz");
            File.WriteAllText(path, "not a zip file");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.None, file.FileType);
        }

        [Fact]
        public void CheckFile_SiwzWithSiwInSubfolder_ReadsDbVersionInMemory()
        {
            string path = Path.Combine(tempDir, "board.siwz");
            CreateZip(path, ("metadata.txt", "x"), ("job/board.siw", "DB_VERSION 2026.1\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.SIwaveArchive, file.FileType);
            Assert.Equal("2026.1", file.FileVersion);
            Assert.Equal(path, file.FileName);
        }

        [Fact]
        public void CheckFile_SiwzWithoutSiw_LeavesTypeNone()
        {
            string path = Path.Combine(tempDir, "board.siwz");
            CreateZip(path, ("job/board.txt", "DB_VERSION 2026.1\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.None, file.FileType);
        }

        [Fact]
        public void CheckFile_IcepakDirectory_ReadsVersionFromModelFile()
        {
            string dir = Path.Combine(tempDir, "packfolder");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "model"), "ICEPAK 2019 Icepak 19.0\n");

            var file = new FileClass();
            file.CheckFile(dir);

            Assert.Equal(FileKind.Icepak, file.FileType);
            Assert.Equal("19.0", file.FileVersion);
        }

        [Fact]
        public void CheckFile_UnsupportedExtension_LeavesTypeNone()
        {
            string path = Path.Combine(tempDir, "readme.txt");
            File.WriteAllText(path, "DB_VERSION 2019.1\n");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.None, file.FileType);
            Assert.Equal("None", file.FileVersion);
        }

        [Fact]
        public void CheckFile_NonGzipTgz_LeavesTypeNone()
        {
            string path = Path.Combine(tempDir, "broken.tgz");
            File.WriteAllText(path, "not a gzip file");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.None, file.FileType);
        }

        [Fact]
        public void Unpack_NonGzipTgz_SetsTypeToError()
        {
            string path = Path.Combine(tempDir, "broken.tgz");
            File.WriteAllText(path, "not a gzip file");

            var file = new FileClass();
            file.CheckFile(path);
            file.Unpack();

            Assert.Equal(FileKind.Error, file.FileType);
        }

        [Fact]
        public void Unpack_ValidPackfile_ExtractsEntriesNextToPackfile()
        {
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("job/model", "ICEPAK 2019 Icepak 19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);
            file.Unpack();

            Assert.Equal(FileKind.IcepakPackfile, file.FileType);
            Assert.Equal("ICEPAK 2019 Icepak 19.0\n", File.ReadAllText(Path.Combine(tempDir, "job", "model")));
        }

        [Fact]
        public void ToString_AfterCheckFile_ReturnsFileName()
        {
            string path = Path.Combine(tempDir, "project.aedt");
            File.WriteAllText(path, "begin 'Desktop'\n\t2019,1\n");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(path, file.ToString());
        }

        [Fact]
        public void CheckFile_MissingPath_LeavesTypeNone()
        {
            var file = new FileClass();
            file.CheckFile(Path.Combine(tempDir, "missing.siw"));

            Assert.Equal(FileKind.None, file.FileType);
        }

        [Fact]
        public void CheckFile_UppercaseExtension_IsRecognized()
        {
            string path = Path.Combine(tempDir, "BOARD.SIW");
            File.WriteAllText(path, "DB_VERSION 2019.1\n");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.SIwave, file.FileType);
        }

        [Fact]
        public void CheckFile_PackfileWithModelAndSuffixedModel_PrefersModel()
        {
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("job/a.model", "ICEPAK 2019 Icepak 18.0\n"), ("job/model", "ICEPAK 2019 Icepak 19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.IcepakPackfile, file.FileType);
            Assert.Equal("19.0", file.FileVersion);
        }

        [Fact]
        public void CheckFile_PackfileWithOnlySuffixedModel_UsesSuffixedModel()
        {
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("job/a.model", "ICEPAK 2019 Icepak 18.0\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.IcepakPackfile, file.FileType);
            Assert.Equal("18.0", file.FileVersion);
        }

        [Fact]
        public void CheckFile_PackfileWithXmodelOnly_LeavesTypeNone()
        {
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("job/xmodel", "ICEPAK 2019 Icepak 19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.None, file.FileType);
        }

        [Theory]
        [InlineData("Icepak", "Classic Icepak")]
        [InlineData("IcepakPackfile", "Classic Icepak")]
        [InlineData("AedtArchive", "AEDT")]
        [InlineData("SIwaveArchive", "SIwave")]
        public void GetTypeName_UsesGuiDisplayNames(string kind, string expected)
        {
            Assert.Equal(expected, FileClass.GetTypeName(Enum.Parse<FileKind>(kind)));
        }

        [Fact]
        public void GetSolutionIds_ReturnsOnlyPairedModelsInNameOrder()
        {
            string dir = Path.Combine(tempDir, "project");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "model"), "main-model");
            File.WriteAllText(Path.Combine(dir, "z.model"), "z-model");
            File.WriteAllText(Path.Combine(dir, "z.problem"), "z-problem");
            File.WriteAllText(Path.Combine(dir, "a.model"), "a-model");
            File.WriteAllText(Path.Combine(dir, "a.problem"), "a-problem");
            File.WriteAllText(Path.Combine(dir, "unpaired.model"), "unpaired");

            Assert.Equal(new[] { "a", "z" }, IcepakPackager.GetSolutionIds(dir));
        }

        [Fact]
        public void Pack_SolutionPackfile_RenamesModelAndProblemWithoutChangingSources()
        {
            string dir = Path.Combine(tempDir, "project");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "model"), "main-model");
            File.WriteAllText(Path.Combine(dir, "problem"), "main-problem");
            File.WriteAllText(Path.Combine(dir, "solution.model"), "solution-model");
            File.WriteAllText(Path.Combine(dir, "solution.problem"), "solution-problem");
            File.WriteAllText(Path.Combine(dir, "job"), "job-data");
            File.WriteAllText(Path.Combine(dir, "mesh.bool"), "bool-data");
            File.WriteAllText(Path.Combine(dir, "notes.txt"), "excluded");

            string output = Assert.Single(IcepakPackager.Pack(dir, "solution"));

            Assert.Equal(Path.Combine(tempDir, "project_solution.tzr"), output);
            Assert.Equal("solution-model", File.ReadAllText(Path.Combine(dir, "solution.model")));
            Assert.Equal("solution-problem", File.ReadAllText(Path.Combine(dir, "solution.problem")));
            Dictionary<string, string> entries = ReadPackfileEntries(output);
            Assert.Equal("solution-model", entries["project_solution/model"]);
            Assert.Equal("solution-problem", entries["project_solution/problem"]);
            Assert.Equal("job-data", entries["project_solution/job"]);
            Assert.Equal("bool-data", entries["project_solution/mesh.bool"]);
            Assert.DoesNotContain("project_solution/notes.txt", entries.Keys);
        }

        [Fact]
        public void Pack_All_CreatesMainAndEachPairedSolution()
        {
            string dir = Path.Combine(tempDir, "project");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "model"), "main-model");
            File.WriteAllText(Path.Combine(dir, "problem"), "main-problem");
            File.WriteAllText(Path.Combine(dir, "a.model"), "a-model");
            File.WriteAllText(Path.Combine(dir, "a.problem"), "a-problem");
            File.WriteAllText(Path.Combine(dir, "b.model"), "b-model");
            File.WriteAllText(Path.Combine(dir, "b.problem"), "b-problem");

            string[] outputs = IcepakPackager.Pack(dir, IcepakPackager.All).ToArray();

            Assert.Equal(new[]
            {
                Path.Combine(tempDir, "project_main.tzr"),
                Path.Combine(tempDir, "project_a.tzr"),
                Path.Combine(tempDir, "project_b.tzr"),
            }, outputs);
            Assert.All(outputs, output => Assert.True(File.Exists(output)));
            Assert.Equal("main-model", ReadPackfileEntries(outputs[0])["project_main/model"]);
            Assert.Equal("a-model", ReadPackfileEntries(outputs[1])["project_a/model"]);
            Assert.Equal("b-model", ReadPackfileEntries(outputs[2])["project_b/model"]);
        }

        [Theory]
        [InlineData("2024.2", 2024, 2)]
        [InlineData("24.2", 2024, 2)]
        [InlineData("19.0", 2019, 0)]
        public void ReleaseVersion_Parse_NormalizesTwoDigitYear(string text, int year, int release)
        {
            Assert.Equal(new ReleaseVersion(year, release), ReleaseVersion.Parse(text));
        }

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

        private static void CreateZip(string path, params (string Name, string Content)[] entries)
        {
            using var fileStream = File.Create(path);
            using var zip = new ZipArchive(fileStream, ZipArchiveMode.Create);
            foreach (var (name, content) in entries)
            {
                using var entryStream = zip.CreateEntry(name).Open();
                entryStream.Write(Encoding.UTF8.GetBytes(content));
            }
        }

        private static void CreatePackfile(string path, params (string Name, string Content)[] entries)
        {
            using var fileStream = File.Create(path);
            using var gzStream = new GZipStream(fileStream, CompressionLevel.Optimal);
            using var tarWriter = new TarWriter(gzStream, new TarWriterOptions(CompressionType.None, true));
            foreach (var (name, content) in entries)
            {
                using var data = new MemoryStream(Encoding.UTF8.GetBytes(content));
                tarWriter.Write(name, data, DateTime.Now);
            }
        }

        private static Dictionary<string, string> ReadPackfileEntries(string path)
        {
            var entries = new Dictionary<string, string>(StringComparer.Ordinal);
            using var fileStream = File.OpenRead(path);
            using var reader = TarReader.OpenReader(fileStream);
            while (reader.MoveToNextEntry())
            {
                using var entryStream = reader.OpenEntryStream();
                using var streamReader = new StreamReader(entryStream);
                entries[reader.Entry.Key ?? string.Empty] = streamReader.ReadToEnd();
            }
            return entries;
        }
    }
}
