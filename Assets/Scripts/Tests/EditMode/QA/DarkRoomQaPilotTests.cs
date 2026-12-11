using NUnit.Framework;
using YunaLegend.Qa.Core;

namespace YunaLegend.Qa.Tests
{
    public sealed class DarkRoomQaPilotTests
    {
        [TestCase(false, 2f, true, false)]
        [TestCase(true, 0.99f, true, false)]
        [TestCase(true, 2f, false, false)]
        [TestCase(true, 1f, true, true)]
        public void FlowAdvanceRequiresWaitingInputReadyPresentationAndMinimumAge(
            bool awaitingInput, float phaseAge, bool presentationReady, bool expected)
        {
            Assert.That(DarkRoomQaPilot.ShouldAdvanceFlow(awaitingInput, phaseAge, presentationReady), Is.EqualTo(expected));
        }

        [Test]
        public void ShouldJump_WhenApproachingForwardSupportEdge_ReturnsTrue()
        {
            bool jump = DarkRoomQaPilot.ShouldJump(
                playerX: 4.75f,
                runDirection: 1f,
                runSpeed: 5.2f,
                isGrounded: true,
                hasCurrentSupportEdge: true,
                currentSupportForwardEdgeX: 5.0f,
                hasNextPlatform: true,
                nextPlatformNearEdgeX: 7.2f);

            Assert.IsTrue(jump);
        }

        [Test]
        public void ShouldJump_WhenAirborne_ReturnsFalse()
        {
            bool jump = DarkRoomQaPilot.ShouldJump(
                playerX: 4.85f,
                runDirection: 1f,
                runSpeed: 5.2f,
                isGrounded: false,
                hasCurrentSupportEdge: true,
                currentSupportForwardEdgeX: 5.0f,
                hasNextPlatform: true,
                nextPlatformNearEdgeX: 7.2f);

            Assert.IsFalse(jump);
        }

        [Test]
        public void ShouldJump_OnReturnDirectionNearEdge_ReturnsTrue()
        {
            bool jump = DarkRoomQaPilot.ShouldJump(
                playerX: 10.2f,
                runDirection: -1f,
                runSpeed: 5.2f,
                isGrounded: true,
                hasCurrentSupportEdge: true,
                currentSupportForwardEdgeX: 10.0f,
                hasNextPlatform: true,
                nextPlatformNearEdgeX: 7.5f);

            Assert.IsTrue(jump);
        }
    }
}
