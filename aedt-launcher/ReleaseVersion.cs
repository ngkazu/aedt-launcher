using System;
using System.Text.RegularExpressions;

namespace aedt_launcher
{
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
}
