using System;

namespace FrenchiePet
{
    internal enum PomodoroPhase
    {
        Inactive = 0,
        Working = 1,
        Break = 2
    }

    internal enum PomodoroEvent
    {
        None = 0,
        WorkFinished = 1,
        BreakFinished = 2
    }

    internal sealed class PomodoroTimer
    {
        public PomodoroPhase Phase { get; private set; }
        public double RemainingMs { get; private set; }
        public int WorkMinutes { get; private set; }
        public int BreakMinutes { get; private set; }

        public bool IsActive
        {
            get { return Phase != PomodoroPhase.Inactive; }
        }

        public void Start(int workMinutes, int breakMinutes)
        {
            WorkMinutes = workMinutes < 1 ? 1 : workMinutes;
            BreakMinutes = breakMinutes < 1 ? 1 : breakMinutes;
            Phase = PomodoroPhase.Working;
            RemainingMs = WorkMinutes * 60.0 * 1000.0;
        }

        public void Stop()
        {
            Phase = PomodoroPhase.Inactive;
            RemainingMs = 0;
        }

        public PomodoroEvent Update(double dtMs)
        {
            if (Phase == PomodoroPhase.Inactive || dtMs <= 0)
            {
                return PomodoroEvent.None;
            }

            RemainingMs -= dtMs;
            if (RemainingMs > 0)
            {
                return PomodoroEvent.None;
            }

            if (Phase == PomodoroPhase.Working)
            {
                Phase = PomodoroPhase.Break;
                RemainingMs = BreakMinutes * 60.0 * 1000.0;
                return PomodoroEvent.WorkFinished;
            }

            Phase = PomodoroPhase.Inactive;
            RemainingMs = 0;
            return PomodoroEvent.BreakFinished;
        }

        public string FormatRemaining()
        {
            if (Phase == PomodoroPhase.Inactive || RemainingMs <= 0)
            {
                return "00:00";
            }
            int totalSeconds = (int)Math.Ceiling(RemainingMs / 1000.0);
            if (totalSeconds < 0) totalSeconds = 0;
            int mins = totalSeconds / 60;
            int secs = totalSeconds % 60;
            return string.Format("{0:D2}:{1:D2}", mins, secs);
        }
    }
}
