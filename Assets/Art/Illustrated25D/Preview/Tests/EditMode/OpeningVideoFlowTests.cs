using NUnit.Framework;
using YunaLegend.Illustrated25D.Environment;

namespace YunaLegend.Illustrated25D.Tests
{
    public sealed class OpeningVideoFlowTests
    {
        [Test]
        public void VideoSequenceWaitsAndThenEntersGameplayDirectly()
        {
            var flow = new StageFlowStateMachine();
            flow.ConfigureOpeningVideo(true);
            flow.ConfigureNarrativeContent((phase, beat) => "text");
            flow.Tick(100f, true, true);
            flow.AdvanceStep();
            Assert.That(flow.Phase, Is.EqualTo(StageFlowStateMachine.FlowPhase.OpeningNandaWake1));
            Assert.That(flow.CompleteOpeningVideo(), Is.True);
            Assert.That(flow.Phase, Is.EqualTo(StageFlowStateMachine.FlowPhase.Stage1Gameplay));
            Assert.That(flow.ShowIdlePose, Is.False);
            Assert.That(flow.CompleteOpeningVideo(), Is.False);
        }

        [Test]
        public void VideoNeverTransitionsThroughLegacyOpeningCards()
        {
            var flow = new StageFlowStateMachine();
            var phases = new System.Collections.Generic.List<StageFlowStateMachine.FlowPhase>();
            flow.OnPhaseChanged += phases.Add;
            flow.ConfigureOpeningVideo(true);
            flow.Reset();
            flow.Tick(100f, true, true);
            flow.CompleteOpeningVideo();
            CollectionAssert.AreEqual(new[]
            {
                StageFlowStateMachine.FlowPhase.OpeningNandaWake1,
                StageFlowStateMachine.FlowPhase.Stage1Gameplay
            }, phases);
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
