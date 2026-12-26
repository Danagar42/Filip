using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace FrenchiePet
{
    [DataContract]
    internal sealed class PetBalanceConfig
    {
        private static readonly object SyncRoot = new object();
        private static PetBalanceConfig _current;

        [DataMember(Name = "energyDefault")] public float EnergyDefault = 82f;
        [DataMember(Name = "hungerDefault")] public float HungerDefault = 22f;
        [DataMember(Name = "lonelinessDefault")] public float LonelinessDefault = 18f;

        [DataMember(Name = "sleepEnergyPerSec")] public float SleepEnergyPerSec = 1.35f;
        [DataMember(Name = "sleepHungerPerSec")] public float SleepHungerPerSec = 0.008f;

        [DataMember(Name = "activeEnergyDrainPerSec")] public float ActiveEnergyDrainPerSec = 0.45f;
        [DataMember(Name = "activeHotDayDrainPerSec")] public float ActiveHotDayDrainPerSec = 0.72f;
        [DataMember(Name = "zoomiesDrainMultiplier")] public float ZoomiesDrainMultiplier = 1.55f;
        [DataMember(Name = "activeHungerPerSec")] public float ActiveHungerPerSec = 0.042f;

        [DataMember(Name = "walkEnergyDrainPerSec")] public float WalkEnergyDrainPerSec = 0.14f;
        [DataMember(Name = "playEnergyDrainPerSec")] public float PlayEnergyDrainPerSec = 0.24f;
        [DataMember(Name = "hotDayWalkMultiplier")] public float HotDayWalkMultiplier = 1.35f;
        [DataMember(Name = "walkHungerPerSec")] public float WalkHungerPerSec = 0.025f;

        [DataMember(Name = "idleEnergyRegenPerSec")] public float IdleEnergyRegenPerSec = 0.08f;
        [DataMember(Name = "idleHungerPerSec")] public float IdleHungerPerSec = 0.015f;

        [DataMember(Name = "lonelinessDecaySocialPerSec")] public float LonelinessDecaySocialPerSec = 0.60f;
        [DataMember(Name = "lonelinessRisePerSec")] public float LonelinessRisePerSec = 0.022f;

        [DataMember(Name = "offlineMaxHours")] public double OfflineMaxHours = 48.0;
        [DataMember(Name = "offlineEnergyPerHour")] public double OfflineEnergyPerHour = 12.0;
        [DataMember(Name = "offlineHungerPerHour")] public double OfflineHungerPerHour = 8.5;
        [DataMember(Name = "offlineLonelinessPerHour")] public double OfflineLonelinessPerHour = 7.5;

        [DataMember(Name = "feedBiteHungerDelta")] public float FeedBiteHungerDelta = 24f;
        [DataMember(Name = "feedBiteEnergyDelta")] public float FeedBiteEnergyDelta = 6f;
        [DataMember(Name = "mealFinishedHungerDelta")] public float MealFinishedHungerDelta = 8f;
        [DataMember(Name = "crumbHungerDelta")] public float CrumbHungerDelta = 5f;
        [DataMember(Name = "drinkEnergyDelta")] public float DrinkEnergyDelta = 10f;

        [DataMember(Name = "bondDaysDivisor")] public float BondDaysDivisor = 14f;
        [DataMember(Name = "bondInteractionsDivisor")] public float BondInteractionsDivisor = 60f;
        [DataMember(Name = "bondDaysWeight")] public float BondDaysWeight = 0.45f;
        [DataMember(Name = "bondInteractionsWeight")] public float BondInteractionsWeight = 0.55f;

        [DataMember(Name = "pomodoroDefaultWorkMinutes")] public int PomodoroDefaultWorkMinutes = 25;
        [DataMember(Name = "pomodoroDefaultBreakMinutes")] public int PomodoroDefaultBreakMinutes = 5;

        public PetBalanceConfig()
        {
            SetDefaults();
        }

        private void SetDefaults()
        {
            EnergyDefault = 82f;
            HungerDefault = 22f;
            LonelinessDefault = 18f;
            SleepEnergyPerSec = 1.35f;
            SleepHungerPerSec = 0.008f;
            ActiveEnergyDrainPerSec = 0.45f;
            ActiveHotDayDrainPerSec = 0.72f;
            ZoomiesDrainMultiplier = 1.55f;
            ActiveHungerPerSec = 0.042f;
            WalkEnergyDrainPerSec = 0.14f;
            PlayEnergyDrainPerSec = 0.24f;
            HotDayWalkMultiplier = 1.35f;
            WalkHungerPerSec = 0.025f;
            IdleEnergyRegenPerSec = 0.08f;
            IdleHungerPerSec = 0.015f;
            LonelinessDecaySocialPerSec = 0.60f;
            LonelinessRisePerSec = 0.022f;
            OfflineMaxHours = 48.0;
            OfflineEnergyPerHour = 12.0;
            OfflineHungerPerHour = 8.5;
            OfflineLonelinessPerHour = 7.5;
            FeedBiteHungerDelta = 24f;
            FeedBiteEnergyDelta = 6f;
            MealFinishedHungerDelta = 8f;
            CrumbHungerDelta = 5f;
            DrinkEnergyDelta = 10f;
            BondDaysDivisor = 14f;
            BondInteractionsDivisor = 60f;
            BondDaysWeight = 0.45f;
            BondInteractionsWeight = 0.55f;
            PomodoroDefaultWorkMinutes = 25;
            PomodoroDefaultBreakMinutes = 5;
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            SetDefaults();
        }

        public static PetBalanceConfig Current
        {
            get
            {
                if (_current == null)
                {
                    lock (SyncRoot)
                    {
                        if (_current == null)
                        {
                            _current = Load();
                        }
                    }
                }
                return _current;
            }
        }

        public static PetBalanceConfig LoadFromJsonStream(Stream stream)
        {
            if (stream == null) return new PetBalanceConfig();
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(PetBalanceConfig));
            PetBalanceConfig cfg = ser.ReadObject(stream) as PetBalanceConfig;
            if (cfg == null) return new PetBalanceConfig();
            cfg.Sanitize();
            return cfg;
        }

        public static PetBalanceConfig Load()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string filePath = Path.Combine(baseDir, "balance.json");
                if (AppLogger.UseExternalAssets && File.Exists(filePath))
                {
                    using (FileStream fs = File.OpenRead(filePath))
                    {
                        return LoadFromJsonStream(fs);
                    }
                }

                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream res = asm.GetManifestResourceStream("balance.json"))
                {
                    if (res != null)
                    {
                        return LoadFromJsonStream(res);
                    }
                }

                if (File.Exists(filePath))
                {
                    using (FileStream fs = File.OpenRead(filePath))
                    {
                        return LoadFromJsonStream(fs);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Balance", "Failed to load balance.json, using defaults: " + ex.Message);
            }
            return new PetBalanceConfig();
        }

        private void Sanitize()
        {
            if (BondDaysDivisor <= 0f) BondDaysDivisor = 14f;
            if (BondInteractionsDivisor <= 0f) BondInteractionsDivisor = 60f;
            if (OfflineMaxHours <= 0.0) OfflineMaxHours = 48.0;
            if (PomodoroDefaultWorkMinutes < 5 || PomodoroDefaultWorkMinutes > 120) PomodoroDefaultWorkMinutes = 25;
            if (PomodoroDefaultBreakMinutes < 1 || PomodoroDefaultBreakMinutes > 60) PomodoroDefaultBreakMinutes = 5;
        }
    }
}
