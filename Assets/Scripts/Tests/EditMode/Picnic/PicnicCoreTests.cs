using YunaLegend.Dialogue.Core;
using System.Linq;
using NUnit.Framework;
using YunaLegend.Picnic.Core;

namespace YunaLegend.Picnic.Tests
{
    public sealed class PicnicCoreTests
    {
        [Test]
        public void LevelCatalog_PreservesSectionsAndUsesCondensedFinale()
        {
            var level = PicnicLevelData.Default;
            Assert.That(level.Sections.Count, Is.EqualTo(9));
            Assert.That(level.Wheels.Count, Is.EqualTo(4));
            Assert.That(level.StaticPlatforms.Count(p => p.Terrain == PicnicTerrain.Cloud), Is.EqualTo(11));
            Assert.That(level.Waters.Count, Is.EqualTo(4));
            Assert.That(level.Checkpoints.Count, Is.EqualTo(10));
            float lateStart = level.Sections.Single(section => section.Id == "trecho-8").X;
            const float previousLateDistance = 14450f;
            Assert.That(1f - (level.Goal - lateStart) / previousLateDistance, Is.InRange(0.25f, 0.30f));
            Assert.That(level.Sections[level.Sections.Count - 1].Name, Is.EqualTo("A grande árvore"));
        }

        [TestCase(false, 30)]
        [TestCase(false, 60)]
        [TestCase(false, 120)]
        [TestCase(true, 30)]
        [TestCase(true, 60)]
        [TestCase(true, 120)]
        public void QaPilot_CompletesFinaleFromLastThreeSavedCheckpoints(bool easy, int hz)
        {
            var level = PicnicLevelData.Default;
            for (int checkpoint = level.Checkpoints.Count - 3; checkpoint < level.Checkpoints.Count; checkpoint++)
            {
                var sim = new PicnicSimulation(easyMode: easy, initialCheckpoint: checkpoint);
                int arrivals = 0;
                int endingCompletions = 0;
                bool hitByPatrol = false;
                sim.Event += evt =>
                {
                    if (evt == "complete") arrivals++;
                    if (evt == "scene-seen:ending") endingCompletions++;
                    if (evt == "hurt:trecho-10-rio-formiga") hitByPatrol = true;
                };

                for (int frame = 0; frame < hz * 90 && sim.Stage == PicnicStage.Running; frame++)
                {
                    sim.Step(1f / hz, PicnicQaPilot.Read(sim));
                }

                Assert.That(sim.Stage, Is.EqualTo(PicnicStage.Complete), $"Checkpoint {checkpoint}");
                Assert.That(sim.EndingDone, Is.False);
                for (int card = 0; card < PicnicNarrativeData.Ending.Length + 1; card++)
                {
                    sim.AdvanceStory();
                }

                Assert.That(sim.EndingDone, Is.True);
                Assert.That(endingCompletions, Is.EqualTo(1));
                Assert.That(arrivals, Is.EqualTo(1));
                Assert.That(hitByPatrol, Is.False);
                Assert.That(sim.SupportId, Is.EqualTo("arvore"));
            }
        }

        [TestCase(30, 0, "nuvem-inicial-0")]
        [TestCase(60, 0, "nuvem-inicial-0")]
        [TestCase(120, 0, "nuvem-inicial-0")]
        [TestCase(30, 4, "aereo-nuvem-0")]
        [TestCase(60, 4, "aereo-nuvem-0")]
        [TestCase(120, 4, "aereo-nuvem-0")]
        public void QaPilot_LandsOnCloudAfterRotatingPlatform(int hz, int checkpoint, string cloud)
        {
            // Match the opt-in runtime QA configuration; this case verifies cloud reachability.
            var sim = new PicnicSimulation(initialCheckpoint: checkpoint, qaInvulnerable: true);
            bool landed = false;
            float accumulatedTime = 0f;
            sim.Event += evt => landed |= evt == "cloud_armed:" + cloud;

            float budget = 45f + (checkpoint == 0 ? PicnicNarrativeData.OpeningDuration : 0f);
            for (int frame = 0; frame < budget * hz && !landed && sim.Stage != PicnicStage.GameOver; frame++)
            {
                PicnicQaPilot.Advance(sim, 1f / hz, ref accumulatedTime);
            }

            Assert.That(landed, Is.True, $"Stopped at x={sim.PlayerX}, stage={sim.Stage}");
        }

        [Test]
        public void ButterflyMeadow_BeesWarnBeforeDivingToPlayerHeight()
        {
            var level = PicnicLevelData.Default;
            var bees = new PicnicEncountersState(level).Bees
                .Where(bee => bee.SupportId.StartsWith("trecho-8-gramado")).ToArray();
            Assert.That(bees.Length, Is.EqualTo(2));
            foreach (var bee in bees)
            {
                var ground = level.PlatformById[bee.SupportId];
                float center = (bee.HomeX + bee.OtherX) * 0.5f;
                float surface = PicnicLevelData.SurfaceY(ground, center);
                float lowest = bee.Y;
                bool warned = false;
                for (int step = 0; step < 360; step++)
                {
                    PicnicEncountersState.TickBee(bee, level, center, surface, PicnicLevelData.FixedStep, out _, out _);
                    warned |= bee.Phase == PicnicBeePhase.Prepare;
                    if (bee.Phase == PicnicBeePhase.Dive)
                    {
                        Assert.That(warned, Is.True);
                        lowest = System.Math.Max(lowest, bee.Y);
                    }
                }

                Assert.That(lowest, Is.InRange(surface - 20f, surface));
                Assert.That(bee.Cooldown, Is.GreaterThan(0f));
            }
        }

        [TestCase(false, 30)]
        [TestCase(false, 60)]
        [TestCase(false, 120)]
        [TestCase(true, 60)]
        public void InvulnerableAutoplay_CompletesFromTheOpening(bool easy, int hz)
        {
            var sim = new PicnicSimulation(easyMode: easy, qaInvulnerable: true);
            float accumulatedTime = 0f;
            int damageEvents = 0;
            sim.Event += evt =>
            {
                if (evt.StartsWith("hurt:", System.StringComparison.Ordinal)) damageEvents++;
            };

            float budget = 360f + PicnicNarrativeData.OpeningDuration + PicnicNarrativeData.EndingDuration;
            for (int frame = 0; frame < budget * hz && !sim.EndingDone && sim.Stage != PicnicStage.GameOver; frame++)
            {
                PicnicQaPilot.Advance(sim, 1f / hz, ref accumulatedTime);
            }

            Assert.That(sim.EndingDone, Is.True, $"Stopped at x={sim.PlayerX}, stage={sim.Stage}");
            Assert.That(sim.CheckpointIndex, Is.EqualTo(sim.Level.Checkpoints.Count - 1));
            Assert.That(damageEvents, Is.Zero);
        }

        [Test]
        public void Narrative_Preserves9OpeningAnd14EndingCards()
        {
            Assert.That(PicnicNarrativeData.Opening.Length, Is.EqualTo(9));
            Assert.That(PicnicNarrativeData.Ending.Length, Is.EqualTo(14));
            Assert.That(PicnicNarrativeData.Opening.Sum(c => c.Duration), Is.EqualTo(50f));
            Assert.That(PicnicNarrativeData.Ending.Sum(c => c.Duration), Is.EqualTo(84f));
        }

        [Test]
        public void SensorySpeeds_AndPoseSelection_MatchLegacy()
        {
            Assert.That(PicnicLevelData.TerrainSpeed(PicnicTerrain.Grass), Is.EqualTo(100f));
            Assert.That(PicnicLevelData.TerrainSpeed(PicnicTerrain.Soil), Is.EqualTo(220f));
            Assert.That(PicnicLevelData.TerrainSpeed(PicnicTerrain.Gravel), Is.EqualTo(410f));

            var grassPose = PicnicContact.SelectGirlPose(true, 80f, 0f, PicnicTerrain.Grass, 0.9f, 1.0f, null);
            Assert.That(grassPose.SetName, Is.EqualTo("girl-discomfort-v1"));

            var gravelPose = PicnicContact.SelectGirlPose(true, 300f, 0f, PicnicTerrain.Gravel, 0.9f, 1.0f, null);
            Assert.That(gravelPose.SetName, Is.EqualTo("girl-pebbles-v2"));
        }

        [Test]
        public void SavedCheckpoints_ResumeOnTheirGroundWithYunaAndFairy()
        {
            var checkpoints = PicnicLevelData.Default.Checkpoints;
            for (int i = 1; i < checkpoints.Count; i++)
            {
                var simulation = new PicnicSimulation(initialCheckpoint: i);
                Assert.That(simulation.Stage, Is.EqualTo(PicnicStage.Running));
                Assert.That(simulation.OpeningDone, Is.True);
                Assert.That(simulation.PlayerX, Is.EqualTo(checkpoints[i]));
                Assert.That(simulation.FairyX, Is.EqualTo(simulation.PlayerX));
                var support = simulation.Level.StaticPlatforms.Single(p => p.Id == simulation.SupportId);
                Assert.That(support.Ground, Is.True);
                Assert.That(simulation.PlayerX, Is.InRange(support.X, support.X + support.Width));
                Assert.That(float.IsFinite(simulation.PlayerY), Is.True);
                simulation.Step(PicnicLevelData.FixedStep, default);
                Assert.That(simulation.CheckpointIndex, Is.EqualTo(i));
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(int.MaxValue)]
        public void EntranceOrUnknownCheckpoint_StartsWithOpening(int checkpoint)
        {
            var simulation = new PicnicSimulation(initialCheckpoint: checkpoint);
            Assert.That(simulation.Stage, Is.EqualTo(PicnicStage.Intro));
            Assert.That(simulation.CheckpointIndex, Is.Zero);
        }

        [Test]
        public void IntroWalksDownStairsAndEntersRunning()
        {
            var sim = new PicnicSimulation();
            Assert.That(sim.Stage, Is.EqualTo(PicnicStage.Intro));
            for (int i = 0; i < 9; i++) sim.AdvanceStory();
            Assert.That(sim.OpeningDone, Is.True);
            for (int i = 0; i < 32; i++) sim.Step(0.1f, default);
            Assert.That(sim.Stage, Is.EqualTo(PicnicStage.Running));
            Assert.That(sim.PlayerX, Is.EqualTo(PicnicLevelData.HomeSteps[3].X).Within(1f));
        }

        [Test]
        public void OpeningAdvancesAfterTheSharedReadingWindow()
        {
            var simulation = new PicnicSimulation();
            float duration = DialogueCommandContract.ReadingSeconds(PicnicNarrativeData.Opening[0].Text);
            int framesBeforeAdvance = (int)((duration - 0.1f) * 60f);
            for (int frame = 0; frame < framesBeforeAdvance; frame++)
            {
                simulation.Step(1f / 60f, default);
            }
            Assert.That(simulation.OpeningIndex, Is.Zero);
            simulation.Step(0.15f, default);
            Assert.That(simulation.OpeningIndex, Is.EqualTo(1));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void QaPilot_HoldsEveryOpeningCardBeforeAdvancingInOrder(int hz)
        {
            var sim = new PicnicSimulation();
            float dt = 1f / hz;
            for (int card = 0; card < PicnicNarrativeData.Opening.Length; card++)
            {
                Assert.That(sim.OpeningIndex, Is.EqualTo(card));
                Assert.That(sim.IsReadingStory, Is.True);
                Assert.That(sim.CardAge, Is.LessThan(dt + 0.001f));
                int steps = 0;
                while (sim.CardAge < 1.5f && steps++ < hz * 2)
                {
                    var held = PicnicQaPilot.Read(sim);
                    Assert.That(held.Skip, Is.False);
                    Assert.That(held.Advance, Is.False);
                    sim.Step(dt, held);
                    Assert.That(sim.OpeningIndex, Is.EqualTo(card), "No card may disappear before its QA dwell time");
                }
                Assert.That(sim.CardAge, Is.GreaterThanOrEqualTo(1.5f));
                var advance = PicnicQaPilot.Read(sim);
                Assert.That(advance.Skip, Is.False);
                Assert.That(advance.Advance, Is.True);
                sim.Step(dt, advance);
            }

            Assert.That(sim.OpeningDone, Is.True);
            for (int frame = 0; frame < hz * 4 && sim.Stage != PicnicStage.Running; frame++)
            {
                sim.Step(dt, PicnicQaPilot.Read(sim));
            }
            Assert.That(sim.Stage, Is.EqualTo(PicnicStage.Running));
            float startX = sim.PlayerX;
            for (int frame = 0; frame < hz * 2; frame++)
            {
                sim.Step(dt, PicnicQaPilot.Read(sim));
            }
            Assert.That(sim.PlayerX, Is.GreaterThan(startX + 150f));
        }
    }
}
