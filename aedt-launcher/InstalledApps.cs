using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace aedt_launcher
{
    internal enum AppKind
    {
        Aedt,
        SIwave,
        Icepak
    }

    internal readonly record struct ReleaseVersion(int Year, int Release) : IComparable<ReleaseVersion>
    {
        public static readonly ReleaseVersion Aedt2024_1 = new(2024, 1);
        public static readonly ReleaseVersion Cutoff2024_2 = new(2024, 2);
        public static readonly ReleaseVersion Aedt2025_1 = new(2025, 1);

        private static readonly Regex VersionPattern = new(@"^\s*(\d{4}|\d{2})\.(\d)(?!\d)", RegexOptions.CultureInvariant);

        public string Display => $"{Year}.{Release}";

        public static ReleaseVersion? Parse(string? text)
        {
            Match match = VersionPattern.Match(text ?? string.Empty);
            if (!match.Success) return null;

            int year = int.Parse(match.Groups[1].Value);
            if (year < 100) year += 2000;
            return new ReleaseVersion(year, int.Parse(match.Groups[2].Value));
        }

        public int CompareTo(ReleaseVersion other) => (Year, Release).CompareTo((other.Year, other.Release));

        public static bool operator <(ReleaseVersion left, ReleaseVersion right) => left.CompareTo(right) < 0;
        public static bool operator >(ReleaseVersion left, ReleaseVersion right) => left.CompareTo(right) > 0;
        public static bool operator <=(ReleaseVersion left, ReleaseVersion right) => left.CompareTo(right) <= 0;
        public static bool operator >=(ReleaseVersion left, ReleaseVersion right) => left.CompareTo(right) >= 0;
    }

    internal sealed record InstalledApp(AppKind Kind, ReleaseVersion Version, string ExecutablePath)
    {
        public string Display => Version.Display;
    }

    internal static class InstalledApps
    {
        // Environment variable names end with the release number as 3 digits, e.g. ANSYSEM_ROOT241 = 2024.1.
        private static readonly Regex AnsysEmRootPattern = new(@"^ANSYSEM_ROOT(\d{2})(\d)$", RegexOptions.CultureInvariant);
        private static readonly Regex AwpRootPattern = new(@"^AWP_ROOT(\d{2})(\d)$", RegexOptions.CultureInvariant);

        public static IReadOnlyList<InstalledApp> FromEnvironment()
        {
            IEnumerable<(string Name, string Value)> variables = Environment.GetEnvironmentVariables()
                .Cast<DictionaryEntry>()
                .Select(entry => (Name: (string)entry.Key, Value: (string?)entry.Value ?? string.Empty));
            return Detect(variables, File.Exists);
        }

        public static IReadOnlyList<InstalledApp> Detect(IEnumerable<(string Name, string Value)> variables, Func<string, bool> fileExists)
        {
            var apps = new List<InstalledApp>();
            foreach (var (name, value) in variables)
            {
                if (string.IsNullOrWhiteSpace(value)) continue;

                Match aemMatch = AnsysEmRootPattern.Match(name);
                if (aemMatch.Success)
                {
                    ReleaseVersion version = ParseEnvSuffix(aemMatch);
                    AddIfExists(apps, fileExists, AppKind.Aedt, version, Path.Combine(value, "ansysedt.exe"));
                    AddIfExists(apps, fileExists, AppKind.SIwave, version, Path.Combine(value, "siwave.exe"));
                    continue;
                }

                Match awpMatch = AwpRootPattern.Match(name);
                if (awpMatch.Success)
                {
                    ReleaseVersion version = ParseEnvSuffix(awpMatch);
                    string batch = $"icepak{version.Year % 100}.{version.Release}win64.bat";
                    AddIfExists(apps, fileExists, AppKind.Icepak, version, Path.Combine(value, "Icepak", "bin", batch));
                }
            }
            return apps;
        }

        public static IReadOnlyList<InstalledApp> GetCandidates(FileKind fileKind, ReleaseVersion? fileVersion, IEnumerable<InstalledApp> installed)
        {
            if (fileVersion is not { } version) return Array.Empty<InstalledApp>();

            IEnumerable<InstalledApp> matches = fileKind switch
            {
                FileKind.Aedt or FileKind.AedtArchive => installed.Where(a => a.Kind == AppKind.Aedt && IsAedtCompatible(version, a.Version)),
                FileKind.Icepak or FileKind.IcepakPackfile => installed.Where(a => a.Kind == AppKind.Icepak && a.Version <= ReleaseVersion.Cutoff2024_2),
                FileKind.SIwave or FileKind.SIwaveArchive => installed.Where(a => a.Kind == AppKind.SIwave),
                _ => Enumerable.Empty<InstalledApp>(),
            };
            return matches.OrderByDescending(a => a.Version).ToList();
        }

        public static InstalledApp? SelectDefault(ReleaseVersion? fileVersion, IReadOnlyList<InstalledApp> candidates)
        {
            if (candidates.Count == 0) return null;

            if (fileVersion is { } version)
            {
                InstalledApp? sameVersion = candidates.FirstOrDefault(a => a.Version == version);
                if (sameVersion != null) return sameVersion;

                if (version <= ReleaseVersion.Cutoff2024_2)
                {
                    InstalledApp? olderOrEqual = candidates.FirstOrDefault(a => a.Version <= ReleaseVersion.Cutoff2024_2);
                    if (olderOrEqual != null) return olderOrEqual;
                }
            }
            return candidates[0];
        }

        private static bool IsAedtCompatible(ReleaseVersion file, ReleaseVersion app)
        {
            if (file < ReleaseVersion.Aedt2024_1) return app.Year <= 2024;
            if (file >= ReleaseVersion.Aedt2025_1) return app >= ReleaseVersion.Aedt2025_1;
            return true;
        }

        private static ReleaseVersion ParseEnvSuffix(Match match) =>
            new(2000 + int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));

        private static void AddIfExists(List<InstalledApp> apps, Func<string, bool> fileExists, AppKind kind, ReleaseVersion version, string executablePath)
        {
            if (fileExists(executablePath))
            {
                apps.Add(new InstalledApp(kind, version, executablePath));
            }
        }
    }
}
