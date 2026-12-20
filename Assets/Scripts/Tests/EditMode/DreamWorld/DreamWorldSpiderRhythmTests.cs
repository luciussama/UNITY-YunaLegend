using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldSpiderRhythmTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void LowOpeningIsBriefAndWithdrawalFollowsAVisibleWarning(int hz)
        {
            int lowFrames = 0;
            int warningFrames = 0;
            for (int frame = 0; frame < hz * DreamWorldSpiderRhythm.CycleSeconds; frame++)
            {
                float time = frame / (float)hz;
                if (DreamWorldSpiderRhythm.StateAt(time) == DreamWorldSpiderState.Low)
                {
                    lowFrames++;
                }
                if (DreamWorldSpiderRhythm.WarningAt(time) > 0f)
                {
                    warningFrames++;
                }
            }
            Assert.That(lowFrames / (float)hz, Is.EqualTo(1.4f).Within(1.01f / hz));
            Assert.That(warningFrames / (float)hz, Is.EqualTo(0.3f).Within(1.01f / hz));
            Assert.That(DreamWorldSpiderRhythm.StateAt(3.9f), Is.EqualTo(DreamWorldSpiderState.High));
            Assert.That(DreamWorldSpiderRhythm.RetractionSeconds, Is.LessThan(DreamWorldSpiderRhythm.DescentSeconds * 0.4f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void EachAdjacentWebHasAnArrivalWindowForTheActualJump(int hz)
        {
            float flight = (260f - DreamWorldConfig.ClimberCaptureHalfWidth) / DreamWorldConfig.ClimbJumpLateral;
            float arrivalY = 445f - DreamWorldConfig.ClimbJumpVertical * flight
                + 0.5f * DreamWorldConfig.Gravity * flight * flight;
            for (int index = 0; index < 5; index++)
            {
                int opportunities = 0;
                for (int frame = 0; frame < hz * DreamWorldSpiderRhythm.CycleSeconds; frame++)
                {
                    float t = frame / (float)hz;
                    float offset = index * DreamWorldSpiderRhythm.RecommendedPhaseStep;
                    float next = offset + DreamWorldSpiderRhythm.RecommendedPhaseStep;
                    bool currentLow = DreamWorldSpiderRhythm.StateAt(t, offset) == DreamWorldSpiderState.Low;
                    bool nextSafe = DreamWorldSpiderRhythm.YAt(t + flight, next) > arrivalY + 120f;
                    if (currentLow && nextSafe)
                    {
                        opportunities++;
                    }
                }
                Assert.That(opportunities / (float)hz, Is.GreaterThanOrEqualTo(0.7f), "No fair arrival margin at web " + index);
            }
        }

        [Test]
        public void PositionAndWarningRepeatAcrossNegativeOffsetsAndCycles()
        {
            foreach (float time in new[] { 0.4f, 1.8f, 3.05f, 3.4f, 8f })
            {
                Assert.That(DreamWorldSpiderRhythm.YAt(time, -4f),
                    Is.EqualTo(DreamWorldSpiderRhythm.YAt(time + 9f, -4f)).Within(0.002f));
                Assert.That(DreamWorldSpiderRhythm.WarningAt(time, -4f),
                    Is.EqualTo(DreamWorldSpiderRhythm.WarningAt(time + 9f, -4f)).Within(0.002f));
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void EasyLowOpeningLasts1Point2SecondsLonger(int hz)
        {
            int lowFrames = 0;
            for (int frame = 0; frame < hz * DreamWorldSpiderRhythm.CycleSecondsFor(true); frame++)
            {
                float time = frame / (float)hz;
                if (DreamWorldSpiderRhythm.StateAt(time, 0f, true) == DreamWorldSpiderState.Low)
                {
                    lowFrames++;
                }
            }
            Assert.That(lowFrames / (float)hz, Is.EqualTo(2.6f).Within(1.01f / hz));
            Assert.That(DreamWorldSpiderRhythm.StateAt(4.3f, 0f, true), Is.EqualTo(DreamWorldSpiderState.Low));
            Assert.That(DreamWorldSpiderRhythm.StateAt(5.1f, 0f, true), Is.EqualTo(DreamWorldSpiderState.High));
            Assert.That(DreamWorldSpiderRhythm.SilkWindowSeconds(true) - DreamWorldSpiderRhythm.SilkWindowSeconds(false),
                Is.EqualTo(1.2f).Within(0.001f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void EasyKeepsAFairArrivalWindowForTheActualJump(int hz)
        {
            float flight = (260f - DreamWorldConfig.ClimberCaptureHalfWidth - DreamWorldConfig.EasyCaptureMargin)
                / DreamWorldConfig.ClimbJumpLateral;
            float arrivalY = 445f - DreamWorldConfig.ClimbJumpVertical * flight
                + 0.5f * DreamWorldConfig.Gravity * flight * flight;
            for (int index = 0; index < 5; index++)
            {
                int opportunities = 0;
                for (int frame = 0; frame < hz * DreamWorldSpiderRhythm.CycleSecondsFor(true); frame++)
                {
                    float t = frame / (float)hz;
                    float offset = index * DreamWorldSpiderRhythm.RecommendedPhaseStep;
                    float next = offset + DreamWorldSpiderRhythm.RecommendedPhaseStep;
                    bool currentLow = DreamWorldSpiderRhythm.StateAt(t, offset, true) == DreamWorldSpiderState.Low;
                    bool nextSafe = DreamWorldSpiderRhythm.YAt(t + flight, next, true) > arrivalY + 120f;
                    if (currentLow && nextSafe)
                    {
                        opportunities++;
                    }
                }
                Assert.That(opportunities / (float)hz, Is.GreaterThanOrEqualTo(0.7f), "No fair Easy arrival margin at web " + index);
            }
        }

        [Test]
        public void NoTeleportAtTheBeginningAndEndOfTheRetraction()
        {
            Assert.That(DreamWorldSpiderRhythm.YAt(3.2f), Is.EqualTo(DreamWorldConfig.SpiderLowY).Within(0.001f));
            Assert.That(DreamWorldSpiderRhythm.YAt(3.85f), Is.EqualTo(DreamWorldConfig.SpiderHighY).Within(0.001f));
            Assert.That(DreamWorldSpiderRhythm.YAt(3.2f + 0.00001f), Is.EqualTo(DreamWorldConfig.SpiderLowY).Within(0.1f));
            Assert.That(DreamWorldSpiderRhythm.YAt(3.85f - 0.00001f), Is.EqualTo(DreamWorldConfig.SpiderHighY).Within(0.1f));
        }
    }
}
