using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.Illustrated25D.Environment;

namespace YunaLegend.Illustrated25D.Tests
{
    public sealed class StageFlowStateMachineTests
    {
        [Test]
        public void Opening_AutoAdvances_ThroughTimers_UntilPreJumpCue()
        {
            var sm = new StageFlowStateMachine();
            var transitions = new List<StageFlowStateMachine.FlowPhase>();
            sm.OnPhaseChanged += transitions.Add;

            Assert.AreEqual(StageFlowStateMachine.FlowPhase.OpeningNandaWake1, sm.Phase);
            Assert.IsTrue(sm.ShowIdlePose);

            sm.ConfigureNarrativeContent((phase, beat) => "Uma fala completa para ler.");
            sm.Tick(10f, confirmPressed: false, jumpOrStartPressed: false);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.OpeningPoeticIntro, sm.Phase);
            sm.Tick(10f, confirmPressed: false, jumpOrStartPressed: false);
            Assert.AreEqual(1, sm.DialogueBeat);
            sm.Tick(10f, confirmPressed: false, jumpOrStartPressed: false);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.OpeningNandaWake2, sm.Phase);
            sm.Tick(10f, confirmPressed: false, jumpOrStartPressed: false);
            sm.Tick(10f, confirmPressed: false, jumpOrStartPressed: false);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.PreJumpCue, sm.Phase);

            // PreJumpCue waits indefinitely until player presses jump/start
            sm.Tick(10f, confirmPressed: false, jumpOrStartPressed: false);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.PreJumpCue, sm.Phase);

            sm.Tick(0.016f, confirmPressed: false, jumpOrStartPressed: true);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.Stage1Gameplay, sm.Phase);
            Assert.IsFalse(sm.ShowIdlePose);

            CollectionAssert.AreEqual(
                new[]
                {
                    StageFlowStateMachine.FlowPhase.OpeningPoeticIntro,
                    StageFlowStateMachine.FlowPhase.OpeningNandaWake2,
                    StageFlowStateMachine.FlowPhase.PreJumpCue,
                    StageFlowStateMachine.FlowPhase.Stage1Gameplay
                },
                transitions);
        }

        [Test]
        public void CastleCutscene_OnlyTriggersOnce_InStage1_AndSetsStage2Checkpoint()
        {
            var sm = new StageFlowStateMachine();
            sm.AdvanceStep();
            sm.AdvanceStep();
            sm.AdvanceStep();
            sm.AdvanceStep(); // -> Stage1Gameplay

            Assert.IsTrue(sm.TryTriggerCastleCutscene());
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.CastleCutsceneStep0, sm.Phase);
            Assert.IsTrue(sm.ShowIdlePose);
            Assert.IsFalse(sm.TryTriggerCastleCutscene());

            sm.Tick(0.25f, confirmPressed: true, jumpOrStartPressed: false);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.CastleCutsceneStep1, sm.Phase);
            Assert.IsFalse(sm.Stage2CheckpointReached);

            sm.Tick(0.25f, confirmPressed: true, jumpOrStartPressed: false);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.Stage2Gameplay, sm.Phase);
            Assert.IsTrue(sm.Stage2CheckpointReached);
            Assert.IsFalse(sm.ShowIdlePose);
        }

        [Test]
        public void Stage2CheckpointRespawn_AndCompletion_WorkDeterministically()
        {
            var sm = new StageFlowStateMachine();
            sm.RespawnAtStage2Checkpoint();
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.Stage2Gameplay, sm.Phase);
            Assert.IsTrue(sm.Stage2CheckpointReached);

            Assert.IsTrue(sm.TryCompleteStage2());
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.Stage2Completed, sm.Phase);
            Assert.IsTrue(sm.ShowIdlePose);
            Assert.IsFalse(sm.TryCompleteStage2());

            sm.Reset();
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.OpeningNandaWake1, sm.Phase);
            Assert.IsFalse(sm.Stage2CheckpointReached);
            Assert.IsFalse(sm.Stage3CheckpointReached);
            Assert.IsFalse(sm.CastleCutsceneTriggered);
            Assert.IsFalse(sm.FalseDoorTriggered);
        }

        [Test]
        public void FalseDoorPlotTwist_TransitionsToStage3_AndTruePortalVictory()
        {
            var sm = new StageFlowStateMachine();
            sm.RespawnAtStage2Checkpoint();

            Assert.IsTrue(sm.TryTriggerFalseDoorFall());
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.FalseDoorFalling, sm.Phase);
            Assert.IsFalse(sm.TryTriggerFalseDoorFall());

            Assert.IsTrue(sm.NotifyCinematicFallLanded());
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.FalseDoorCutsceneStep0, sm.Phase);
            Assert.IsTrue(sm.ShowIdlePose);

            sm.Tick(0.25f, confirmPressed: true, jumpOrStartPressed: false);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.FalseDoorCutsceneStep1, sm.Phase);
            Assert.IsFalse(sm.Stage3CheckpointReached);

            sm.Tick(0.25f, confirmPressed: true, jumpOrStartPressed: false);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.Stage3Gameplay, sm.Phase);
            Assert.IsTrue(sm.Stage3CheckpointReached);
            Assert.IsFalse(sm.ShowIdlePose);

            Assert.IsTrue(sm.TryCompleteTruePortal());
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.TruePortalVictory, sm.Phase);
            Assert.IsTrue(sm.ShowIdlePose);
            Assert.IsFalse(sm.TryCompleteTruePortal());
        }

        [Test]
        public void Stage3CheckpointRespawn_WorksDeterministically()
        {
            var sm = new StageFlowStateMachine();
            sm.RespawnAtStage3Checkpoint();
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.Stage3Gameplay, sm.Phase);
            Assert.IsTrue(sm.Stage2CheckpointReached);
            Assert.IsTrue(sm.Stage3CheckpointReached);
            Assert.IsFalse(sm.ShowIdlePose);
        }

        [Test]
        public void ColdResume_RebuildsReachedMilestonesAndAllowsTheRemainingRoute()
        {
            var restored = new StageFlowStateMachine();
            restored.RespawnAtStage2Checkpoint();
            Assert.AreEqual(StageFlowStateMachine.CastleCheckpoint, restored.CurrentCheckpoint);
            Assert.IsTrue(restored.CastleCutsceneTriggered);
            Assert.IsTrue(restored.TryTriggerFalseDoorFall());

            restored = new StageFlowStateMachine();
            restored.RespawnAtStage3Checkpoint();
            Assert.AreEqual(StageFlowStateMachine.FalseDoorCheckpoint, restored.CurrentCheckpoint);
            Assert.IsTrue(restored.CastleCutsceneTriggered);
            Assert.IsTrue(restored.FalseDoorTriggered);
            Assert.IsTrue(restored.TryCompleteTruePortal());
        }

        [Test]
        public void Stage1CheckpointRespawn_ResumesGameplayWithoutAnotherStartCommand()
        {
            var sm = new StageFlowStateMachine();
            sm.RespawnAtStage1Checkpoint();

            Assert.AreEqual(StageFlowStateMachine.FlowPhase.Stage1Gameplay, sm.Phase);
            Assert.IsFalse(sm.Stage2CheckpointReached);
            Assert.IsFalse(sm.Stage3CheckpointReached);
            Assert.IsFalse(sm.CastleCutsceneTriggered);
            Assert.IsFalse(sm.FalseDoorTriggered);
            Assert.IsFalse(sm.ShowIdlePose);

            sm.Tick(0.5f, confirmPressed: false, jumpOrStartPressed: false);
            Assert.AreEqual(StageFlowStateMachine.FlowPhase.Stage1Gameplay, sm.Phase);
            Assert.IsFalse(sm.ShowIdlePose);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void RepeatedStage1Respawn_KeepsMovingRigInRun(int hz)
        {
            var sm = new StageFlowStateMachine();
            for (int retry = 0; retry < 3; retry++)
            {
                sm.RespawnAtStage1Checkpoint();
                for (int frame = 0; frame < hz; frame++)
                {
                    sm.Tick(1f / hz, confirmPressed: false, jumpOrStartPressed: false);
                    var input = new DarkRoomYunaRigInput(
                        isGrounded: true, autoRunActive: true, showIdle: sm.ShowIdlePose,
                        isDead: false, isStumbling: false, stumbleDelayRemaining: 0f,
                        stumblePoseAmount: 0f, isCinematicFalling: false,
                        velocityX: 5.2f, velocityY: -2f, runDirection: 1f,
                        gaitPhase: frame / (float)hz);

                    Assert.AreEqual(DarkRoomYunaMotionKind.Run, DarkRoomYunaRigState.Evaluate(input).Motion);
                }
            }
        }
    }
}
