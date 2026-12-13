using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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

        // The editable ComboBox uses ToString() for its text when an item is selected.
        public override string ToString() => FileName;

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
            _ => "None",
        };

        public string FileVersion => _detected.FileVersion;

        public bool HasKnownDisplayVersion => FileReleaseVersion is not null;

        public void Extract()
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
            catch (Exception ex) when (FileDetector.IsParseException(ex))
            {
                _detected = new DetectedFile(_detected.FileName, FileKind.Error, ex.Message, _detected.FilePath, false);
            }
        }

        public void CheckFile(string path)
        {
            _detected = FileDetector.Detect(path) ?? DetectedFile.None(path);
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
                    if (!_detected.IsExtracted) Extract();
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
