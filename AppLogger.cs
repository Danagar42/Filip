using System;
using System.IO;
using System.Text;

namespace FrenchiePet
{
    internal static class AppLogger
    {
        private const long MaxLogBytes = 256 * 1024;
        private static readonly object SyncRoot = new object();

        internal static string LogDirectoryOverride = null;
        internal static volatile bool UseExternalAssets = false;

        public static string GetLogDirectory()
        {
            if (!string.IsNullOrEmpty(LogDirectoryOverride))
            {
                return LogDirectoryOverride;
            }
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FrenchiePet");
        }

        public static string GetLogFilePath()
        {
            return Path.Combine(GetLogDirectory(), "app.log");
        }

        public static void Info(string area, string message)
        {
            Write("INFO", area, message, null);
        }

        public static void Warn(string area, string message)
        {
            Write("WARN", area, message, null);
        }

        public static void Error(string area, string message, Exception ex)
        {
            Write("ERROR", area, message, ex);
        }

        private static void Write(string level, string area, string message, Exception ex)
        {
            try
            {
                lock (SyncRoot)
                {
                    string dir = GetLogDirectory();
                    if (string.IsNullOrEmpty(dir)) return;
                    Directory.CreateDirectory(dir);

                    string logPath = Path.Combine(dir, "app.log");
                    if (File.Exists(logPath))
                    {
                        FileInfo fi = new FileInfo(logPath);
                        if (fi.Length >= MaxLogBytes)
                        {
                            string backupPath = Path.Combine(dir, "app.log.1");
                            if (File.Exists(backupPath))
                            {
                                File.Delete(backupPath);
                            }
                            File.Move(logPath, backupPath);
                        }
                    }

                    StringBuilder sb = new StringBuilder();
                    sb.AppendFormat("[{0:yyyy-MM-dd HH:mm:ss.fff}] [{1}] [{2}] {3}",
                        DateTime.Now,
                        level ?? "INFO",
                        string.IsNullOrEmpty(area) ? "App" : area,
                        message ?? "");
                    sb.AppendLine();

                    if (ex != null)
                    {
                        sb.AppendLine(ex.ToString());
                    }

                    File.AppendAllText(logPath, sb.ToString(), new UTF8Encoding(false));
                }
            }
            catch
            {
            }
        }
    }
}
