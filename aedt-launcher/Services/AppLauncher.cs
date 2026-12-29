using System;
using System.Diagnostics;

namespace aedt_launcher
{
    internal static class AppLauncher
    {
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

        // Returns null on success, otherwise the error message to show.
        public static string? Launch(string executablePath, string path)
        {
            string? validationError = ValidateLaunchPath(executablePath, path);
            if (validationError is not null) return validationError;

            try
            {
                using var process = new Process();
                process.StartInfo.FileName = executablePath;
                process.StartInfo.ArgumentList.Add(path);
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
