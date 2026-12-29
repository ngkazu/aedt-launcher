using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SharpCompress.Common;
using SharpCompress.Writers;
using SharpCompress.Writers.GZip;
using SharpCompress.Writers.Tar;
using SharpCompress.Writers.Zip;

namespace aedt_launcher
{
    internal static class GenericCompressor
    {
        public const string Zip = "ZIP";
        public const string TarOnly = "Tar Only";
        public const string TarGZip = "Tar + GZip";
        public const string TarBZip2 = "Tar + BZip2";
        public const string TarLZip = "Tar + LZip";
        public const string GZipOnly = "GZip Only";

        private static readonly IReadOnlyList<string> FolderFormats = new[] { Zip, TarOnly, TarGZip, TarBZip2, TarLZip };
        private static readonly IReadOnlyList<string> FileFormats = new[] { Zip, TarOnly, TarGZip, TarBZip2, TarLZip, GZipOnly };

        public static IReadOnlyList<string> GetFormats(bool isFolder) => isFolder ? FolderFormats : FileFormats;

        public static string GetDefaultExtension(string format) => format switch
        {
            Zip => ".zip",
            TarOnly => ".tar",
            TarGZip => ".tar.gz",
            TarBZip2 => ".tar.bz2",
            TarLZip => ".tar.lz",
            GZipOnly => ".gz",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported compression format."),
        };

        public static string GetOutputPath(string sourcePath, string format)
        {
            bool isFolder = Directory.Exists(sourcePath);
            string name = GetBaseName(sourcePath, isFolder);
            string parent = GetParentDirectory(sourcePath);
            return Path.Combine(parent, name + GetDefaultExtension(format));
        }

        public static string Compress(string sourcePath, string format)
        {
            bool isFolder = Directory.Exists(sourcePath);
            if (isFolder && format == GZipOnly)
            {
                throw new InvalidDataException("GZip Only does not support compressing folders.");
            }

            string outputPath = GetOutputPath(sourcePath, format);

            using var fileStream = File.Create(outputPath);
            if (format == GZipOnly)
            {
                using var writer = new GZipWriter(fileStream);
                using var source = File.OpenRead(sourcePath);
                writer.Write(Path.GetFileName(sourcePath), source, File.GetLastWriteTimeUtc(sourcePath));
                return outputPath;
            }

            using IWriter archiveWriter = CreateArchiveWriter(fileStream, format);
            if (isFolder)
            {
                WriteFolderEntries(archiveWriter, sourcePath, GetBaseName(sourcePath, true));
            }
            else
            {
                using var source = File.OpenRead(sourcePath);
                archiveWriter.Write(Path.GetFileName(sourcePath), source, File.GetLastWriteTimeUtc(sourcePath));
            }

            return outputPath;
        }

        private static IWriter CreateArchiveWriter(Stream stream, string format) => format switch
        {
            Zip => new ZipWriter(stream, new ZipWriterOptions(CompressionType.Deflate)),
            TarOnly => new TarWriter(stream, new TarWriterOptions(CompressionType.None, true)),
            TarGZip => new TarWriter(stream, new TarWriterOptions(CompressionType.GZip, true)),
            TarBZip2 => new TarWriter(stream, new TarWriterOptions(CompressionType.BZip2, true)),
            TarLZip => new TarWriter(stream, new TarWriterOptions(CompressionType.LZip, true)),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported compression format."),
        };

        private static void WriteFolderEntries(IWriter writer, string rootPath, string rootEntryName)
        {
            foreach (string filePath in Directory.EnumerateFiles(rootPath, "*", SearchOption.AllDirectories)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                string relative = Path.GetRelativePath(rootPath, filePath).Replace(Path.DirectorySeparatorChar, '/');
                string entryName = $"{rootEntryName}/{relative}";
                using var source = File.OpenRead(filePath);
                writer.Write(entryName, source, File.GetLastWriteTimeUtc(filePath));
            }
        }

        private static string GetBaseName(string path, bool isFolder)
        {
            string fullPath = isFolder
                ? Path.TrimEndingDirectorySeparator(Path.GetFullPath(path))
                : Path.GetFullPath(path);
            return Path.GetFileName(fullPath);
        }

        private static string GetParentDirectory(string path)
        {
            string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            return Directory.GetParent(fullPath)?.FullName
                ?? throw new InvalidDataException("The item has no parent directory.");
        }
    }
}
