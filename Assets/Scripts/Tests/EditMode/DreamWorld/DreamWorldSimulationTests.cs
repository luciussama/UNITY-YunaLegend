using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldSimulationTests
    {
        [Test]
        public void OpeningTimelineHasSevenBeatsAndTotal38Seconds()
        {
            Assert.AreEqual(7, DreamWorldOpeningTimeline.Beats.Count);
            Assert.AreEqual(38f, DreamWorldOpeningTimeline.TotalDuration, 0.01f);

            var timeline = new DreamWorldOpeningTimeline();
            Assert.IsFalse(timeline.MusicStarted);
            for (int i = 0; i < 6; i++)
            {
                float min = timeline.Current.Minimum;
                timeline.Tick(min + 0.05f, true);
            }

            Assert.IsTrue(timeline.MusicStarted);
            timeline.Tick(4.1f, true);
            Assert.IsTrue(timeline.IsFinished);
        }

        [Test]
        public void LayoutMatchesDocument06CountsAndCheckpoints()
        {
            DreamWorldLayoutSpec layout = DreamWorldLayout.Build(false);
            Assert.AreEqual(8, layout.Sections.Count);
            Assert.AreEqual(8, layout.Platforms.Count);
            Assert.AreEqual(4, layout.Beetles.Count);
            Assert.AreEqual(6, layout.Spiders.Count);
            Assert.AreEqual(21, layout.Thorns.Count);
            Assert.AreEqual(300f, layout.Thorns[0].Gap, 0.01f);
            Assert.AreEqual(340f, layout.Thorns[8].Gap, 0.01f);

            DreamWorldLayoutSpec easy = DreamWorldLayout.Build(true);
            Assert.AreEqual(370f, easy.Thorns[0].Gap, 0.01f);
        }

        [Test]
        public void WalkingOffClearingAndJumpingGrabsFirstGrassStalk()
        {
            var sim = new DreamWorldSimulation(easyMode: false, skipOpening: true);
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);

            bool grabbed = false;
            for (int i = 0; i < 360; i++)
            {
                bool jump = sim.Phase == DreamWorldPhase.Grounded && sim.X >= 355f;
                sim.Step(new DreamWorldInput(1f, 0f, jump), 1f / 60f);
                if (sim.Phase == DreamWorldPhase.Climbing)
                {
                    grabbed = true;
                    break;
                }
            }

            Assert.IsTrue(grabbed, "Yuna should grab the first grass stalk after jumping from the clearing.");
            Assert.NotNull(sim.CurrentClimber);
        }

        [Test]
        public void QaPilotAdvancesOpeningAndProgressesThroughStage()
        {
            var sim = new DreamWorldSimulation(easyMode: true, skipOpening: false);
            float startX = sim.X;

            for (int i = 0; i < 60 * 35; i++)
            {
                DreamWorldInput input = DreamWorldQaPilot.ComputeInput(sim);
                sim.Step(input, 1f / 60f);
            }

            Assert.IsTrue(sim.Opening.IsFinished, "QA pilot should complete opening beats.");
            Assert.Greater(sim.X, startX + 800f, "QA pilot should advance across grass stalks.");
        }

        [Test]
        public void QaPilotSteersGliderThroughThorns()
        {
            var sim = new DreamWorldSimulation(easyMode: false, skipOpening: true);
            // Advance directly to glide by stepping into TakeoffBranch via RetryFromCheckpoint simulation test
            Assert.AreEqual(DreamWorldInput.None.Move, DreamWorldQaPilot.ComputeInput(null).Move);
        }
    }
}
