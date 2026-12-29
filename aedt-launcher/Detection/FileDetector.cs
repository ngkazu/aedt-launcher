using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using SharpCompress.Common;
using SharpCompress.Readers;
using SharpCompress.Readers.Tar;

namespace aedt_launcher
{
    internal static class FileDetector
    {
        public static DetectedFile? Detect(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    string? folder = Path.GetDirectoryName(path);
                    if (IsEdbDefFile(path) && folder is not null)
                    {
                        return CheckEdbFolder(folder);
                    }
                    return DetectFile(path);
                }
                if (Directory.Exists(path))
                {
                    return CheckFolder(path);
                }
                return null;
            }
            catch (Exception ex) when (IsParseException(ex))
            {
                return null;
            }
        }

        public static bool IsParseException(Exception ex) =>
            ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException or ArchiveException or SharpCompressException;

        internal static string? ParseIcepakVersion(string[] parts)
        {
            if (parts.Length < 3) return null;
            int index = parts[2] == "Icepak" ? 3 : 2;
            return parts.Length > index ? parts[index] : null;
        }

        private static DetectedFile? DetectFile(string path) => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".tzr" => CheckSAversion(path),
            ".aedt" => ParseTextFile(path, FileKind.Aedt, ParseAEDTversion),
            ".aedtz" => ParseZipEntry(path, IsProjectAedtEntry, FileKind.AedtArchive, ParseAEDTversion),
            ".siw" => ParseTextFile(path, FileKind.SIwave, ParseSIversion),
            ".siwz" => ParseZipEntry(path, IsSiwEntry, FileKind.SIwaveArchive, ParseSIversion),
            ".a3dcomp" => ParseThreeDComponent(path),
            ".aedbcomp" => ParseZipEntry(path, IsEdbDefEntry, FileKind.LayoutComponent, ParseEdbVersion),
            _ => DetectArchiveOrFile(path),
        };

        // Unrecognized extensions fall back to sniffing the content with SharpCompress;
        // files that are not a supported archive format are just labeled "File".
        private static DetectedFile DetectArchiveOrFile(string path)
        {
            string? format = DetectArchiveFormat(path);
            return format is not null
                ? new DetectedFile(path, FileKind.Archive, format, path, false)
                : new DetectedFile(path, FileKind.File, "None", path, false);
        }

        private static string? DetectArchiveFormat(string path)
        {
            try
            {
                using var stream = File.OpenRead(path);
                using var reader = ReaderFactory.OpenReader(stream);
                CompressionType compressionType = reader.MoveToNextEntry() ? reader.Entry.CompressionType : CompressionType.None;
                return GetArchiveFormatLabel(reader.Type, compressionType);
            }
            catch (Exception ex) when (IsParseException(ex))
            {
                return null;
            }
        }

        // Tar archives can be wrapped in different outer compressions; other formats map 1:1 to ArchiveType.
        private static string GetArchiveFormatLabel(ArchiveType archiveType, CompressionType compressionType) => archiveType switch
        {
            ArchiveType.Zip => "ZIP",
            ArchiveType.Tar => compressionType switch
            {
                CompressionType.GZip => "Tar + GZip",
                CompressionType.BZip2 => "Tar + BZip2",
                CompressionType.LZip => "Tar + LZip",
                CompressionType.Xz => "Tar + XZ",
                _ => "Tar Only",
            },
            ArchiveType.GZip => "GZip Only",
            ArchiveType.Rar => "RAR",
            ArchiveType.Ace => "ACE",
            ArchiveType.Arc => "ARC",
            ArchiveType.Arj => "ARJ",
            ArchiveType.Lzw => "LZW",
            _ => "Archive",
        };

        private static bool IsEdbDefFile(string path) =>
            string.Equals(Path.GetFileName(path), "edb.def", StringComparison.OrdinalIgnoreCase);

        private static DetectedFile? CheckFolder(string path) =>
            CheckSAdirectory(path) ?? CheckEdbFolder(path) ?? new DetectedFile(path, FileKind.Folder, "None", path, false);

        private static DetectedFile? CheckEdbFolder(string path)
        {
            string defPath = Path.Combine(path, "edb.def");
            if (!File.Exists(defPath)) return null;

            using var defStream = File.OpenRead(defPath);
            using var reader = new StreamReader(defStream, Encoding.UTF8);
            return ToDetected(path, FileKind.EcadDatabase, ParseEdbVersion(reader));
        }

        private static bool IsEdbDefEntry(ZipArchiveEntry entry) =>
            entry.FullName.EndsWith(".aedb/edb.def", StringComparison.OrdinalIgnoreCase);

        // edb.def is mostly binary, so only the head is read. The Hdr block appears near the start of the file.
        private const int EdbHeaderReadLength = 4096;

        private static readonly Regex EdbHeaderVersion = new(
            @"\$begin 'Hdr'(?:(?!\$end 'Hdr').)*?Version='([0-9][0-9.]*)'",
            RegexOptions.Singleline);

        private static string? ParseEdbVersion(TextReader reader)
        {
            var buffer = new char[EdbHeaderReadLength];
            int read = reader.ReadBlock(buffer, 0, buffer.Length);
            Match match = EdbHeaderVersion.Match(new string(buffer, 0, read));
            return match.Success ? match.Groups[1].Value : null;
        }

        private static DetectedFile? ParseThreeDComponent(string path)
        {
            using var reader = File.OpenText(path);
            string? version = null;
            bool encrypted = false;
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                version ??= ParseComponentVersion(line);
                // IsEncrypted is searched in the whole file because it also appears outside the header.
                encrypted |= line.Contains("IsEncrypted=true");
            }
            FileKind kind = encrypted ? FileKind.EncryptedThreeDComp : FileKind.ThreeDComp;
            return ToDetected(path, kind, version);
        }

        private static string? ParseComponentVersion(string line)
        {
            Match match = Regex.Match(line, @"^\s*Version\((\d{4}),\s*(\d+)\)");
            return match.Success ? $"{match.Groups[1].Value}.{match.Groups[2].Value}" : null;
        }

        private static DetectedFile? ParseTextFile(string path, FileKind kind, Func<TextReader, string?> readVersion)
        {
            using var reader = File.OpenText(path);
            return ToDetected(path, kind, readVersion(reader));
        }

        private static DetectedFile? ParseZipEntry(string path, Func<ZipArchiveEntry, bool> match, FileKind kind, Func<TextReader, string?> readVersion)
        {
            using var fileStream = File.OpenRead(path);
            using var zip = new ZipArchive(fileStream, ZipArchiveMode.Read);
            ZipArchiveEntry? entry = zip.Entries.FirstOrDefault(match);
            if (entry == null) return null;

            using var entryStream = entry.Open();
            using var reader = new StreamReader(entryStream, Encoding.UTF8);
            return ToDetected(path, kind, readVersion(reader));
        }

        private static DetectedFile? ToDetected(string path, FileKind kind, string? version) =>
            version == null ? null : new DetectedFile(path, kind, version, path, false);

        private static bool IsSiwEntry(ZipArchiveEntry entry) =>
            entry.FullName.EndsWith(".siw", StringComparison.OrdinalIgnoreCase);

        private static bool IsProjectAedtEntry(ZipArchiveEntry entry)
        {
            string[] parts = entry.FullName.Split('/');
            return parts.Length == 2
                && parts[0] == "$PROJECTDIR"
                && parts[1].EndsWith(".aedt", StringComparison.OrdinalIgnoreCase);
        }

        private static string? ParseSIversion(TextReader reader)
        {
            string? line = ReadLineContaining(reader, "DB_VERSION");
            return line is null ? null : RemoveCharacters(line, @"[^0-9.]");
        }

        // The AEDT version is on the line after the marker.
        private static string? ParseAEDTversion(TextReader reader)
        {
            if (ReadLineContaining(reader, "begin 'Desktop'") is null) return null;

            string? line = reader.ReadLine();
            return line is null ? null : RemoveCharacters(line, @"[^0-9,]")?.Replace(',', '.');
        }

        private static string? ReadLineContaining(TextReader reader, string marker)
        {
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Contains(marker)) return line;
            }
            return null;
        }

        private static string? RemoveCharacters(string line, string pattern)
        {
            string result = Regex.Replace(line, pattern, "");
            return result.Length == 0 ? null : result;
        }

        private static string ReadIcepakVersion(string line) =>
            ParseIcepakVersion(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)) ?? "None";

        private static DetectedFile? CheckSAdirectory(string path)
        {
            string modelPath = Path.Combine(path, "model");
            if (File.Exists(modelPath))
            {
                string? line = File.ReadLines(modelPath, Encoding.UTF8).FirstOrDefault();
                if (line == null) return null;

                return new DetectedFile(path, FileKind.Icepak, ReadIcepakVersion(line), path, false);
            }
            return null;
        }

        private static DetectedFile? CheckSAversion(string path)
        {
            using (var tzrStream = File.OpenRead(path))
            using (var reader = TarReader.OpenReader(tzrStream))
            {
                DetectedFile? fallback = null;
                while (reader.MoveToNextEntry())
                {
                    string entryKey = reader.Entry.Key ?? string.Empty;
                    string name = Path.GetFileName(entryKey);
                    bool isModel = name == "model";
                    bool isFallback = fallback == null && name.EndsWith(".model", StringComparison.Ordinal);
                    if (!isModel && !isFallback) continue;

                    using (var entryStream = reader.OpenEntryStream())
                    using (var streamReader = new StreamReader(entryStream))
                    {
                        string firstLine = streamReader.ReadLine() ?? string.Empty;
                        string head = firstLine.Substring(0, Math.Min(100, firstLine.Length));

                        string? parentDirectory = Path.GetDirectoryName(path);
                        string folder = entryKey.Contains('/')
                            ? Path.Combine(parentDirectory ?? string.Empty, entryKey.Split('/')[0])
                            : parentDirectory ?? string.Empty;
                        var detected = new DetectedFile(path, FileKind.IcepakPackfile, ReadIcepakVersion(head), folder, false);
                        if (isModel) return detected;
                        fallback = detected;
                    }
                }
                return fallback;
            }
        }
    }
}
