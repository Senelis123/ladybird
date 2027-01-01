using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Reflection;
using System.Threading;

namespace LadybirdLauncher
{
    static class Program
    {
        static readonly string BaseDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        // Two attempts per request: a cold start or a flaky connection must not silently skip an update.
        const int Attempts = 2;
        static readonly TimeSpan MetadataTimeout = TimeSpan.FromSeconds(30);
        static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(30);
        static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

        static int Main()
        {
            TryUpdate();
            return LaunchBrowser();
        }

        static int LaunchBrowser()
        {
            string exe = Path.Combine(BaseDir, "bin", "ladybird.exe");
            if (!File.Exists(exe))
                exe = Path.Combine(BaseDir, "Install", "bin", "ladybird.exe");
            if (!File.Exists(exe))
                return 1;
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                WorkingDirectory = Path.GetDirectoryName(exe),
                UseShellExecute = true
            });
            return 0;
        }

        // .NET Framework refuses to change HttpClient.Timeout once a request has run on that instance,
        // and the metadata check and the installer download need different timeouts. So each request
        // gets its own client. (The previous version set the timeout twice on one client, which threw
        // on every update and left the browser running the old build.)
        static HttpClient NewClient(TimeSpan timeout)
        {
            HttpClient http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("LadybirdLauncher/1.1");
            http.Timeout = timeout;
            return http;
        }

        static string GetString(string url, TimeSpan timeout)
        {
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                try
                {
                    using (HttpClient http = NewClient(timeout))
                        return http.GetStringAsync(url).Result;
                }
                catch
                {
                    if (attempt + 1 < Attempts)
                        Thread.Sleep(RetryDelay);
                }
            }
            return null;
        }

        static byte[] GetBytes(string url, TimeSpan timeout)
        {
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                try
                {
                    using (HttpClient http = NewClient(timeout))
                        return http.GetByteArrayAsync(url).Result;
                }
                catch
                {
                    if (attempt + 1 < Attempts)
                        Thread.Sleep(RetryDelay);
                }
            }
            return null;
        }

        static void TryUpdate()
        {
            try
            {
                string versionFile = Path.Combine(BaseDir, "version.txt");
                string localBuild = File.Exists(versionFile) ? File.ReadAllText(versionFile).Trim() : "";

                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                string json = GetString("https://api.github.com/repos/Senelis123/ladybird/releases/latest", MetadataTimeout);
                if (json == null) return;

                Match bm = Regex.Match(json, @"Build-Id:\s*(\d+)");
                if (!bm.Success) return;
                string remoteBuild = bm.Groups[1].Value;

                long r = 0, l = 0;
                long.TryParse(remoteBuild, out r);
                long.TryParse(localBuild, out l);
                if (r == 0 || r <= l) return;

                Match um = Regex.Match(json, @"""browser_download_url""\s*:\s*""([^""]*LadybirdSetup\.exe)""");
                if (!um.Success) return;
                string url = um.Groups[1].Value;

                // The release must publish a SHA256 of the installer. No hash, no update.
                Match hm = Regex.Match(json, @"""browser_download_url""\s*:\s*""([^""]*LadybirdSetup\.exe\.sha256)""");
                if (!hm.Success) return;
                string expected = GetString(hm.Groups[1].Value, MetadataTimeout);
                if (expected == null) return;
                expected = expected.Trim().ToLowerInvariant();
                if (!Regex.IsMatch(expected, @"^[0-9a-f]{64}$")) return;

                byte[] data = GetBytes(url, DownloadTimeout);
                if (data == null) return;

                string actual;
                using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
                    actual = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
                if (actual != expected) return; // mismatch: do not run it, just start the installed browser

                string tmp = Path.Combine(Path.GetTempPath(), "LadybirdSetup-update.exe");
                File.WriteAllBytes(tmp, data);

                Process p = Process.Start(new ProcessStartInfo
                {
                    FileName = tmp,
                    Arguments = "/VERYSILENT /NORESTART",
                    UseShellExecute = true
                });
                if (p != null) p.WaitForExit();
            }
            catch
            {
                // Offline or any check failure: just run the installed browser.
            }
        }
    }
}
