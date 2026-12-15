using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace FrenchiePet
{
#pragma warning disable 0649
    [DataContract]
    internal sealed class ReleaseVersionManifest
    {
        [DataMember(Name = "sha256")]
        public string Sha256;

        [DataMember(Name = "commit")]
        public string Commit;
    }
#pragma warning restore 0649

    internal static class AutoUpdater
    {
        public const string VersionUrl = "https://github.com/Danagar42/Filip/releases/download/latest/version.json";
        public const string ExeUrl = "https://github.com/Danagar42/Filip/releases/download/latest/FrenchiePet.exe";

        public static volatile bool SkipStartupCheck = false;
        private static int _isChecking = 0;

        public static void CheckAndApplyAsync(bool isManual, Action<string> onNotify, Action requestExit)
        {
            if (Interlocked.CompareExchange(ref _isChecking, 1, 0) != 0)
            {
                return;
            }

            Thread worker = new Thread(delegate()
            {
                string updatePath = null;
                try
                {
                    string exePath = Process.GetCurrentProcess().MainModule.FileName;
                    string exeDir = Path.GetDirectoryName(exePath);

                    if (!isManual)
                    {
                        if (SkipStartupCheck)
                        {
                            return;
                        }
                        if (!string.IsNullOrEmpty(exeDir) && Directory.Exists(Path.Combine(exeDir, ".git")))
                        {
                            return;
                        }
                        Thread.Sleep(3000);
                    }

                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;

                    string json = DownloadString(VersionUrl, 10000);
                    ReleaseVersionManifest manifest = ParseManifest(json);
                    if (manifest == null || !IsValidSha256(manifest.Sha256))
                    {
                        if (isManual && onNotify != null)
                        {
                            onNotify(Strings.UpdateFailed);
                        }
                        return;
                    }

                    string localHash = ComputeFileSha256(exePath);
                    if (string.Equals(localHash, manifest.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        if (isManual && onNotify != null)
                        {
                            onNotify(Strings.UpdateUpToDate);
                        }
                        return;
                    }

                    updatePath = exePath + ".update";
                    if (File.Exists(updatePath))
                    {
                        File.Delete(updatePath);
                    }

                    DownloadFile(ExeUrl, updatePath, 30000);
                    string downloadedHash = ComputeFileSha256(updatePath);
                    if (!string.Equals(downloadedHash, manifest.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        try { File.Delete(updatePath); } catch { }
                        if (isManual && onNotify != null)
                        {
                            onNotify(Strings.UpdateFailed);
                        }
                        return;
                    }

                    int pid = Process.GetCurrentProcess().Id;
                    string scriptPath = Path.Combine(Path.GetTempPath(), "FrenchiePet_update.cmd");
                    string scriptContent = string.Format(
                        "@echo off\r\n" +
                        "chcp 65001 >nul\r\n" +
                        "set \"PID={0}\"\r\n" +
                        "set \"SRC={1}\"\r\n" +
                        "set \"DST={2}\"\r\n" +
                        "for /L %%i in (1,1,20) do (\r\n" +
                        "  tasklist /FI \"PID eq %PID%\" 2>nul | find \"%PID%\" >nul\r\n" +
                        "  if errorlevel 1 goto apply\r\n" +
                        "  ping -n 2 127.0.0.1 >nul\r\n" +
                        ")\r\n" +
                        ":apply\r\n" +
                        "move /y \"%SRC%\" \"%DST%\" >nul 2>&1\r\n" +
                        "if exist \"%DST%\" start \"\" \"%DST%\" --updated\r\n" +
                        "(goto) 2>nul & del \"%~f0\"\r\n",
                        pid,
                        updatePath,
                        exePath);

                    File.WriteAllText(scriptPath, scriptContent, new UTF8Encoding(false));

                    if (onNotify != null)
                    {
                        onNotify(Strings.UpdateInstalling);
                    }

                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + scriptPath + "\"");
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    Process.Start(psi);

                    if (requestExit != null)
                    {
                        requestExit();
                    }
                }
                catch
                {
                    if (!string.IsNullOrEmpty(updatePath) && File.Exists(updatePath))
                    {
                        try { File.Delete(updatePath); } catch { }
                    }
                    if (isManual && onNotify != null)
                    {
                        onNotify(Strings.UpdateFailed);
                    }
                }
                finally
                {
                    Interlocked.Exchange(ref _isChecking, 0);
                }
            });

            worker.IsBackground = true;
            worker.Start();
        }

        internal static ReleaseVersionManifest ParseManifest(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(ReleaseVersionManifest));
                    return ser.ReadObject(ms) as ReleaseVersionManifest;
                }
            }
            catch
            {
                return null;
            }
        }

        internal static bool IsValidSha256(string hash)
        {
            if (string.IsNullOrEmpty(hash) || hash.Length != 64)
            {
                return false;
            }
            for (int i = 0; i < hash.Length; i++)
            {
                char c = hash[i];
                bool isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!isHex)
                {
                    return false;
                }
            }
            return true;
        }

        internal static string ComputeBytesSha256(byte[] data)
        {
            if (data == null)
            {
                return string.Empty;
            }
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        internal static string ComputeFileSha256(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private static string DownloadString(string url, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = true;
            req.UserAgent = "FrenchiePet-Updater/1.0";

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static void DownloadFile(string url, string destinationPath, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = true;
            req.UserAgent = "FrenchiePet-Updater/1.0";

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream input = resp.GetResponseStream())
            using (FileStream output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] buffer = new byte[16384];
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                }
            }
        }
    }
}
