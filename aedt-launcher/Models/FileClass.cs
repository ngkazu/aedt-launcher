using System;
using System.Collections.Generic;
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
            FileKind.Aedt or FileKind.AedtArchive => "AEDT",
            FileKind.SIwave or FileKind.SIwaveArchive => "SIwave",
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

        public string? ErrorMessage => _detected.ErrorMessage;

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
                    SetError($"Refusing to extract: unsafe folder name '{unsafeName}'");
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
                SetError(ex.Message);
            }
        }

        private void SetError(string message) =>
            _detected = new DetectedFile(_detected.FileName, FileKind.Error, "None", _detected.FilePath, false, message);

        public void CheckFile(string path)
        {
            _historyPath = path;
            _detected = FileDetector.Detect(path) ?? DetectedFile.None(path);
        }

        private static string? FindUnsafeTopLevelName(string archivePath)
        {
            using var stream = File.OpenRead(archivePath);
            using var reader = ReaderFactory.OpenReader(stream);
            while (reader.MoveToNextEntry())
            {
                string topLevel = (reader.Entry.Key ?? string.Empty).Split('/', '\\')[0];
                if (AppLauncher.HasUnsafePathCharacters(topLevel)) return topLevel;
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
                    if (_detected.FileType == FileKind.Error) return _detected.ErrorMessage;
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

            return AppLauncher.Launch(app.ExecutablePath, myPath);
        }
    }
}
