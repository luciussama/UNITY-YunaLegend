using NUnit.Framework;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Tests
{
    public sealed class PlaygroundSpeedFeetTests
    {
        [Test]
        public void GraphicAccentRequiresGroundedFastTraversalAndLeavesOrdinaryRunningAlone()
        {
            Assert.That(PlaygroundSpeedFeet.Weight(10f, true, true, false), Is.Zero);
            Assert.That(PlaygroundSpeedFeet.Weight(21f, true, true, false), Is.EqualTo(1f));
            Assert.That(PlaygroundSpeedFeet.Weight(-21f, true, true, false), Is.EqualTo(1f));
            Assert.That(PlaygroundSpeedFeet.Weight(15.5f, true, true, false), Is.EqualTo(0.5f).Within(0.00001f));
            Assert.That(PlaygroundSpeedFeet.Weight(50f, false, true, false), Is.Zero);
            Assert.That(PlaygroundSpeedFeet.Weight(50f, true, false, false), Is.Zero);
            Assert.That(PlaygroundSpeedFeet.Weight(50f, true, true, true), Is.Zero);
        }

        [Test]
        public void StrokeFollowsDistanceAndMirrorsWithoutExtendingBelowTheFloor()
        {
            Assert.That(PlaygroundSpeedFeet.Phase(0f), Is.Zero);
            Assert.That(PlaygroundSpeedFeet.Phase(-1.3f), Is.EqualTo(0.75f).Within(0.00001f));
            Assert.That(PlaygroundSpeedFeet.Phase(2f + PlaygroundSpeedFeet.DistancePerCycle),
                Is.EqualTo(PlaygroundSpeedFeet.Phase(2f)).Within(0.00001f));
            for (int i = 0; i <= 100; i++)
            {
                float phase = i / 100f;
                var forward = PlaygroundSpeedFeet.Sample(phase, 1);
                var backward = PlaygroundSpeedFeet.Sample(phase, -1);
                Assert.That(backward.X, Is.EqualTo(-forward.X).Within(0.00001f));
                Assert.That(backward.Y, Is.EqualTo(forward.Y).Within(0.00001f));
                Assert.That(forward.Y, Is.InRange(0.04f - 0.00001f, 0.32f + 0.00001f));
                Assert.That(forward.X, Is.InRange(-0.351f, 0.351f));
            }
        }
    }
}
