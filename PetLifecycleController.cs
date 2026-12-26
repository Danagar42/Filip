using System;

namespace FrenchiePet
{
    internal enum SleepReason
    {
        None = 0,
        Autonomous = 1,
        CursorNap = 2,
        Afk = 3,
        Night = 4,
        Call = 5,
        QuietManual = 6,
        Pomodoro = 7
    }

    internal enum DayCycleAction
    {
        None = 0,
        WakeMorning = 1,
        EnterNightSleep = 2
    }

    internal sealed class PetLifecycleController
    {
        public SleepReason ActiveSleepReason { get; private set; }
        public DayPeriod LastDayPeriod { get; set; }
        public bool NightWakeOverride { get; set; }
        public double NightWakeOverrideTimerMs { get; set; }
        public bool PendingGoToBedAfterFall { get; set; }
        public bool CursorNapPending { get; set; }

        public bool IsForcedQuiet
        {
            get { return ActiveSleepReason >= SleepReason.Call; }
        }

        public bool SleepingFromAfk
        {
            get { return ActiveSleepReason == SleepReason.Afk; }
        }

        public bool SleepingFromNight
        {
            get { return ActiveSleepReason == SleepReason.Night; }
        }

        public bool SleepingFromCall
        {
            get { return ActiveSleepReason == SleepReason.Call; }
        }

        public bool SleepingNearCursor
        {
            get { return ActiveSleepReason == SleepReason.CursorNap; }
        }

        public PetLifecycleController()
        {
            ActiveSleepReason = SleepReason.None;
            LastDayPeriod = DayPeriod.Day;
        }

        public bool RequestSleep(SleepReason reason)
        {
            if (reason == SleepReason.None)
            {
                return false;
            }
            if (reason >= ActiveSleepReason)
            {
                ActiveSleepReason = reason;
                return true;
            }
            return false;
        }

        public bool ReleaseSleep(SleepReason reason)
        {
            if (ActiveSleepReason == SleepReason.None)
            {
                return false;
            }
            if (reason >= ActiveSleepReason)
            {
                ActiveSleepReason = SleepReason.None;
                return true;
            }
            return false;
        }

        public void ForceClearSleep()
        {
            ActiveSleepReason = SleepReason.None;
        }

        public void MarkUserNightInteraction(int currentHour)
        {
            ReleaseSleep(SleepReason.Night);
            if (PetNeeds.GetDayPeriod(currentHour) == DayPeriod.Night)
            {
                NightWakeOverride = true;
                NightWakeOverrideTimerMs = 900000.0;
            }
        }

        public DayCycleAction EvaluateDayCycle(int currentHour, bool autonomousLife, bool isCalmState, bool isBusyInput)
        {
            DayPeriod current = PetNeeds.GetDayPeriod(currentHour);
            DayCycleAction action = DayCycleAction.None;

            if (LastDayPeriod == DayPeriod.Night && current != DayPeriod.Night)
            {
                NightWakeOverride = false;
                if (ActiveSleepReason == SleepReason.Night && ReleaseSleep(SleepReason.Night))
                {
                    action = DayCycleAction.WakeMorning;
                }
            }
            else if (current == DayPeriod.Night
                && autonomousLife
                && ActiveSleepReason == SleepReason.None
                && !NightWakeOverride
                && !isBusyInput
                && isCalmState)
            {
                if (RequestSleep(SleepReason.Night))
                {
                    action = DayCycleAction.EnterNightSleep;
                }
            }

            LastDayPeriod = current;
            return action;
        }

        public bool StepCursorNap(float dt, float petCenterX, float targetCenterX, float pScale, out float deltaX)
        {
            float scale = pScale < 0.5f ? 0.5f : pScale;
            float diffX = targetCenterX - petCenterX;
            if (Math.Abs(diffX) <= 12f * scale)
            {
                deltaX = 0f;
                return true;
            }

            float speed = 64f * scale;
            float step = speed * dt;
            if (step > Math.Abs(diffX))
            {
                deltaX = diffX;
            }
            else
            {
                deltaX = (diffX > 0f ? step : -step);
            }
            return false;
        }

        public static bool StepVictoryHopPhysics(float dt, float pScale, float groundY, ref float posX, ref float posY, ref float velX, ref float velY)
        {
            if (posY < groundY || velY < 0f)
            {
                velY += 1150f * pScale * dt;
                posX += velX * dt;
                posY += velY * dt;
                if (posY >= groundY)
                {
                    posY = groundY;
                    velX = 0f;
                    velY = 0f;
                    return true;
                }
                return false;
            }
            posY = groundY;
            return true;
        }
    }
}
