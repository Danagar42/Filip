using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FrenchiePet
{
    internal enum PetState
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
        Sit = 3,
        Sleep = 4,
        Jump = 5,
        Play = 6,
        Stretch = 7,
        Dragging = 8,
        Falling = 9,
        Eating = 10,
        CleaningCrumbs = 11,
        GoingToBed = 12,
        Fetching = 13,
        Peeking = 14,
        WaitingForFood = 15,
        CuriousCursor = 16,
        Greeting = 17,
        Dizzy = 18,
        Panting = 19,
        LaserChase = 20,
        Zoomies = 21,
        ButterflyHunt = 22,
        RainShelter = 23,
        TypingRest = 24,
        Digging = 25,
        Drinking = 26,
        CarryingTreasure = 27,
        Sniffing = 28,
        TugOfWar = 29,
        WindowHideSeek = 30,
        Yawn = 31,
        EarScratch = 32,
        BellyRoll = 33
    }

    internal enum LaserPhase
    {
        Chasing,
        Pouncing,
        Missed
    }

    internal enum FetchPhase
    {
        ChasingToy,
        ReturningToCursor
    }

    internal enum PeekPhase
    {
        SlidingIn,
        Holding,
        SlidingOut
    }

    internal enum TugPhase
    {
        ApproachingCursor,
        Inviting,
        Tugging,
        VictoryHop
    }

    internal enum HideSeekPhase
    {
        SlidingOut,
        Hiding,
        Retreating
    }

    [DataContract]
    internal sealed class PetSettings
    {
        private const string LegacyRegPath = @"Software\FrenchiePet";
        private const string RunRegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string StartupValueName = "FrenchieDesktopPet";

        [DataMember] public float SizeMultiplier = 1.0f;
        [DataMember] public bool SitOnWindows = true;
        [DataMember] public bool ShowBed = true;
        [DataMember] public bool ShowFoodBowl = true;
        [DataMember] public bool ShowWaterBowl = true;
        [DataMember] public bool PauseInFullscreen = true;
        [DataMember] public bool PauseInCalls = true;
        [DataMember] public bool PeekFromEdge = true;
        [DataMember] public bool AutonomousLife = true;
        [DataMember] public bool HotDayMode = false;
        [DataMember] public bool AutoWeather = true;
        [DataMember] public bool DesktopReactions = true;
        [DataMember] public bool BreakReminders = true;
        [DataMember] public bool ShowThoughtBubbles = true;
        [DataMember] public bool DisableAutoUpdate = false;

        public bool AutoUpdate
        {
            get { return !DisableAutoUpdate; }
            set { DisableAutoUpdate = !value; }
        }
        [DataMember] public bool HasWeatherCoords = false;
        [DataMember] public bool ManualWeatherCity = false;
        [DataMember] public double WeatherLat = 0.0;
        [DataMember] public double WeatherLon = 0.0;
        [DataMember] public string WeatherCity = "";
        [DataMember] public string WeatherCoordsResolvedUtc = "";
        [DataMember] public bool ReducedMotion = false;
        [DataMember] public bool EnableGlobalHotkey = true;
        [DataMember] public int PomodoroWorkMinutes = 25;
        [DataMember] public int PomodoroBreakMinutes = 5;
        [DataMember] public bool PomodoroAutoRepeat = false;
        [DataMember] public string Language = "auto";
        [DataMember] public int SavedBedX = int.MinValue;
        [DataMember] public int SavedBowlX = int.MinValue;
        [DataMember] public int SavedWaterBowlX = int.MinValue;
        [DataMember] public float SavedBedRelX = -1f;
        [DataMember] public float SavedBowlRelX = -1f;
        [DataMember] public float SavedWaterBowlRelX = -1f;

        // Persisted Tamagotchi needs/progress
        [DataMember] public float Energy = 82f;
        [DataMember] public float Hunger = 22f;
        [DataMember] public float Loneliness = 18f;
        [DataMember] public string LastSeenUtc = "";
        [DataMember] public string FirstMetUtc = "";
        [DataMember] public int PetsCount = 0;
        [DataMember] public int MealsFed = 0;
        [DataMember] public int ToysPlayed = 0;
        [DataMember] public bool WelcomeShown = false;
        [DataMember] public double RoutineArrivalHourAvg = -1.0;
        [DataMember] public int RoutineArrivalSamples = 0;
        [DataMember] public double RoutineLunchHourAvg = -1.0;
        [DataMember] public int RoutineLunchSamples = 0;
        [DataMember] public string LastRoutineArrivalDate = "";
        [DataMember] public string LastRoutineLunchDate = "";

        public PetSettings()
        {
            SetDefaults();
        }

        private void SetDefaults()
        {
            SizeMultiplier = 1.0f;
            SitOnWindows = true;
            ShowBed = true;
            ShowFoodBowl = true;
            ShowWaterBowl = true;
            PauseInFullscreen = true;
            PauseInCalls = true;
            PeekFromEdge = true;
            AutonomousLife = true;
            HotDayMode = false;
            AutoWeather = true;
            DesktopReactions = true;
            BreakReminders = true;
            ShowThoughtBubbles = true;
            HasWeatherCoords = false;
            ManualWeatherCity = false;
            WeatherLat = 0.0;
            WeatherLon = 0.0;
            WeatherCity = "";
            if (WeatherCoordsResolvedUtc == null) WeatherCoordsResolvedUtc = "";
            ReducedMotion = false;
            EnableGlobalHotkey = true;
            PetBalanceConfig cfg = PetBalanceConfig.Current;
            PomodoroWorkMinutes = cfg.PomodoroDefaultWorkMinutes;
            PomodoroBreakMinutes = cfg.PomodoroDefaultBreakMinutes;
            PomodoroAutoRepeat = false;
            Language = "auto";
            SavedBedX = int.MinValue;
            SavedBowlX = int.MinValue;
            SavedWaterBowlX = int.MinValue;
            SavedBedRelX = -1f;
            SavedBowlRelX = -1f;
            SavedWaterBowlRelX = -1f;
            Energy = cfg.EnergyDefault;
            Hunger = cfg.HungerDefault;
            Loneliness = cfg.LonelinessDefault;
            if (LastSeenUtc == null) LastSeenUtc = "";
            if (FirstMetUtc == null) FirstMetUtc = "";
            PetsCount = 0;
            MealsFed = 0;
            ToysPlayed = 0;
            WelcomeShown = false;
            RoutineArrivalHourAvg = -1.0;
            RoutineArrivalSamples = 0;
            RoutineLunchHourAvg = -1.0;
            RoutineLunchSamples = 0;
            if (LastRoutineArrivalDate == null) LastRoutineArrivalDate = "";
            if (LastRoutineLunchDate == null) LastRoutineLunchDate = "";
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            SetDefaults();
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            ClampValues();
        }

        public static string GetSettingsFilePath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(Path.Combine(appData, "FrenchiePet"), "settings.json");
        }

        public static PetSettings Load()
        {
            return LoadFromFile(GetSettingsFilePath(), true);
        }

        public static PetSettings LoadFromFile(string path, bool fallbackToRegistry)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                PetSettings loaded = TryReadSettingsFile(path);
                if (loaded != null)
                {
                    return loaded;
                }

                // Preserve the corrupt file before falling back to backup or defaults.
                try
                {
                    File.Copy(path, path + ".corrupt", true);
                }
                catch
                {
                }

                string backupPath = path + ".bak";
                if (File.Exists(backupPath))
                {
                    PetSettings fromBak = TryReadSettingsFile(backupPath);
                    if (fromBak != null)
                    {
                        AppLogger.Warn("Settings", "Recovered settings.json from settings.json.bak.");
                        return fromBak;
                    }
                }
            }

            PetSettings s = new PetSettings();
            if (fallbackToRegistry)
            {
                s.TryLoadFromLegacyRegistry();
            }
            s.ClampValues();
            return s;
        }

        private static PetSettings TryReadSettingsFile(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(PetSettings));
                    PetSettings loaded = ser.ReadObject(ms) as PetSettings;
                    if (loaded != null)
                    {
                        loaded.ClampValues();
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Settings", "Failed to load " + path + ": " + ex.Message);
            }
            return null;
        }

        public void Save()
        {
            SaveToFile(GetSettingsFilePath());
        }

        public void SaveToFile(string path)
        {
            try
            {
                ClampValues();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(PetSettings));
                    ser.WriteObject(ms, this);
                    byte[] data = ms.ToArray();
                    string tmpPath = path + ".tmp";
                    File.WriteAllBytes(tmpPath, data);
                    if (File.Exists(path))
                    {
                        File.Replace(tmpPath, path, path + ".bak");
                    }
                    else
                    {
                        File.Move(tmpPath, path);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Error("Settings", "Failed to save settings.json", ex);
            }
        }

        private void ClampValues()
        {
            if (SizeMultiplier < 0.9f || SizeMultiplier > 2.1f) SizeMultiplier = 1.0f;
            Energy = ClampRange(Energy, 0f, 100f);
            Hunger = ClampRange(Hunger, 0f, 100f);
            Loneliness = ClampRange(Loneliness, 0f, 100f);
            if (PetsCount < 0) PetsCount = 0;
            if (MealsFed < 0) MealsFed = 0;
            if (ToysPlayed < 0) ToysPlayed = 0;
            if (FirstMetUtc == null) FirstMetUtc = "";
            if (LastSeenUtc == null) LastSeenUtc = "";
            if (LastRoutineArrivalDate == null) LastRoutineArrivalDate = "";
            if (LastRoutineLunchDate == null) LastRoutineLunchDate = "";
            if (RoutineArrivalSamples < 0) RoutineArrivalSamples = 0;
            if (RoutineLunchSamples < 0) RoutineLunchSamples = 0;
            if (double.IsNaN(RoutineArrivalHourAvg) || double.IsInfinity(RoutineArrivalHourAvg) || RoutineArrivalHourAvg > 24.0) RoutineArrivalHourAvg = -1.0;
            if (double.IsNaN(RoutineLunchHourAvg) || double.IsInfinity(RoutineLunchHourAvg) || RoutineLunchHourAvg > 24.0) RoutineLunchHourAvg = -1.0;
            if (WeatherCity == null) WeatherCity = "";
            if (WeatherCoordsResolvedUtc == null) WeatherCoordsResolvedUtc = "";
            if (string.IsNullOrEmpty(Language)) Language = "auto";
            if (PomodoroWorkMinutes < 5) PomodoroWorkMinutes = 5;
            if (PomodoroWorkMinutes > 120) PomodoroWorkMinutes = 120;
            if (PomodoroBreakMinutes < 1) PomodoroBreakMinutes = 1;
            if (PomodoroBreakMinutes > 60) PomodoroBreakMinutes = 60;
            SavedBedRelX = ClampRelPos(SavedBedRelX);
            SavedBowlRelX = ClampRelPos(SavedBowlRelX);
            SavedWaterBowlRelX = ClampRelPos(SavedWaterBowlRelX);
            if (double.IsNaN(WeatherLat) || double.IsInfinity(WeatherLat) || WeatherLat < -90.0 || WeatherLat > 90.0
                || double.IsNaN(WeatherLon) || double.IsInfinity(WeatherLon) || WeatherLon < -180.0 || WeatherLon > 180.0)
            {
                HasWeatherCoords = false;
                WeatherLat = 0.0;
                WeatherLon = 0.0;
            }
        }

        public int GetDaysTogether()
        {
            if (string.IsNullOrEmpty(FirstMetUtc)) return 1;
            DateTime firstMet;
            if (DateTime.TryParse(FirstMetUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out firstMet))
            {
                int days = (int)Math.Floor((DateTime.UtcNow - firstMet.ToUniversalTime()).TotalDays) + 1;
                return days < 1 ? 1 : days;
            }
            return 1;
        }

        public float GetBondLevel()
        {
            PetBalanceConfig cfg = PetBalanceConfig.Current;
            int days = GetDaysTogether();
            float dayScore = Math.Min(1.0f, (days - 1) / cfg.BondDaysDivisor);
            float interactionScore = Math.Min(1.0f, (PetsCount + MealsFed * 2 + ToysPlayed * 2) / cfg.BondInteractionsDivisor);
            return ClampRange(dayScore * cfg.BondDaysWeight + interactionScore * cfg.BondInteractionsWeight, 0f, 1f);
        }

        public string GetBondStageText()
        {
            float b = GetBondLevel();
            if (b < 0.30f) return Strings.BondNew;
            if (b < 0.70f) return Strings.BondFriend;
            return Strings.BondBest;
        }

        private static float ClampRelPos(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v) || v < 0f) return -1f;
            if (v > 1f) return 1f;
            return v;
        }

        private static float ClampRange(float v, float min, float max)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return (min + max) * 0.5f;
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private void TryLoadFromLegacyRegistry()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(LegacyRegPath, false))
                {
                    if (key == null) return;
                    string sz = key.GetValue("SizeMultiplier", "1.0") as string;
                    float parsedSize;
                    if (sz != null && float.TryParse(sz, NumberStyles.Float, CultureInfo.InvariantCulture, out parsedSize))
                    {
                        if (parsedSize >= 0.9f && parsedSize <= 2.1f)
                        {
                            SizeMultiplier = parsedSize;
                        }
                    }
                    SitOnWindows = Convert.ToInt32(key.GetValue("SitOnWindows", 1)) != 0;
                    ShowBed = Convert.ToInt32(key.GetValue("ShowBed", 1)) != 0;
                    ShowFoodBowl = Convert.ToInt32(key.GetValue("ShowFoodBowl", 1)) != 0;
                    PauseInFullscreen = Convert.ToInt32(key.GetValue("PauseInFullscreen", 1)) != 0;
                    PeekFromEdge = Convert.ToInt32(key.GetValue("PeekFromEdge", 1)) != 0;
                    AutonomousLife = Convert.ToInt32(key.GetValue("AutonomousLife", 1)) != 0;
                    HotDayMode = Convert.ToInt32(key.GetValue("HotDayMode", 0)) != 0;

                    object bedX = key.GetValue("SavedBedX", null);
                    if (bedX != null) SavedBedX = Convert.ToInt32(bedX);

                    object bowlX = key.GetValue("SavedBowlX", null);
                    if (bowlX != null) SavedBowlX = Convert.ToInt32(bowlX);
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Settings", "Failed to read legacy registry settings: " + ex.Message);
            }
        }

        public static bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegPath, false))
                {
                    if (key != null)
                    {
                        string val = key.GetValue(StartupValueName, null) as string;
                        if (string.IsNullOrEmpty(val)) return false;
                        string normalizedVal = val.Trim().Trim('"');
                        return string.Equals(normalizedVal, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Settings", "Failed to check startup registry key: " + ex.Message);
            }
            return false;
        }

        public static void SetStartupEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunRegPath))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        string exePath = Application.ExecutablePath;
                        key.SetValue(StartupValueName, "\"" + exePath + "\"", RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(StartupValueName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Settings", "Failed to update startup registry key: " + ex.Message);
            }
        }
    }
}
