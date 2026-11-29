using NUnit.Framework;
using YunaLegend.Illustrated25D;

namespace YunaLegend.Illustrated25D.Tests
{
    public sealed class DarkRoomYunaRigStateTests
    {
        [Test]
        public void ClassifyMotion_IdleWhenShowIdleOrStopped()
        {
            var stopped = new DarkRoomYunaRigInput(
                isGrounded: true, autoRunActive: false, showIdle: false, isDead: false,
                isStumbling: false, stumbleDelayRemaining: 0f, stumblePoseAmount: 0f,
                isCinematicFalling: false, velocityX: 0f, velocityY: 0f, runDirection: 1f, gaitPhase: 0f);
            Assert.AreEqual(DarkRoomYunaMotionKind.Idle, DarkRoomYunaRigState.ClassifyMotion(stopped));

            var forcedIdle = new DarkRoomYunaRigInput(
                isGrounded: true, autoRunActive: true, showIdle: true, isDead: false,
                isStumbling: false, stumbleDelayRemaining: 0f, stumblePoseAmount: 0f,
                isCinematicFalling: false, velocityX: 5.2f, velocityY: 0f, runDirection: 1f, gaitPhase: 0.25f);
            Assert.AreEqual(DarkRoomYunaMotionKind.Idle, DarkRoomYunaRigState.ClassifyMotion(forcedIdle));
        }

        [Test]
        public void ClassifyMotion_RunWhenGroundedAndAutoRunning()
        {
            var running = new DarkRoomYunaRigInput(
                isGrounded: true, autoRunActive: true, showIdle: false, isDead: false,
                isStumbling: false, stumbleDelayRemaining: 0f, stumblePoseAmount: 0f,
                isCinematicFalling: false, velocityX: 5.2f, velocityY: 0f, runDirection: 1f, gaitPhase: 0.4f);

            DarkRoomYunaRigCommand cmd = DarkRoomYunaRigState.Evaluate(running);
            Assert.AreEqual(DarkRoomYunaMotionKind.Run, cmd.Motion);
            Assert.AreEqual(DarkRoomYunaExpressionKind.Neutral, cmd.Expression);
            Assert.IsFalse(cmd.FreezePose);
            Assert.IsTrue(cmd.OnGround);
            Assert.AreEqual(1, cmd.Facing);
            Assert.That(cmd.HorizontalSpeedPx, Is.GreaterThan(200f));
            Assert.That(cmd.StridePhase, Is.EqualTo(0.4f).Within(1e-4f));
        }

        [Test]
        public void ClassifyMotion_JumpRiseApexAndFallConvertVerticalSign()
        {
            var rise = new DarkRoomYunaRigInput(
                isGrounded: false, autoRunActive: true, showIdle: false, isDead: false,
                isStumbling: false, stumbleDelayRemaining: 0f, stumblePoseAmount: 0f,
                isCinematicFalling: false, velocityX: 5.2f, velocityY: 9.5f, runDirection: 1f, gaitPhase: 0.1f);
            DarkRoomYunaRigCommand riseCmd = DarkRoomYunaRigState.Evaluate(rise);
            Assert.AreEqual(DarkRoomYunaMotionKind.JumpRise, riseCmd.Motion);
            Assert.IsFalse(riseCmd.OnGround);
            Assert.That(riseCmd.VerticalVelocityPx, Is.LessThan(-300f));

            var apex = new DarkRoomYunaRigInput(
                isGrounded: false, autoRunActive: true, showIdle: false, isDead: false,
                isStumbling: false, stumbleDelayRemaining: 0f, stumblePoseAmount: 0f,
                isCinematicFalling: false, velocityX: 5.2f, velocityY: 0.5f, runDirection: 1f, gaitPhase: 0.1f);
            Assert.AreEqual(DarkRoomYunaMotionKind.JumpApex, DarkRoomYunaRigState.ClassifyMotion(apex));

            var fall = new DarkRoomYunaRigInput(
                isGrounded: false, autoRunActive: true, showIdle: false, isDead: false,
                isStumbling: false, stumbleDelayRemaining: 0f, stumblePoseAmount: 0f,
                isCinematicFalling: false, velocityX: 5.2f, velocityY: -7.5f, runDirection: -1f, gaitPhase: 0.1f);
            DarkRoomYunaRigCommand fallCmd = DarkRoomYunaRigState.Evaluate(fall);
            Assert.AreEqual(DarkRoomYunaMotionKind.Fall, fallCmd.Motion);
            Assert.AreEqual(-1, fallCmd.Facing);
            Assert.That(fallCmd.VerticalVelocityPx, Is.GreaterThan(250f));
        }

        [Test]
        public void Evaluate_StumblePreserves80msLocalFreezeThenScaredRecovery()
        {
            var frozen = new DarkRoomYunaRigInput(
                isGrounded: true, autoRunActive: true, showIdle: false, isDead: false,
                isStumbling: true, stumbleDelayRemaining: 0.08f, stumblePoseAmount: 0f,
                isCinematicFalling: false, velocityX: 0f, velocityY: 0f, runDirection: 1f, gaitPhase: 0.3f);
            DarkRoomYunaRigCommand frozenCmd = DarkRoomYunaRigState.Evaluate(frozen);
            Assert.IsTrue(frozenCmd.FreezePose);

            var recovering = new DarkRoomYunaRigInput(
                isGrounded: true, autoRunActive: true, showIdle: false, isDead: false,
                isStumbling: true, stumbleDelayRemaining: 0f, stumblePoseAmount: 0.85f,
                isCinematicFalling: false, velocityX: 5.2f, velocityY: 0f, runDirection: 1f, gaitPhase: 0.6f);
            DarkRoomYunaRigCommand recCmd = DarkRoomYunaRigState.Evaluate(recovering);
            Assert.IsFalse(recCmd.FreezePose);
            Assert.AreEqual(DarkRoomYunaMotionKind.Stumble, recCmd.Motion);
            Assert.AreEqual(DarkRoomYunaExpressionKind.Scared, recCmd.Expression);
            Assert.That(recCmd.ExtraTiltDeg, Is.LessThan(0f));
            Assert.That(recCmd.ExtraBounceY, Is.LessThan(0f));
        }

        [Test]
        public void Evaluate_DeadAlwaysOverridesToPanicAndNoFreeze()
        {
            var dead = new DarkRoomYunaRigInput(
                isGrounded: false, autoRunActive: false, showIdle: true, isDead: true,
                isStumbling: true, stumbleDelayRemaining: 0.05f, stumblePoseAmount: 1f,
                isCinematicFalling: false, velocityX: 0f, velocityY: -5f, runDirection: 1f, gaitPhase: 0f);
            DarkRoomYunaRigCommand cmd = DarkRoomYunaRigState.Evaluate(dead);
            Assert.AreEqual(DarkRoomYunaMotionKind.Dead, cmd.Motion);
            Assert.AreEqual(DarkRoomYunaExpressionKind.Panic, cmd.Expression);
            Assert.IsFalse(cmd.FreezePose);
        }

        [Test]
        public void Evaluate_WrapsNegativeOrOverflowGaitPhase()
        {
            var input = new DarkRoomYunaRigInput(
                isGrounded: true, autoRunActive: true, showIdle: false, isDead: false,
                isStumbling: false, stumbleDelayRemaining: 0f, stumblePoseAmount: 0f,
                isCinematicFalling: false, velocityX: 5.2f, velocityY: 0f, runDirection: 1f, gaitPhase: -0.25f);
            DarkRoomYunaRigCommand cmd = DarkRoomYunaRigState.Evaluate(input);
            Assert.That(cmd.StridePhase, Is.EqualTo(0.75f).Within(1e-4f));
            Assert.That(DarkRoomYunaRigState.DarkRoomRigWorldScale, Is.EqualTo(1.28f).Within(1e-4f));
        }

        [Test]
        public void ComputeLookAtPlatformHeadTiltDeg_NeverLooksDownAndTracksElevatedPlatform()
        {
            float level = DarkRoomYunaRigState.ComputeLookAtPlatformHeadTiltDeg(3.0f, 0f);
            float elevated = DarkRoomYunaRigState.ComputeLookAtPlatformHeadTiltDeg(2.5f, 1.5f);
            float lower = DarkRoomYunaRigState.ComputeLookAtPlatformHeadTiltDeg(3.0f, -2.0f);

            Assert.GreaterOrEqual(level, 0f, "Yuna must not stare down at the floor during run.");
            Assert.Greater(elevated, level + 8f, "Yuna should lift her gaze toward an elevated next platform.");
            Assert.LessOrEqual(elevated, 22f);
            Assert.GreaterOrEqual(lower, 0f, "Even when next platform is lower, gaze stays level ahead rather than staring at feet.");
        }
    }
}
