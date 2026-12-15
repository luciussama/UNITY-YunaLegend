using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldThornContactTests
    {
        private static DreamWorldThornPairSpec Thorn => new DreamWorldThornPairSpec(
            "contact-test", 0f, 200f, 400f, 1400f, 1400f, 26f, 28f);

        [Test]
        public void SideTangencyCountsWithoutRequiringBodyCenterToEnterBranch()
        {
            float x = Thorn.UpperHalfThickness + DreamWorldConfig.YunaHalfWidth;
            Assert.That(DreamWorldThornContact.Touches(Thorn, x, 60f, x, 60f), Is.True);
            Assert.That(DreamWorldThornContact.Touches(Thorn, x + 0.01f, 60f, x + 0.01f, 60f), Is.False);
        }

        [Test]
        public void HeadAndFeetTangencyCountButClearanceDoesNot()
        {
            Assert.That(DreamWorldThornContact.Touches(Thorn, 0f, 120f, 0f, 120f), Is.True);
            Assert.That(DreamWorldThornContact.Touches(Thorn, 0f, 120.01f, 0f, 120.01f), Is.False);
            Assert.That(DreamWorldThornContact.Touches(Thorn, 0f, 400f, 0f, 400f), Is.True);
            Assert.That(DreamWorldThornContact.Touches(Thorn, 0f, 399.99f, 0f, 399.99f), Is.False);
        }

        [Test]
        public void CompleteCrossingBetweenFramesStillHits()
        {
            Assert.That(DreamWorldThornContact.Touches(Thorn, -200f, 60f, 200f, 60f), Is.True);
            Assert.That(DreamWorldThornContact.Touches(Thorn, 200f, 60f, -200f, 60f), Is.True);
        }

        [Test]
        public void DiagonalPassBesideCornerDoesNotFillTheWholeTravelBoundingBox()
        {
            Assert.That(DreamWorldThornContact.Touches(Thorn, -200f, 0f, 0f, 300f), Is.False);
        }

        [Test]
        public void SafeGapRemainsSafeDuringHorizontalTravel()
        {
            Assert.That(DreamWorldThornContact.Touches(Thorn, -200f, 240f, 200f, 240f), Is.False);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void SamePathHasContactAtEverySimulationRate(int hz)
        {
            float x = -120f;
            bool contact = false;
            while (x < 120f)
            {
                float next = x + 720f / hz;
                contact |= DreamWorldThornContact.Touches(Thorn, x, 60f, next, 60f);
                x = next;
            }
            Assert.That(contact, Is.True);
        }

        [Test]
        public void SeparateMeasuredLeafEnvelopeDoesNotEnlargeTheBodyBelowTheLeaf()
        {
            Assert.That(DreamWorldThornContact.Touches(Thorn, 0f, 150f, 0f, 150f), Is.False);
            Assert.That(DreamWorldThornContact.Touches(Thorn, 0f, 150f, 0f, 150f,
                40f, -150f, -130f), Is.True);
            Assert.That(DreamWorldThornContact.Touches(Thorn, 65f, 60f, 65f, 60f), Is.False);
        }
    }
}
