using NUnit.Framework;
using YunaLegend.Arena.Core;

namespace YunaLegend.Arena.Tests
{
    public sealed class ArenaMobileCameraFramingTests
    {
        [TestCase(390f / 844f, true)]
        [TestCase(844f / 390f, true)]
        [TestCase(16f / 9f, false)]
        public void CloseShotStaysTightToCombatants(float aspect, bool isMobile)
        {
            var frame = ArenaMobileCameraFraming.Evaluate(-0.8f, 0f, 0.8f, 0f, aspect, false, 1.40f, 2.50f, isMobile);
            Assert.That(frame.WorldWidth, Is.LessThan(aspect < 1f ? 4.5f : 8.0f));
            Assert.That(frame.Distance, Is.LessThan(aspect < 1f ? 12.0f : 6.2f));
        }

        [TestCase(390f / 844f, true)]
        [TestCase(844f / 390f, true)]
        [TestCase(16f / 9f, false)]
        public void PullsBackContinuouslyAsOpponentsSeparate(float aspect, bool isMobile)
        {
            float previousWidth = 0f;
            for (int i = 0; i <= 1280; i++)
            {
                float separation = i * 0.01f;
                var frame = ArenaMobileCameraFraming.Evaluate(
                    -separation * 0.5f, 0f, separation * 0.5f, 0f,
                    aspect, false, 1.40f, 2.50f, isMobile);
                Assert.That(frame.WorldWidth, Is.GreaterThanOrEqualTo(previousWidth - 0.0001f));
                if (i > 0)
                {
                    Assert.That(frame.WorldWidth - previousWidth, Is.LessThan(0.025f));
                }

                previousWidth = frame.WorldWidth;
            }

            var nearFrame = ArenaMobileCameraFraming.Evaluate(-0.8f, 0f, 0.8f, 0f, aspect, false, 1.40f, 2.50f, isMobile);
            var farFrame = ArenaMobileCameraFraming.Evaluate(-5.8f, 0f, 5.8f, 0f, aspect, false, 1.40f, 2.50f, isMobile);
            Assert.That(farFrame.Distance, Is.GreaterThan(nearFrame.Distance * 1.6f));
        }

        [TestCase(390f / 844f, true)]
        [TestCase(844f / 390f, true)]
        [TestCase(16f / 9f, false)]
        public void KeepsBothCombatantsInsideFrameEvenNearArenaEdge(float aspect, bool isMobile)
        {
            const float playerHalfW = 0.65f;
            const float trainWidth = 3.40f;
            float trainHalfW = trainWidth * 0.54f;

            for (float player = -6.4f; player <= 6.4f; player += 0.4f)
            {
                for (float enemy = -6.4f; enemy <= 6.4f; enemy += 0.4f)
                {
                    var frame = ArenaMobileCameraFraming.Evaluate(
                        player, 0f, enemy, 0f, aspect, false, trainWidth, 2.25f, isMobile);
                    Assert.That(System.Math.Abs(player - frame.CenterX) + playerHalfW, Is.LessThanOrEqualTo(frame.WorldWidth * 0.5f + 0.001f));
                    Assert.That(System.Math.Abs(enemy - frame.CenterX) + trainHalfW, Is.LessThanOrEqualTo(frame.WorldWidth * 0.5f + 0.001f));
                }
            }
        }

        [Test]
        public void PortraitAdaptsToEnemyWidthTrainVsRobot()
        {
            var trainFrame = ArenaMobileCameraFraming.Evaluate(-1f, 0f, 1f, 0f, 390f / 844f, false, 3.40f, 2.25f, true);
            var robotFrame = ArenaMobileCameraFraming.Evaluate(-1f, 0f, 1f, 0f, 390f / 844f, false, 1.40f, 2.50f, true);

            Assert.That(trainFrame.CenterX, Is.GreaterThan(0f));
            Assert.That(trainFrame.WorldWidth * 0.5f - (1f - trainFrame.CenterX), Is.GreaterThanOrEqualTo(1.83f));
            Assert.That(robotFrame.WorldWidth, Is.LessThan(trainFrame.WorldWidth));
            Assert.That(robotFrame.WorldWidth, Is.LessThan(4.3f));
        }

        [Test]
        public void LandscapeCloseShotZoomsCloserThanFormerMobileFloor()
        {
            var frame = ArenaMobileCameraFraming.Evaluate(-1f, 0f, 1f, 0f, 844f / 390f, false, 1.40f, 2.50f, true);
            Assert.That(frame.WorldWidth, Is.LessThan(8.2f));
            Assert.That(frame.Distance, Is.LessThan(6.2f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void ExponentialSmoothingHasSameOneSecondResponse(int hz)
        {
            float smoothed = 0f;
            for (int i = 0; i < hz; i++)
            {
                smoothed += (1f - smoothed) * ArenaMobileCameraFraming.SmoothingFactor(1f / hz, 5.8f);
            }
            Assert.That(smoothed, Is.EqualTo(1f - (float)System.Math.Exp(-5.8f)).Within(0.00001f));
        }
    }
}
