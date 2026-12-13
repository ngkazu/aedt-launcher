using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using SharpCompress.Common;
using SharpCompress.Writers;
using SharpCompress.Writers.Tar;

namespace aedt_launcher
{
    internal static class IcepakPackager
    {
        public const string Main = "main";
        public const string All = "ALL";

        public static IReadOnlyList<string> GetSolutionIds(string directory)
        {
            if (!Directory.Exists(directory)) return Array.Empty<string>();

            return Directory.EnumerateFiles(directory, "*.model", SearchOption.TopDirectoryOnly)
                .Select(path => Path.GetFileName(path))
                .Where(name => name is not null && !name.Equals("model", StringComparison.OrdinalIgnoreCase))
                .Select(name => Path.GetFileNameWithoutExtension(name!))
                .Where(id => File.Exists(Path.Combine(directory, id + ".problem")))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static string GetOutputPath(string directory, string solutionId)
        {
            string folderName = GetFolderName(directory);
            string parent = Directory.GetParent(directory)?.FullName
                ?? throw new InvalidDataException("The Icepak folder has no parent directory.");
            return Path.Combine(parent, $"{folderName}_{solutionId}.tzr");
        }

        public static IReadOnlyList<string> Create(string directory, string selection)
        {
            string[] solutionIds = selection == All
                ? new[] { Main }.Concat(GetSolutionIds(directory)).ToArray()
                : new[] { selection };

            return solutionIds.Select(id => CreateOne(directory, id)).ToList();
        }

        private static string CreateOne(string directory, string solutionId)
        {
            string folderName = GetFolderName(directory);
            string outputPath = GetOutputPath(directory, solutionId);
            string modelName = solutionId == Main ? "model" : solutionId + ".model";
            string problemName = solutionId == Main ? "problem" : solutionId + ".problem";

            var inputs = new List<(string SourcePath, string ArchiveName)>
            {
                (RequireFile(directory, modelName), "model"),
                (RequireFile(directory, problemName), "problem"),
            };
            AddCommonFile(inputs, directory, "job");
            AddCommonFile(inputs, directory, "image.ppm");
            AddCommonFile(inputs, directory, "materials_from_libraries");
            AddMatchingFiles(inputs, directory, "*.bool");
            AddMatchingFiles(inputs, directory, "*.info");

            using var fileStream = File.Create(outputPath);
            using var gzipStream = new GZipStream(fileStream, CompressionLevel.Optimal);
            using var tarWriter = new TarWriter(gzipStream, new TarWriterOptions(CompressionType.None, true));
            foreach ((string sourcePath, string archiveName) in inputs)
            {
                using var source = File.OpenRead(sourcePath);
                string entryName = $"{folderName}_{solutionId}/{archiveName}";
                tarWriter.Write(entryName, source, File.GetLastWriteTimeUtc(sourcePath));
            }

            return outputPath;
        }

        private static string GetFolderName(string directory)
        {
            string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
            return Path.GetFileName(fullPath);
        }

        private static string RequireFile(string directory, string name)
        {
            string path = Path.Combine(directory, name);
            if (!File.Exists(path))
            {
                throw new InvalidDataException($"Required Icepak file is missing: {name}");
            }
            return path;
        }

        private static void AddCommonFile(List<(string SourcePath, string ArchiveName)> inputs, string directory, string name)
        {
            string path = Path.Combine(directory, name);
            if (File.Exists(path))
            {
                inputs.Add((path, name));
            }
        }

        private static void AddMatchingFiles(
            List<(string SourcePath, string ArchiveName)> inputs,
            string directory,
            string pattern)
        {
            foreach (string path in Directory.EnumerateFiles(directory, pattern, SearchOption.TopDirectoryOnly)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                inputs.Add((path, Path.GetFileName(path)));
            }
        }
    }
}
