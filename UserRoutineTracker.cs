using System;
using System.Globalization;

namespace FrenchiePet
{
    internal static class UserRoutineTracker
    {
        private const double EmaAlpha = 0.25;
        public const int MinSamplesForHabit = 3;

        public static bool RecordArrival(DateTime localNow, PetSettings settings)
        {
            if (settings == null) return false;
            int hour = localNow.Hour;
            if (hour < 6 || hour >= 12) return false;

            string today = localNow.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (string.Equals(settings.LastRoutineArrivalDate, today, StringComparison.Ordinal))
            {
                return false;
            }

            double hourDecimal = hour + localNow.Minute / 60.0;
            settings.RoutineArrivalHourAvg = UpdateAverage(settings.RoutineArrivalHourAvg, settings.RoutineArrivalSamples, hourDecimal);
            settings.RoutineArrivalSamples++;
            settings.LastRoutineArrivalDate = today;
            return true;
        }

        public static bool RecordLunchActivity(DateTime localNow, PetSettings settings)
        {
            if (settings == null) return false;
            int hour = localNow.Hour;
            int minute = localNow.Minute;
            if (hour < 11 || hour > 15 || (hour == 15 && minute > 30)) return false;

            string today = localNow.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (string.Equals(settings.LastRoutineLunchDate, today, StringComparison.Ordinal))
            {
                return false;
            }

            double hourDecimal = hour + minute / 60.0;
            settings.RoutineLunchHourAvg = UpdateAverage(settings.RoutineLunchHourAvg, settings.RoutineLunchSamples, hourDecimal);
            settings.RoutineLunchSamples++;
            settings.LastRoutineLunchDate = today;
            return true;
        }

        public static bool IsNearUsualArrival(DateTime localNow, PetSettings settings)
        {
            if (settings == null || settings.RoutineArrivalSamples < MinSamplesForHabit || settings.RoutineArrivalHourAvg < 0.0)
            {
                return false;
            }
            double hourDecimal = localNow.Hour + localNow.Minute / 60.0;
            return Math.Abs(hourDecimal - settings.RoutineArrivalHourAvg) <= 0.35;
        }

        public static bool IsNearUsualLunch(DateTime localNow, PetSettings settings)
        {
            if (settings == null || settings.RoutineLunchSamples < MinSamplesForHabit || settings.RoutineLunchHourAvg < 0.0)
            {
                return false;
            }
            double hourDecimal = localNow.Hour + localNow.Minute / 60.0;
            return Math.Abs(hourDecimal - settings.RoutineLunchHourAvg) <= 0.25;
        }

        private static double UpdateAverage(double currentAvg, int sampleCount, double newValue)
        {
            if (sampleCount <= 0 || currentAvg < 0.0)
            {
                return newValue;
            }
            if (sampleCount < MinSamplesForHabit)
            {
                return (currentAvg * sampleCount + newValue) / (sampleCount + 1);
            }
            return currentAvg * (1.0 - EmaAlpha) + newValue * EmaAlpha;
        }
    }
}
