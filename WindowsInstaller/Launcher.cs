using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Reflection;

namespace LadybirdLauncher
{
    static class Program
    {
        static readonly string BaseDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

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

        static void TryUpdate()
        {
            try
            {
                string versionFile = Path.Combine(BaseDir, "version.txt");
                string localBuild = File.Exists(versionFile) ? File.ReadAllText(versionFile).Trim() : "";

                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                using (var http = new HttpClient())
                {
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("LadybirdLauncher/1.0");
                    http.Timeout = TimeSpan.FromSeconds(8);
                    string json = http.GetStringAsync("https://api.github.com/repos/Senelis123/ladybird/releases/latest").Result;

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
                    string expected = http.GetStringAsync(hm.Groups[1].Value).Result.Trim().ToLowerInvariant();
                    if (!Regex.IsMatch(expected, @"^[0-9a-f]{64}$")) return;

                    string tmp = Path.Combine(Path.GetTempPath(), "LadybirdSetup-update.exe");
                    http.Timeout = TimeSpan.FromMinutes(30);
                    byte[] data = http.GetByteArrayAsync(url).Result;

                    string actual;
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                        actual = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
                    if (actual != expected) return; // mismatch: do not run it, just start the installed browser

                    File.WriteAllBytes(tmp, data);

                    Process p = Process.Start(new ProcessStartInfo
                    {
                        FileName = tmp,
                        Arguments = "/VERYSILENT /NORESTART",
                        UseShellExecute = true
                    });
                    if (p != null) p.WaitForExit();
                }
            }
            catch
            {
                // Offline or any check failure: just run the installed browser.
            }
        }
    }
}
