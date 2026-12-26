using System;
using System.IO;

namespace FrenchiePet.Tests
{
    internal static class PetTests
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            TestBallisticJumpReachable();
            TestBallisticJumpTooFarReturnsFalse();
            TestPickNextStateDeterministicWithSeed();
            TestPickNextStateLowEnergyAvoidsRunAndJump();
            TestPickNextStateSleepWakesToStretchOrIdle();
            TestAnimationManifestRoundTrip();
            TestPetSettingsJsonRoundTripAndClamping();
            TestPetSettingsPartialLegacyJsonPreservesDefaults();
            TestPetNeedsOfflineTimeAndZoomies();
            TestBondLevelAndLateNightBehavior();
            TestDayPeriodAndCycleBehavior();
            TestWeatherParsingAndClassification();
            TestDesktopEventMonitorLogic();
            TestPetSettingsNewFieldsRoundTripAndLegacy();
            TestSnowWeatherWaterAndBreakReminders();
            TestAuditGuardsAndPolish();
            TestThoughtBubbleDesireAndSettings();
            TestHorizontalScreenWrap();
            TestTugOfWarAndWindowHideSeek();
            TestNightFireflies();
            TestAutoUpdaterHelpers();
            TestAppLoggerWriteAndRotation();
            TestAutoUpdaterVersioning();
            TestWeatherGeocodingAndIpApiCo();
            TestPomodoroTimerCycle();
            TestPetNeedsPickNextStateInvariants();
            TestPetSettingsV11RoundTripAndClamping();
            TestHungryEatingScattersMoreCrumbs();
            TestSharedBalanceConfigAndSync();
            TestKeyloggerFreeTypingSample();
            TestCallWindowTitleDetection();
            TestPomodoroAutoRepeatAndSessions();
            TestLanguageSwitchingAndTugMidpoint();
            TestDigThroughScreenPhysicsAndProgress();
            TestEnergeticSleepFrequencyAndActivityDrain();
            TestPomodoroCustomDurationPreservedAndDpiFontScale();
            TestWeatherAutoCoordsTtlAndWindParsing();
            TestThrowVelocityDpiAndPollingRateInvariant();
            TestAdaptiveTickInterval();
            TestWindDriftAndRelativePropPosition();
            TestUserRoutineLearningAndTriggers();
            TestWindowShakeClingAndFallOff();
            TestSleepNearCursorTargetPosition();
            TestSeasonalHelpers();
            TestNightModeAlphaComputation();
            TestNonZeroWorkAreaCursorNap();
            TestLifecycleNightToMorningRespectsPomodoroAndQuietMode();
            TestLifecycleCursorNapNoDoubleSpeedOrAbort();
            TestVictoryHopRemainsAirborneOnFirstTicks();
            TestPlayDesireUrgencyAndOfflineTimeNoDowngrade();
            TestFastTypingIgnoresSlowMouseAt30MsTick();
            TestPomodoroBadgeFontUsesPixelUnitsAtHighDpi();
            TestQuoteExplorerArgumentHandlesSpaces();
            TestCorruptSettingsJsonIsBackedUpAndRecoversFromBak();
            TestAutoUpdaterParsesUnifiedAndLegacyManifest();
            TestAtomicReplaceExecutableSucceedsAndPreservesOldOnLock();
            TestStagedUpdateNotesOnlyPromotedOnSuccess();

            Console.WriteLine("Tests passed: {0}, failed: {1}", _passed, _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Assert(bool condition, string name)
        {
            if (condition)
            {
                _passed++;
            }
            else
            {
                _failed++;
                Console.Error.WriteLine("FAIL: " + name);
            }
        }

        private static void TestBallisticJumpReachable()
        {
            float vx, vy;
            bool ok = PetForm.TryComputeBallisticJump(200f, 900f, 280f, 780f, 1.0f, out vx, out vy);
            Assert(ok, "TryComputeBallisticJump reachable up-right");
            Assert(vx > 0f && vy < 0f, "TryComputeBallisticJump velocities point up-right");
        }

        private static void TestBallisticJumpTooFarReturnsFalse()
        {
            float vx, vy;
            bool ok = PetForm.TryComputeBallisticJump(100f, 900f, 1200f, 800f, 1.0f, out vx, out vy);
            Assert(!ok, "TryComputeBallisticJump rejects excessive horizontal distance");
        }

        private static void TestPickNextStateDeterministicWithSeed()
        {
            PetNeeds a = new PetNeeds { Energy = 70f, Hunger = 20f, Loneliness = 30f };
            PetNeeds b = new PetNeeds { Energy = 70f, Hunger = 20f, Loneliness = 30f };
            PetState s1 = a.PickNextState(PetState.Idle, false, new Random(12345));
            PetState s2 = b.PickNextState(PetState.Idle, false, new Random(12345));
            Assert(s1 == s2, "PickNextState is deterministic with seeded Random");
        }

        private static void TestPickNextStateLowEnergyAvoidsRunAndJump()
        {
            PetNeeds tired = new PetNeeds { Energy = 10f, Hunger = 20f, Loneliness = 20f };
            Random rng = new Random(42);
            bool sawRunOrJump = false;
            for (int i = 0; i < 100; i++)
            {
                PetState next = tired.PickNextState(PetState.Idle, false, rng);
                if (next == PetState.Run || next == PetState.Jump)
                {
                    sawRunOrJump = true;
                    break;
                }
            }
            Assert(!sawRunOrJump, "PickNextState never picks Run or Jump when Energy < 28");
        }

        private static void TestPickNextStateSleepWakesToStretchOrIdle()
        {
            PetNeeds needs = new PetNeeds();
            Random rng = new Random(7);
            for (int i = 0; i < 20; i++)
            {
                PetState next = needs.PickNextState(PetState.Sleep, false, rng);
                Assert(next == PetState.Stretch || next == PetState.Yawn || next == PetState.Idle, "Sleep wakes only to Stretch, Yawn, or Idle");
            }
        }

        private static void TestAnimationManifestRoundTrip()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "frenchie_anim_test_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                AnimationManifest loaded = AnimationManifest.LoadDefaultOrFromDisk(tmp);
                AnimationClipDef idle = loaded.GetClip("Idle");
                Assert(loaded.Rows == 18, "AnimationManifest has 18 rows");
                Assert(idle.Row == 0 && idle.GetFrameDurationMs(0) == 1400.0 && idle.GetFrameDurationMs(2) == 90.0, "AnimationManifest Idle clip preserved");
                Assert(loaded.GetClip("EatingBite").Row == 8, "EatingBite uses row 8");
                Assert(loaded.GetClip("Panting").Row == 9, "Panting uses row 9");
                Assert(loaded.GetClip("Dizzy").Row == 10 && !loaded.GetClip("Dizzy").Loop, "Dizzy uses non-looping row 10");
                Assert(loaded.GetClip("LaserMiss").Row == 6 && !loaded.GetClip("LaserMiss").Loop, "LaserMiss uses non-looping row 6");
                Assert(loaded.GetClip("LickGround").Row == 11 && loaded.GetClip("CleaningCrumbsBite").Row == 11, "LickGround and CleaningCrumbsBite use row 11");
                Assert(loaded.GetClip("SleepFloor").Row == 12, "SleepFloor uses row 12");
                Assert(loaded.GetClip("Digging").Row == 13, "Digging uses row 13");
                Assert(loaded.GetClip("Sniffing").Row == 14, "Sniffing uses row 14");
                Assert(loaded.GetClip("Yawn").Row == 15 && !loaded.GetClip("Yawn").Loop, "Yawn uses non-looping row 15");
                Assert(loaded.GetClip("EarScratch").Row == 16 && loaded.GetClip("EarScratch").Loop, "EarScratch uses looping row 16");
                Assert(loaded.GetClip("BellyRoll").Row == 17 && loaded.GetClip("BellyRoll").Loop, "BellyRoll uses looping row 17");
                Assert(loaded.GetClip("CuriousArrived").Row == 3 && loaded.GetClip("GreetingArrived").Row == 3, "CuriousArrived and GreetingArrived use row 3");
            }
            finally
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }
        }

        private static void TestPetSettingsJsonRoundTripAndClamping()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "frenchie_settings_test_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                PetSettings s = new PetSettings
                {
                    SizeMultiplier = 1.5f,
                    HotDayMode = true,
                    Energy = 150f,
                    Hunger = -10f,
                    Loneliness = 42.5f
                };
                s.SaveToFile(tmp);

                PetSettings loaded = PetSettings.LoadFromFile(tmp, false);
                Assert(Math.Abs(loaded.SizeMultiplier - 1.5f) < 0.01f, "PetSettings SizeMultiplier preserved");
                Assert(loaded.HotDayMode, "PetSettings HotDayMode preserved");
                Assert(loaded.Energy == 100f && loaded.Hunger == 0f && Math.Abs(loaded.Loneliness - 42.5f) < 0.01f, "PetSettings clamps and preserves needs");
            }
            finally
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }
        }

        private static void TestPetSettingsPartialLegacyJsonPreservesDefaults()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "frenchie_legacy_test_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                // Simulate an older settings.json missing Energy, ShowBed, SavedBedX, etc.
                File.WriteAllText(tmp, "{\"SizeMultiplier\":1.5}");
                PetSettings loaded = PetSettings.LoadFromFile(tmp, false);
                Assert(Math.Abs(loaded.SizeMultiplier - 1.5f) < 0.01f, "Legacy JSON preserves SizeMultiplier");
                Assert(loaded.ShowBed && loaded.ShowFoodBowl && loaded.AutonomousLife && loaded.PeekFromEdge, "Legacy JSON preserves bool defaults");
                Assert(loaded.SavedBedX == int.MinValue && loaded.SavedBowlX == int.MinValue, "Legacy JSON preserves int.MinValue sentinel");
                Assert(Math.Abs(loaded.Energy - 82f) < 0.01f && Math.Abs(loaded.Hunger - 22f) < 0.01f && Math.Abs(loaded.Loneliness - 18f) < 0.01f, "Legacy JSON preserves needs defaults");
                Assert(!loaded.WelcomeShown && loaded.PetsCount == 0 && loaded.GetDaysTogether() >= 1, "Legacy JSON preserves memory defaults");
            }
            finally
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }

            string tmpFull = Path.Combine(Path.GetTempPath(), "frenchie_memory_test_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                PetSettings mem = new PetSettings
                {
                    FirstMetUtc = DateTime.UtcNow.AddDays(-3).ToString("O"),
                    PetsCount = 14,
                    MealsFed = 5,
                    ToysPlayed = 9,
                    WelcomeShown = true
                };
                mem.SaveToFile(tmpFull);
                PetSettings loadedMem = PetSettings.LoadFromFile(tmpFull, false);
                Assert(loadedMem.WelcomeShown && loadedMem.PetsCount == 14 && loadedMem.MealsFed == 5 && loadedMem.ToysPlayed == 9, "PetSettings round-trips memory counters");
                Assert(loadedMem.GetDaysTogether() >= 4, "PetSettings GetDaysTogether computes elapsed days");
            }
            finally
            {
                if (File.Exists(tmpFull)) File.Delete(tmpFull);
            }
        }

        private static void TestPetNeedsOfflineTimeAndZoomies()
        {
            PetNeeds needs = new PetNeeds { Energy = 30f, Hunger = 10f, Loneliness = 10f };
            needs.ApplyOfflineTime(TimeSpan.FromHours(12));
            Assert(needs.Energy > 80f, "Offline time restores Energy");
            Assert(needs.Hunger > 50f && needs.Loneliness > 50f, "Offline time increases Hunger and Loneliness");

            PetNeeds highEnergy = new PetNeeds { Energy = 95f, Hunger = 10f, Loneliness = 10f };
            Random rng = new Random(123);
            bool sawZoomies = false;
            for (int i = 0; i < 150; i++)
            {
                if (highEnergy.PickNextState(PetState.Idle, false, rng) == PetState.Zoomies)
                {
                    sawZoomies = true;
                    break;
                }
            }
            Assert(sawZoomies, "High energy daytime can trigger Zoomies");
        }

        private static void TestBondLevelAndLateNightBehavior()
        {
            PetSettings fresh = new PetSettings();
            Assert(fresh.GetBondLevel() < 0.30f, "Fresh PetSettings starts with low bond level");
            Assert(fresh.GetBondStageText() == Strings.BondNew, "Fresh PetSettings starts at BondNew stage");

            PetSettings close = new PetSettings
            {
                FirstMetUtc = DateTime.UtcNow.AddDays(-20).ToString("O"),
                PetsCount = 50,
                MealsFed = 10,
                ToysPlayed = 10
            };
            Assert(close.GetBondLevel() >= 0.99f, "Experienced PetSettings reaches high bond level");
            Assert(close.GetBondStageText() == Strings.BondBest, "Experienced PetSettings reaches BondBest stage");

            PetNeeds energetic = new PetNeeds { Energy = 95f, Hunger = 15f, Loneliness = 15f };
            Random rng = new Random(99);
            bool sawActiveNight = false;
            for (int i = 0; i < 100; i++)
            {
                PetState next = energetic.PickNextState(PetState.Idle, true, true, false, rng);
                if (next == PetState.Run || next == PetState.Jump || next == PetState.Zoomies)
                {
                    sawActiveNight = true;
                    break;
                }
            }
            Assert(!sawActiveNight, "Late night never picks Run, Jump, or Zoomies");
        }

        private static void TestDayPeriodAndCycleBehavior()
        {
            Assert(PetNeeds.GetDayPeriod(0) == DayPeriod.Night, "Hour 0 is Night");
            Assert(PetNeeds.GetDayPeriod(5) == DayPeriod.Night, "Hour 5 is Night");
            Assert(PetNeeds.GetDayPeriod(6) == DayPeriod.Morning, "Hour 6 is Morning");
            Assert(PetNeeds.GetDayPeriod(10) == DayPeriod.Morning, "Hour 10 is Morning");
            Assert(PetNeeds.GetDayPeriod(11) == DayPeriod.Day, "Hour 11 is Day");
            Assert(PetNeeds.GetDayPeriod(18) == DayPeriod.Day, "Hour 18 is Day");
            Assert(PetNeeds.GetDayPeriod(19) == DayPeriod.Evening, "Hour 19 is Evening");
            Assert(PetNeeds.GetDayPeriod(22) == DayPeriod.Evening, "Hour 22 is Evening");
            Assert(PetNeeds.GetDayPeriod(23) == DayPeriod.Night, "Hour 23 is Night");

            PetNeeds energetic = new PetNeeds { Energy = 95f, Hunger = 15f, Loneliness = 15f };
            Random rngNight = new Random(101);
            bool sawNightActive = false;
            for (int i = 0; i < 100; i++)
            {
                PetState next = energetic.PickNextState(PetState.Idle, DayPeriod.Night, rngNight);
                if (next == PetState.Run || next == PetState.Jump || next == PetState.Zoomies)
                {
                    sawNightActive = true;
                    break;
                }
            }
            Assert(!sawNightActive, "Night DayPeriod never picks Run, Jump, or Zoomies");

            int eveningCalm = 0;
            int dayCalm = 0;
            Random rngEv = new Random(202);
            Random rngDay = new Random(202);
            for (int i = 0; i < 200; i++)
            {
                PetState evState = energetic.PickNextState(PetState.Idle, DayPeriod.Evening, rngEv);
                if (evState == PetState.Sleep || evState == PetState.Sit) eveningCalm++;
                PetState dState = energetic.PickNextState(PetState.Idle, DayPeriod.Day, rngDay);
                if (dState == PetState.Sleep || dState == PetState.Sit) dayCalm++;
            }
            Assert(eveningCalm > dayCalm, "Evening picks Sleep or Sit more often than Day");

            bool sawMorningStretch = false;
            Random rngMorn = new Random(303);
            for (int i = 0; i < 100; i++)
            {
                if (energetic.PickNextState(PetState.Idle, DayPeriod.Morning, rngMorn) == PetState.Stretch)
                {
                    sawMorningStretch = true;
                    break;
                }
            }
            Assert(sawMorningStretch, "Morning DayPeriod picks Stretch");
        }

        private static void TestWeatherParsingAndClassification()
        {
            Assert(!WeatherService.IsRainWmoCode(0), "WMO 0 is not rain");
            Assert(!WeatherService.IsRainWmoCode(3), "WMO 3 is not rain");
            Assert(WeatherService.IsRainWmoCode(51), "WMO 51 is rain");
            Assert(WeatherService.IsRainWmoCode(61), "WMO 61 is rain");
            Assert(WeatherService.IsRainWmoCode(80), "WMO 80 is rain");
            Assert(WeatherService.IsRainWmoCode(95), "WMO 95 is rain");

            Assert(!WeatherService.IsHotTemperature(25.9), "25.9C is not hot");
            Assert(WeatherService.IsHotTemperature(26.0), "26.0C is hot");

            string meteoJson = "{\"current\":{\"temperature_2m\":27.4,\"weather_code\":61}}";
            WeatherSnapshot snap = WeatherService.ParseOpenMeteoJson(meteoJson, "Kyiv");
            Assert(snap != null && snap.IsValid, "ParseOpenMeteoJson returns valid snapshot");
            Assert(Math.Abs(snap.TemperatureC - 27.4) < 0.01 && snap.WeatherCode == 61, "ParseOpenMeteoJson parses temp and weather code");
            Assert(snap.IsHot && snap.IsRaining && snap.CityName == "Kyiv", "ParseOpenMeteoJson classifies hot and raining");

            double lat, lon;
            string city;
            string ipWhoJson = "{\"success\":true,\"city\":\"Lviv\",\"latitude\":49.8397,\"longitude\":24.0297}";
            Assert(WeatherService.TryParseGeoJson(ipWhoJson, out lat, out lon, out city), "TryParseGeoJson parses ipwho.is");
            Assert(Math.Abs(lat - 49.8397) < 0.001 && Math.Abs(lon - 24.0297) < 0.001 && city == "Lviv", "ipwho.is fields preserved");
        }

        private static void TestDesktopEventMonitorLogic()
        {
            DesktopEventMonitor mon = new DesktopEventMonitor();
            bool triggered = false;
            for (int i = 0; i < DesktopEventMonitor.FastTypingKeyThreshold - 1; i++)
            {
                if (mon.RecordKeyPress(1000.0 + i * 100.0)) triggered = true;
            }
            Assert(!triggered, "Fast typing does not trigger before threshold");
            Assert(mon.RecordKeyPress(2200.0), "Fast typing triggers at threshold within 3s window");

            DesktopEventMonitor slowMon = new DesktopEventMonitor();
            bool slowTriggered = false;
            for (int i = 0; i < 20; i++)
            {
                if (slowMon.RecordKeyPress(i * 500.0)) slowTriggered = true;
            }
            Assert(!slowTriggered, "Slow typing spread > 3s does not trigger");

            DesktopEventMonitor binMon = new DesktopEventMonitor();
            Assert(!binMon.CheckRecycleBinCount(0), "Initial 0 recycle items does not trigger");
            Assert(!binMon.CheckRecycleBinCount(0), "0 -> 0 recycle items does not trigger");
            Assert(!binMon.CheckRecycleBinCount(5), "0 -> 5 recycle items does not trigger");
            Assert(!binMon.CheckRecycleBinCount(3), "5 -> 3 recycle items does not trigger");
            Assert(binMon.CheckRecycleBinCount(0), "3 -> 0 recycle items triggers emptied event");
        }

        private static void TestPetSettingsNewFieldsRoundTripAndLegacy()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "frenchie_new_settings_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                PetSettings s = new PetSettings
                {
                    AutoWeather = false,
                    DesktopReactions = false,
                    HasWeatherCoords = true,
                    WeatherLat = 50.45,
                    WeatherLon = 30.52,
                    WeatherCity = "Kyiv"
                };
                s.SaveToFile(tmp);

                PetSettings loaded = PetSettings.LoadFromFile(tmp, false);
                Assert(!loaded.AutoWeather && !loaded.DesktopReactions, "AutoWeather and DesktopReactions round-trip");
                Assert(loaded.HasWeatherCoords && Math.Abs(loaded.WeatherLat - 50.45) < 0.001 && Math.Abs(loaded.WeatherLon - 30.52) < 0.001 && loaded.WeatherCity == "Kyiv", "Weather coords round-trip");
            }
            finally
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }

            string tmpLegacy = Path.Combine(Path.GetTempPath(), "frenchie_legacy_new_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(tmpLegacy, "{\"SizeMultiplier\":1.0}");
                PetSettings legacy = PetSettings.LoadFromFile(tmpLegacy, false);
                Assert(legacy.AutoWeather && legacy.DesktopReactions && !legacy.HasWeatherCoords && legacy.WeatherCity == "", "Legacy JSON preserves new feature defaults");
                Assert(legacy.ShowWaterBowl && legacy.SavedWaterBowlX == int.MinValue && legacy.BreakReminders, "Legacy JSON preserves water bowl and break reminder defaults");
            }
            finally
            {
                if (File.Exists(tmpLegacy)) File.Delete(tmpLegacy);
            }
        }

        private static void TestSnowWeatherWaterAndBreakReminders()
        {
            Assert(!WeatherService.IsSnowWmoCode(0), "WMO 0 is not snow");
            Assert(!WeatherService.IsSnowWmoCode(61), "WMO 61 (rain) is not snow");
            Assert(WeatherService.IsSnowWmoCode(71) && WeatherService.IsSnowWmoCode(73) && WeatherService.IsSnowWmoCode(75), "WMO 71/73/75 are snow");
            Assert(WeatherService.IsSnowWmoCode(77) && WeatherService.IsSnowWmoCode(85) && WeatherService.IsSnowWmoCode(86), "WMO 77/85/86 are snow");

            string snowJson = "{\"current\":{\"temperature_2m\":-2.3,\"weather_code\":73}}";
            WeatherSnapshot snowSnap = WeatherService.ParseOpenMeteoJson(snowJson, "Kyiv");
            Assert(snowSnap != null && snowSnap.IsValid && snowSnap.IsSnowing && !snowSnap.IsRaining && !snowSnap.IsHot, "ParseOpenMeteoJson classifies snow correctly");

            bool prevEng = Strings.UseEnglish;
            try
            {
                Strings.UseEnglish = true;
                string enSnow = Strings.FormatAutoWeatherMenu(-2.3, false, true);
                Assert(enSnow.IndexOf("snow", StringComparison.OrdinalIgnoreCase) >= 0, "FormatAutoWeatherMenu includes snow in English");
                Strings.UseEnglish = false;
                string ukSnow = Strings.FormatAutoWeatherMenu(-2.3, false, true);
                Assert(ukSnow.IndexOf("сніг", StringComparison.OrdinalIgnoreCase) >= 0, "FormatAutoWeatherMenu includes snow in Ukrainian");
            }
            finally
            {
                Strings.UseEnglish = prevEng;
            }

            PetNeeds hotNeeds = new PetNeeds { Energy = 60f, HeatExertion = 0.95f };
            hotNeeds.OnDrankWater();
            Assert(hotNeeds.HeatExertion == 0f && hotNeeds.Energy > 60f, "OnDrankWater resets HeatExertion and restores Energy");

            string tmpWater = Path.Combine(Path.GetTempPath(), "frenchie_water_settings_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                PetSettings ws = new PetSettings { ShowWaterBowl = false, SavedWaterBowlX = 320, BreakReminders = false };
                ws.SaveToFile(tmpWater);
                PetSettings loadedWs = PetSettings.LoadFromFile(tmpWater, false);
                Assert(!loadedWs.ShowWaterBowl && loadedWs.SavedWaterBowlX == 320 && !loadedWs.BreakReminders, "WaterBowl and BreakReminders round-trip");
            }
            finally
            {
                if (File.Exists(tmpWater)) File.Delete(tmpWater);
            }

            using (DesktopEventMonitor breakMon = new DesktopEventMonitor())
            {
                Assert(breakMon.UpdateBreakReminder(60.0 * 60.0 * 1000.0, 100, 14) == BreakReminderKind.None, "No Pomodoro before 90 min");
                Assert(breakMon.UpdateBreakReminder(30.0 * 60.0 * 1000.0, 100, 14) == BreakReminderKind.PomodoroBall, "Pomodoro triggers at 90 min");
                Assert(breakMon.UpdateBreakReminder(10.0 * 60.0 * 1000.0, 100, 14) == BreakReminderKind.None, "Pomodoro respects cooldown");

                // AFK reset
                Assert(breakMon.UpdateBreakReminder(1000.0, DesktopEventMonitor.BreakResetIdleThresholdMs + 100, 2) == BreakReminderKind.None, "AFK resets continuous work timer");
                Assert(breakMon.UpdateBreakReminder(15.0 * 60.0 * 1000.0, 100, 2) == BreakReminderKind.LateNightSleepy, "LateNightSleepy triggers at 2 AM after 15 min");
                Assert(breakMon.UpdateBreakReminder(5.0 * 60.0 * 1000.0, 100, 2) == BreakReminderKind.None, "LateNightSleepy respects cooldown");
            }
        }

        private static void TestAuditGuardsAndPolish()
        {
            AnimationClipDef zeroDur = new AnimationClipDef(0, true, 0, -5, 40);
            Assert(zeroDur.GetFrameDurationMs(0) >= 16.0, "GetFrameDurationMs clamps 0 to >= 16ms");
            Assert(zeroDur.GetFrameDurationMs(1) >= 16.0, "GetFrameDurationMs clamps negative to >= 16ms");
            Assert(Math.Abs(zeroDur.GetFrameDurationMs(2) - 40.0) < 0.01, "GetFrameDurationMs preserves valid duration");

            bool prevEng = Strings.UseEnglish;
            try
            {
                Strings.UseEnglish = false;
                string zeroWeather = Strings.FormatAutoWeatherMenu(0.0, false, false);
                Assert(zeroWeather.IndexOf("0°C", StringComparison.Ordinal) >= 0 && zeroWeather.IndexOf("+0°C", StringComparison.Ordinal) < 0, "FormatAutoWeatherMenu formats 0C without plus sign");
                Assert(Strings.ActionZoomies == "Зуміс (тигидик!)", "ActionZoomies uses polished Ukrainian text");
                Assert(Strings.MoodDizzy == "запаморочився", "MoodDizzy uses polished Ukrainian text");
            }
            finally
            {
                Strings.UseEnglish = prevEng;
            }

            string tmpNull = Path.Combine(Path.GetTempPath(), "frenchie_null_lastseen_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(tmpNull, "{\"LastSeenUtc\":null}");
                PetSettings loadedNull = PetSettings.LoadFromFile(tmpNull, false);
                Assert(loadedNull.LastSeenUtc != null, "PetSettings clamps null LastSeenUtc to empty string");
            }
            finally
            {
                if (File.Exists(tmpNull)) File.Delete(tmpNull);
            }

            WeatherService ws = new WeatherService();
            double lat, lon;
            string city;
            Assert(!ws.TryGetResolvedCoords(out lat, out lon, out city), "WeatherService.TryGetResolvedCoords returns false before fetch");
        }

        private static void TestThoughtBubbleDesireAndSettings()
        {
            PetNeeds content = new PetNeeds { Energy = 80f, Hunger = 20f, Loneliness = 20f, HeatExertion = 0f, HotDayMode = false };
            Assert(content.GetPrimaryDesire() == PetDesire.None, "Content pet has no desire");
            Assert(!content.IsDesireUrgent(PetDesire.None), "None desire is not urgent");

            PetNeeds playful = new PetNeeds { Energy = 75f, Hunger = 20f, Loneliness = 55f };
            Assert(playful.GetPrimaryDesire() == PetDesire.Play, "Moderate loneliness with high energy desires Play");
            Assert(!playful.IsDesireUrgent(PetDesire.Play), "Play at 55 loneliness is not urgent");

            PetNeeds lonely = new PetNeeds { Energy = 75f, Hunger = 20f, Loneliness = 82f };
            Assert(lonely.GetPrimaryDesire() == PetDesire.Attention, "High loneliness desires Attention");
            Assert(lonely.IsDesireUrgent(PetDesire.Attention), "Attention at 82 loneliness is urgent");

            PetNeeds sleepy = new PetNeeds { Energy = 20f, Hunger = 20f, Loneliness = 85f };
            Assert(sleepy.GetPrimaryDesire() == PetDesire.Sleep, "Low energy prioritizes Sleep over Attention");
            Assert(sleepy.IsDesireUrgent(PetDesire.Sleep), "Sleep at 20 energy is urgent");

            PetNeeds hungry = new PetNeeds { Energy = 15f, Hunger = 82f, Loneliness = 90f };
            Assert(hungry.GetPrimaryDesire() == PetDesire.Food, "Hunger >= 62 prioritizes Food over Sleep");
            Assert(hungry.IsDesireUrgent(PetDesire.Food), "Food at 82 hunger is urgent");

            PetNeeds thirsty = new PetNeeds { Energy = 15f, Hunger = 90f, Loneliness = 90f, HeatExertion = 0.70f };
            Assert(thirsty.GetPrimaryDesire() == PetDesire.Water, "High heat exertion prioritizes Water over Food");
            Assert(!thirsty.IsDesireUrgent(PetDesire.Water), "Water at 0.70 exertion without HotDayMode is not urgent");

            PetNeeds hotThirsty = new PetNeeds { Energy = 80f, Hunger = 10f, Loneliness = 10f, HotDayMode = true, HeatExertion = 0.40f };
            Assert(hotThirsty.GetPrimaryDesire() == PetDesire.Water, "HotDayMode with moderate exertion desires Water");
            hotThirsty.HeatExertion = 0.66f;
            Assert(hotThirsty.IsDesireUrgent(PetDesire.Water), "HotDayMode at 0.66 exertion is urgent Water");

            PetSettings defSettings = new PetSettings();
            Assert(defSettings.ShowThoughtBubbles, "PetSettings.ShowThoughtBubbles defaults to true");

            string tmp = Path.Combine(Path.GetTempPath(), "frenchie_thought_settings_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                PetSettings s = new PetSettings { ShowThoughtBubbles = false };
                s.SaveToFile(tmp);
                PetSettings loaded = PetSettings.LoadFromFile(tmp, false);
                Assert(!loaded.ShowThoughtBubbles, "PetSettings.ShowThoughtBubbles round-trips false");

                File.WriteAllText(tmp, "{\"SizeMultiplier\":1.0}");
                PetSettings legacy = PetSettings.LoadFromFile(tmp, false);
                Assert(legacy.ShowThoughtBubbles, "Legacy JSON preserves ShowThoughtBubbles=true default");
            }
            finally
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }

            bool prevEng = Strings.UseEnglish;
            try
            {
                Strings.UseEnglish = true;
                Assert(Strings.OptThoughtBubbles == "Thought Bubbles (Wants)", "OptThoughtBubbles English text");
                Strings.UseEnglish = false;
                Assert(Strings.OptThoughtBubbles == "Хмарки думок (чого хоче)", "OptThoughtBubbles Ukrainian text");
            }
            finally
            {
                Strings.UseEnglish = prevEng;
            }
        }

        private static void TestHorizontalScreenWrap()
        {
            float wrapped;

            // Partially off right edge, but not fully past maxScreenRight -> no wrap yet
            Assert(!PetForm.TryWrapHorizontal(1880f, 100, 0f, 1920f, true, out wrapped), "No wrap while partially visible on right edge");
            Assert(Math.Abs(wrapped - 1880f) < 0.01f, "Unwrapped posX preserved on right");

            // Fully past right edge -> wraps to left off-screen edge
            Assert(PetForm.TryWrapHorizontal(1920f, 100, 0f, 1920f, true, out wrapped), "Wraps when fully past right edge");
            Assert(Math.Abs(wrapped - (-99f)) < 0.01f, "Right wrap places sprite just outside left edge");

            // Partially off left edge, but not fully past minScreenLeft - width -> no wrap yet
            Assert(!PetForm.TryWrapHorizontal(-50f, 100, 0f, 1920f, false, out wrapped), "No wrap while partially visible on left edge");

            // Fully past left edge -> wraps to right off-screen edge
            Assert(PetForm.TryWrapHorizontal(-100f, 100, 0f, 1920f, false, out wrapped), "Wraps when fully past left edge");
            Assert(Math.Abs(wrapped - 1919f) < 0.01f, "Left wrap places sprite just outside right edge");

            // Multi-monitor outer span (-1920..1920)
            Assert(!PetForm.TryWrapHorizontal(-50f, 100, -1920f, 1920f, false, out wrapped), "Multi-monitor does not wrap at inner seam");
            Assert(PetForm.TryWrapHorizontal(-2020f, 100, -1920f, 1920f, false, out wrapped), "Multi-monitor wraps at outer left edge");
            Assert(Math.Abs(wrapped - 1919f) < 0.01f, "Multi-monitor left wrap enters outer right edge");
        }

        private static void TestTugOfWarAndWindowHideSeek()
        {
            Assert(!PetForm.IsTugVictory(399.0), "IsTugVictory false below 400ms");
            Assert(PetForm.IsTugVictory(400.0), "IsTugVictory true at 400ms");
            Assert(PetForm.IsTugVictory(1500.0), "IsTugVictory true above 400ms");

            System.Drawing.Rectangle wa = new System.Drawing.Rectangle(0, 0, 1920, 1040);
            bool peekRight;
            float hideX;

            System.Drawing.Rectangle winCenter = new System.Drawing.Rectangle(300, 100, 1000, 700);
            Assert(PetForm.TryPickWindowHideSpot(winCenter, wa, 100, out peekRight, out hideX), "TryPickWindowHideSpot picks side with more room");
            Assert(peekRight && Math.Abs(hideX - 1300f) < 0.01f, "Picks right edge when right room > left room");

            System.Drawing.Rectangle winRight = new System.Drawing.Rectangle(800, 100, 1100, 700);
            Assert(PetForm.TryPickWindowHideSpot(winRight, wa, 100, out peekRight, out hideX), "TryPickWindowHideSpot picks left edge when right is tight");
            Assert(!peekRight && Math.Abs(hideX - 700f) < 0.01f, "Left edge places sprite at winRect.Left - spriteWidth");

            System.Drawing.Rectangle winMax = new System.Drawing.Rectangle(0, 0, 1900, 1020);
            Assert(!PetForm.TryPickWindowHideSpot(winMax, wa, 100, out peekRight, out hideX), "Rejects maximized/near-full window");

            System.Drawing.Rectangle winTight = new System.Drawing.Rectangle(30, 100, 1860, 700);
            Assert(!PetForm.TryPickWindowHideSpot(winTight, wa, 100, out peekRight, out hideX), "Rejects window with insufficient room on both sides");

            bool prevEng = Strings.UseEnglish;
            try
            {
                Strings.UseEnglish = true;
                Assert(Strings.MenuTugOfWar == "Tug-of-War Rope", "MenuTugOfWar English");
                Assert(Strings.ActionHideSeek == "Hide && Seek (Behind Window)", "ActionHideSeek English");
                Assert(Strings.MoodTugOfWar == "playing tug-of-war", "MoodTugOfWar English");
                Assert(Strings.MoodHideSeek == "playing hide-and-seek", "MoodHideSeek English");

                Strings.UseEnglish = false;
                Assert(Strings.MenuTugOfWar == "Перетягування канату", "MenuTugOfWar Ukrainian");
                Assert(Strings.ActionHideSeek == "Хованки (за вікном)", "ActionHideSeek Ukrainian");
                Assert(Strings.MoodTugOfWar == "тягне канат", "MoodTugOfWar Ukrainian");
                Assert(Strings.MoodHideSeek == "грає в хованки", "MoodHideSeek Ukrainian");
            }
            finally
            {
                Strings.UseEnglish = prevEng;
            }
        }

        private static void TestNightFireflies()
        {
            Assert(!PetForm.ShouldSpawnFireflyForHour(6), "Hour 6 (morning) spawns butterflies");
            Assert(!PetForm.ShouldSpawnFireflyForHour(12), "Hour 12 (day) spawns butterflies");
            Assert(!PetForm.ShouldSpawnFireflyForHour(18), "Hour 18 (day) spawns butterflies");
            Assert(PetForm.ShouldSpawnFireflyForHour(19), "Hour 19 (evening) spawns fireflies");
            Assert(PetForm.ShouldSpawnFireflyForHour(22), "Hour 22 (evening) spawns fireflies");
            Assert(PetForm.ShouldSpawnFireflyForHour(0), "Hour 0 (night) spawns fireflies");
            Assert(PetForm.ShouldSpawnFireflyForHour(5), "Hour 5 (night) spawns fireflies");

            bool prevEng = Strings.UseEnglish;
            try
            {
                Strings.UseEnglish = true;
                Assert(Strings.MenuSpawnFirefly == "Spawn Firefly", "MenuSpawnFirefly English");
                Assert(Strings.MoodFirefly == "watching fireflies", "MoodFirefly English");

                Strings.UseEnglish = false;
                Assert(Strings.MenuSpawnFirefly == "Запустити світлячка", "MenuSpawnFirefly Ukrainian");
                Assert(Strings.MoodFirefly == "ловить світлячків", "MoodFirefly Ukrainian");
            }
            finally
            {
                Strings.UseEnglish = prevEng;
            }
        }

        private static void TestAutoUpdaterHelpers()
        {
            string validHash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
            Assert(AutoUpdater.IsValidSha256(validHash), "IsValidSha256 accepts 64-char hex");
            Assert(!AutoUpdater.IsValidSha256("abc"), "IsValidSha256 rejects short string");
            Assert(!AutoUpdater.IsValidSha256("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz"), "IsValidSha256 rejects non-hex");

            string emptyFile = Path.Combine(Path.GetTempPath(), "frenchie_empty_sha_" + Guid.NewGuid().ToString("N") + ".bin");
            try
            {
                File.WriteAllBytes(emptyFile, new byte[0]);
                string emptySha = AutoUpdater.ComputeFileSha256(emptyFile);
                Assert(string.Equals(emptySha, validHash, StringComparison.OrdinalIgnoreCase), "ComputeFileSha256 matches empty SHA-256");
            }
            finally
            {
                if (File.Exists(emptyFile)) File.Delete(emptyFile);
            }

            string json = "{\"sha256\":\"" + validHash + "\",\"commit\":\"9d0fea8\"}";
            ReleaseVersionManifest manifest = AutoUpdater.ParseManifest(json);
            Assert(manifest != null && manifest.Sha256 == validHash && manifest.Commit == "9d0fea8", "ParseManifest parses sha256 and commit");
            Assert(AutoUpdater.ParseManifest("not-json") == null, "ParseManifest returns null for invalid json");
        }

        private static void TestAppLoggerWriteAndRotation()
        {
            string prevDir = AppLogger.LogDirectoryOverride;
            string tempDir = Path.Combine(Path.GetTempPath(), "FrenchiePetLogTest_" + Guid.NewGuid().ToString("N"));
            try
            {
                AppLogger.LogDirectoryOverride = tempDir;
                AppLogger.Info("Test", "Hello log");
                string logPath = AppLogger.GetLogFilePath();
                Assert(File.Exists(logPath), "AppLogger creates app.log");
                string content = File.ReadAllText(logPath);
                Assert(content.Contains("[INFO]") && content.Contains("[Test]") && content.Contains("Hello log"), "AppLogger writes formatted line");

                File.WriteAllText(logPath, new string('x', 260 * 1024));
                AppLogger.Warn("Test", "Rotated line");
                string backupPath = Path.Combine(tempDir, "app.log.1");
                Assert(File.Exists(backupPath), "AppLogger rotates app.log to app.log.1 when > 256KB");
                Assert(File.ReadAllText(logPath).Contains("Rotated line"), "AppLogger writes new entry after rotation");
            }
            finally
            {
                AppLogger.LogDirectoryOverride = prevDir;
                try
                {
                    if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
                }
                catch
                {
                }
            }
        }

        private static void TestAutoUpdaterVersioning()
        {
            string validHash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
            string otherHash = "1111111111111111111111111111111111111111111111111111111111111111";

            Version parsed;
            Assert(AutoUpdater.TryParseVersion("v1.2.3", out parsed) && parsed.Major == 1 && parsed.Minor == 2 && parsed.Build == 3, "TryParseVersion strips v prefix");
            Assert(!AutoUpdater.TryParseVersion("invalid", out parsed), "TryParseVersion rejects invalid version");

            Version local = new Version(1, 1, 0, 0);
            ReleaseVersionManifest newer = new ReleaseVersionManifest { Version = "1.2.0.0", Sha256 = validHash, Notes = "New stuff" };
            ReleaseVersionManifest same = new ReleaseVersionManifest { Version = "1.1.0.0", Sha256 = otherHash };
            ReleaseVersionManifest older = new ReleaseVersionManifest { Version = "1.0.0.0", Sha256 = otherHash };
            ReleaseVersionManifest noVerDiffHash = new ReleaseVersionManifest { Version = "", Sha256 = otherHash };
            ReleaseVersionManifest noVerSameHash = new ReleaseVersionManifest { Version = "", Sha256 = validHash };

            Assert(AutoUpdater.IsUpdateAvailable(local, newer, validHash), "IsUpdateAvailable returns true for newer version");
            Assert(!AutoUpdater.IsUpdateAvailable(local, same, validHash), "IsUpdateAvailable returns false for equal version even if hash differs");
            Assert(!AutoUpdater.IsUpdateAvailable(local, older, validHash), "IsUpdateAvailable returns false for older version");
            Assert(AutoUpdater.IsUpdateAvailable(local, noVerDiffHash, validHash), "IsUpdateAvailable falls back to hash when version missing (diff)");
            Assert(!AutoUpdater.IsUpdateAvailable(local, noVerSameHash, validHash), "IsUpdateAvailable falls back to hash when version missing (same)");

            string json = "{\"version\":\"1.2.0.0\",\"sha256\":\"" + validHash + "\",\"commit\":\"abc1234\",\"notes\":\"Bug fixes\"}";
            ReleaseVersionManifest parsedManifest = AutoUpdater.ParseManifest(json);
            Assert(parsedManifest != null && parsedManifest.Version == "1.2.0.0" && parsedManifest.Notes == "Bug fixes", "ParseManifest parses version and notes");
        }

        private static void TestWeatherGeocodingAndIpApiCo()
        {
            double lat, lon;
            string city;
            string ipApiCoJson = "{\"city\":\"Kyiv\",\"latitude\":50.4501,\"longitude\":30.5234}";
            Assert(WeatherService.TryParseGeoJson(ipApiCoJson, out lat, out lon, out city) && city == "Kyiv" && Math.Abs(lat - 50.4501) < 0.001, "TryParseGeoJson parses ipapi.co HTTPS JSON");

            string geoJson = "{\"results\":[{\"name\":\"Київ\",\"country\":\"Україна\",\"admin1\":\"Київ\",\"latitude\":50.4547,\"longitude\":30.5238},{\"name\":\"Львів\",\"country\":\"Україна\",\"admin1\":\"Львівська область\",\"latitude\":49.8397,\"longitude\":24.0297}]}";
            System.Collections.Generic.List<GeoCityResult> cities = WeatherService.ParseGeocodingJson(geoJson);
            Assert(cities.Count == 2 && cities[0].Name == "Київ" && cities[1].Name == "Львів", "ParseGeocodingJson parses Open-Meteo city results");
            Assert(cities[1].DisplayName == "Львів, Львівська область, Україна", "GeoCityResult.DisplayName formats city, admin1, country");
            Assert(WeatherService.ParseGeocodingJson("{}").Count == 0, "ParseGeocodingJson handles empty results");
        }

        private static void TestPomodoroTimerCycle()
        {
            PomodoroTimer timer = new PomodoroTimer();
            Assert(!timer.IsActive && timer.Phase == PomodoroPhase.Inactive, "PomodoroTimer starts inactive");
            timer.Start(25, 5);
            Assert(timer.IsActive && timer.Phase == PomodoroPhase.Working, "PomodoroTimer enters Working phase");
            Assert(timer.FormatRemaining() == "25:00", "PomodoroTimer formats 25:00");

            Assert(timer.Update(60 * 1000.0) == PomodoroEvent.None, "PomodoroTimer stays Working after 1 min");
            Assert(timer.FormatRemaining() == "24:00", "PomodoroTimer formats 24:00");

            Assert(timer.Update(24 * 60 * 1000.0) == PomodoroEvent.WorkFinished, "PomodoroTimer fires WorkFinished");
            Assert(timer.Phase == PomodoroPhase.Break && timer.FormatRemaining() == "05:00", "PomodoroTimer enters 5-min Break");

            Assert(timer.Update(5 * 60 * 1000.0) == PomodoroEvent.BreakFinished, "PomodoroTimer fires BreakFinished");
            Assert(!timer.IsActive && timer.Phase == PomodoroPhase.Inactive, "PomodoroTimer becomes Inactive after Break");

            timer.Start(25, 5);
            timer.Stop();
            Assert(!timer.IsActive && timer.FormatRemaining() == "00:00", "PomodoroTimer Stop resets state");
        }

        private static void TestPetNeedsPickNextStateInvariants()
        {
            DayPeriod[] periods = new DayPeriod[] { DayPeriod.Night, DayPeriod.Morning, DayPeriod.Day, DayPeriod.Evening };
            float[] levels = new float[] { 0f, 50f, 100f };
            Random rng = new Random(777);

            for (int p = 0; p < periods.Length; p++)
            {
                for (int e = 0; e < levels.Length; e++)
                {
                    PetNeeds needs = new PetNeeds { Energy = levels[e], Hunger = levels[2 - e], Loneliness = levels[e] };
                    for (int i = 0; i < 20; i++)
                    {
                        PetState chosen = needs.PickNextState(PetState.Idle, periods[p], rng);
                        Assert(Enum.IsDefined(typeof(PetState), chosen), "PickNextState returns valid PetState");
                    }
                }
            }
        }

        private static void TestPetSettingsV11RoundTripAndClamping()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "FrenchiePetSettingsTest_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                PetSettings s = new PetSettings();
                s.ManualWeatherCity = true;
                s.WeatherCity = "Львів";
                s.ReducedMotion = true;
                s.EnableGlobalHotkey = false;
                s.PomodoroWorkMinutes = 50;
                s.PomodoroBreakMinutes = 10;
                s.SaveToFile(tempFile);

                PetSettings loaded = PetSettings.LoadFromFile(tempFile, false);
                Assert(loaded.ManualWeatherCity, "ManualWeatherCity round-trips");
                Assert(loaded.WeatherCity == "Львів", "WeatherCity round-trips");
                Assert(loaded.ReducedMotion, "ReducedMotion round-trips");
                Assert(!loaded.EnableGlobalHotkey, "EnableGlobalHotkey round-trips");
                Assert(loaded.PomodoroWorkMinutes == 50, "PomodoroWorkMinutes round-trips");
                Assert(loaded.PomodoroBreakMinutes == 10, "PomodoroBreakMinutes round-trips");

                loaded.PomodoroWorkMinutes = 999;
                loaded.PomodoroBreakMinutes = 0;
                loaded.SaveToFile(tempFile);
                PetSettings clamped = PetSettings.LoadFromFile(tempFile, false);
                Assert(clamped.PomodoroWorkMinutes == 120, "PomodoroWorkMinutes clamps to 120");
                Assert(clamped.PomodoroBreakMinutes == 1, "PomodoroBreakMinutes clamps to 1");
            }
            finally
            {
                try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
            }
        }

        private static void TestHungryEatingScattersMoreCrumbs()
        {
            Random rng = new Random(123);
            float spreadNormal, spreadHungry, spreadVeryHungry;
            int maxNormal, maxHungry, maxVeryHungry;

            int countNormal = PetForm.ComputeEatingCrumbCount(20f, rng, out spreadNormal, out maxNormal);
            int countHungry = PetForm.ComputeEatingCrumbCount(65f, rng, out spreadHungry, out maxHungry);
            int countVeryHungry = PetForm.ComputeEatingCrumbCount(90f, rng, out spreadVeryHungry, out maxVeryHungry);

            Assert(countNormal >= 1 && countNormal <= 2 && maxNormal == 10 && Math.Abs(spreadNormal - 1.0f) < 0.01f, "Normal hunger crumb scatter");
            Assert(countHungry >= 2 && countHungry <= 4 && maxHungry == 15 && spreadHungry > 1.2f, "Hungry crumb scatter is larger");
            Assert(countVeryHungry >= 4 && countVeryHungry <= 6 && maxVeryHungry == 20 && spreadVeryHungry > spreadHungry, "Very hungry crumb scatter is largest");
        }

        private static void TestSharedBalanceConfigAndSync()
        {
            PetBalanceConfig cfg = PetBalanceConfig.Current;
            Assert(cfg != null, "PetBalanceConfig.Current is non-null");
            Assert(Math.Abs(cfg.EnergyDefault - 82f) < 0.01f, "Balance EnergyDefault matches balance.json");
            Assert(Math.Abs(cfg.BondDaysWeight + cfg.BondInteractionsWeight - 1.0f) < 0.01f, "Bond weights sum to 1.0");
            Assert(cfg.PomodoroDefaultWorkMinutes == 25 && cfg.PomodoroDefaultBreakMinutes == 5, "Default Pomodoro minutes match balance.json");
        }

        private static void TestKeyloggerFreeTypingSample()
        {
            DesktopEventMonitor mon = new DesktopEventMonitor();
            bool triggered = false;
            for (int i = 0; i < DesktopEventMonitor.FastTypingKeyThreshold + 1; i++)
            {
                if (mon.RecordInputSample(200.0, 50, 500, 500))
                {
                    triggered = true;
                }
            }
            Assert(triggered, "Stationary cursor with fresh idleMs triggers fast typing burst");

            DesktopEventMonitor mouseMon = new DesktopEventMonitor();
            bool mouseTriggered = false;
            for (int i = 0; i < 20; i++)
            {
                if (mouseMon.RecordInputSample(200.0, 50, 500 + i * 25, 500))
                {
                    mouseTriggered = true;
                }
            }
            Assert(!mouseTriggered, "Moving mouse cursor does not trigger fast typing burst");
        }

        private static void TestCallWindowTitleDetection()
        {
            Assert(NativeMethods.IsCallWindowTitle("Zoom Meeting", "Zoom.exe"), "Detects Zoom Meeting");
            Assert(NativeMethods.IsCallWindowTitle("Meet - abc-defg-hij", "chrome.exe"), "Detects Google Meet");
            Assert(NativeMethods.IsCallWindowTitle("Microsoft Teams - Daily Standup call", "ms-teams.exe"), "Detects Teams call");
            Assert(NativeMethods.IsCallWindowTitle("Discord | Voice Connected", "Discord.exe"), "Detects Discord voice");
            Assert(!NativeMethods.IsCallWindowTitle("Visual Studio Code - README.md", "Code.exe"), "Ignores normal editor window");
        }

        private static void TestPomodoroAutoRepeatAndSessions()
        {
            PomodoroTimer timer = new PomodoroTimer();
            timer.Start(10, 2, true);
            Assert(timer.AutoRepeat, "AutoRepeat set on Start");
            Assert(timer.Update(10 * 60 * 1000.0) == PomodoroEvent.WorkFinished, "Work finishes into Break");
            Assert(timer.Update(2 * 60 * 1000.0) == PomodoroEvent.BreakFinishedRestarting, "AutoRepeat Break restarts into Working");
            Assert(timer.CompletedSessions == 1, "CompletedSessions increments");
            Assert(timer.Phase == PomodoroPhase.Working && timer.FormatRemaining() == "10:00", "Timer restarts at 10:00 Working");
        }

        private static void TestLanguageSwitchingAndTugMidpoint()
        {
            bool prevEng = Strings.UseEnglish;
            try
            {
                Strings.ApplyLanguage("en");
                Assert(Strings.UseEnglish && Strings.MenuPomodoro == "Focus Mode (Pomodoro)", "ApplyLanguage(en) switches to English");
                Strings.ApplyLanguage("uk");
                Assert(!Strings.UseEnglish && Strings.MenuPomodoro == "Фокус-режим (Помодоро)", "ApplyLanguage(uk) switches to Ukrainian");
            }
            finally
            {
                Strings.UseEnglish = prevEng;
            }

            System.Drawing.PointF slack = TugRopeProp.ComputeRopeMidpoint(0f, 0f, 100f, 0f, 0f, 0f);
            System.Drawing.PointF taut = TugRopeProp.ComputeRopeMidpoint(0f, 0f, 100f, 0f, 1f, 0f);
            Assert(slack.Y > taut.Y + 10f, "Slack tug rope sags lower than taut tug rope");
        }

        private static void TestDigThroughScreenPhysicsAndProgress()
        {
            Assert(PetForm.ComputeDigBurrowProgress(-0.5f) == 0f, "Dig burrow progress clamps below 0");
            Assert(PetForm.ComputeDigBurrowProgress(0f) == 0f, "Dig burrow progress starts at 0");
            Assert(PetForm.ComputeDigBurrowProgress(0.5f) == 0.5f, "Dig burrow progress midpoint is 0.5");
            Assert(PetForm.ComputeDigBurrowProgress(1f) == 1f, "Dig burrow progress ends at 1");
            Assert(PetForm.ComputeDigBurrowProgress(2f) == 1f, "Dig burrow progress clamps above 1");

            System.Drawing.Rectangle wa = new System.Drawing.Rectangle(0, 0, 1920, 1040);
            System.Drawing.PointF drop = PetForm.ComputeDigThroughDropPosition(800f, wa, 128, 128, 12f);
            Assert(drop.X >= wa.Left + 24f && drop.X <= wa.Right - 128 - 24f, "Dig-through drop X stays inside horizontal margin");
            Assert(drop.Y < wa.Top, "Dig-through drop Y starts emerging from top edge");
            Assert(drop.Y + 128 * 0.5f >= wa.Top, "Dig-through drop center stays inside monitor top for Screen.FromPoint");

            System.Drawing.PointF clampedLeft = PetForm.ComputeDigThroughDropPosition(-200f, wa, 128, 128, -50f);
            Assert(clampedLeft.X == wa.Left + 24f, "Dig-through drop X clamps at left margin");

            System.Drawing.PointF clampedRight = PetForm.ComputeDigThroughDropPosition(2500f, wa, 128, 128, 50f);
            Assert(clampedRight.X == wa.Right - 128 - 24f, "Dig-through drop X clamps at right margin");
        }

        private static void TestEnergeticSleepFrequencyAndActivityDrain()
        {
            PetNeeds energetic = new PetNeeds { Energy = 95f, Hunger = 15f, Loneliness = 15f };
            Random rngDay = new Random(404);
            Random rngMorning = new Random(505);
            bool sawDaySleep = false;
            bool sawMorningSleep = false;
            for (int i = 0; i < 200; i++)
            {
                if (energetic.PickNextState(PetState.Idle, DayPeriod.Day, rngDay) == PetState.Sleep)
                {
                    sawDaySleep = true;
                }
                if (energetic.PickNextState(PetState.Idle, DayPeriod.Morning, rngMorning) == PetState.Sleep)
                {
                    sawMorningSleep = true;
                }
            }
            Assert(!sawDaySleep, "Energetic pet never picks autonomous Sleep in Day");
            Assert(!sawMorningSleep, "Energetic pet never picks autonomous Sleep in Morning");

            Random rngEvening = new Random(606);
            int eveningSleeps = 0;
            for (int i = 0; i < 300; i++)
            {
                if (energetic.PickNextState(PetState.Idle, DayPeriod.Evening, rngEvening) == PetState.Sleep)
                {
                    eveningSleeps++;
                }
            }
            Assert(eveningSleeps < 60, "Energetic pet in Evening picks Sleep less than 20% of the time");

            PetNeeds digging = new PetNeeds { Energy = 80f, RestDurationMs = 1000.0 };
            digging.Update(PetState.Digging, false, false, 1.0f, 1000.0);
            Assert(digging.Energy < 80f && digging.RestDurationMs == 0.0, "Digging drains energy and resets RestDurationMs");

            PetNeeds goingToBed = new PetNeeds { Energy = 80f, RestDurationMs = 1000.0 };
            goingToBed.Update(PetState.GoingToBed, false, false, 1.0f, 1000.0);
            Assert(goingToBed.Energy < 80f && goingToBed.RestDurationMs == 0.0, "GoingToBed drains energy and resets RestDurationMs");
        }

        private static void TestPomodoroCustomDurationPreservedAndDpiFontScale()
        {
            Assert(!PetForm.ShouldPersistPomodoroDuration(false), "Quick preset Pomodoro does not overwrite custom duration");
            Assert(PetForm.ShouldPersistPomodoroDuration(true), "Settings-started Pomodoro persists custom duration");

            float expected = 9.2f * 1.5f * 96f / 72f;
            float actual = SettingsForm.ComputePixelFontSize(9.2f, 1.5f);
            Assert(Math.Abs(actual - expected) < 0.05f, "ComputePixelFontSize scales pt to px accurately for 150% DPI");

            float clamped = SettingsForm.ComputePixelFontSize(10f, 0.5f);
            Assert(Math.Abs(clamped - (10f * 96f / 72f)) < 0.05f, "ComputePixelFontSize clamps dpi below 1.0");
        }

        private static void TestWeatherAutoCoordsTtlAndWindParsing()
        {
            DateTime now = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
            Assert(WeatherService.IsAutoCoordsExpired(false, "", now, 12.0), "Empty resolvedUtc is expired for auto coords");
            Assert(WeatherService.IsAutoCoordsExpired(false, now.AddHours(-13).ToString("O"), now, 12.0), "13h old auto coords are expired");
            Assert(!WeatherService.IsAutoCoordsExpired(false, now.AddHours(-2).ToString("O"), now, 12.0), "2h old auto coords are still fresh");
            Assert(!WeatherService.IsAutoCoordsExpired(true, now.AddHours(-72).ToString("O"), now, 12.0), "Manual city coords never expire");

            string windJson = "{\"current\":{\"temperature_2m\":12.5,\"weather_code\":0,\"wind_speed_10m\":24.5,\"is_day\":0}}";
            WeatherSnapshot windSnap = WeatherService.ParseOpenMeteoJson(windJson, "Kyiv");
            Assert(windSnap != null && windSnap.IsValid && Math.Abs(windSnap.WindSpeedKmh - 24.5) < 0.01 && !windSnap.IsDay, "ParseOpenMeteoJson parses wind_speed_10m and is_day=0");

            string legacyJson = "{\"current\":{\"temperature_2m\":18.0,\"weather_code\":0}}";
            WeatherSnapshot legacySnap = WeatherService.ParseOpenMeteoJson(legacyJson, "Lviv");
            Assert(legacySnap != null && legacySnap.IsValid && legacySnap.WindSpeedKmh == 0.0 && legacySnap.IsDay, "ParseOpenMeteoJson defaults wind=0 and is_day=true when omitted");
        }

        private static void TestThrowVelocityDpiAndPollingRateInvariant()
        {
            float vxFast, vyFast, vxSlow, vySlow;
            LayeredPropForm.ComputeThrowVelocity(8, 0, 0.008, 0f, 0f, 1.0f, out vxFast, out vyFast);
            LayeredPropForm.ComputeThrowVelocity(16, 0, 0.016, 0f, 0f, 1.0f, out vxSlow, out vySlow);
            Assert(Math.Abs(vxFast - vxSlow) < 1.0f && vxFast > 500f, "ComputeThrowVelocity is polling-rate invariant");

            float vx1, vy1, vx2, vy2;
            LayeredPropForm.ComputeThrowVelocity(80, 0, 0.016, 0f, 0f, 1.0f, out vx1, out vy1);
            LayeredPropForm.ComputeThrowVelocity(80, 0, 0.016, 0f, 0f, 2.0f, out vx2, out vy2);
            Assert(Math.Abs(vx1 - 950f) < 1.0f && Math.Abs(vx2 - 1900f) < 1.0f, "ComputeThrowVelocity caps scale with physicsScale");

            Assert(AutoUpdater.CanWriteToDirectory(Path.GetTempPath()), "AutoUpdater.CanWriteToDirectory returns true for temp path");
            Assert(!AutoUpdater.CanWriteToDirectory(Path.Combine(Path.GetTempPath(), "nonexistent_" + Guid.NewGuid().ToString("N"))), "AutoUpdater.CanWriteToDirectory returns false for missing dir");
        }

        private static void TestAdaptiveTickInterval()
        {
            Assert(PetForm.ComputeDesiredTickIntervalMs(true, PetState.Run, 5, 2, true) == 250, "Paused/hidden uses 250ms tick");
            Assert(PetForm.ComputeDesiredTickIntervalMs(false, PetState.Sleep, 0, 0, false) == 100, "Quiet sleep uses 100ms tick");
            Assert(PetForm.ComputeDesiredTickIntervalMs(false, PetState.Idle, 0, 0, false) == 80, "Calm idle without props uses 80ms tick");
            Assert(PetForm.ComputeDesiredTickIntervalMs(false, PetState.Sit, 0, 0, false) == 80, "Calm sit without props uses 80ms tick");
            Assert(PetForm.ComputeDesiredTickIntervalMs(false, PetState.Idle, 1, 0, false) == 30, "Idle with particles uses 30ms tick");
            Assert(PetForm.ComputeDesiredTickIntervalMs(false, PetState.Idle, 0, 0, true) == 30, "Idle with cursor near pet uses 30ms tick");
            Assert(PetForm.ComputeDesiredTickIntervalMs(false, PetState.Run, 0, 0, false) == 30, "Active Run uses 30ms tick");
            Assert(PetForm.ComputeDesiredTickIntervalMs(false, PetState.TugOfWar, 0, 0, false) == 30, "Active TugOfWar uses 30ms tick");
        }

        private static void TestWindDriftAndRelativePropPosition()
        {
            Assert(PetForm.ComputeWindDriftPxPerSec(0.0, 1.0f) == 0f, "Calm wind produces 0 drift");
            Assert(PetForm.ComputeWindDriftPxPerSec(5.0, 1.0f) == 0f, "Light breeze below 6 km/h produces 0 drift");
            float wind30 = PetForm.ComputeWindDriftPxPerSec(30.0, 1.0f);
            Assert(wind30 > 10f && wind30 <= 42f, "30 km/h wind produces moderate clamped drift");
            float wind100 = PetForm.ComputeWindDriftPxPerSec(100.0, 1.0f);
            Assert(Math.Abs(wind100 - 42f) < 0.01f, "Extreme wind clamps to 42 px/s");

            System.Drawing.Rectangle wa = new System.Drawing.Rectangle(0, 0, 1920, 1040);
            float center = PetForm.ResolvePropX(0.5f, int.MinValue, wa, 100, 10f);
            Assert(Math.Abs(center - 910f) < 0.5f, "ResolvePropX uses relative X when set");
            float legacy = PetForm.ResolvePropX(-1f, 300, wa, 100, 10f);
            Assert(Math.Abs(legacy - 300f) < 0.5f, "ResolvePropX falls back to legacy absolute X");
            float fallback = PetForm.ResolvePropX(-1f, int.MinValue, wa, 100, 120f);
            Assert(Math.Abs(fallback - 120f) < 0.5f, "ResolvePropX falls back to default X when unset");
        }

        private static void TestUserRoutineLearningAndTriggers()
        {
            PetSettings s = new PetSettings();
            DateTime d1 = new DateTime(2026, 12, 1, 9, 0, 0);
            Assert(UserRoutineTracker.RecordArrival(d1, s), "First arrival recorded");
            Assert(!UserRoutineTracker.RecordArrival(d1.AddMinutes(30), s), "Duplicate same-day arrival ignored");
            Assert(!UserRoutineTracker.IsNearUsualArrival(d1, s), "Not enough samples before 3 days");

            Assert(UserRoutineTracker.RecordArrival(new DateTime(2026, 12, 2, 9, 10, 0), s), "Second arrival recorded");
            Assert(UserRoutineTracker.RecordArrival(new DateTime(2026, 12, 3, 9, 5, 0), s), "Third arrival recorded");
            Assert(UserRoutineTracker.IsNearUsualArrival(new DateTime(2026, 12, 4, 9, 12, 0), s), "Detects usual arrival window");
            Assert(!UserRoutineTracker.IsNearUsualArrival(new DateTime(2026, 12, 4, 11, 30, 0), s), "Rejects arrival far from usual time");

            Assert(UserRoutineTracker.RecordLunchActivity(new DateTime(2026, 12, 1, 13, 30, 0), s), "First lunch recorded");
            Assert(UserRoutineTracker.RecordLunchActivity(new DateTime(2026, 12, 2, 13, 20, 0), s), "Second lunch recorded");
            Assert(UserRoutineTracker.RecordLunchActivity(new DateTime(2026, 12, 3, 13, 25, 0), s), "Third lunch recorded");
            Assert(UserRoutineTracker.IsNearUsualLunch(new DateTime(2026, 12, 4, 13, 28, 0), s), "Detects usual lunch window");
            Assert(!UserRoutineTracker.IsNearUsualLunch(new DateTime(2026, 12, 4, 15, 0, 0), s), "Rejects lunch far from usual time");
        }

        private static void TestWindowShakeClingAndFallOff()
        {
            int lastDir = 0;
            int reversals = 0;
            double winMs = 0;

            Assert(PetForm.EvaluateWindowShake(40, 0, 30, 1.0f, ref lastDir, ref reversals, ref winMs) == PetForm.WindowShakeOutcome.None, "Smooth drag returns None");
            Assert(PetForm.EvaluateWindowShake(-25, 0, 30, 1.0f, ref lastDir, ref reversals, ref winMs) == PetForm.WindowShakeOutcome.None, "Single reversal returns None");
            Assert(PetForm.EvaluateWindowShake(25, 0, 30, 1.0f, ref lastDir, ref reversals, ref winMs) == PetForm.WindowShakeOutcome.Cling, "2 reversals trigger Cling");
            PetForm.EvaluateWindowShake(-25, 0, 30, 1.0f, ref lastDir, ref reversals, ref winMs);
            PetForm.EvaluateWindowShake(25, 0, 30, 1.0f, ref lastDir, ref reversals, ref winMs);
            Assert(PetForm.EvaluateWindowShake(-25, 0, 30, 1.0f, ref lastDir, ref reversals, ref winMs) == PetForm.WindowShakeOutcome.FallOff, "5 reversals trigger FallOff");

            Assert(PetForm.EvaluateWindowShake(0, 100, 30, 1.0f, ref lastDir, ref reversals, ref winMs) == PetForm.WindowShakeOutcome.FallOff, "Sharp downward drop triggers FallOff");
        }

        private static void TestSleepNearCursorTargetPosition()
        {
            System.Drawing.Rectangle wa = new System.Drawing.Rectangle(0, 0, 1920, 1040);
            float mid = PetForm.ComputeCursorNapTargetX(800, wa, 120, 1.0f);
            Assert(mid + 60f > 800f && mid >= wa.Left, "Normal cursor nap parks to the right of cursor");

            float nearRight = PetForm.ComputeCursorNapTargetX(1890, wa, 120, 1.0f);
            Assert(nearRight + 60f < 1890f && nearRight + 120f <= wa.Right, "Right-edge cursor nap parks safely to the left");

            float nearLeft = PetForm.ComputeCursorNapTargetX(10, wa, 120, 1.0f);
            Assert(nearLeft >= wa.Left && nearLeft + 60f > 10f, "Left-edge cursor nap stays inside screen");
        }

        private static void TestSeasonalHelpers()
        {
            Assert(PetForm.IsHolidayGarlandDate(new DateTime(2026, 12, 1)), "Dec 1 has holiday garland");
            Assert(PetForm.IsHolidayGarlandDate(new DateTime(2026, 12, 25)), "Dec 25 has holiday garland");
            Assert(PetForm.IsHolidayGarlandDate(new DateTime(2027, 1, 1)), "Jan 1 has holiday garland");
            Assert(PetForm.IsHolidayGarlandDate(new DateTime(2027, 1, 14)), "Jan 14 has holiday garland");
            Assert(!PetForm.IsHolidayGarlandDate(new DateTime(2027, 1, 15)), "Jan 15 has no garland");
            Assert(!PetForm.IsHolidayGarlandDate(new DateTime(2026, 11, 30)), "Nov 30 has no garland");
            Assert(!PetForm.IsHolidayGarlandDate(new DateTime(2026, 7, 1)), "Jul 1 has no garland");

            Assert(PetForm.IsAutumnMonth(9) && PetForm.IsAutumnMonth(10) && PetForm.IsAutumnMonth(11), "Sep-Nov are autumn");
            Assert(!PetForm.IsAutumnMonth(8) && !PetForm.IsAutumnMonth(12), "Aug and Dec are not autumn");
        }

        private static void TestNightModeAlphaComputation()
        {
            Assert(PetForm.ComputePetRenderAlpha(true, true, true, true) == 110, "Alt pass-through always wins (110)");
            Assert(PetForm.ComputePetRenderAlpha(false, true, true, true) == 195, "Forced sleep uses 195");
            Assert(PetForm.ComputePetRenderAlpha(false, false, true, true) == 215, "Night visual mode deeper sleep dims to 215");
            Assert(PetForm.ComputePetRenderAlpha(false, false, false, true) == 228, "Night visual mode awake dims to 228");
            Assert(PetForm.ComputePetRenderAlpha(false, false, false, false) == 255, "Day mode uses full alpha 255");
        }

        private static void TestNonZeroWorkAreaCursorNap()
        {
            System.Drawing.Rectangle leftTaskbarWa = new System.Drawing.Rectangle(64, 40, 1856, 1040);
            float napX = PetForm.ComputeCursorNapTargetX(70, leftTaskbarWa, 120, 1.0f);
            Assert(napX >= leftTaskbarWa.Left && napX + 120f <= leftTaskbarWa.Right, "Non-zero left/top workArea clamps cursor nap safely");
        }

        private static void TestLifecycleNightToMorningRespectsPomodoroAndQuietMode()
        {
            PetLifecycleController lc = new PetLifecycleController();
            lc.LastDayPeriod = DayPeriod.Night;
            DayCycleAction nightSleep = lc.EvaluateDayCycle(5, true, true, false);
            Assert(nightSleep == DayCycleAction.EnterNightSleep && lc.ActiveSleepReason == SleepReason.Night, "Night hour enters Night sleep when idle and autonomous");

            Assert(lc.RequestSleep(SleepReason.Pomodoro), "Pomodoro upgrades Night sleep");
            Assert(lc.ActiveSleepReason == SleepReason.Pomodoro && lc.IsForcedQuiet, "Pomodoro is forced quiet");

            // Simulate 05:55 -> 06:05 transition
            DayCycleAction morningAction = lc.EvaluateDayCycle(6, true, true, false);
            Assert(morningAction == DayCycleAction.None, "Night->Morning must NOT wake active Pomodoro");
            Assert(lc.ActiveSleepReason == SleepReason.Pomodoro, "Pomodoro sleep remains active after 06:00");

            // Call ending must not wake Pomodoro either
            Assert(!lc.ReleaseSleep(SleepReason.Call), "Call release must NOT clear Pomodoro");
            Assert(lc.ReleaseSleep(SleepReason.Pomodoro), "Pomodoro release clears Pomodoro");
            Assert(lc.ActiveSleepReason == SleepReason.None, "Sleep cleared after Pomodoro finishes");

            // Pure Night sleep DOES wake at 06:00
            lc.LastDayPeriod = DayPeriod.Night;
            Assert(lc.RequestSleep(SleepReason.Night), "Night sleep set");
            Assert(lc.EvaluateDayCycle(6, true, true, false) == DayCycleAction.WakeMorning, "Night->Morning wakes pure Night sleep");
            Assert(lc.ActiveSleepReason == SleepReason.None, "Pure Night sleep cleared at 06:00");
        }

        private static void TestLifecycleCursorNapNoDoubleSpeedOrAbort()
        {
            PetLifecycleController lc = new PetLifecycleController();
            float x = 0f;
            float targetX = 900f;
            float dt = 0.03f;
            bool arrived = false;
            float totalMoved = 0f;
            int ticks = 0;

            for (int i = 0; i < 600; i++)
            {
                float dx;
                arrived = lc.StepCursorNap(dt, x, targetX, 1.0f, out dx);
                x += dx;
                totalMoved += Math.Abs(dx);
                ticks++;
                if (arrived) break;
            }

            float elapsedSec = ticks * dt;
            Assert(arrived, "CursorNap reaches 900px target");
            Assert(elapsedSec >= 13.0f && elapsedSec <= 15.0f, "CursorNap walks at ~64 px/s without double speed");
            Assert(totalMoved <= 900f && Math.Abs(x - targetX) <= 12f, "CursorNap stops cleanly within reach");
        }

        private static void TestVictoryHopRemainsAirborneOnFirstTicks()
        {
            float groundY = 900f;
            float posX = 500f;
            float posY = groundY;
            float velX = 115f;
            float velY = -265f;

            bool landed1 = PetLifecycleController.StepVictoryHopPhysics(0.03f, 1.0f, groundY, ref posX, ref posY, ref velX, ref velY);
            Assert(!landed1 && posY < groundY && velY < 0f, "VictoryHop stays airborne on first tick");

            bool landedEver = false;
            for (int i = 0; i < 40; i++)
            {
                if (PetLifecycleController.StepVictoryHopPhysics(0.03f, 1.0f, groundY, ref posX, ref posY, ref velX, ref velY))
                {
                    landedEver = true;
                    break;
                }
            }
            Assert(landedEver && Math.Abs(posY - groundY) < 0.01f && velY == 0f, "VictoryHop lands cleanly after arc");
        }

        private static void TestPlayDesireUrgencyAndOfflineTimeNoDowngrade()
        {
            PetNeeds playful = new PetNeeds { Energy = 75f, Hunger = 20f, Loneliness = 60f };
            Assert(playful.GetPrimaryDesire() == PetDesire.Play, "Loneliness 60 with high Energy desires Play");
            Assert(playful.IsDesireUrgent(PetDesire.Play), "Play desire at 60 loneliness and 75 energy is now reachable as urgent");

            PetNeeds rested = new PetNeeds { Energy = 100f, Hunger = 92f, Loneliness = 98f };
            rested.ApplyOfflineTime(TimeSpan.FromSeconds(20));
            Assert(rested.Energy == 100f, "Short restart does not lower Energy from 100 to 94");
            Assert(rested.Hunger == 92f && rested.Loneliness == 98f, "Short restart does not lower already higher Hunger or Loneliness");
        }

        private static void TestFastTypingIgnoresSlowMouseAt30MsTick()
        {
            DesktopEventMonitor mouseMon = new DesktopEventMonitor();
            bool triggered = false;
            float x = 500f;
            // 125 px/s at 30ms ticks = 3.75 px/tick (< 6 px per tick, but ~22.5 px per 180ms pulse window)
            for (int i = 0; i < 140; i++)
            {
                x += 3.75f;
                if (mouseMon.RecordInputSample(30.0, 50, (int)Math.Round(x), 500))
                {
                    triggered = true;
                }
            }
            Assert(!triggered, "Smooth 125 px/s mouse move at 30ms ticks does not trigger fast typing");
        }

        private static void TestPomodoroBadgeFontUsesPixelUnitsAtHighDpi()
        {
            float px10 = PomodoroBadgeProp.ComputePomodoroBadgeFontPx(1.0f);
            float px15 = PomodoroBadgeProp.ComputePomodoroBadgeFontPx(1.5f);
            float px20 = PomodoroBadgeProp.ComputePomodoroBadgeFontPx(2.0f);
            Assert(Math.Abs(px15 - px10 * 1.5f) < 0.05f, "PomodoroBadgeProp font scales linearly at 1.5x without double DPI");
            Assert(Math.Abs(px20 - px10 * 2.0f) < 0.05f, "PomodoroBadgeProp font scales linearly at 2.0x without double DPI");
        }

        private static void TestQuoteExplorerArgumentHandlesSpaces()
        {
            string quoted = SettingsForm.QuoteExplorerArgument(@"C:\Users\Ivan Petrenko\AppData\Local\FrenchiePet");
            Assert(quoted == "\"C:\\Users\\Ivan Petrenko\\AppData\\Local\\FrenchiePet\"", "QuoteExplorerArgument wraps paths with spaces in quotes");
        }

        private static void TestCorruptSettingsJsonIsBackedUpAndRecoversFromBak()
        {
            string dir = Path.Combine(Path.GetTempPath(), "FrenchieSettingsBakTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "settings.json");
            try
            {
                PetSettings good = new PetSettings { PetsCount = 42, WeatherCity = "Kyiv" };
                good.SaveToFile(path);
                // Second save creates settings.json.bak via File.Replace
                good.PetsCount = 43;
                good.SaveToFile(path);
                Assert(File.Exists(path + ".bak"), "Second SaveToFile creates .bak backup");

                File.WriteAllText(path, "{broken json!!!");
                PetSettings recovered = PetSettings.LoadFromFile(path, false);
                Assert(File.Exists(path + ".corrupt"), "Corrupt settings.json is preserved as .corrupt");
                Assert(File.ReadAllText(path + ".corrupt") == "{broken json!!!", "Corrupt file preserves original bad content");
                Assert(recovered.PetsCount == 42 && recovered.WeatherCity == "Kyiv", "Recovers valid data from .bak when primary corrupt");
            }
            finally
            {
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
            }
        }

        private static void TestAutoUpdaterParsesUnifiedAndLegacyManifest()
        {
            string winHash = "1111111111111111111111111111111111111111111111111111111111111111";
            string topHash = "2222222222222222222222222222222222222222222222222222222222222222";
            string macHash = "3333333333333333333333333333333333333333333333333333333333333333";

            string unifiedJson = "{\"version\":\"1.4.0.0\",\"sha256\":\"" + topHash + "\",\"windows\":{\"version\":\"1.5.0.0\",\"sha256\":\"" + winHash + "\",\"url\":\"https://github.com/Danagar42/Filip/releases/download/latest/FrenchiePet.exe\"},\"macos\":{\"version\":\"1.5.0\",\"sha256\":\"" + macHash + "\",\"url\":\"https://github.com/Danagar42/Filip/releases/download/latest/MiniFilip.dmg\"}}";
            ReleaseVersionManifest unified = AutoUpdater.ParseManifest(unifiedJson);
            string ver, sha, url;
            Assert(AutoUpdater.ResolveWindowsTarget(unified, out ver, out sha, out url), "Resolves unified windows target");
            Assert(ver == "1.5.0.0" && sha == winHash && url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase), "Prefers windows section over top-level fields");
            Assert(unified.MacOS != null && unified.MacOS.Version == "1.5.0" && unified.MacOS.Sha256 == macHash, "Parses macos section cleanly");

            string badUrlJson = "{\"windows\":{\"version\":\"1.5.0.0\",\"sha256\":\"" + winHash + "\",\"url\":\"http://evil.example/FrenchiePet.exe\"}}";
            ReleaseVersionManifest badUrl = AutoUpdater.ParseManifest(badUrlJson);
            Assert(AutoUpdater.ResolveWindowsTarget(badUrl, out ver, out sha, out url) && url == AutoUpdater.ExeUrl, "Rejects untrusted URL and falls back to ExeUrl");
            Assert(!AutoUpdater.IsTrustedReleaseUrl("file:///C:/Windows/System32/cmd.exe"), "Rejects file:// URL");
        }

        private static void TestAtomicReplaceExecutableSucceedsAndPreservesOldOnLock()
        {
            string dir = Path.Combine(Path.GetTempPath(), "FrenchieAtomicTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string src = Path.Combine(dir, "new_app.exe");
            string dst = Path.Combine(dir, "app.exe");
            try
            {
                File.WriteAllText(dst, "OLD_BINARY_DATA");
                File.WriteAllText(src, "NEW_BINARY_DATA");

                // Simulate locked target file -> replace must fail without corrupting old or leaving .new
                using (FileStream lockStream = new FileStream(dst, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert(!AutoUpdater.TryAtomicReplaceExecutable(src, dst), "Atomic replace fails cleanly when target is locked");
                }
                Assert(File.ReadAllText(dst) == "OLD_BINARY_DATA", "Old binary preserved intact on failure");
                Assert(!File.Exists(dst + ".new"), "Temp .new cleaned up on failure");

                Assert(AutoUpdater.TryAtomicReplaceExecutable(src, dst), "Atomic replace succeeds when unlocked");
                Assert(File.ReadAllText(dst) == "NEW_BINARY_DATA", "Target updated to new binary");
                Assert(File.Exists(dst + ".bak") && File.ReadAllText(dst + ".bak") == "OLD_BINARY_DATA", "Backup .bak holds old binary");

                AutoUpdater.CleanupBackupExe(dst);
                Assert(!File.Exists(dst + ".bak"), "CleanupBackupExe removes .bak");
            }
            finally
            {
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
            }
        }

        private static void TestStagedUpdateNotesOnlyPromotedOnSuccess()
        {
            string prevDir = AppLogger.LogDirectoryOverride;
            string tempDir = Path.Combine(Path.GetTempPath(), "FrenchieNotesTest_" + Guid.NewGuid().ToString("N"));
            try
            {
                AppLogger.LogDirectoryOverride = tempDir;

                AutoUpdater.StagePendingUpdateNotes("1.5.0.0", "Failed test");
                AutoUpdater.FinalizeStagedUpdateNotes(false);
                Assert(AutoUpdater.ConsumePendingUpdateNotes() == null, "Failed update does NOT show pending update notes");

                AutoUpdater.StagePendingUpdateNotes("1.5.0.0", "Atomic updater");
                AutoUpdater.FinalizeStagedUpdateNotes(true);
                string consumed = AutoUpdater.ConsumePendingUpdateNotes();
                Assert(consumed == "1.5.0.0: Atomic updater", "Successful update promotes and consumes pending update notes");
            }
            finally
            {
                AppLogger.LogDirectoryOverride = prevDir;
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }
    }
}
