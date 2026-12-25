using System;

namespace YunaLegend.Theatre.Core
{
    public static class TheatreRhythmRules
    {
        public const double FlightSeconds = BeatGrid.OfficialBeatPeriodSeconds;
        public const float Gravity = 60f;
        public const float JumpVelocity = Gravity * (float)FlightSeconds / 2f;
        public const float MoveSpeed = 5f;
        public const double LandingWindowSeconds = 0.200; // v4.4: janela mais generosa a pedido do Sergio (playtest v4.3)
        public const float DisturbanceSeconds = 2.5f;

        public static TheatreLandingResult ClassifyInput(BeatClock clock, double time)
        {
            return ClassifyLanding(clock, time, false);
        }

        public static TheatreLandingResult ClassifyLanding(BeatClock clock, double time, bool stageFloor)
        {
            if (stageFloor)
            {
                return TheatreLandingResult.StageFloor;
            }
            return !double.IsNaN(time) && !double.IsInfinity(time) && clock.IsWithinHitWindowOfNearestBeat(time, LandingWindowSeconds)
                ? TheatreLandingResult.OnBeat : TheatreLandingResult.OffBeat;
        }

        public static float Pulse(BeatClock clock, double time, bool next)
        {
            double phase = clock.PhaseInBeatAt(time);
            double distance = Math.Min(phase, 1.0 - phase);
            return (float)(Math.Max(0.0, 1.0 - distance * 5.0) * (next ? 1.0 : 0.45));
        }

        public static float RingScale(BeatClock clock, double time)
        {
            return (float)(1.8 - clock.PhaseInBeatAt(time) * 0.8);
        }
    }
}
