using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Principal;
using System.Text;
using aedt_launcher;
using SharpCompress.Common;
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
        public void CheckFile_IcepakDirectoryWithRepeatedSpaces_ReadsVersionFromModelFile()
        {
            string dir = Path.Combine(tempDir, "packfolder");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "model"), "ICEPAK  2019 Icepak  19.0\n");

            var file = new FileClass();
            file.CheckFile(dir);

            Assert.Equal("19.0", file.FileVersion);
        }

        [Fact]
        public void CheckFile_PackfileWithRootLevelModel_UsesPackfileDirectory()
        {
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("model", "ICEPAK 2019 Icepak 19.0\n"));

            DetectedFile? detected = FileDetector.Detect(path);

            Assert.NotNull(detected);
            Assert.Equal(tempDir, detected.FilePath);
        }

        [Fact]
        public void CheckFile_PackfileModelWithRepeatedSpaces_ReadsVersion()
        {
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("job/model", "ICEPAK  2019 Icepak  19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal("19.0", file.FileVersion);
        }

        [Theory]
        [InlineData("project.aedt", "begin 'Desktop'\nno version\n")]
        [InlineData("board.siw", "DB_VERSION no version\n")]
        [InlineData("project.aedt", "begin 'Desktop'\n")]
        public void CheckFile_FileWithoutNumericVersion_LeavesTypeNone(string name, string content)
        {
            string path = Path.Combine(tempDir, name);
            File.WriteAllText(path, content);

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.None, file.FileType);
        }

        [Fact]
        public void CheckFile_UnsupportedExtension_DetectsAsGenericFile()
        {
            // Not a recognized project extension, and the content is not a
            // supported archive format either, so it is labeled as a plain file.
            string path = Path.Combine(tempDir, "readme.txt");
            File.WriteAllText(path, "DB_VERSION 2019.1\n");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.File, file.FileType);
            Assert.Equal("None", file.FileVersion);
        }

        [Fact]
        public void CheckFile_InvalidTgz_DetectsAsGenericFile()
        {
            // .tgz is no longer routed to CheckSAversion by extension, so it falls back
            // to archive-format sniffing; since the content isn't a valid archive either,
            // it is labeled as a plain file.
            string path = Path.Combine(tempDir, "broken.tgz");
            File.WriteAllText(path, "not a gzip file");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.File, file.FileType);
        }

        [Fact]
        public void CheckFile_ValidTgzPackfile_DetectsAsArchive()
        {
            // A .tgz file that happens to be a well-formed Icepak packfile is no longer
            // auto-promoted to IcepakPackfile; it is detected as a generic Tar+GZip
            // archive instead. Unpacking it and reopening the resulting folder is what
            // then detects it as Classic Icepak.
            string path = Path.Combine(tempDir, "packfile.tgz");
            CreatePackfile(path, ("model", "ICEPAK 2019 Icepak 19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.Archive, file.FileType);
            Assert.Equal("Tar + GZip", file.FileVersion);
        }

        [Fact]
        public void CheckFile_TarOnlyWithModel_DetectsAsArchiveNotIcepak()
        {
            // Only .tzr or content-sniffed Tar+GZip are eligible for the Icepak
            // packfile shortcut; a plain (uncompressed) tar with a "model" entry is
            // still just a generic archive.
            string path = Path.Combine(tempDir, "payload.dat");
            CreatePlainTar(path, ("model", "ICEPAK 2019 Icepak 19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.Archive, file.FileType);
            Assert.Equal("Tar Only", file.FileVersion);
        }

        [Fact]
        public void CheckFile_ZipWithUnknownExtension_DetectsAsZipArchive()
        {
            string path = Path.Combine(tempDir, "payload.bin");
            CreateZip(path, ("readme.txt", "x"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.Archive, file.FileType);
            Assert.Equal("ZIP", file.FileVersion);
        }

        [Fact]
        public void Unpack_GenericZipArchive_ExtractsEntriesNextToArchive()
        {
            string path = Path.Combine(tempDir, "payload.bin");
            CreateZip(path, ("notes/readme.txt", "hello"));

            var file = new FileClass();
            file.CheckFile(path);
            file.Unpack();

            Assert.Equal(FileKind.Archive, file.FileType);
            Assert.Equal("hello", File.ReadAllText(Path.Combine(tempDir, "notes", "readme.txt")));
        }

        [Fact]
        public void Unpack_GenericZipWithSpacesAndNonAsciiNames_ExtractsEntries()
        {
            string dir = Path.Combine(tempDir, "My Project 日本語");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "テスト ファイル.bin");
            CreateZip(path, ("notes 日本/読み取り 1.txt", "hello"));

            var file = new FileClass();
            file.CheckFile(path);
            file.Unpack();

            Assert.Equal(FileKind.Archive, file.FileType);
            Assert.Equal("hello", File.ReadAllText(Path.Combine(dir, "notes 日本", "読み取り 1.txt")));
        }

        [Fact]
        public void Unpack_PackfileInFolderWithSpacesAndNonAsciiNames_ExtractsEntries()
        {
            string dir = Path.Combine(tempDir, "My Project 日本語");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "テスト ファイル.tzr");
            CreatePackfile(path, ("job 1/model", "ICEPAK 2019 Icepak 19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);
            file.Unpack();

            Assert.Equal(FileKind.IcepakPackfile, file.FileType);
            Assert.Equal("ICEPAK 2019 Icepak 19.0\n", File.ReadAllText(Path.Combine(dir, "job 1", "model")));
        }

        [Fact]
        public void Unpack_NonGzipTgz_SetsTypeToError()
        {
            // Unpack() does not gate on FileType, so it still attempts to
            // extract the file and reports the failure independent of detection.
            string path = Path.Combine(tempDir, "broken.tgz");
            File.WriteAllText(path, "not a gzip file");

            var file = new FileClass();
            file.CheckFile(path);
            file.Unpack();

            Assert.Equal(FileKind.Error, file.FileType);
            Assert.Equal("None", file.FileVersion);
            Assert.False(string.IsNullOrEmpty(file.ErrorMessage));
        }

        [Fact]
        public void CheckFile_EmptyFolder_DetectsAsFolder()
        {
            string dir = Path.Combine(tempDir, "plainfolder");
            Directory.CreateDirectory(dir);

            var file = new FileClass();
            file.CheckFile(dir);

            Assert.Equal(FileKind.Folder, file.FileType);
        }

        [Fact]
        public void CheckFile_EdbDefFolderWithoutAedbExtension_DetectsAsEcadDatabase()
        {
            // edb.def detection no longer requires the folder to have an .aedb extension.
            string dir = Path.Combine(tempDir, "plainfolder");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "edb.def"), "$begin 'Hdr'\nVersion='14.2'\n$end 'Hdr'\n");

            var file = new FileClass();
            file.CheckFile(dir);

            Assert.Equal(FileKind.EcadDatabase, file.FileType);
            Assert.Equal("EDB 14.2", file.DisplayVersion);
        }

        [Fact]
        public void Unpack_PackfileWithPathTraversalEntry_SetsTypeToErrorAndWritesNothingOutside()
        {
            string escapedName = "escaped-" + Guid.NewGuid().ToString("N") + ".txt";
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("../" + escapedName, "outside"));

            var file = new FileClass();
            file.CheckFile(path);
            file.Unpack();

            Assert.Equal(FileKind.Error, file.FileType);
            Assert.False(File.Exists(Path.Combine(tempDir, "..", escapedName)));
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
        public void Unpack_UnsafeTopLevelFolderName_DoesNotExtract()
        {
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("a&echo X&b/model", "ICEPAK 2019 Icepak 19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);
            file.Unpack();

            Assert.Equal(FileKind.Error, file.FileType);
            Assert.False(Directory.Exists(Path.Combine(tempDir, "a&echo X&b")));
        }

        [Fact]
        public void LaunchApplication_UnpackFails_ReturnsUnpackErrorMessage()
        {
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("a&echo X&b/model", "ICEPAK 2019 Icepak 19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);
            var app = new InstalledApp(AppKind.Icepak, new ReleaseVersion(2019, 1), Path.Combine(tempDir, "missing.bat"));

            string? error = file.LaunchApplication(app);

            Assert.Contains("unsafe folder name", error);
            Assert.Equal(file.ErrorMessage, error);
        }

        [Fact]
        public void CheckFile_UnreadableAedtFile_LeavesTypeNoneWithoutThrowing()
        {
            string path = Path.Combine(tempDir, "project.aedt");
            File.WriteAllText(path, "begin 'Desktop'\n\t2019,1\n");

            SetReadDenied(path, denied: true);
            try
            {
                var file = new FileClass();
                file.CheckFile(path);

                Assert.Equal(FileKind.None, file.FileType);
            }
            finally
            {
                SetReadDenied(path, denied: false);
            }
        }

        [Fact]
        public void Unpack_UnreadablePackfile_SetsTypeToError()
        {
            string path = Path.Combine(tempDir, "packfile.tzr");
            CreatePackfile(path, ("job/model", "ICEPAK 2019 Icepak 19.0\n"));

            var file = new FileClass();
            file.CheckFile(path);
            SetReadDenied(path, denied: true);
            try
            {
                file.Unpack();

                Assert.Equal(FileKind.Error, file.FileType);
            }
            finally
            {
                SetReadDenied(path, denied: false);
            }
        }

        [Theory]
        [InlineData(@"C:\Ansys\run.bat", @"C:\work\a&calc&b", true)]
        [InlineData(@"C:\Ansys\run.bat", @"C:\work\50%PATH%", true)]
        [InlineData(@"C:\Ansys\run.bat", "C:\\work\\bad\"name", true)]
        [InlineData(@"C:\Ansys\ansysedt.exe", @"C:\work\a&calc&b", false)]
        [InlineData(@"C:\Ansys\run.bat", @"C:\work\My Project 日本語", false)]
        [InlineData(@"C:\Ansys\ansysedt.exe", "-RunScript", true)]
        [InlineData(@"C:\Ansys\ansysedt.exe", "/tmp/x", true)]
        public void ValidateLaunchPath_RejectsUnsafeInput(string executable, string path, bool rejected)
        {
            Assert.Equal(rejected, AppLauncher.ValidateLaunchPath(executable, path) is not null);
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

        [Fact]
        public void CheckFile_UnencryptedThreeDComponent_ReadsVersionFromVersionLine()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "TestData", "IcepakDesign1.a3dcomp");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.ThreeDComp, file.FileType);
            Assert.Equal("2027.1", file.FileVersion);
            Assert.Empty(file.LaunchCandidates);
        }

        [Fact]
        public void CheckFile_EncryptedThreeDComponent_ReadsVersionFromVersionLine()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "TestData", "IcepakDesign1_with_enc.a3dcomp");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.EncryptedThreeDComp, file.FileType);
            Assert.Equal("2027.1", file.FileVersion);
            Assert.Empty(file.LaunchCandidates);
        }

        [Fact]
        public void CheckFile_LayoutComponentArchive_ReadsEdbVersionFromHeader()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "TestData", "Wide_PCB_EMDesign1.aedbcomp");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.LayoutComponent, file.FileType);
            Assert.Equal("EDB 14.2", file.DisplayVersion);
            Assert.Empty(file.LaunchCandidates);
        }

        [Fact]
        public void CheckFile_LayoutComponentFolder_ReadsEdbVersionFromEdbDef()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "TestData", "bd-sample.aedb");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.EcadDatabase, file.FileType);
            Assert.Equal("EDB 12.1", file.DisplayVersion);
        }

        [Fact]
        public void CheckFile_EdbDefFileOutsideAedbFolder_DetectsContainingFolder()
        {
            string dir = Path.Combine(tempDir, "plain");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "edb.def");
            File.WriteAllText(path, "$begin 'Hdr'\nVersion='14.2'\n$end 'Hdr'\n");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.EcadDatabase, file.FileType);
            Assert.Equal(dir, file.FileName);
            Assert.Equal(path, file.HistoryPath);
            Assert.Equal("EDB 14.2", file.DisplayVersion);
        }

        [Fact]
        public void CheckFile_EdbDefFile_DetectsParentAedbFolder()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "TestData", "bd-sample.aedb", "edb.def");

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.EcadDatabase, file.FileType);
            Assert.Equal(Path.GetDirectoryName(path), file.FileName);
            Assert.Equal(path, file.HistoryPath);
            Assert.Equal("EDB 12.1", file.DisplayVersion);
        }

        [Fact]
        public void CheckFile_LayoutComponentArchiveWithoutEdbDef_IsNotDetected()
        {
            string path = Path.Combine(tempDir, "empty.aedbcomp");
            CreateZip(path, ("readme.txt", "x"));

            var file = new FileClass();
            file.CheckFile(path);

            Assert.Equal(FileKind.None, file.FileType);
        }

        [Theory]
        [InlineData("Icepak", "Classic Icepak")]
        [InlineData("IcepakPackfile", "Classic Icepak")]
        [InlineData("AedtArchive", "AEDT")]
        [InlineData("SIwaveArchive", "SIwave")]
        [InlineData("ThreeDComp", "3D Component")]
        [InlineData("EncryptedThreeDComp", "Encrypted 3D Component")]
        [InlineData("LayoutComponent", "Layout Component")]
        [InlineData("EcadDatabase", "ECAD Database")]
        public void GetTypeName_UsesGuiDisplayNames(string kind, string expected)
        {
            Assert.Equal(expected, FileClass.GetTypeName(Enum.Parse<FileKind>(kind)));
        }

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

        private static void SetReadDenied(string path, bool denied)
        {
            string sid = "*" + WindowsIdentity.GetCurrent().User!.Value;
            var psi = new ProcessStartInfo("icacls") { UseShellExecute = false, CreateNoWindow = true };
            psi.ArgumentList.Add(path);
            if (denied)
            {
                psi.ArgumentList.Add("/deny");
                psi.ArgumentList.Add(sid + ":(R)");
            }
            else
            {
                psi.ArgumentList.Add("/remove:d");
                psi.ArgumentList.Add(sid);
            }

            using Process process = Process.Start(psi)!;
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"icacls failed with exit code {process.ExitCode}.");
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

        private static void CreatePlainTar(string path, params (string Name, string Content)[] entries)
        {
            using var fileStream = File.Create(path);
            using var tarWriter = new TarWriter(fileStream, new TarWriterOptions(CompressionType.None, true));
            foreach (var (name, content) in entries)
            {
                using var data = new MemoryStream(Encoding.UTF8.GetBytes(content));
                tarWriter.Write(name, data, DateTime.Now);
            }
        }
    }
}
