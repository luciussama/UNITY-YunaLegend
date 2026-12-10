using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    [TestFixture]
    public sealed class CityInteriorFramingTests
    {
        [TestCase(1280f, 720f)]
        [TestCase(1920f, 1080f)]
        [TestCase(844f, 390f)]
        [TestCase(800f, 360f)]
        [TestCase(390f, 844f)]
        [TestCase(360f, 800f)]
        public void CompleteRoomFitsViewportWithoutDistortion(float width, float height)
        {
            float scale = CityInteriorFraming.EvaluateScale(width, height);
            float roomWidth = CityInteriorFraming.ReferenceWidth * scale;
            float roomHeight = CityInteriorFraming.ReferenceHeight * scale;

            Assert.Greater(scale, 0f);
            Assert.LessOrEqual(roomWidth, width + 0.001f);
            Assert.LessOrEqual(roomHeight, height + 0.001f);
            Assert.AreEqual(16f / 9f, roomWidth / roomHeight, 0.0001f);
            Assert.IsTrue(
                System.Math.Abs(roomWidth - width) < 0.001f || System.Math.Abs(roomHeight - height) < 0.001f,
                "Fit must use the available space on at least one axis.");
        }

        [Test]
        public void DesktopReferenceCompositionIsUnchanged()
        {
            Assert.AreEqual(1f, CityInteriorFraming.EvaluateScale(1280f, 720f));
        }

        [TestCase(0f, 720f)]
        [TestCase(1280f, -1f)]
        [TestCase(float.NaN, 720f)]
        [TestCase(1280f, float.PositiveInfinity)]
        public void UnavailableViewportUsesSafeReferenceScale(float width, float height)
        {
            Assert.AreEqual(1f, CityInteriorFraming.EvaluateScale(width, height));
        }
    }
}
