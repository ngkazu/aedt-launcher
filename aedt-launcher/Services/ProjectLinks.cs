namespace aedt_launcher
{
    internal static class ProjectLinks
    {
        public const string Repository = "https://github.com/ngkazu/aedt-launcher";

        // URLs are opened with ShellExecute, so only pages under this prefix are trusted.
        public const string TrustedUrlPrefix = Repository + "/";
    }
}
