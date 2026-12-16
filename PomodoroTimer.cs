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
        BreakFinished = 2,
        BreakFinishedRestarting = 3
    }

    internal sealed class PomodoroTimer
    {
        public PomodoroPhase Phase { get; private set; }
        public double RemainingMs { get; private set; }
        public int WorkMinutes { get; private set; }
        public int BreakMinutes { get; private set; }
        public bool AutoRepeat { get; set; }
        public int CompletedSessions { get; private set; }

        public bool IsActive
        {
            get { return Phase != PomodoroPhase.Inactive; }
        }

        public double PhaseProgressRatio
        {
            get
            {
                if (Phase == PomodoroPhase.Inactive) return 0.0;
                double totalMs = (Phase == PomodoroPhase.Working ? WorkMinutes : BreakMinutes) * 60.0 * 1000.0;
                if (totalMs <= 0) return 0.0;
                double done = 1.0 - (RemainingMs / totalMs);
                if (done < 0.0) return 0.0;
                if (done > 1.0) return 1.0;
                return done;
            }
        }

        public void Start(int workMinutes, int breakMinutes)
        {
            Start(workMinutes, breakMinutes, false);
        }

        public void Start(int workMinutes, int breakMinutes, bool autoRepeat)
        {
            WorkMinutes = workMinutes < 1 ? 1 : workMinutes;
            BreakMinutes = breakMinutes < 1 ? 1 : breakMinutes;
            AutoRepeat = autoRepeat;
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

            CompletedSessions++;
            if (AutoRepeat)
            {
                Phase = PomodoroPhase.Working;
                RemainingMs = WorkMinutes * 60.0 * 1000.0;
                return PomodoroEvent.BreakFinishedRestarting;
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
