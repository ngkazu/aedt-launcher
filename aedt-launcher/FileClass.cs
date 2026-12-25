using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace aedt_launcher
{
    class FileClass
    {
        private DetectedFile _detected = DetectedFile.None(string.Empty);
        private string _historyPath = string.Empty;
        private readonly IReadOnlyList<InstalledApp> _installed;

        public FileClass() : this(InstalledApps.FromEnvironment())
        {
        }

        public FileClass(IReadOnlyList<InstalledApp> installed)
        {
            _installed = installed;
        }

        public string FileName => _detected.FileName;

        // The path that was dropped or entered. It can differ from FileName, e.g. dropping edb.def detects the parent .aedb folder.
        public string HistoryPath => _historyPath;

        // The editable ComboBox uses ToString() for its text when an item is selected.
        public override string ToString() => HistoryPath;

        public FileKind FileType => _detected.FileType;

        public ReleaseVersion? FileReleaseVersion => ReleaseVersion.Parse(_detected.FileVersion);

        public IReadOnlyList<InstalledApp> LaunchCandidates =>
            InstalledApps.GetCandidates(_detected.FileType, FileReleaseVersion, _installed);

        public static string GetTypeName(FileKind kind) => kind switch
        {
            FileKind.Error => "Error",
            FileKind.Icepak or FileKind.IcepakPackfile => "Classic Icepak",
            FileKind.Aedt => "AEDT",
            FileKind.AedtArchive => "AEDT",
            FileKind.SIwave => "SIwave",
            FileKind.SIwaveArchive => "SIwave",
            FileKind.ThreeDComp => "3D Component",
            FileKind.EncryptedThreeDComp => "Encrypted 3D Component",
            FileKind.LayoutComponent => "Layout Component",
            FileKind.EcadDatabase => "ECAD Database",
            FileKind.Archive => "Archive",
            FileKind.Folder => "Folder",
            FileKind.File => "File",
            _ => "None",
        };

        public string FileVersion => _detected.FileVersion;

        public bool HasKnownDisplayVersion => FileReleaseVersion is not null || FileType is FileKind.LayoutComponent or FileKind.EcadDatabase;

        // EDB versions (e.g. 14.2) use a different numbering from AEDT releases, so they are shown as-is and never parsed as ReleaseVersion.
        public string DisplayVersion => FileType switch
        {
            FileKind.LayoutComponent or FileKind.EcadDatabase => $"EDB {FileVersion}",
            FileKind.Archive => FileVersion,
            _ => FileReleaseVersion?.Display ?? "Version unknown",
        };

        public void Unpack()
        {
            string folder = Path.GetDirectoryName(_detected.FileName) ?? string.Empty;

            try
            {
                string? unsafeName = FindUnsafeTopLevelName(_detected.FileName);
                if (unsafeName is not null)
                {
                    _detected = new DetectedFile(_detected.FileName, FileKind.Error, $"Refusing to extract: unsafe folder name '{unsafeName}'", _detected.FilePath, false);
                    return;
                }

                using (var archiveStream = File.OpenRead(_detected.FileName))
                using (var reader = ReaderFactory.OpenReader(archiveStream))
                {
                    reader.WriteAllToDirectory(folder, new ExtractionOptions { ExtractFullPath = true, Overwrite = true });
                }
                _detected = _detected with { IsUnpacked = true };
            }
            catch (Exception ex) when (FileDetector.IsParseException(ex))
            {
                _detected = new DetectedFile(_detected.FileName, FileKind.Error, ex.Message, _detected.FilePath, false);
            }
        }

        public void CheckFile(string path)
        {
            _historyPath = path;
            _detected = FileDetector.Detect(path) ?? DetectedFile.None(path);
        }

        // cmd.exe treats these characters specially when a .bat file is run.
        private static readonly char[] CmdMetacharacters = { '&', '|', '^', '%', '!', '<', '>', '(', ')', '"' };

        internal static bool HasUnsafePathCharacters(string value)
        {
            foreach (char c in value)
            {
                if (char.IsControl(c) || Array.IndexOf(CmdMetacharacters, c) >= 0) return true;
            }
            return false;
        }

        internal static string? ValidateLaunchPath(string executablePath, string path)
        {
            if (path.StartsWith('-') || path.StartsWith('/'))
            {
                return "Refusing to launch: path must not start with '-' or '/'.";
            }
            if (executablePath.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) && HasUnsafePathCharacters(path))
            {
                return "Refusing to launch: path contains characters that cmd.exe would interpret.";
            }
            return null;
        }

        private static string? FindUnsafeTopLevelName(string archivePath)
        {
            using var stream = File.OpenRead(archivePath);
            using var reader = ReaderFactory.OpenReader(stream);
            while (reader.MoveToNextEntry())
            {
                string topLevel = (reader.Entry.Key ?? string.Empty).Split('/', '\\')[0];
                if (HasUnsafePathCharacters(topLevel)) return topLevel;
            }
            return null;
        }

        public string? LaunchApplication(InstalledApp app)
        {
            string myPath;

            switch (_detected.FileType)
            {
                case FileKind.Icepak:
                    myPath = _detected.FilePath;
                    break;
                case FileKind.IcepakPackfile:
                    if (!_detected.IsUnpacked) Unpack();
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

            string? validationError = ValidateLaunchPath(app.ExecutablePath, myPath);
            if (validationError is not null) return validationError;

            try
            {
                using var process = new Process();
                process.StartInfo.FileName = app.ExecutablePath;
                process.StartInfo.ArgumentList.Add(myPath);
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
