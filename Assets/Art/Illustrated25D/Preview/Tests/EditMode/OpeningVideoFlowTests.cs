using NUnit.Framework;
using YunaLegend.Illustrated25D.Environment;

namespace YunaLegend.Illustrated25D.Tests
{
    public sealed class OpeningVideoFlowTests
    {
        [Test]
        public void VideoWaitsForCompletionAndContinuesAtSecondCall()
        {
            var flow = new StageFlowStateMachine();
            flow.ConfigureOpeningVideo(true);
            flow.ConfigureNarrativeContent((phase, beat) => "text");
            flow.Tick(100f, true, true);
            Assert.That(flow.Phase, Is.EqualTo(StageFlowStateMachine.FlowPhase.OpeningNandaWake1));
            Assert.That(flow.CompleteOpeningVideo(), Is.True);
            Assert.That(flow.Phase, Is.EqualTo(StageFlowStateMachine.FlowPhase.OpeningNandaWake2));
            Assert.That(flow.DialogueBeat, Is.Zero);
            Assert.That(flow.DialogueAge, Is.Zero);
            Assert.That(flow.CompleteOpeningVideo(), Is.False);
        }

        [Test]
        public void VideoPreservesBothRemainingCallsAndBothPoeticCards()
        {
            var flow = new StageFlowStateMachine();
            flow.ConfigureOpeningVideo(true);
            flow.CompleteOpeningVideo();
            flow.Tick(1f, true, false);
            Assert.That(flow.DialogueBeat, Is.EqualTo(1));
            Assert.That(flow.Phase, Is.EqualTo(StageFlowStateMachine.FlowPhase.OpeningNandaWake2));
            flow.Tick(1f, true, false);
            Assert.That(flow.Phase, Is.EqualTo(StageFlowStateMachine.FlowPhase.OpeningPoeticIntro));
            flow.Tick(1f, true, false);
            Assert.That(flow.DialogueBeat, Is.EqualTo(1));
            flow.Tick(1f, true, false);
            Assert.That(flow.Phase, Is.EqualTo(StageFlowStateMachine.FlowPhase.PreJumpCue));
            Assert.That(flow.ShowIdlePose, Is.True);
        }

        [Test]
        public void CompletionCannotAlterCheckpointOrGameplay()
        {
            var flow = new StageFlowStateMachine();
            Assert.That(flow.CompleteOpeningVideo(), Is.False);
            flow.ConfigureOpeningVideo(true);
            flow.RespawnAtStage2Checkpoint();
            Assert.That(flow.CompleteOpeningVideo(), Is.False);
            Assert.That(flow.Stage2CheckpointReached, Is.True);
            Assert.That(flow.Phase, Is.EqualTo(StageFlowStateMachine.FlowPhase.Stage2Gameplay));
        }
    }
}
