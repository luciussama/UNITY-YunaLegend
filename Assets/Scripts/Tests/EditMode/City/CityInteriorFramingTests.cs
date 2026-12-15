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

        [Test]
        public void DesktopViewportStaysAtExactWideCompositionWithoutPushIn()
        {
            CityInteriorCameraTransform cam = CityInteriorFraming.EvaluateMobileCamera(
                1280f, 720f, focusNormX: 0.2f, focusNormY: 0.25f, sceneElapsedSeconds: 10f, isMobileViewport: false);

            Assert.AreEqual(1f, cam.Scale, 0.0001f);
            Assert.AreEqual(1f, cam.ZoomFactor, 0.0001f);
            Assert.AreEqual(0f, cam.OffsetX, 0.0001f);
            Assert.AreEqual(0f, cam.OffsetY, 0.0001f);
        }

        [Test]
        public void MobilePortrait_StartsWideThenPushesInOnYunaWithClampedPan()
        {
            float baseScale = CityInteriorFraming.EvaluateScale(390f, 844f);

            // Establishing wide shot before push-in starts
            CityInteriorCameraTransform wide = CityInteriorFraming.EvaluateMobileCamera(
                390f, 844f, focusNormX: 0.25f, focusNormY: 0.2f, sceneElapsedSeconds: 0.4f, isMobileViewport: true);
            Assert.AreEqual(baseScale, wide.Scale, 0.0001f);
            Assert.AreEqual(1f, wide.ZoomFactor, 0.0001f);
            Assert.AreEqual(0f, wide.OffsetX, 0.0001f);

            // Dialogue advance is held on mobile while push-in is in progress, never on desktop
            Assert.IsTrue(CityInteriorFraming.ShouldHoldDialogueForPushIn(0.4f, isMobileViewport: true));
            Assert.IsTrue(CityInteriorFraming.ShouldHoldDialogueForPushIn(1.2f, isMobileViewport: true));
            Assert.IsFalse(CityInteriorFraming.ShouldHoldDialogueForPushIn(1.7f, isMobileViewport: true));
            Assert.IsFalse(CityInteriorFraming.ShouldHoldDialogueForPushIn(0.4f, isMobileViewport: false));

            // After push-in completes, Yuna is enlarged uniformly and panned toward her side without exposing empty edges
            CityInteriorCameraTransform closeLeft = CityInteriorFraming.EvaluateMobileCamera(
                390f, 844f, focusNormX: 0.15f, focusNormY: 0.2f, sceneElapsedSeconds: 4.0f, isMobileViewport: true);
            CityInteriorCameraTransform closeRight = CityInteriorFraming.EvaluateMobileCamera(
                390f, 844f, focusNormX: 0.85f, focusNormY: 0.2f, sceneElapsedSeconds: 4.0f, isMobileViewport: true);

            Assert.AreEqual(CityInteriorFraming.PortraitTargetZoom, closeLeft.ZoomFactor, 0.001f);
            Assert.Greater(closeLeft.OffsetX, 0f, "Focusing left side of room must shift art right.");
            Assert.Less(closeRight.OffsetX, 0f, "Focusing right side of room must shift art left.");

            float maxPanX = (CityInteriorFraming.ReferenceWidth * closeLeft.Scale - 390f) * 0.5f;
            Assert.LessOrEqual(System.Math.Abs(closeLeft.OffsetX), maxPanX + 0.001f);
            Assert.LessOrEqual(System.Math.Abs(closeRight.OffsetX), maxPanX + 0.001f);
        }
    }
}
