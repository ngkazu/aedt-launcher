using System;
using System.Collections.Generic;
using System.IO;
using SharpCompress.Readers;
using Xunit;

namespace aedt_launcher.Tests
{
    public class GenericCompressorTests : IDisposable
    {
        private readonly string tempDir = Path.Combine(Path.GetTempPath(), "aedt-launcher-tests-" + Guid.NewGuid().ToString("N"));

        public GenericCompressorTests()
        {
            Directory.CreateDirectory(tempDir);
        }

        public void Dispose()
        {
            Directory.Delete(tempDir, recursive: true);
        }

        [Theory]
        [InlineData(GenericCompressor.Zip, ".zip")]
        [InlineData(GenericCompressor.TarOnly, ".tar")]
        [InlineData(GenericCompressor.TarGZip, ".tar.gz")]
        [InlineData(GenericCompressor.TarBZip2, ".tar.bz2")]
        [InlineData(GenericCompressor.TarLZip, ".tar.lz")]
        [InlineData(GenericCompressor.GZipOnly, ".gz")]
        public void GetOutputPath_AppendsDefaultExtensionForFormat(string format, string extension)
        {
            string filePath = Path.Combine(tempDir, "data.txt");
            File.WriteAllText(filePath, "content");

            string output = GenericCompressor.GetOutputPath(filePath, format);

            Assert.Equal(Path.Combine(tempDir, "data.txt" + extension), output);
        }

        [Fact]
        public void GetFormats_Folder_ExcludesGZipOnly()
        {
            IReadOnlyList<string> formats = GenericCompressor.GetFormats(isFolder: true);

            Assert.DoesNotContain(GenericCompressor.GZipOnly, formats);
        }

        [Fact]
        public void GetFormats_File_IncludesGZipOnly()
        {
            IReadOnlyList<string> formats = GenericCompressor.GetFormats(isFolder: false);

            Assert.Contains(GenericCompressor.GZipOnly, formats);
        }

        [Theory]
        [InlineData(GenericCompressor.Zip)]
        [InlineData(GenericCompressor.TarOnly)]
        [InlineData(GenericCompressor.TarGZip)]
        [InlineData(GenericCompressor.TarBZip2)]
        [InlineData(GenericCompressor.TarLZip)]
        public void Compress_Folder_CreatesArchiveContainingAllFiles(string format)
        {
            string dir = Path.Combine(tempDir, "project");
            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(Path.Combine(dir, "sub"));
            File.WriteAllText(Path.Combine(dir, "a.txt"), "a-content");
            File.WriteAllText(Path.Combine(dir, "sub", "b.txt"), "b-content");

            string output = GenericCompressor.Compress(dir, format);

            Assert.Equal(Path.Combine(tempDir, "project" + GenericCompressor.GetDefaultExtension(format)), output);
            Assert.True(File.Exists(output));
            Dictionary<string, string> entries = ReadArchiveEntries(output);
            Assert.Equal("a-content", entries["project/a.txt"]);
            Assert.Equal("b-content", entries["project/sub/b.txt"]);
        }

        [Fact]
        public void Compress_SingleFileAsGZipOnly_CreatesGZipWithOriginalContent()
        {
            string filePath = Path.Combine(tempDir, "data.txt");
            File.WriteAllText(filePath, "hello world");

            string output = GenericCompressor.Compress(filePath, GenericCompressor.GZipOnly);

            Assert.Equal(Path.Combine(tempDir, "data.txt.gz"), output);
            Dictionary<string, string> entries = ReadArchiveEntries(output);
            Assert.Equal("hello world", Assert.Single(entries).Value);
        }

        [Fact]
        public void Compress_FolderAsGZipOnly_ThrowsInvalidDataException()
        {
            string dir = Path.Combine(tempDir, "project");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "a.txt"), "a-content");

            Assert.Throws<InvalidDataException>(() => GenericCompressor.Compress(dir, GenericCompressor.GZipOnly));
        }

        [Theory]
        [InlineData(GenericCompressor.Zip)]
        [InlineData(GenericCompressor.TarOnly)]
        [InlineData(GenericCompressor.TarGZip)]
        [InlineData(GenericCompressor.TarBZip2)]
        [InlineData(GenericCompressor.TarLZip)]
        public void Compress_FolderWithSpacesAndNonAsciiNames_PreservesEntryNames(string format)
        {
            string dir = Path.Combine(tempDir, "テスト フォルダ (1)");
            Directory.CreateDirectory(Path.Combine(dir, "サブ フォルダ"));
            File.WriteAllText(Path.Combine(dir, "サブ フォルダ", "データ 1.txt"), "content-ja");

            string output = GenericCompressor.Compress(dir, format);

            Assert.Equal(Path.Combine(tempDir, "テスト フォルダ (1)" + GenericCompressor.GetDefaultExtension(format)), output);
            Dictionary<string, string> entries = ReadArchiveEntries(output);
            Assert.Equal("content-ja", entries["テスト フォルダ (1)/サブ フォルダ/データ 1.txt"]);
        }

        [Theory]
        [InlineData(GenericCompressor.Zip)]
        [InlineData(GenericCompressor.TarOnly)]
        [InlineData(GenericCompressor.TarGZip)]
        [InlineData(GenericCompressor.TarBZip2)]
        [InlineData(GenericCompressor.TarLZip)]
        [InlineData(GenericCompressor.GZipOnly)]
        public void Compress_FileWithSpacesAndNonAsciiName_RoundTripsContent(string format)
        {
            string filePath = Path.Combine(tempDir, "データ ファイル 1.txt");
            File.WriteAllText(filePath, "content-ja");

            string output = GenericCompressor.Compress(filePath, format);

            Assert.Equal(Path.Combine(tempDir, "データ ファイル 1.txt" + GenericCompressor.GetDefaultExtension(format)), output);
            Assert.Equal("content-ja", Assert.Single(ReadArchiveEntries(output)).Value);
        }

        private static Dictionary<string, string> ReadArchiveEntries(string path)
        {
            var entries = new Dictionary<string, string>(StringComparer.Ordinal);
            using var fileStream = File.OpenRead(path);
            using var reader = ReaderFactory.OpenReader(fileStream);
            while (reader.MoveToNextEntry())
            {
                if (reader.Entry.IsDirectory) continue;
                using var entryStream = reader.OpenEntryStream();
                using var streamReader = new StreamReader(entryStream);
                entries[reader.Entry.Key ?? string.Empty] = streamReader.ReadToEnd();
            }
            return entries;
        }
    }
}
