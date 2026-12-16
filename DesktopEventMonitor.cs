using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace FrenchiePet
{
    internal enum BreakReminderKind
    {
        None,
        PomodoroBall,
        LateNightSleepy
    }

    internal sealed class DesktopEventMonitor : IDisposable
    {
        public const double TypingWindowMs = 3000.0;
        public const int FastTypingKeyThreshold = 12;
        public const double PomodoroWorkThresholdMs = 90.0 * 60.0 * 1000.0;
        public const double LateNightWorkThresholdMs = 15.0 * 60.0 * 1000.0;
        public const uint BreakResetIdleThresholdMs = 180000;

        private static readonly int[] TypingVirtualKeys = BuildTypingVirtualKeys();

        private readonly bool[] _prevKeyDown = new bool[256];
        private readonly Queue<double> _keyTimestampsMs = new Queue<double>();
        private double _elapsedMs = 0;

        private IntPtr _lastFgWindow = IntPtr.Zero;
        private readonly List<IntPtr> _trackedWindows = new List<IntPtr>();
        private double _minCheckAccumMs = 0;

        private long _lastRecycleItems = -1;
        private double _recycleCheckAccumMs = 0;

        private double _continuousWorkMs = 0;
        private double _pomodoroCooldownMs = 0;
        private double _lateNightCooldownMs = 0;

        private FileSystemWatcher _desktopWatcher;
        private int _newDesktopFileFlag = 0;
        private double _desktopFileCooldownMs = 0;

        public DesktopEventMonitor()
        {
            TryStartDesktopWatcher();
        }

        private void TryStartDesktopWatcher()
        {
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (!string.IsNullOrEmpty(desktop) && Directory.Exists(desktop))
                {
                    _desktopWatcher = new FileSystemWatcher(desktop);
                    _desktopWatcher.IncludeSubdirectories = false;
                    _desktopWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName;
                    _desktopWatcher.Created += OnDesktopEntryCreated;
                    _desktopWatcher.EnableRaisingEvents = true;
                }
            }
            catch (Exception ex)
            {
                _desktopWatcher = null;
                AppLogger.Warn("DesktopMonitor", "Failed to initialize desktop FileSystemWatcher: " + ex.Message);
            }
        }

        private void OnDesktopEntryCreated(object sender, FileSystemEventArgs e)
        {
            if (e != null && !string.IsNullOrEmpty(e.Name))
            {
                string name = e.Name;
                if (name.StartsWith("~", StringComparison.Ordinal) ||
                    name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "desktop.ini", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
            Interlocked.Exchange(ref _newDesktopFileFlag, 1);
        }

        public bool PollNewDesktopFile(double dtMs)
        {
            if (_desktopFileCooldownMs > 0)
            {
                _desktopFileCooldownMs -= dtMs;
            }
            if (Interlocked.Exchange(ref _newDesktopFileFlag, 0) == 1 && _desktopFileCooldownMs <= 0)
            {
                _desktopFileCooldownMs = 30000.0;
                return true;
            }
            return false;
        }

        public BreakReminderKind UpdateBreakReminder(double dtMs, uint idleMs, int currentHour)
        {
            if (_pomodoroCooldownMs > 0) _pomodoroCooldownMs = Math.Max(0, _pomodoroCooldownMs - dtMs);
            if (_lateNightCooldownMs > 0) _lateNightCooldownMs = Math.Max(0, _lateNightCooldownMs - dtMs);

            if (idleMs >= BreakResetIdleThresholdMs)
            {
                _continuousWorkMs = 0;
                return BreakReminderKind.None;
            }

            _continuousWorkMs += dtMs;

            if (currentHour >= 2 && currentHour < 5)
            {
                if (_continuousWorkMs >= LateNightWorkThresholdMs && _lateNightCooldownMs <= 0)
                {
                    _lateNightCooldownMs = 30.0 * 60.0 * 1000.0;
                    return BreakReminderKind.LateNightSleepy;
                }
            }
            else
            {
                if (_continuousWorkMs >= PomodoroWorkThresholdMs && _pomodoroCooldownMs <= 0)
                {
                    _pomodoroCooldownMs = 45.0 * 60.0 * 1000.0;
                    return BreakReminderKind.PomodoroBall;
                }
            }

            return BreakReminderKind.None;
        }

        public void Dispose()
        {
            if (_desktopWatcher != null)
            {
                try
                {
                    _desktopWatcher.EnableRaisingEvents = false;
                    _desktopWatcher.Created -= OnDesktopEntryCreated;
                    _desktopWatcher.Dispose();
                }
                catch
                {
                }
                _desktopWatcher = null;
            }
        }

        private static int[] BuildTypingVirtualKeys()
        {
            List<int> keys = new List<int>();
            for (int vk = 0x30; vk <= 0x39; vk++) keys.Add(vk);
            for (int vk = 0x41; vk <= 0x5A; vk++) keys.Add(vk);
            keys.Add(0x20); // Space
            keys.Add(0x08); // Backspace
            keys.Add(0x0D); // Enter
            keys.Add(0xBC); // Comma
            keys.Add(0xBE); // Period
            return keys.ToArray();
        }

        public bool RecordKeyPress(double nowMs)
        {
            _keyTimestampsMs.Enqueue(nowMs);
            double cutoff = nowMs - TypingWindowMs;
            while (_keyTimestampsMs.Count > 0 && _keyTimestampsMs.Peek() < cutoff)
            {
                _keyTimestampsMs.Dequeue();
            }

            if (_keyTimestampsMs.Count >= FastTypingKeyThreshold)
            {
                _keyTimestampsMs.Clear();
                return true;
            }
            return false;
        }

        public bool PollFastTyping(double dtMs)
        {
            _elapsedMs += dtMs;
            bool triggered = false;
            for (int i = 0; i < TypingVirtualKeys.Length; i++)
            {
                int vk = TypingVirtualKeys[i];
                bool isDown = (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0;
                if (isDown && !_prevKeyDown[vk])
                {
                    if (RecordKeyPress(_elapsedMs))
                    {
                        triggered = true;
                    }
                }
                _prevKeyDown[vk] = isDown;
            }
            return triggered;
        }

        public bool PollWindowMinimized(double dtMs)
        {
            _minCheckAccumMs += dtMs;
            if (_minCheckAccumMs < 150.0) return false;
            _minCheckAccumMs = 0;

            bool minimized = false;
            if (_lastFgWindow != IntPtr.Zero && NativeMethods.IsWindow(_lastFgWindow) && NativeMethods.IsIconic(_lastFgWindow))
            {
                minimized = true;
            }
            else
            {
                for (int i = 0; i < _trackedWindows.Count; i++)
                {
                    IntPtr h = _trackedWindows[i];
                    if (h != IntPtr.Zero && NativeMethods.IsWindow(h) && NativeMethods.IsIconic(h))
                    {
                        minimized = true;
                        break;
                    }
                }
            }

            _lastFgWindow = NativeMethods.GetForegroundWindow();
            _trackedWindows.Clear();
            List<WindowSurface> surfaces = WindowSurfaceTracker.GetTopLevelSurfaces();
            for (int i = 0; i < surfaces.Count; i++)
            {
                _trackedWindows.Add(surfaces[i].Handle);
            }

            return minimized;
        }

        public bool CheckRecycleBinCount(long currentItems)
        {
            if (_lastRecycleItems < 0)
            {
                _lastRecycleItems = currentItems;
                return false;
            }

            bool emptied = (_lastRecycleItems > 0 && currentItems == 0);
            _lastRecycleItems = currentItems;
            return emptied;
        }

        public bool PollRecycleBinEmptied(double dtMs)
        {
            _recycleCheckAccumMs += dtMs;
            if (_recycleCheckAccumMs < 2000.0) return false;
            _recycleCheckAccumMs = 0;

            long count;
            if (!NativeMethods.TryGetRecycleBinItemCount(out count))
            {
                return false;
            }
            return CheckRecycleBinCount(count);
        }
    }
}
