using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace FrenchiePet
{
#pragma warning disable 0649
    [DataContract]
    internal sealed class PlatformReleaseInfo
    {
        [DataMember(Name = "version")]
        public string Version;

        [DataMember(Name = "sha256")]
        public string Sha256;

        [DataMember(Name = "url")]
        public string Url;
    }

    [DataContract]
    internal sealed class ReleaseVersionManifest
    {
        [DataMember(Name = "version")]
        public string Version;

        [DataMember(Name = "sha256")]
        public string Sha256;

        [DataMember(Name = "commit")]
        public string Commit;

        [DataMember(Name = "notes")]
        public string Notes;

        [DataMember(Name = "windows")]
        public PlatformReleaseInfo Windows;

        [DataMember(Name = "macos")]
        public PlatformReleaseInfo MacOS;
    }
#pragma warning restore 0649

    internal static class AutoUpdater
    {
        public const string VersionUrl = "https://github.com/Danagar42/Filip/releases/download/latest/version.json";
        public const string ExeUrl = "https://github.com/Danagar42/Filip/releases/download/latest/FrenchiePet.exe";
        private const string TempUpdaterFileName = "FrenchiePet_updater.exe";
        private const string PendingNotesFileName = "pending_update_notes.txt";
        private const string StagedNotesFileName = "pending_update_notes.staged";

        public static volatile bool SkipStartupCheck = false;
        private static int _isChecking = 0;

        internal static Version GetCurrentVersion()
        {
            try
            {
                return Assembly.GetExecutingAssembly().GetName().Version;
            }
            catch
            {
                return new Version(1, 1, 0, 0);
            }
        }

        internal static string GetDisplayVersion(Version v)
        {
            if (v == null) return "1.1.0";
            if (v.Build >= 0)
            {
                return string.Format("{0}.{1}.{2}", v.Major, v.Minor, v.Build);
            }
            return string.Format("{0}.{1}.0", v.Major, v.Minor);
        }

        internal static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrEmpty(text)) return false;
            string cleaned = text.Trim();
            if (cleaned.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned.Substring(1).Trim();
            }
            if (string.IsNullOrEmpty(cleaned)) return false;

            Version parsed;
            if (!Version.TryParse(cleaned, out parsed))
            {
                return false;
            }
            int build = parsed.Build < 0 ? 0 : parsed.Build;
            int rev = parsed.Revision < 0 ? 0 : parsed.Revision;
            version = new Version(parsed.Major, parsed.Minor, build, rev);
            return true;
        }

        internal static bool IsTrustedReleaseUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
            if (!string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase)) return false;
            string host = uri.Host ?? string.Empty;
            return string.Equals(host, "github.com", StringComparison.OrdinalIgnoreCase)
                || string.Equals(host, "objects.githubusercontent.com", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool ResolveWindowsTarget(ReleaseVersionManifest manifest, out string version, out string sha256, out string downloadUrl)
        {
            version = null;
            sha256 = null;
            downloadUrl = ExeUrl;
            if (manifest == null) return false;

            if (manifest.Windows != null && IsValidSha256(manifest.Windows.Sha256))
            {
                version = manifest.Windows.Version;
                sha256 = manifest.Windows.Sha256;
                if (IsTrustedReleaseUrl(manifest.Windows.Url))
                {
                    downloadUrl = manifest.Windows.Url;
                }
                return true;
            }

            if (IsValidSha256(manifest.Sha256))
            {
                version = manifest.Version;
                sha256 = manifest.Sha256;
                return true;
            }

            return false;
        }

        internal static bool IsUpdateAvailable(Version localVersion, ReleaseVersionManifest manifest, string localSha256)
        {
            string targetVersion;
            string targetSha;
            string targetUrl;
            if (!ResolveWindowsTarget(manifest, out targetVersion, out targetSha, out targetUrl))
            {
                return false;
            }

            Version remoteVersion;
            if (localVersion != null && TryParseVersion(targetVersion, out remoteVersion))
            {
                int localBuild = localVersion.Build < 0 ? 0 : localVersion.Build;
                int localRev = localVersion.Revision < 0 ? 0 : localVersion.Revision;
                Version normalizedLocal = new Version(localVersion.Major, localVersion.Minor, localBuild, localRev);
                return remoteVersion > normalizedLocal;
            }

            return !string.Equals(localSha256, targetSha, StringComparison.OrdinalIgnoreCase);
        }

        public static void CheckAndApplyAsync(bool isManual, Action<string> onNotify, Action requestExit)
        {
            if (Interlocked.CompareExchange(ref _isChecking, 1, 0) != 0)
            {
                return;
            }

            Thread worker = new Thread(delegate()
            {
                string tempUpdaterPath = null;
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

                    WeatherService.EnsureModernTls();

                    string json = DownloadString(VersionUrl, 10000);
                    ReleaseVersionManifest manifest = ParseManifest(json);
                    string targetVersion;
                    string targetSha;
                    string targetUrl;
                    if (!ResolveWindowsTarget(manifest, out targetVersion, out targetSha, out targetUrl))
                    {
                        AppLogger.Warn("Updater", "Invalid or empty release manifest received.");
                        if (isManual && onNotify != null)
                        {
                            onNotify(Strings.UpdateFailed);
                        }
                        return;
                    }

                    Version localVersion = GetCurrentVersion();
                    string localHash = ComputeFileSha256(exePath);
                    if (!IsUpdateAvailable(localVersion, manifest, localHash))
                    {
                        AppLogger.Info("Updater", "Up to date. Local=" + GetDisplayVersion(localVersion) + ", Remote=" + (targetVersion ?? "(none)"));
                        if (isManual && onNotify != null)
                        {
                            onNotify(Strings.UpdateUpToDate);
                        }
                        return;
                    }

                    AppLogger.Info("Updater", "Update found: " + (targetVersion ?? manifest.Commit ?? "new"));

                    tempUpdaterPath = Path.Combine(Path.GetTempPath(), TempUpdaterFileName);
                    if (File.Exists(tempUpdaterPath))
                    {
                        File.Delete(tempUpdaterPath);
                    }

                    DownloadFile(targetUrl, tempUpdaterPath, 30000);
                    string downloadedHash = ComputeFileSha256(tempUpdaterPath);
                    if (!string.Equals(downloadedHash, targetSha, StringComparison.OrdinalIgnoreCase))
                    {
                        AppLogger.Warn("Updater", "Downloaded SHA256 mismatch.");
                        try { File.Delete(tempUpdaterPath); } catch { }
                        if (isManual && onNotify != null)
                        {
                            onNotify(Strings.UpdateFailed);
                        }
                        return;
                    }

                    if (!CanWriteToDirectory(exeDir))
                    {
                        AppLogger.Warn("Updater", "Target directory is not writable; skipping auto-update: " + (exeDir ?? "(null)"));
                        try { File.Delete(tempUpdaterPath); } catch { }
                        if (isManual && onNotify != null)
                        {
                            onNotify(Strings.UpdateFailed);
                        }
                        return;
                    }

                    StagePendingUpdateNotes(targetVersion, manifest.Notes);

                    int pid = Process.GetCurrentProcess().Id;
                    ProcessStartInfo psi = new ProcessStartInfo(
                        tempUpdaterPath,
                        string.Format("--apply-update {0} \"{1}\"", pid, exePath));
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    Process.Start(psi);

                    if (onNotify != null)
                    {
                        onNotify(Strings.UpdateInstalling);
                    }

                    if (requestExit != null)
                    {
                        requestExit();
                    }
                }
                catch (Exception ex)
                {
                    AppLogger.Error("Updater", "Update check/apply failed.", ex);
                    if (!string.IsNullOrEmpty(tempUpdaterPath) && File.Exists(tempUpdaterPath))
                    {
                        try { File.Delete(tempUpdaterPath); } catch { }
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

        internal static bool CanWriteToDirectory(string dirPath)
        {
            if (string.IsNullOrEmpty(dirPath)) return false;
            try
            {
                if (!Directory.Exists(dirPath)) return false;
                string probe = Path.Combine(dirPath, ".minifilip_write_probe_" + Guid.NewGuid().ToString("N"));
                using (FileStream fs = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    fs.WriteByte(0);
                }
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static bool TryAtomicReplaceExecutable(string sourceExePath, string targetExePath)
        {
            if (string.IsNullOrEmpty(sourceExePath) || string.IsNullOrEmpty(targetExePath) || !File.Exists(sourceExePath))
            {
                return false;
            }

            string newPath = targetExePath + ".new";
            string bakPath = targetExePath + ".bak";
            try
            {
                File.Copy(sourceExePath, newPath, true);
                if (File.Exists(targetExePath))
                {
                    File.Replace(newPath, targetExePath, bakPath);
                }
                else
                {
                    File.Move(newPath, targetExePath);
                }
                return true;
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Updater", "Atomic replace failed: " + ex.Message);
                try { if (File.Exists(newPath)) File.Delete(newPath); } catch { }
                return false;
            }
        }

        internal static void CleanupBackupExe(string exePath)
        {
            try
            {
                if (string.IsNullOrEmpty(exePath)) return;
                string bakPath = exePath + ".bak";
                if (File.Exists(bakPath))
                {
                    File.Delete(bakPath);
                }
            }
            catch
            {
            }
        }

        internal static void ApplyUpdateAndRestart(int parentPid, string targetExePath)
        {
            if (string.IsNullOrEmpty(targetExePath)) return;

            try
            {
                for (int i = 0; i < 60; i++)
                {
                    bool stillRunning = false;
                    try
                    {
                        using (Process p = Process.GetProcessById(parentPid))
                        {
                            if (!p.HasExited)
                            {
                                stillRunning = true;
                            }
                        }
                    }
                    catch
                    {
                        stillRunning = false;
                    }

                    if (!stillRunning) break;
                    Thread.Sleep(250);
                }

                string sourceExePath = Process.GetCurrentProcess().MainModule.FileName;
                bool copied = false;
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    if (TryAtomicReplaceExecutable(sourceExePath, targetExePath))
                    {
                        copied = true;
                        break;
                    }
                    Thread.Sleep(300);
                }

                FinalizeStagedUpdateNotes(copied);

                if (copied && File.Exists(targetExePath))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(targetExePath, "--updated");
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                }
                else if (File.Exists(targetExePath))
                {
                    AppLogger.Warn("Updater", "Update copy failed; relaunching existing executable.");
                    ProcessStartInfo psi = new ProcessStartInfo(targetExePath, "--no-update");
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                }
            }
            catch (Exception ex)
            {
                FinalizeStagedUpdateNotes(false);
                AppLogger.Error("Updater", "ApplyUpdateAndRestart failed.", ex);
            }
        }

        internal static void CleanupTempUpdater()
        {
            try
            {
                string tempUpdaterPath = Path.Combine(Path.GetTempPath(), TempUpdaterFileName);
                if (File.Exists(tempUpdaterPath))
                {
                    for (int i = 0; i < 6; i++)
                    {
                        try
                        {
                            File.Delete(tempUpdaterPath);
                            break;
                        }
                        catch
                        {
                            Thread.Sleep(200);
                        }
                    }
                }
            }
            catch
            {
            }
        }

        internal static void StagePendingUpdateNotes(string version, string notes)
        {
            try
            {
                string ver = !string.IsNullOrEmpty(version) ? version.Trim() : "";
                string noteText = !string.IsNullOrEmpty(notes) ? notes.Trim() : "";
                if (string.IsNullOrEmpty(ver) && string.IsNullOrEmpty(noteText)) return;

                string dir = AppLogger.GetLogDirectory();
                Directory.CreateDirectory(dir);
                string stagedPath = Path.Combine(dir, StagedNotesFileName);
                string text = string.IsNullOrEmpty(noteText) ? ver : (string.IsNullOrEmpty(ver) ? noteText : (ver + ": " + noteText));
                File.WriteAllText(stagedPath, text, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Updater", "Failed to stage pending update notes: " + ex.Message);
            }
        }

        internal static void FinalizeStagedUpdateNotes(bool updateSucceeded)
        {
            try
            {
                string dir = AppLogger.GetLogDirectory();
                string stagedPath = Path.Combine(dir, StagedNotesFileName);
                string finalPath = Path.Combine(dir, PendingNotesFileName);
                if (!File.Exists(stagedPath)) return;

                if (updateSucceeded)
                {
                    if (File.Exists(finalPath))
                    {
                        File.Replace(stagedPath, finalPath, null);
                    }
                    else
                    {
                        File.Move(stagedPath, finalPath);
                    }
                }
                else
                {
                    File.Delete(stagedPath);
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Updater", "Failed to finalize staged update notes: " + ex.Message);
            }
        }

        internal static string ConsumePendingUpdateNotes()
        {
            try
            {
                string path = Path.Combine(AppLogger.GetLogDirectory(), PendingNotesFileName);
                if (!File.Exists(path)) return null;
                string text = File.ReadAllText(path, Encoding.UTF8);
                File.Delete(path);
                return string.IsNullOrEmpty(text) ? null : text.Trim();
            }
            catch
            {
                return null;
            }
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
            catch (Exception ex)
            {
                AppLogger.Warn("Updater", "Failed to parse version manifest: " + ex.Message);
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
            req.UserAgent = "FrenchiePet-Updater/1.1";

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
            req.UserAgent = "FrenchiePet-Updater/1.1";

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
