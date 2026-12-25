using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreBeatClockTests
    {
        private const double Period = BeatGrid.OfficialBeatPeriodSeconds;
        private const double Tolerance = 1e-9;

        private static BeatClock OfficialClock()
        {
            // Desde o v4.7 a grade oficial é a MEDIDA (tabela de batidas);
            // estes testes são da grade constante, então ela é construída
            // explicitamente com o período nominal. A grade medida tem a
            // sua própria suíte (TheatreActOneV47Tests).
            return new BeatClock(new BeatGrid(BeatGrid.OfficialBeatPeriodSeconds, BeatGrid.OfficialBeatsPerBar, 0.0));
        }

        [Test]
        public void OfficialGrid_MatchesMeasuredTrackSpec()
        {
            BeatGrid grid = BeatGrid.Official;

            Assert.That(grid.BeatPeriodSeconds, Is.EqualTo(0.5341).Within(Tolerance));
            Assert.That(grid.BeatsPerBar, Is.EqualTo(4));
            Assert.That(grid.BarDurationSeconds, Is.EqualTo(2.1364).Within(1e-9));
            Assert.That(BeatGrid.OfficialBpm, Is.EqualTo(112.35).Within(Tolerance));
            Assert.That(BeatGrid.HitWindowFor(TheatreDifficulty.Normal), Is.EqualTo(0.200).Within(Tolerance));
            Assert.That(BeatGrid.HitWindowFor(TheatreDifficulty.Easy), Is.GreaterThan(BeatGrid.HitWindowFor(TheatreDifficulty.Normal)));
            Assert.That(grid.UsesMeasuredBeats, Is.True);
            Assert.That(BeatGrid.OfficialBeatTimesSeconds.Length, Is.EqualTo(228));
            Assert.That(BeatGrid.OfficialLoopDurationSeconds, Is.EqualTo(119.664).Within(Tolerance));
        }

        [Test]
        public void BeatIndex_StartsAtZeroOnAnchor()
        {
            BeatClock clock = OfficialClock();

            Assert.That(clock.BeatIndexAt(0.0), Is.EqualTo(0));
            Assert.That(clock.BeatIndexAt(Period - 0.0001), Is.EqualTo(0));
            Assert.That(clock.BeatIndexAt(Period), Is.EqualTo(1));
            Assert.That(clock.BeatIndexAt(Period * 7.999), Is.EqualTo(7));
            Assert.That(clock.BeatIndexAt(Period * 8), Is.EqualTo(8));
        }

        [Test]
        public void BeatIndex_BeforeAnchorIsNegative()
        {
            BeatClock clock = OfficialClock();

            Assert.That(clock.BeatIndexAt(-0.0001), Is.EqualTo(-1));
            Assert.That(clock.BeatIndexAt(-Period), Is.EqualTo(-1));
            Assert.That(clock.BeatIndexAt(-Period - 0.0001), Is.EqualTo(-2));
        }

        [Test]
        public void BarAndBeatInBar_FollowFourFour()
        {
            BeatClock clock = OfficialClock();

            Assert.That(clock.BarIndexAt(0.0), Is.EqualTo(0));
            Assert.That(clock.BarIndexAt(Period * 3.5), Is.EqualTo(0));
            Assert.That(clock.BarIndexAt(Period * 4), Is.EqualTo(1));
            Assert.That(clock.BarIndexAt(Period * 4), Is.EqualTo(1));
            Assert.That(clock.BeatInBarAt(Period * 4), Is.EqualTo(0));
            Assert.That(clock.BeatInBarAt(Period * 6.2), Is.EqualTo(2));
            Assert.That(clock.BeatInBarAt(Period * 7.999), Is.EqualTo(3));
        }

        [Test]
        public void PhaseInBeat_GoesFromZeroToOne()
        {
            BeatClock clock = OfficialClock();

            Assert.That(clock.PhaseInBeatAt(0.0), Is.EqualTo(0.0).Within(Tolerance));
            Assert.That(clock.PhaseInBeatAt(Period * 0.5), Is.EqualTo(0.5).Within(1e-9));
            Assert.That(clock.PhaseInBeatAt(Period * 3.25), Is.EqualTo(0.25).Within(1e-9));
            Assert.That(clock.PhaseInBeatAt(-Period * 0.5), Is.EqualTo(0.5).Within(1e-9));
        }

        [Test]
        public void TimeOfBeatAndBar_InvertIndexLookups()
        {
            BeatClock clock = OfficialClock();

            Assert.That(clock.TimeOfBeat(0), Is.EqualTo(0.0).Within(Tolerance));
            Assert.That(clock.TimeOfBeat(8), Is.EqualTo(Period * 8).Within(1e-9));
            Assert.That(clock.TimeOfBar(2), Is.EqualTo(Period * 8).Within(1e-9));
            Assert.That(clock.BeatIndexAt(clock.TimeOfBeat(13)), Is.EqualTo(13));
            Assert.That(clock.BarIndexAt(clock.TimeOfBar(5)), Is.EqualTo(5));
        }

        [Test]
        public void NextBeatTime_IsStrictlyAfterInstant()
        {
            BeatClock clock = OfficialClock();

            Assert.That(clock.NextBeatTime(0.0), Is.EqualTo(Period).Within(1e-9));
            Assert.That(clock.NextBeatTime(Period * 2.5), Is.EqualTo(Period * 3).Within(1e-9));
            Assert.That(clock.NextBeatTime(Period * 3), Is.EqualTo(Period * 4).Within(1e-9));
        }

        [Test]
        public void HitWindow_IncludesEdgesAndExcludesOutside()
        {
            BeatClock clock = OfficialClock();
            double target = clock.TimeOfBeat(8);
            const double window = BeatGrid.DefaultHitWindowSeconds;

            Assert.That(clock.IsWithinHitWindow(target, 8, window), Is.True);
            Assert.That(clock.IsWithinHitWindow(target - 0.199, 8, window), Is.True);
            Assert.That(clock.IsWithinHitWindow(target + 0.199, 8, window), Is.True);
            Assert.That(clock.IsWithinHitWindow(target - window, 8, window), Is.True);
            Assert.That(clock.IsWithinHitWindow(target + window, 8, window), Is.True);
            Assert.That(clock.IsWithinHitWindow(target - 0.201, 8, window), Is.False);
            Assert.That(clock.IsWithinHitWindow(target + 0.250, 8, window), Is.False);
            Assert.That(clock.IsWithinHitWindow(target + Period * 0.5, 8, window), Is.False);
        }

        [Test]
        public void HitWindow_EasyIsMoreForgivingThanNormal()
        {
            BeatClock clock = OfficialClock();
            double late = clock.TimeOfBeat(4) + 0.250;

            Assert.That(clock.IsWithinHitWindow(late, 4, TheatreDifficulty.Normal), Is.False);
            Assert.That(clock.IsWithinHitWindow(late, 4, TheatreDifficulty.Easy), Is.True);
        }

        [Test]
        public void AnchorOffset_ShiftsWholeGrid()
        {
            var clock = new BeatClock(new BeatGrid(Period, BeatGrid.OfficialBeatsPerBar, 0.0).WithAnchor(2.5));

            Assert.That(clock.BeatIndexAt(2.5), Is.EqualTo(0));
            Assert.That(clock.BeatIndexAt(2.5 - 0.0001), Is.EqualTo(-1));
            Assert.That(clock.TimeOfBeat(0), Is.EqualTo(2.5).Within(Tolerance));
            Assert.That(clock.TimeOfBeat(4), Is.EqualTo(2.5 + Period * 4).Within(1e-9));
            Assert.That(clock.IsWithinHitWindow(2.5 + Period * 4 + 0.1, 4, BeatGrid.DefaultHitWindowSeconds), Is.True);
        }

        [Test]
        public void SignedOffsetFromNearestBeat_HasSignAndMagnitude()
        {
            BeatClock clock = OfficialClock();

            Assert.That(clock.SignedOffsetFromNearestBeat(Period * 2 + 0.1), Is.EqualTo(0.1).Within(1e-9));
            Assert.That(clock.SignedOffsetFromNearestBeat(Period * 3 - 0.1), Is.EqualTo(-0.1).Within(1e-9));
            Assert.That(clock.IsWithinHitWindowOfNearestBeat(Period * 5 + 0.19, 0.2), Is.True);
            Assert.That(clock.IsWithinHitWindowOfNearestBeat(Period * 5 + 0.21, 0.2), Is.False);
        }
    }
}
