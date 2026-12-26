using System;

namespace FrenchiePet
{
    internal enum DayPeriod
    {
        Night,
        Morning,
        Day,
        Evening
    }

    internal enum PetDesire
    {
        None = 0,
        Food = 1,
        Water = 2,
        Sleep = 3,
        Attention = 4,
        Play = 5
    }

    internal sealed class PetNeeds
    {
        public float Energy = 82f;       // 100 = rested, 0 = exhausted
        public float Hunger = 22f;       // 0 = full, 100 = starving
        public float Loneliness = 18f;   // 0 = loved, 100 = misses user
        public float HeatExertion = 0f;  // 0..1.1, triggers panting at >= 1.0
        public bool HotDayMode = false;

        public double ActiveMoveDurationMs = 0;
        public double RestDurationMs = 0;
        public PetState LastAutonomousState = PetState.Idle;
        public int SameStateStreak = 0;

        public void LoadFromSettings(PetSettings settings)
        {
            if (settings == null) return;
            Energy = Clamp(settings.Energy, 0f, 100f);
            Hunger = Clamp(settings.Hunger, 0f, 100f);
            Loneliness = Clamp(settings.Loneliness, 0f, 100f);
            HotDayMode = settings.HotDayMode;
        }

        public void SaveToSettings(PetSettings settings)
        {
            if (settings == null) return;
            settings.Energy = Clamp(Energy, 0f, 100f);
            settings.Hunger = Clamp(Hunger, 0f, 100f);
            settings.Loneliness = Clamp(Loneliness, 0f, 100f);
            settings.HotDayMode = HotDayMode;
            settings.LastSeenUtc = DateTime.UtcNow.ToString("O");
        }

        public void ApplyOfflineTime(TimeSpan elapsed)
        {
            if (elapsed.TotalSeconds <= 10.0) return;
            PetBalanceConfig cfg = PetBalanceConfig.Current;
            double hours = Math.Min(cfg.OfflineMaxHours, elapsed.TotalHours);
            // Rested while app was closed, but grew hungry and missed the user
            // Never lower already-higher values on short restarts.
            Energy = Math.Max(Energy, Clamp(Energy + (float)(cfg.OfflineEnergyPerHour * hours), 0f, 94f));
            Hunger = Math.Max(Hunger, Clamp(Hunger + (float)(cfg.OfflineHungerPerHour * hours), 0f, 88f));
            Loneliness = Math.Max(Loneliness, Clamp(Loneliness + (float)(cfg.OfflineLonelinessPerHour * hours), 0f, 95f));
        }

        public void Update(PetState state, bool forcedSleep, bool sleepingFromAfk, float dt, double dtMs)
        {
            PetBalanceConfig cfg = PetBalanceConfig.Current;
            if (state == PetState.Sleep)
            {
                Energy = Clamp(Energy + cfg.SleepEnergyPerSec * dt, 0f, 100f);
                Hunger = Clamp(Hunger + cfg.SleepHungerPerSec * dt, 0f, 100f);
                ActiveMoveDurationMs = Math.Max(0, ActiveMoveDurationMs - dtMs * 2.0);
                RestDurationMs += dtMs;
            }
            else if (state == PetState.Run || state == PetState.Fetching || state == PetState.Jump || state == PetState.LaserChase || state == PetState.Zoomies || state == PetState.ButterflyHunt)
            {
                float mult = (state == PetState.Zoomies) ? cfg.ZoomiesDrainMultiplier : 1.0f;
                float drain = (HotDayMode ? cfg.ActiveHotDayDrainPerSec : cfg.ActiveEnergyDrainPerSec) * mult;
                Energy = Clamp(Energy - drain * dt, 0f, 100f);
                Hunger = Clamp(Hunger + cfg.ActiveHungerPerSec * dt, 0f, 100f);
                ActiveMoveDurationMs += dtMs;
                RestDurationMs = 0;
            }
            else if (state == PetState.Walk || state == PetState.Play ||
                     state == PetState.GoingToBed || state == PetState.CleaningCrumbs ||
                     state == PetState.CuriousCursor || state == PetState.Greeting ||
                     state == PetState.CarryingTreasure || state == PetState.Digging)
            {
                float drain = (state == PetState.Play ? cfg.PlayEnergyDrainPerSec : cfg.WalkEnergyDrainPerSec) * (HotDayMode ? cfg.HotDayWalkMultiplier : 1.0f);
                Energy = Clamp(Energy - drain * dt, 0f, 100f);
                Hunger = Clamp(Hunger + cfg.WalkHungerPerSec * dt, 0f, 100f);
                ActiveMoveDurationMs += dtMs;
                RestDurationMs = 0;
            }
            else if (state == PetState.TugOfWar)
            {
                Hunger = Clamp(Hunger + cfg.WalkHungerPerSec * dt, 0f, 100f);
                ActiveMoveDurationMs += dtMs;
                RestDurationMs = 0;
            }
            else if (state == PetState.Panting)
            {
                Energy = Clamp(Energy + 0.12f * dt, 0f, 100f);
                Hunger = Clamp(Hunger + 0.020f * dt, 0f, 100f);
                ActiveMoveDurationMs = Math.Max(0, ActiveMoveDurationMs - dtMs);
                RestDurationMs += dtMs;
            }
            else
            {
                Energy = Clamp(Energy + cfg.IdleEnergyRegenPerSec * dt, 0f, 100f);
                Hunger = Clamp(Hunger + cfg.IdleHungerPerSec * dt, 0f, 100f);
                ActiveMoveDurationMs = Math.Max(0, ActiveMoveDurationMs - dtMs * 0.5);
                RestDurationMs += dtMs;
            }

            if (state == PetState.Play || state == PetState.BellyRoll || state == PetState.Fetching || state == PetState.CuriousCursor || state == PetState.Greeting || state == PetState.LaserChase || state == PetState.ButterflyHunt || state == PetState.Zoomies)
            {
                Loneliness = Clamp(Loneliness - cfg.LonelinessDecaySocialPerSec * dt, 0f, 100f);
            }
            else if (!forcedSleep && !sleepingFromAfk)
            {
                Loneliness = Clamp(Loneliness + cfg.LonelinessRisePerSec * dt, 0f, 100f);
            }
        }

        public void OnFedBite()
        {
            PetBalanceConfig cfg = PetBalanceConfig.Current;
            Hunger = Clamp(Hunger - cfg.FeedBiteHungerDelta, 0f, 100f);
            Energy = Clamp(Energy + cfg.FeedBiteEnergyDelta, 0f, 100f);
        }

        public void OnMealFinished()
        {
            Hunger = Clamp(Hunger - PetBalanceConfig.Current.MealFinishedHungerDelta, 0f, 100f);
        }

        public void OnCrumbEaten()
        {
            Hunger = Clamp(Hunger - PetBalanceConfig.Current.CrumbHungerDelta, 0f, 100f);
        }

        public void OnDrankWater()
        {
            HeatExertion = 0f;
            Energy = Clamp(Energy + PetBalanceConfig.Current.DrinkEnergyDelta, 0f, 100f);
        }

        public void OnSocialInteraction(float amount)
        {
            Loneliness = Clamp(Loneliness - amount, 0f, 100f);
        }

        public PetDesire GetPrimaryDesire()
        {
            if (HeatExertion >= 0.65f || (HotDayMode && HeatExertion >= 0.50f)) return PetDesire.Water;
            if (Hunger >= 62f) return PetDesire.Food;
            if (Energy <= 32f) return PetDesire.Sleep;
            if (Loneliness >= 65f) return PetDesire.Attention;
            if (Loneliness >= 48f && Energy >= 50f) return PetDesire.Play;
            if (HotDayMode && HeatExertion >= 0.35f) return PetDesire.Water;
            return PetDesire.None;
        }

        public bool IsDesireUrgent(PetDesire desire)
        {
            switch (desire)
            {
                case PetDesire.Water:
                    return HeatExertion >= 0.85f || (HotDayMode && HeatExertion >= 0.65f);
                case PetDesire.Food:
                    return Hunger >= 80f;
                case PetDesire.Sleep:
                    return Energy <= 20f;
                case PetDesire.Attention:
                    return Loneliness >= 80f;
                case PetDesire.Play:
                    return Loneliness >= 58f && Energy >= 65f;
                default:
                    return false;
            }
        }

        public static DayPeriod GetDayPeriod(int hour)
        {
            if (hour >= 23 || hour < 6) return DayPeriod.Night;
            if (hour >= 6 && hour < 11) return DayPeriod.Morning;
            if (hour >= 11 && hour < 19) return DayPeriod.Day;
            return DayPeriod.Evening;
        }

        public PetState PickNextState(PetState currentState, bool isNight, Random rng)
        {
            return PickNextState(currentState, isNight, false, false, false, rng);
        }

        public PetState PickNextState(PetState currentState, DayPeriod period, Random rng)
        {
            return PickNextState(
                currentState,
                period == DayPeriod.Night || period == DayPeriod.Evening,
                period == DayPeriod.Night,
                period == DayPeriod.Morning,
                period == DayPeriod.Evening,
                rng);
        }

        public PetState PickNextState(PetState currentState, bool isNight, bool isLateNight, bool isMorning, Random rng)
        {
            return PickNextState(currentState, isNight, isLateNight, isMorning, false, rng);
        }

        public PetState PickNextState(PetState currentState, bool isNight, bool isLateNight, bool isMorning, bool isEvening, Random rng)
        {
            if (rng == null) rng = new Random();

            if (currentState == PetState.Sleep)
            {
                int wakeRoll = rng.Next(100);
                return wakeRoll < 50 ? PetState.Stretch : (wakeRoll < 80 ? PetState.Yawn : PetState.Idle);
            }

            if (currentState == PetState.Stretch || currentState == PetState.Yawn)
            {
                return (Energy > 40f && rng.Next(100) < 62) ? PetState.Walk : PetState.Idle;
            }

            float wIdle = 26f;
            float wWalk = 18f;
            float wRun = 6f;
            float wSit = 26f;
            float wPlay = 12f;
            float wStretch = 9f;
            float wYawn = (isEvening || isNight || Energy < 55f) ? 8f : 3f;
            float wEarScratch = 5f;
            float wJump = 5f;
            float wSleep = 9f;
            float wZoomies = 0f;

            if (Energy > 85f && !isNight && !HotDayMode && HeatExertion < 0.4f)
            {
                wZoomies = 7f;
            }

            if (isLateNight)
            {
                wSleep *= 4.0f;
                wSit *= 1.8f;
                wRun = 0f;
                wJump = 0f;
                wZoomies = 0f;
                wPlay *= 0.2f;
            }
            else if (isEvening)
            {
                wSleep *= 1.6f;
                wSit *= 1.45f;
                wRun *= 0.35f;
                wJump *= 0.45f;
                wPlay *= 0.6f;
                wZoomies = 0f;
            }
            else if (isNight)
            {
                wRun *= 0.25f;
                wJump *= 0.35f;
                wPlay *= 0.55f;
                wSit *= 1.55f;
                wSleep *= 2.2f;
            }
            else if (isMorning && Energy > 40f)
            {
                wStretch += 14f;
                wPlay += 4f;
            }

            if (Energy < 28f)
            {
                wSleep += 48f;
                wSit += 22f;
                wIdle += 12f;
                wRun = 0f;
                wJump = 0f;
                wPlay *= 0.25f;
            }
            else if (Energy < 50f)
            {
                wSleep += 9f;
                wSit += 10f;
                wRun *= 0.4f;
                wJump *= 0.5f;
            }
            else if (Energy > 78f)
            {
                if (!isNight && !isLateNight && !isEvening)
                {
                    wSleep = 0f;
                    wRun += 8f;
                    wPlay += 8f;
                    wJump += 5f;
                }
                else if (isEvening)
                {
                    wSleep *= 0.35f;
                }
            }
            else
            {
                if (!isNight && !isLateNight && !isEvening)
                {
                    wSleep *= 0.30f;
                }
            }

            if (ActiveMoveDurationMs > 12000.0)
            {
                wWalk *= 0.35f;
                wRun *= 0.25f;
                wSit += 24f;
                wIdle += 14f;
            }
            else if (RestDurationMs > 38000.0 && Energy > 45f)
            {
                wIdle *= 0.4f;
                wSit *= 0.4f;
                wWalk += 22f;
                wStretch += 14f;
                wPlay += 10f;
            }

            if (Loneliness > 60f && Energy > 35f)
            {
                wPlay += 16f;
                wJump += 6f;
            }

            if (HotDayMode || HeatExertion > 0.55f)
            {
                wRun *= 0.35f;
                wJump *= 0.45f;
                wSit += 10f;
            }

            if (currentState == PetState.Idle) wIdle *= 0.2f;
            else if (currentState == PetState.Walk) wWalk *= (SameStateStreak >= 2 ? 0.15f : 0.45f);
            else if (currentState == PetState.Run) wRun *= 0.2f;
            else if (currentState == PetState.Sit) wSit *= 0.2f;
            else if (currentState == PetState.Play) wPlay *= 0.25f;
            else if (currentState == PetState.Zoomies) wZoomies = 0f;

            float total = wIdle + wWalk + wRun + wSit + wPlay + wStretch + wYawn + wEarScratch + wJump + wSleep + wZoomies;
            double pick = rng.NextDouble() * total;

            PetState chosen;
            if ((pick -= wIdle) < 0) chosen = PetState.Idle;
            else if ((pick -= wWalk) < 0) chosen = PetState.Walk;
            else if ((pick -= wRun) < 0) chosen = PetState.Run;
            else if ((pick -= wSit) < 0) chosen = PetState.Sit;
            else if ((pick -= wPlay) < 0) chosen = PetState.Play;
            else if ((pick -= wStretch) < 0) chosen = PetState.Stretch;
            else if ((pick -= wYawn) < 0) chosen = PetState.Yawn;
            else if ((pick -= wEarScratch) < 0) chosen = PetState.EarScratch;
            else if ((pick -= wJump) < 0) chosen = PetState.Jump;
            else if ((pick -= wZoomies) < 0) chosen = PetState.Zoomies;
            else chosen = PetState.Sleep;

            if (chosen == LastAutonomousState) SameStateStreak++;
            else SameStateStreak = 1;
            LastAutonomousState = chosen;

            return chosen;
        }

        private static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
