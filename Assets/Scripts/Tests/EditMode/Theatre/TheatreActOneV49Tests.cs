using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV49Tests
    {
        [Test]
        public void RunClassificationIsOnlyTheFinalEighteenDestinations()
        {
            for (int i = -10; i <= 120; i++)
            {
                Assert.AreEqual(i >= 90 && i <= 107, TheatreRouteMechanics.IsRunDestination(i));
            }
            Assert.IsFalse(TheatreRouteMechanics.IsRunDestination(int.MinValue));
            Assert.IsFalse(TheatreRouteMechanics.IsRunDestination(int.MaxValue));
        }

        [TestCase(88, "PULAR")]
        [TestCase(89, "ANDAR")]
        [TestCase(106, "ANDAR")]
        [TestCase(107, "PULAR")]
        [TestCase(-1, "PULAR")]
        [TestCase(int.MaxValue, "PULAR")]
        public void ActionLabelDescribesTheNextTraversal(int current, string expected)
        {
            Assert.AreEqual(expected, TheatreRouteMechanics.ActionLabelFor(current));
        }

        [Test]
        public void RunBobHasTwoRaisedStepsAndNeverDipsBelowSupports()
        {
            Assert.AreEqual(0f, TheatreRouteMechanics.RunBob(0f), 0.00001f);
            Assert.AreEqual(0f, TheatreRouteMechanics.RunBob(0.5f), 0.00001f);
            Assert.AreEqual(0f, TheatreRouteMechanics.RunBob(1f), 0.00001f);
            Assert.AreEqual(0.06f, TheatreRouteMechanics.RunBob(0.25f), 0.00001f);
            Assert.AreEqual(0.06f, TheatreRouteMechanics.RunBob(0.75f), 0.00001f);
            for (int i = 0; i <= 1000; i++)
            {
                float bob = TheatreRouteMechanics.RunBob(i / 1000f);
                Assert.GreaterOrEqual(bob, 0f);
                Assert.LessOrEqual(bob, 0.060001f);
            }
        }

        [Test]
        public void ObservationCarriesCompletedRunCountWithoutChangingDefaults()
        {
            var legacy = new TheatreActOneQaObservation(TheatreActOneState.Traversal, 0, 0, 0, false, true);
            Assert.AreEqual(0, legacy.RunTraversalCount);
            var current = new TheatreActOneQaObservation(TheatreActOneState.Traversal, 0, 0, 0, false, true,
                runTraversalCount: 18);
            Assert.AreEqual(18, current.RunTraversalCount);
        }
    }
}
