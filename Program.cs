using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal static class Program
    {
        private static readonly object CrashLogLock = new object();
        private static DateTime _lastCrashLogUtc = DateTime.MinValue;
        private static int _crashLogCount = 0;
        private const int MaxCrashLogsPerSession = 50;

        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length >= 3 && string.Equals(args[0], "--apply-update", StringComparison.OrdinalIgnoreCase))
            {
                int parentPid;
                if (int.TryParse(args[1], out parentPid) && !string.IsNullOrEmpty(args[2]))
                {
                    AutoUpdater.ApplyUpdateAndRestart(parentPid, args[2]);
                }
                return;
            }

            bool isRestartAfterUpdate = false;
            bool isNoUpdate = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--updated", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(args[i], "--no-update", StringComparison.OrdinalIgnoreCase))
                    {
                        AutoUpdater.SkipStartupCheck = true;
                        if (string.Equals(args[i], "--updated", StringComparison.OrdinalIgnoreCase))
                        {
                            isRestartAfterUpdate = true;
                        }
                        if (string.Equals(args[i], "--no-update", StringComparison.OrdinalIgnoreCase))
                        {
                            isNoUpdate = true;
                        }
                    }
                    else if (string.Equals(args[i], "--external-assets", StringComparison.OrdinalIgnoreCase))
                    {
                        AppLogger.UseExternalAssets = true;
                    }
                }
            }

            if (isRestartAfterUpdate || isNoUpdate)
            {
                AutoUpdater.CleanupTempUpdater();
            }
            if (isRestartAfterUpdate)
            {
                AutoUpdater.CleanupBackupExe(Application.ExecutablePath);
            }

            AppLogger.Info("Startup", "Starting Mini Filip v" + AutoUpdater.GetDisplayVersion(AutoUpdater.GetCurrentVersion()));

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                LogCrash("UI ThreadException", e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                LogCrash("AppDomain UnhandledException", e.ExceptionObject as Exception);
            };

            bool createdNew;
            using (Mutex singleInstanceMutex = new Mutex(false, @"Local\FrenchieDesktopPet_SingleInstance", out createdNew))
            {
                bool acquired = false;
                try
                {
                    acquired = singleInstanceMutex.WaitOne(isRestartAfterUpdate ? 4000 : 0, false);
                }
                catch (AbandonedMutexException)
                {
                    acquired = true;
                }

                if (!acquired)
                {
                    return;
                }

                try
                {
                    NativeMethods.EnablePerMonitorDpiV2();

                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    using (Bitmap sheet = LoadSpriteSheet())
                    {
                        if (sheet == null)
                        {
                            MessageBox.Show(
                                Strings.MissingSpriteSheet,
                                Strings.PetName,
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);
                            return;
                        }

                        using (SpriteAtlas atlas = new SpriteAtlas(sheet))
                        {
                            sheet.Dispose();
                            using (PetForm form = new PetForm(atlas))
                            {
                                Application.Run(form);
                            }
                        }
                    }
                }
                finally
                {
                    try { singleInstanceMutex.ReleaseMutex(); } catch { }
                }
            }
        }

        private static void LogCrash(string source, Exception ex)
        {
            try
            {
                lock (CrashLogLock)
                {
                    if (_crashLogCount >= MaxCrashLogsPerSession) return;
                    DateTime now = DateTime.UtcNow;
                    if (_lastCrashLogUtc != DateTime.MinValue && (now - _lastCrashLogUtc).TotalSeconds < 5.0)
                    {
                        return;
                    }
                    _lastCrashLogUtc = now;
                    _crashLogCount++;
                }

                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FrenchiePet");
                Directory.CreateDirectory(dir);
                string logPath = Path.Combine(dir, "crash.log");
                string entry = string.Format(
                    "[{0:yyyy-MM-dd HH:mm:ss}] {1}: {2}{3}{4}{3}",
                    DateTime.Now,
                    source,
                    ex != null ? ex.ToString() : "(null exception)",
                    Environment.NewLine,
                    new string('-', 60));
                File.AppendAllText(logPath, entry);
                AppLogger.Error(source, "Unhandled exception", ex);
            }
            catch
            {
            }
        }

        private static Bitmap LoadSpriteSheet()
        {
            if (AppLogger.UseExternalAssets)
            {
                string diskPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "frenchie_sheet.png");
                if (File.Exists(diskPath))
                {
                    using (FileStream fs = new FileStream(diskPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (Image img = Image.FromStream(fs))
                    {
                        return new Bitmap(img);
                    }
                }
            }

            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream("frenchie_sheet.png"))
            {
                if (stream != null)
                {
                    using (Image img = Image.FromStream(stream))
                    {
                        return new Bitmap(img);
                    }
                }
            }

            string fallbackDiskPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "frenchie_sheet.png");
            if (File.Exists(fallbackDiskPath))
            {
                using (FileStream fs = new FileStream(fallbackDiskPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image img = Image.FromStream(fs))
                {
                    return new Bitmap(img);
                }
            }

            return null;
        }
    }
}
