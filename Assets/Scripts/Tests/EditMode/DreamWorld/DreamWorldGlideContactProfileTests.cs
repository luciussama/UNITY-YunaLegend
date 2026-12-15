using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldGlideContactProfileTests
    {
        private static DreamWorldThornPairSpec Thorn => new DreamWorldThornPairSpec(
            "rig-contact", 0f, 200f, 400f, 1400f, 1400f, 26f, 28f);

        [Test]
        public void MeasuredHeadHitsWhereTheOldBodyEnvelopeMissed()
        {
            Assert.That(DreamWorldThornContact.Touches(Thorn, 0f, 130f, 0f, 130f), Is.False);
            Assert.That(DreamWorldGlideContactProfile.Touches(Thorn, 0f, 130f, 0f, 0f, 130f, 0f), Is.True);
        }

        [Test]
        public void MeasuredHairContactIsNotLostAtTheSideOfTheHead()
        {
            Assert.That(DreamWorldThornContact.Touches(Thorn, 70f, 100f, 70f, 100f), Is.False);
            Assert.That(DreamWorldGlideContactProfile.Touches(Thorn, 70f, 100f, 0f, 70f, 100f, 0f), Is.True);
        }

        [Test]
        public void EmptyLowerCornerIsNotFilledByTheHairWidth()
        {
            Assert.That(DreamWorldGlideContactProfile.Touches(Thorn, 70f, 400f, 0f, 70f, 400f, 0f), Is.False);
        }

        [Test]
        public void FullRigFitsInTheAuthoredGapAtItsMeasuredCenter()
        {
            float feetY = 200f + DreamWorldGlideContactProfile.CenterOffset;
            Assert.That(DreamWorldGlideContactProfile.Touches(Thorn, -200f, feetY, 0f,
                200f, feetY, 0f), Is.False);
            Assert.That(DreamWorldGlideContactProfile.Height, Is.GreaterThan(140f));
            Assert.That(DreamWorldGlideContactProfile.RigScale, Is.EqualTo(1.48f));
        }

        [TestCase(30, -0.18f)]
        [TestCase(60, -0.18f)]
        [TestCase(120, -0.18f)]
        [TestCase(30, 0f)]
        [TestCase(60, 0f)]
        [TestCase(120, 0f)]
        [TestCase(30, 0.18f)]
        [TestCase(60, 0.18f)]
        [TestCase(120, 0.18f)]
        public void SweptHeadContactPersistsAcrossRatesAndTilt(int hz, float pitch)
        {
            float x = -200f;
            bool hit = false;
            while (x < 200f)
            {
                float next = x + 720f / hz;
                hit |= DreamWorldGlideContactProfile.Touches(Thorn, x, 130f, pitch,
                    next, 130f, pitch);
                x = next;
            }
            Assert.That(hit, Is.True);
        }

        [Test]
        public void LargeRotationAndTravelStillSweepTheInterveningPose()
        {
            Assert.That(DreamWorldGlideContactProfile.Touches(Thorn,
                -200f, 100f, -0.18f, 200f, 100f, 0.18f), Is.True);
        }

        [Test]
        public void DistantThornExitsBeforeTheDetailedProfile()
        {
            Assert.That(DreamWorldGlideContactProfile.Touches(Thorn,
                500f, 100f, -0.18f, 550f, 100f, 0.18f), Is.False);
        }
    }
}
