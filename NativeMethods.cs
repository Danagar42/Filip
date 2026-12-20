using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FrenchiePet
{
    internal enum QUERY_USER_NOTIFICATION_STATE
    {
        QUNS_NOT_PRESENT = 1,
        QUNS_BUSY = 2,
        QUNS_RUNNING_D3D_FULL_SCREEN = 3,
        QUNS_PRESENTATION_MODE = 4,
        QUNS_ACCEPTS_NOTIFICATIONS = 5,
        QUNS_QUIET_TIME = 6,
        QUNS_APP = 7
    }

    internal static class NativeMethods
    {
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TRANSPARENT = 0x00000020;

        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int WM_DEVICECHANGE = 0x0219;
        public const int DBT_DEVICEARRIVAL = 0x8000;
        public const int WM_DROPFILES = 0x0233;
        public const int WM_DPICHANGED = 0x02E0;
        public const int WM_HOTKEY = 0x0312;
        public const int MA_NOACTIVATE = 3;

        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_NOREPEAT = 0x4000;

        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x00000002;

        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        public const int DWMWA_CLOAKED = 14;
        public const int GWL_EXSTYLE = -20;

        public const uint MONITOR_DEFAULTTONEAREST = 2;
        public const int MDT_EFFECTIVE_DPI = 0;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;

        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        [StructLayout(LayoutKind.Sequential)]
        public struct PointStruct
        {
            public int x;
            public int y;

            public PointStruct(int x, int y)
            {
                this.x = x;
                this.y = y;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SizeStruct
        {
            public int cx;
            public int cy;

            public SizeStruct(int cx, int cy)
            {
                this.cx = cx;
                this.cy = cy;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public Rectangle ToRectangle()
            {
                return Rectangle.FromLTRB(Left, Top, Right, Bottom);
            }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd,
            IntPtr hdcDst,
            ref PointStruct pptDst,
            ref SizeStruct psize,
            IntPtr hdcSrc,
            ref PointStruct pptSrc,
            int crKey,
            ref BLENDFUNCTION pblend,
            int dwFlags);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);

        private static readonly uint CurrentProcessId = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int X,
            int Y,
            int cx,
            int cy,
            uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(PointStruct pt, uint dwFlags);

        [DllImport("shcore.dll")]
        public static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

        [DllImport("user32.dll")]
        public static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [DllImport("shell32.dll")]
        public static extern int SHQueryUserNotificationState(out QUERY_USER_NOTIFICATION_STATE pquns);

        [DllImport("shell32.dll")]
        public static extern void DragAcceptFiles(IntPtr hWnd, bool fAccept);

        [DllImport("shell32.dll")]
        public static extern void DragFinish(IntPtr hDrop);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        private struct SHQUERYRBINFO64
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct SHQUERYRBINFO32
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO64 pSHQueryRBInfo);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO32 pSHQueryRBInfo);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        public static long GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            if (IntPtr.Size == 8)
            {
                return GetWindowLongPtr64(hWnd, nIndex).ToInt64();
            }
            return GetWindowLong32(hWnd, nIndex);
        }

        public static long SetWindowLongPtr(IntPtr hWnd, int nIndex, long dwNewLong)
        {
            if (IntPtr.Size == 8)
            {
                return SetWindowLongPtr64(hWnd, nIndex, new IntPtr(dwNewLong)).ToInt64();
            }
            return SetWindowLong32(hWnd, nIndex, (int)dwNewLong);
        }

        public static void SetClickThrough(IntPtr hwnd, bool enabled)
        {
            if (hwnd == IntPtr.Zero) return;
            long exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
            long target = enabled ? (exStyle | WS_EX_TRANSPARENT) : (exStyle & ~((long)WS_EX_TRANSPARENT));
            if (target != exStyle)
            {
                SetWindowLongPtr(hwnd, GWL_EXSTYLE, target);
            }
        }

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        public static void EnablePerMonitorDpiV2()
        {
            try
            {
                if (SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2))
                {
                    return;
                }
            }
            catch
            {
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }
        }

        public static float GetDpiScaleForPoint(Point pt)
        {
            try
            {
                IntPtr hMon = MonitorFromPoint(new PointStruct(pt.X, pt.Y), MONITOR_DEFAULTTONEAREST);
                if (hMon != IntPtr.Zero)
                {
                    uint dpiX, dpiY;
                    if (GetDpiForMonitor(hMon, MDT_EFFECTIVE_DPI, out dpiX, out dpiY) == 0 && dpiY >= 96)
                    {
                        return dpiY / 96.0f;
                    }
                }
            }
            catch
            {
            }

            IntPtr hdc = GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero) return 1.0f;
            try
            {
                using (Graphics g = Graphics.FromHdc(hdc))
                {
                    float scale = g.DpiY / 96.0f;
                    return scale < 1.0f ? 1.0f : scale;
                }
            }
            catch
            {
                return 1.0f;
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, hdc);
            }
        }

        public static bool TryGetRecycleBinItemCount(out long itemCount)
        {
            itemCount = 0;
            try
            {
                if (IntPtr.Size == 8)
                {
                    SHQUERYRBINFO64 info = new SHQUERYRBINFO64();
                    info.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO64));
                    if (SHQueryRecycleBin(null, ref info) == 0)
                    {
                        itemCount = info.i64NumItems;
                        return true;
                    }
                }
                else
                {
                    SHQUERYRBINFO32 info = new SHQUERYRBINFO32();
                    info.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO32));
                    if (SHQueryRecycleBin(null, ref info) == 0)
                    {
                        itemCount = info.i64NumItems;
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static uint GetIdleTimeMs()
        {
            LASTINPUTINFO info = new LASTINPUTINFO();
            info.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
            if (!GetLastInputInfo(ref info))
            {
                return 0;
            }
            unchecked
            {
                return (uint)Environment.TickCount - info.dwTime;
            }
        }

        public static bool IsFullscreenAppActive()
        {
            try
            {
                QUERY_USER_NOTIFICATION_STATE state;
                if (SHQueryUserNotificationState(out state) == 0)
                {
                    if (state == QUERY_USER_NOTIFICATION_STATE.QUNS_RUNNING_D3D_FULL_SCREEN
                        || state == QUERY_USER_NOTIFICATION_STATE.QUNS_PRESENTATION_MODE)
                    {
                        return true;
                    }
                }
            }
            catch
            {
            }

            try
            {
                return IsForegroundWindowCoveringMonitor();
            }
            catch
            {
            }
            return false;
        }

        public static bool IsSystemDarkTheme()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val != null)
                        {
                            return Convert.ToInt32(val) == 0;
                        }
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static bool IsNightLightActive()
        {
            try
            {
                const string keyPath = @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.bluelightreductionstate\windows.data.bluelightreduction.bluelightreductionstate";
                using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(keyPath, false))
                {
                    if (key != null)
                    {
                        byte[] data = key.GetValue("Data") as byte[];
                        if (data != null && data.Length > 24)
                        {
                            // Windows 10/11 stores active state flag as 0x10 0x00 at offset 23-24 when enabled.
                            return data[23] == 0x10 && data[24] == 0x00;
                        }
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static bool IsCallOrScreenShareActive()
        {
            try
            {
                if (IsDeviceCapabilityInUse(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone")
                    || IsDeviceCapabilityInUse(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam"))
                {
                    return true;
                }
            }
            catch
            {
            }

            try
            {
                bool found = false;
                EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
                {
                    if (!IsWindowVisible(hWnd) || IsIconic(hWnd)) return true;
                    int len = GetWindowTextLength(hWnd);
                    if (len <= 0) return true;
                    StringBuilder sb = new StringBuilder(Math.Min(len + 1, 256));
                    GetWindowText(hWnd, sb, sb.Capacity);
                    string title = sb.ToString();
                    if (IsCallWindowTitle(title, string.Empty))
                    {
                        found = true;
                        return false;
                    }
                    return true;
                }, IntPtr.Zero);
                return found;
            }
            catch
            {
            }
            return false;
        }

        public static bool IsCallWindowTitle(string title, string processName)
        {
            string t = (title ?? string.Empty).ToLowerInvariant();
            string p = (processName ?? string.Empty).ToLowerInvariant();

            if (t.Contains("zoom meeting")
                || t.Contains("zoom workplace") && t.Contains("meeting")
                || t.Contains("google meet")
                || t.StartsWith("meet - ")
                || t.Contains("is sharing your screen")
                || t.Contains("you are screen sharing")
                || t.Contains("надає доступ до екрана"))
            {
                return true;
            }

            if ((t.Contains("microsoft teams") || p.Contains("teams"))
                && (t.Contains("call") || t.Contains("meeting") || t.Contains("дзвінок") || t.Contains("нарада") || t.Contains("sharing")))
            {
                return true;
            }

            if ((t.Contains("discord") || p.Contains("discord"))
                && (t.Contains("voice connected") || t.Contains("screen share") || t.Contains("stream")))
            {
                return true;
            }

            return false;
        }

        private static bool IsDeviceCapabilityInUse(string consentSubKeyPath)
        {
            using (RegistryKey root = Registry.CurrentUser.OpenSubKey(consentSubKeyPath, false))
            {
                if (root == null) return false;
                if (HasActiveConsentSubkeys(root)) return true;
                using (RegistryKey nonPackaged = root.OpenSubKey("NonPackaged", false))
                {
                    if (nonPackaged != null && HasActiveConsentSubkeys(nonPackaged))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool HasActiveConsentSubkeys(RegistryKey parent)
        {
            string[] names = parent.GetSubKeyNames();
            for (int i = 0; i < names.Length; i++)
            {
                string subName = names[i];
                if (string.Equals(subName, "NonPackaged", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    using (RegistryKey sub = parent.OpenSubKey(subName, false))
                    {
                        if (sub == null) continue;
                        object startObj = sub.GetValue("LastUsedTimeStart");
                        object stopObj = sub.GetValue("LastUsedTimeStop");
                        if (startObj != null && stopObj != null)
                        {
                            long start = Convert.ToInt64(startObj);
                            long stop = Convert.ToInt64(stopObj);
                            if (start > 0 && stop == 0)
                            {
                                return true;
                            }
                        }
                    }
                }
                catch
                {
                }
            }
            return false;
        }

        [ThreadStatic]
        private static StringBuilder t_classNameBuf;

        private static string GetWindowClassName(IntPtr hWnd)
        {
            if (t_classNameBuf == null)
            {
                t_classNameBuf = new StringBuilder(64);
            }
            t_classNameBuf.Length = 0;
            GetClassName(hWnd, t_classNameBuf, t_classNameBuf.Capacity);
            return t_classNameBuf.ToString();
        }

        private static bool IsForegroundWindowCoveringMonitor()
        {
            IntPtr hWnd = GetForegroundWindow();
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd) || !IsWindowVisible(hWnd) || IsIconic(hWnd))
            {
                return false;
            }

            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            if (pid == CurrentProcessId)
            {
                return false;
            }

            long exStyle = GetWindowLongPtr(hWnd, GWL_EXSTYLE);
            if ((exStyle & WS_EX_TOOLWINDOW) != 0 || (exStyle & WS_EX_NOACTIVATE) != 0)
            {
                return false;
            }

            if (GetWindowTextLength(hWnd) <= 0)
            {
                return false;
            }

            string className = GetWindowClassName(hWnd);
            if (className == "Progman"
                || className == "WorkerW"
                || className == "Shell_TrayWnd"
                || className == "Shell_SecondaryTrayWnd"
                || className == "Windows.UI.Core.CoreWindow"
                || className == "ApplicationManager_DesktopShellWindow"
                || className == "Shell_InputSwitchTopLevelWindow"
                || className == "ImmersiveLauncher"
                || className == "TaskListThumbnailWnd"
                || className == "MultitaskingViewFrame"
                || className == "XamlExplorerHostIslandWindow"
                || className == "ForegroundStaging")
            {
                return false;
            }

            int cloaked = 0;
            if (DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, Marshal.SizeOf(typeof(int))) == 0 && cloaked != 0)
            {
                return false;
            }

            RECT rawRect;
            if (DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out rawRect, Marshal.SizeOf(typeof(RECT))) != 0)
            {
                if (!GetWindowRect(hWnd, out rawRect))
                {
                    return false;
                }
            }

            Rectangle winRect = rawRect.ToRectangle();
            if (winRect.Width <= 0 || winRect.Height <= 0)
            {
                return false;
            }

            Rectangle screenBounds = Screen.FromHandle(hWnd).Bounds;
            return winRect.Left <= screenBounds.Left + 1
                && winRect.Top <= screenBounds.Top + 1
                && winRect.Right >= screenBounds.Right - 1
                && winRect.Bottom >= screenBounds.Bottom - 1;
        }

        public static void BringToTopWithoutActivate(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        public static bool ApplyLayeredHBitmap(IntPtr hwnd, IntPtr hBitmap, int width, int height, int x, int y, byte alpha = 255)
        {
            if (hwnd == IntPtr.Zero || hBitmap == IntPtr.Zero || width <= 0 || height <= 0)
            {
                return false;
            }

            IntPtr screenDc = GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero)
            {
                return false;
            }

            IntPtr memDc = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                memDc = CreateCompatibleDC(screenDc);
                if (memDc == IntPtr.Zero)
                {
                    return false;
                }

                oldBitmap = SelectObject(memDc, hBitmap);
                if (oldBitmap == IntPtr.Zero)
                {
                    return false;
                }

                SizeStruct size = new SizeStruct(width, height);
                PointStruct srcPoint = new PointStruct(0, 0);
                PointStruct dstPoint = new PointStruct(x, y);

                BLENDFUNCTION blend = new BLENDFUNCTION();
                blend.BlendOp = AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = alpha;
                blend.AlphaFormat = AC_SRC_ALPHA;

                return UpdateLayeredWindow(
                    hwnd,
                    screenDc,
                    ref dstPoint,
                    ref size,
                    memDc,
                    ref srcPoint,
                    0,
                    ref blend,
                    ULW_ALPHA);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero && memDc != IntPtr.Zero)
                {
                    SelectObject(memDc, oldBitmap);
                }
                if (memDc != IntPtr.Zero)
                {
                    DeleteDC(memDc);
                }
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }
    }

    internal struct WindowSurface
    {
        public IntPtr Handle;
        public Rectangle Bounds;
    }

    internal static class WindowSurfaceTracker
    {
        private static readonly uint CurrentPid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        private static readonly object CacheLock = new object();
        private static List<WindowSurface> _cachedSurfaces = new List<WindowSurface>();
        private static long _lastSurfaceEnumTickMs = -1000;
        [ThreadStatic]
        private static StringBuilder t_surfaceClassBuf;

        private static string GetClassNameFast(IntPtr hWnd)
        {
            if (t_surfaceClassBuf == null)
            {
                t_surfaceClassBuf = new StringBuilder(64);
            }
            t_surfaceClassBuf.Length = 0;
            NativeMethods.GetClassName(hWnd, t_surfaceClassBuf, t_surfaceClassBuf.Capacity);
            return t_surfaceClassBuf.ToString();
        }

        public static bool TryGetWindowBounds(IntPtr hWnd, out Rectangle bounds)
        {
            bounds = Rectangle.Empty;
            if (hWnd == IntPtr.Zero || !NativeMethods.IsWindow(hWnd) || !NativeMethods.IsWindowVisible(hWnd) || NativeMethods.IsIconic(hWnd))
            {
                return false;
            }

            if (!VirtualDesktopHelper.IsWindowOnCurrentDesktop(hWnd))
            {
                return false;
            }

            int cloaked = 0;
            if (NativeMethods.DwmGetWindowAttribute(hWnd, NativeMethods.DWMWA_CLOAKED, out cloaked, Marshal.SizeOf(typeof(int))) == 0 && cloaked != 0)
            {
                return false;
            }

            NativeMethods.RECT rect;
            if (NativeMethods.DwmGetWindowAttribute(hWnd, NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS, out rect, Marshal.SizeOf(typeof(NativeMethods.RECT))) != 0)
            {
                if (!NativeMethods.GetWindowRect(hWnd, out rect))
                {
                    return false;
                }
            }

            bounds = rect.ToRectangle();
            return bounds.Width >= 140 && bounds.Height >= 60;
        }

        public static bool IsForegroundWindowMaximized(out Rectangle monitorWorkArea)
        {
            monitorWorkArea = Rectangle.Empty;
            IntPtr hWnd = NativeMethods.GetForegroundWindow();
            if (hWnd == IntPtr.Zero) return false;

            uint pid;
            NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
            if (pid == CurrentPid) return false;

            string className = GetClassNameFast(hWnd);
            if (className == "Progman" || className == "WorkerW" || className == "Shell_TrayWnd" || className == "Shell_SecondaryTrayWnd")
            {
                return false;
            }

            Rectangle rect;
            if (!TryGetWindowBounds(hWnd, out rect)) return false;

            Point center = new Point(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
            Rectangle wa = Screen.FromPoint(center).WorkingArea;

            bool coversWorkArea = rect.Width >= (int)(wa.Width * 0.92) && rect.Height >= (int)(wa.Height * 0.90);
            if (NativeMethods.IsZoomed(hWnd) || coversWorkArea)
            {
                monitorWorkArea = wa;
                return true;
            }

            return false;
        }

        public static bool IsWindowTopUsableForPerch(Rectangle rect)
        {
            Point topCenter = new Point(rect.Left + rect.Width / 2, rect.Top + 10);
            Rectangle wa = Screen.FromPoint(topCenter).WorkingArea;
            return rect.Top >= wa.Top + 24 && rect.Top < wa.Bottom - 20;
        }

        public static List<WindowSurface> GetTopLevelSurfaces()
        {
            long nowMs = Environment.TickCount & int.MaxValue;
            lock (CacheLock)
            {
                if (_cachedSurfaces != null && (nowMs - _lastSurfaceEnumTickMs) >= 0 && (nowMs - _lastSurfaceEnumTickMs) < 120)
                {
                    return _cachedSurfaces;
                }
            }

            List<WindowSurface> list = new List<WindowSurface>();

            NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                if (pid == CurrentPid) return true;

                if (!NativeMethods.IsWindowVisible(hWnd) || NativeMethods.IsIconic(hWnd)) return true;

                long exStyle = NativeMethods.GetWindowLongPtr(hWnd, NativeMethods.GWL_EXSTYLE);
                if ((exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0) return true;

                if (NativeMethods.GetWindowTextLength(hWnd) <= 0) return true;

                string className = GetClassNameFast(hWnd);
                if (className == "Progman" || className == "WorkerW" || className == "Shell_TrayWnd" || className == "Shell_SecondaryTrayWnd")
                {
                    return true;
                }

                Rectangle rect;
                if (!TryGetWindowBounds(hWnd, out rect)) return true;

                if (!IsWindowTopUsableForPerch(rect)) return true;

                WindowSurface surface;
                surface.Handle = hWnd;
                surface.Bounds = rect;
                list.Add(surface);
                return true;
            }, IntPtr.Zero);

            lock (CacheLock)
            {
                _cachedSurfaces = list;
                _lastSurfaceEnumTickMs = nowMs;
                return _cachedSurfaces;
            }
        }

        public static bool IsPointOccludedAboveWindow(IntPtr targetWindow, int x, int y)
        {
            bool occluded = false;
            NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (hWnd == targetWindow)
                {
                    return false;
                }

                uint pid;
                NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                if (pid == CurrentPid) return true;

                if (!NativeMethods.IsWindowVisible(hWnd) || NativeMethods.IsIconic(hWnd)) return true;
                long exStyle = NativeMethods.GetWindowLongPtr(hWnd, NativeMethods.GWL_EXSTYLE);
                if ((exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0) return true;
                if ((exStyle & NativeMethods.WS_EX_TRANSPARENT) != 0) return true;

                Rectangle rect;
                if (TryGetWindowBounds(hWnd, out rect) && rect.Contains(x, y))
                {
                    occluded = true;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            return occluded;
        }
    }

    internal enum TaskbarEdge
    {
        Bottom,
        Top,
        Left,
        Right,
        AutoHidden
    }

    internal static class TaskbarHelper
    {
        public static TaskbarEdge GetTaskbarEdge(Rectangle screenBounds, Rectangle workArea)
        {
            if (workArea.Top > screenBounds.Top) return TaskbarEdge.Top;
            if (workArea.Left > screenBounds.Left) return TaskbarEdge.Left;
            if (workArea.Right < screenBounds.Right) return TaskbarEdge.Right;
            if (workArea.Bottom < screenBounds.Bottom) return TaskbarEdge.Bottom;
            return TaskbarEdge.AutoHidden;
        }
    }

    internal static class VirtualDesktopHelper
    {
        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B")]
        private interface IVirtualDesktopManager
        {
            [PreserveSig]
            int IsWindowOnCurrentVirtualDesktop(IntPtr topLevelWindow, out bool onCurrentDesktop);

            [PreserveSig]
            int GetWindowDesktopId(IntPtr topLevelWindow, out Guid desktopId);

            [PreserveSig]
            int MoveWindowToDesktop(IntPtr topLevelWindow, ref Guid desktopId);
        }

        private static bool _initAttempted;
        private static IVirtualDesktopManager _manager;

        private static IVirtualDesktopManager GetManager()
        {
            if (_initAttempted) return _manager;
            _initAttempted = true;
            try
            {
                Type t = Type.GetTypeFromCLSID(new Guid("AA509086-5CA9-4C25-8F95-589D3C07B48A"));
                if (t != null)
                {
                    _manager = Activator.CreateInstance(t) as IVirtualDesktopManager;
                }
            }
            catch
            {
                _manager = null;
            }
            return _manager;
        }

        public static bool IsWindowOnCurrentDesktop(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return false;
            try
            {
                IVirtualDesktopManager mgr = GetManager();
                if (mgr == null) return true;
                bool onCurrent;
                int hr = mgr.IsWindowOnCurrentVirtualDesktop(hWnd, out onCurrent);
                return hr == 0 ? onCurrent : true;
            }
            catch
            {
                return true;
            }
        }
    }
}
