using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace aedt_launcher
{
    public enum UpdateStatus
    {
        UpToDate,
        Available,
        Failed,
    }

    public sealed record UpdateCheckResult(UpdateStatus Status, string? LatestVersion = null, string? ReleaseUrl = null);

    public static class UpdateChecker
    {
        private const string LatestReleaseUrl = "https://api.github.com/repos/ngkazu/aedt-launcher/releases/latest";

        // The release link is opened with ShellExecute, so only this project's GitHub pages are accepted.
        private const string TrustedReleaseUrlPrefix = "https://github.com/ngkazu/aedt-launcher/";

        private static readonly HttpClient HttpClient = CreateHttpClient();

        public static async Task<UpdateCheckResult> CheckAsync(string currentVersion)
        {
            try
            {
                using HttpResponseMessage response = await HttpClient.GetAsync(LatestReleaseUrl);
                if (!response.IsSuccessStatusCode)
                {
                    return new UpdateCheckResult(UpdateStatus.Failed);
                }

                using Stream stream = await response.Content.ReadAsStreamAsync();
                using JsonDocument document = await JsonDocument.ParseAsync(stream);
                JsonElement root = document.RootElement;
                string tagName = root.GetProperty("tag_name").GetString() ?? string.Empty;
                string releaseUrl = root.GetProperty("html_url").GetString() ?? string.Empty;

                return Evaluate(currentVersion, tagName, releaseUrl);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException)
            {
                return new UpdateCheckResult(UpdateStatus.Failed);
            }
        }

        public static UpdateCheckResult Evaluate(string currentVersion, string tagName, string releaseUrl)
        {
            if (!Version.TryParse(currentVersion, out Version? current)
                || !Version.TryParse(tagName.TrimStart('v', 'V'), out Version? latest))
            {
                return new UpdateCheckResult(UpdateStatus.Failed);
            }

            UpdateStatus status = latest > current ? UpdateStatus.Available : UpdateStatus.UpToDate;
            string? trustedUrl = releaseUrl.StartsWith(TrustedReleaseUrlPrefix, StringComparison.OrdinalIgnoreCase) ? releaseUrl : null;
            return new UpdateCheckResult(status, latest.ToString(), trustedUrl);
        }

        private static HttpClient CreateHttpClient()
        {
            // GitHub's API rejects requests without a User-Agent header.
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("aedt-launcher");
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            return client;
        }
    }
}
