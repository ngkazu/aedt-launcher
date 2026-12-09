using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    internal enum FileKind
    {
        None,
        Error,
        Icepak,
        IcepakPackfile,
        Aedt,
        AedtArchive,
        SIwave,
        SIwaveArchive
    }

    internal sealed record DetectedFile(string FileName, FileKind FileType, string FileVersion, string FilePath, bool IsExtracted)
    {
        public static DetectedFile None(string fileName) => new(fileName, FileKind.None, "None", "None", false);
    }

    class FileClass
    {
        private DetectedFile _detected = DetectedFile.None(string.Empty);
        private readonly IReadOnlyList<InstalledApp> _installed;

        public FileClass() : this(InstalledApps.FromEnvironment())
        {
        }

        public FileClass(IReadOnlyList<InstalledApp> installed)
        {
            _installed = installed;
        }

        public string FileName => _detected.FileName;

        public FileKind FileType => _detected.FileType;

        public ReleaseVersion? FileReleaseVersion => ReleaseVersion.Parse(_detected.FileVersion);

        public IReadOnlyList<InstalledApp> LaunchCandidates =>
            InstalledApps.GetCandidates(_detected.FileType, FileReleaseVersion, _installed);

        public static string GetTypeName(FileKind kind) => kind switch
        {
            FileKind.Error => "Error",
            FileKind.Icepak => "ICEPAK",
            FileKind.IcepakPackfile => "ICEPAK Packfile",
            FileKind.Aedt => "AEDT",
            FileKind.AedtArchive => "AEDT Archive File",
            FileKind.SIwave => "SIwave",
            FileKind.SIwaveArchive => "SIwave Archive File",
            _ => "None",
        };

        public string FileVersion => _detected.FileVersion;

        public void ExtractSAversion()
        {
            string folder = Path.GetDirectoryName(_detected.FileName) ?? string.Empty;

            try
            {
                using (var tzrStream = File.OpenRead(_detected.FileName))
                using (var reader = TarReader.OpenReader(tzrStream))
                {
                    reader.WriteAllToDirectory(folder, new ExtractionOptions { ExtractFullPath = true, Overwrite = true });
                }
                _detected = _detected with { IsExtracted = true };
            }
            catch (Exception ex) when (IsParseException(ex))
            {
                _detected = new DetectedFile(_detected.FileName, FileKind.Error, ex.Message, _detected.FilePath, false);
            }
        }

        private static DetectedFile? CheckSIversion(string path)
        {
            using var reader = File.OpenText(path);
            return ParseSIversion(path, reader, FileKind.SIwave);
        }

        private static DetectedFile? CheckSIZversion(string path)
        {
            using var fileStream = File.OpenRead(path);
            using var zip = new ZipArchive(fileStream, ZipArchiveMode.Read);
            ZipArchiveEntry? entry = zip.Entries.FirstOrDefault(e => e.FullName.EndsWith(".siw", StringComparison.OrdinalIgnoreCase));
            if (entry == null) return null;

            using var entryStream = entry.Open();
            using var reader = new StreamReader(entryStream, Encoding.UTF8);
            return ParseSIversion(path, reader, FileKind.SIwaveArchive);
        }

        private static DetectedFile? ParseSIversion(string path, TextReader reader, FileKind kind)
        {
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Contains("DB_VERSION"))
                {
                    return new DetectedFile(path, kind, Regex.Replace(line, @"[^0-9.]", ""), path, false);
                }
            }
            return null;
        }

        private static DetectedFile? CheckAEDTversion(string path)
        {
            using var reader = File.OpenText(path);
            return ParseAEDTversion(path, reader, FileKind.Aedt);
        }

        private static DetectedFile? CheckAEDTZversion(string path)
        {
            using var fileStream = File.OpenRead(path);
            using var zip = new ZipArchive(fileStream, ZipArchiveMode.Read);
            ZipArchiveEntry? entry = zip.Entries.FirstOrDefault(IsProjectAedtEntry);
            if (entry == null) return null;

            using var entryStream = entry.Open();
            using var reader = new StreamReader(entryStream, Encoding.UTF8);
            return ParseAEDTversion(path, reader, FileKind.AedtArchive);
        }

        private static bool IsProjectAedtEntry(ZipArchiveEntry entry)
        {
            string[] parts = entry.FullName.Split('/');
            return parts.Length == 2
                && parts[0] == "$PROJECTDIR"
                && parts[1].EndsWith(".aedt", StringComparison.OrdinalIgnoreCase);
        }

        private static DetectedFile? ParseAEDTversion(string path, TextReader reader, FileKind kind)
        {
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Contains("begin 'Desktop'") && (line = reader.ReadLine()) != null)
                {
                    var versionText = Regex.Replace(line, @"[^0-9,]", "");
                    var version = Regex.Replace(versionText, @",", ".");
                    return new DetectedFile(path, kind, version, path, false);
                }
            }
            return null;
        }

        internal static string? ParseIcepakVersion(string[] parts)
        {
            if (parts.Length < 3) return null;
            int index = parts[2] == "Icepak" ? 3 : 2;
            return parts.Length > index ? parts[index] : null;
        }

        private static DetectedFile? CheckSAdirectory(string path)
        {
            string modelPath = Path.Combine(path, "model");
            if (File.Exists(modelPath))
            {
                string? line = File.ReadLines(modelPath, Encoding.UTF8).FirstOrDefault();
                if (line == null) return null;

                return new DetectedFile(path, FileKind.Icepak, ParseIcepakVersion(line.Split(' ')) ?? "None", path, false);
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
                        string content = streamReader.ReadToEnd();
                        string firstLine = content.Split('\n')[0].TrimEnd('\r');
                        string head = firstLine.Substring(0, Math.Min(100, firstLine.Length));

                        string folder = Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, entryKey.Split('/')[0]);
                        var detected = new DetectedFile(path, FileKind.IcepakPackfile, ParseIcepakVersion(head.Split(' ')) ?? "None", folder, false);
                        if (isModel) return detected;
                        fallback = detected;
                    }
                }
                return fallback;
            }
        }

        private static bool IsParseException(Exception ex) =>
            ex is IOException or InvalidDataException or NotSupportedException or ArchiveException;

        public void CheckFile(string path)
        {
            DetectedFile? detected = null;

            try
            {
                if (File.Exists(path))
                {
                    string extension = Path.GetExtension(path).ToLowerInvariant();
                    switch (extension)
                    {
                        case ".tzr":
                        case ".tgz":
                            detected = CheckSAversion(path);
                            break;
                        case ".aedt":
                            detected = CheckAEDTversion(path);
                            break;
                        case ".aedtz":
                            detected = CheckAEDTZversion(path);
                            break;
                        case ".siw":
                            detected = CheckSIversion(path);
                            break;
                        case ".siwz":
                            detected = CheckSIZversion(path);
                            break;
                        default:
                            break;
                    }
                }
                else if (Directory.Exists(path))
                {
                    detected = CheckSAdirectory(path);
                }
            }
            catch (Exception ex) when (IsParseException(ex))
            {
                detected = null;
            }

            _detected = detected ?? DetectedFile.None(path);
        }

        public string? launchApplication(InstalledApp app)
        {
            string myPath;

            switch (_detected.FileType)
            {
                case FileKind.Icepak:
                    myPath = _detected.FilePath;
                    break;
                case FileKind.IcepakPackfile:
                    if (!_detected.IsExtracted) ExtractSAversion();
                    if (_detected.FileType == FileKind.Error) return _detected.FileVersion;
                    myPath = _detected.FilePath;
                    break;
                case FileKind.Aedt:
                case FileKind.AedtArchive:
                case FileKind.SIwave:
                case FileKind.SIwaveArchive:
                    myPath = _detected.FileName;
                    break;
                default:
                    return "Unsupported file type";
            }

            try
            {
                using var process = new Process();
                process.StartInfo.FileName = app.ExecutablePath;
                process.StartInfo.Arguments = myPath;
                process.Start();
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }
    }
}
