using System;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV414Tests
    {
        // Frozen independently from the delivered v4.13 scene at 310bb4b8.
        [TestCase(0, -10.60000000f, 7.20000000f, 6.00000000f, TheatreSupportKind.Scaffold)]
        [TestCase(1, -7.75000050f, 7.37749880f, 2.15000000f, TheatreSupportKind.Lantern)]
        [TestCase(2, -5.35000040f, 7.46607700f, 2.30000000f, TheatreSupportKind.Scaffold)]
        [TestCase(3, -2.45000030f, 7.44410670f, 2.00000000f, TheatreSupportKind.Lantern)]
        [TestCase(4, 0.09999967f, 7.37362200f, 2.15000000f, TheatreSupportKind.Scaffold)]
        [TestCase(5, 2.94999960f, 7.35337030f, 2.30000000f, TheatreSupportKind.Lantern)]
        [TestCase(6, 5.34999940f, 7.44408530f, 2.00000000f, TheatreSupportKind.Scaffold)]
        [TestCase(7, 8.25000000f, 7.62252200f, 2.15000000f, TheatreSupportKind.Lantern)]
        [TestCase(8, 10.80000000f, 7.79905000f, 2.30000000f, TheatreSupportKind.Scaffold)]
        [TestCase(9, 13.65000000f, 7.88548340f, 2.00000000f, TheatreSupportKind.Lantern)]
        [TestCase(10, 16.05000000f, 8.16201700f, 2.15000000f, TheatreSupportKind.Spotlight)]
        [TestCase(11, 18.94999900f, 8.33867700f, 2.30000000f, TheatreSupportKind.Spotlight)]
        [TestCase(12, 21.49999800f, 8.37077500f, 2.00000000f, TheatreSupportKind.Spotlight)]
        [TestCase(13, 24.34999800f, 8.38708750f, 2.15000000f, TheatreSupportKind.Spotlight)]
        [TestCase(14, 26.74999800f, 8.53951600f, 2.30000000f, TheatreSupportKind.Spotlight)]
        [TestCase(15, 29.64999800f, 8.78055300f, 2.00000000f, TheatreSupportKind.Spotlight)]
        [TestCase(16, 32.19999700f, 8.93287900f, 2.15000000f, TheatreSupportKind.Spotlight)]
        [TestCase(17, 35.04999500f, 8.94913600f, 2.30000000f, TheatreSupportKind.Spotlight)]
        [TestCase(18, 37.44999700f, 8.98130800f, 3.20000000f, TheatreSupportKind.Spotlight)]
        [TestCase(19, 40.35000000f, 9.15806400f, 2.15000000f, TheatreSupportKind.Spotlight)]
        [TestCase(20, 42.89999800f, 9.39625500f, 2.30000000f, TheatreSupportKind.Spotlight)]
        [TestCase(21, 45.74999600f, 9.52273200f, 2.00000000f, TheatreSupportKind.Spotlight)]
        [TestCase(22, 48.14999800f, 9.52800500f, 2.15000000f, TheatreSupportKind.Spotlight)]
        [TestCase(23, 51.05000000f, 9.58015000f, 2.30000000f, TheatreSupportKind.Spotlight)]
        [TestCase(24, 53.60000000f, 9.77857500f, 2.00000000f, TheatreSupportKind.Spotlight)]
        [TestCase(25, 56.44999700f, 9.80000000f, 2.15000000f, TheatreSupportKind.LightBox)]
        [TestCase(26, 58.85000000f, 10.11361200f, 2.30000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(27, 61.75000000f, 10.33472400f, 2.00000000f, TheatreSupportKind.LightBox)]
        [TestCase(28, 64.30000000f, 10.39811900f, 2.15000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(29, 67.15000000f, 10.28509800f, 2.30000000f, TheatreSupportKind.LightBox)]
        [TestCase(30, 69.55000000f, 10.02899600f, 2.00000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(31, 72.45000500f, 9.70535200f, 2.15000000f, TheatreSupportKind.LightBox)]
        [TestCase(32, 75.00001000f, 9.40962500f, 2.30000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(33, 77.85000600f, 9.22903900f, 2.00000000f, TheatreSupportKind.LightBox)]
        [TestCase(34, 80.25001000f, 9.21685800f, 2.15000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(35, 83.15001000f, 9.37667500f, 2.30000000f, TheatreSupportKind.LightBox)]
        [TestCase(36, 85.65001000f, 9.66135300f, 3.20000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(37, 88.50001000f, 9.98692500f, 2.15000000f, TheatreSupportKind.LightBox)]
        [TestCase(38, 90.90001000f, 10.25736300f, 2.30000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(39, 93.80001000f, 10.39290100f, 2.00000000f, TheatreSupportKind.LightBox)]
        [TestCase(40, 96.35001000f, 10.35356200f, 2.15000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(41, 99.20001000f, 10.15095000f, 2.30000000f, TheatreSupportKind.LightBox)]
        [TestCase(42, 101.60001000f, 9.84482400f, 2.00000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(43, 104.50001500f, 9.52547800f, 2.15000000f, TheatreSupportKind.LightBox)]
        [TestCase(44, 107.05002000f, 9.28710200f, 2.30000000f, TheatreSupportKind.SceneryBar)]
        [TestCase(45, 109.90002000f, 10.83710300f, 2.00000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(46, 112.30002000f, 11.33971300f, 2.15000000f, TheatreSupportKind.GridDeck)]
        [TestCase(47, 115.20002000f, 11.52073500f, 2.30000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(48, 117.75002000f, 11.59874800f, 2.00000000f, TheatreSupportKind.GridDeck)]
        [TestCase(49, 120.60002000f, 11.55464900f, 2.15000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(50, 123.00002000f, 11.39923600f, 2.30000000f, TheatreSupportKind.GridDeck)]
        [TestCase(51, 125.90002400f, 11.17056050f, 2.00000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(52, 128.45003000f, 10.92460900f, 2.15000000f, TheatreSupportKind.GridDeck)]
        [TestCase(53, 131.30003000f, 10.72159900f, 2.30000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(54, 133.70003000f, 10.61123500f, 3.20000000f, TheatreSupportKind.GridDeck)]
        [TestCase(55, 136.60002000f, 10.62053800f, 2.15000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(56, 139.15002000f, 10.74723000f, 2.30000000f, TheatreSupportKind.GridDeck)]
        [TestCase(57, 142.00003000f, 10.96029200f, 2.00000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(58, 144.40002000f, 11.20756000f, 2.15000000f, TheatreSupportKind.GridDeck)]
        [TestCase(59, 147.30002000f, 11.42849300f, 2.30000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(60, 149.85002000f, 11.56900000f, 2.00000000f, TheatreSupportKind.Drum)]
        [TestCase(61, 152.70003000f, 11.59467950f, 2.15000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(62, 155.10002000f, 11.49924300f, 2.30000000f, TheatreSupportKind.GridDeck)]
        [TestCase(63, 158.00002000f, 11.30605950f, 2.00000000f, TheatreSupportKind.Drum)]
        [TestCase(64, 160.55002000f, 11.06242400f, 2.15000000f, TheatreSupportKind.GridDeck)]
        [TestCase(65, 163.40002000f, 10.82798900f, 2.30000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(66, 165.80002000f, 10.66015200f, 2.00000000f, TheatreSupportKind.Drum)]
        [TestCase(67, 168.70001000f, 10.60000500f, 2.15000000f, TheatreSupportKind.GridWalkway)]
        [TestCase(68, 171.25002000f, 10.66227400f, 2.30000000f, TheatreSupportKind.GridDeck)]
        [TestCase(69, 174.10002000f, 10.83171300f, 2.00000000f, TheatreSupportKind.Drum)]
        [TestCase(70, 176.50002000f, 10.67176700f, 2.15000000f, TheatreSupportKind.RopeBar)]
        [TestCase(71, 179.40001000f, 10.63730300f, 2.30000000f, TheatreSupportKind.Lantern)]
        public void EveryRetainedSupportMatchesFrozenV413(int index, float x, float top, float width, TheatreSupportKind kind)
        {
            Assert.AreEqual(x, TheatreRhythmRoute.X(index), 0.0001f, "X " + index);
            Assert.AreEqual(top, TheatreRhythmRoute.Top(index), 0.0001f, "top " + index);
            Assert.AreEqual(width, TheatreRhythmRoute.SupportWidth(index), 0.0001f, "width " + index);
            Assert.AreEqual(kind, TheatreRhythmRoute.Kind(index), "kind " + index);
        }

        private static TheatreActOneMachine AtEntry()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            var clock = new BeatClock(BeatGrid.Official);
            for (int i = 1; i <= TheatreCurtainSlide.EntryIndex; i++)
            {
                Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(i * 2)));
                machine.ReportJumpLanded();
            }
            return machine;
        }

        [Test]
        public void RouteStopsAt71AndCurtainKeepsEntryAndHorizontalArrival()
        {
            Assert.AreEqual(72, TheatreRhythmRoute.Count);
            CollectionAssert.AreEqual(new[] { 18, 36, 54 }, TheatreRhythmRoute.CheckpointIndices);
            Assert.AreEqual(72, TheatreCurtainSlide.EntryIndex);
            Assert.IsFalse(TheatreCurtainSlide.IsEntry(71));
            Assert.IsTrue(TheatreCurtainSlide.IsEntry(72));
            Assert.IsFalse(TheatreCurtainSlide.IsEntry(73));
            var start = TheatreCurtainSlide.Sample(0);
            var end = TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds);
            Assert.AreEqual(181.9000091553f, start.X, 0.0001f);
            Assert.AreEqual(10.5802125931f, start.Y, 0.0001f);
            Assert.AreEqual(275.3499755859f, end.X, 0.0001f);
            Assert.AreEqual(TheatreCurtainSlide.StageFloorY + 1.3f, end.Y, 0.0001f);
            Assert.Greater(start.X, TheatreRhythmRoute.X(71));
        }

        [Test]
        public void SpeedIncreasesThroughoutTheDescentAndEndsAtLeastThreeTimesFaster()
        {
            Assert.That(TheatreCurtainSlide.DurationSeconds, Is.InRange(9f, 12f));
            double previousSpeed = TheatreCurtainSlide.SpeedAt(0);
            Assert.Greater(previousSpeed, 0);
            for (int i = 1; i <= 1000; i++)
            {
                double time = TheatreCurtainSlide.DurationSeconds * i / 1000.0;
                double speed = TheatreCurtainSlide.SpeedAt(time);
                Assert.Greater(speed, previousSpeed, "speed at " + time);
                previousSpeed = speed;
            }
            Assert.GreaterOrEqual(TheatreCurtainSlide.SpeedAt(TheatreCurtainSlide.DurationSeconds),
                3 * TheatreCurtainSlide.SpeedAt(0));
        }

        [Test]
        public void RenderedPathDistanceAlsoAcceleratesAcrossTheEntireDescent()
        {
            // Verify positions independently of SpeedAt so parameter easing alone
            // cannot conceal a decrease in actual speed along the curved path.
            double previousSpeed = 0;
            const int bins = 100;
            for (int bin = 0; bin < bins; bin++)
            {
                double distance = 0;
                var previous = TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds * bin / (double)bins);
                for (int step = 1; step <= 20; step++)
                {
                    double time = TheatreCurtainSlide.DurationSeconds * (bin + step / 20.0) / bins;
                    var sample = TheatreCurtainSlide.Sample(time);
                    double dx = sample.X - previous.X;
                    double dy = sample.Y - previous.Y;
                    distance += Math.Sqrt(dx * dx + dy * dy);
                    previous = sample;
                }
                double speed = distance / (TheatreCurtainSlide.DurationSeconds / bins);
                Assert.Greater(speed, previousSpeed, "measured bin " + bin);
                previousSpeed = speed;
            }
        }

        [Test]
        public void ClothRemainsContinuousAndUsesFiniteForwardTangents()
        {
            float previousX = float.NegativeInfinity;
            for (int i = 0; i <= 1000; i++)
            {
                var sample = TheatreCurtainSlide.AtParameter(i / 1000f);
                Assert.IsFalse(float.IsNaN(sample.Y));
                Assert.Greater(sample.X, previousX);
                Assert.Greater(sample.TangentX, 0);
                previousX = sample.X;
            }
        }

        [Test]
        public void FinalBeatLaunchesFrom71AndOnlyTheHandGripStartsTheDescent()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            var clock = new BeatClock(BeatGrid.Official);
            for (int i = 1; i <= 71; i++)
            {
                Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(i * 2)));
                machine.ReportJumpLanded();
            }
            Assert.AreEqual(TheatreActOneState.Traversal, machine.State);
            Assert.AreEqual(71, machine.JumpCount);
            Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(144)));
            Assert.AreEqual(TheatreActOneState.Traversal, machine.State);
            Assert.IsTrue(machine.JumpInProgress);
            machine.ReportJumpLanded();
            Assert.AreEqual(TheatreActOneState.Sliding, machine.State);
            Assert.AreEqual(72, machine.RespawnJumpIndex);
            Assert.AreEqual(0f, machine.SlidingElapsedSeconds);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void DescentIgnoresEveryTouchAndFloorReportAndCompletesExactlyOnce(int hz)
        {
            var machine = AtEntry();
            Assert.AreEqual(TheatreActOneState.Sliding, machine.State);
            Assert.AreEqual(72, machine.RespawnJumpIndex);
            Assert.AreEqual("ato1-descida", TheatreRhythmRoute.CheckpointId(machine.RespawnJumpIndex));
            int completions = 0;
            machine.StateChanged += (_, next) => { if (next == TheatreActOneState.ActComplete) completions++; };
            float dt = 1f / hz;
            for (int i = 0; i < hz * 13; i++)
            {
                Assert.AreEqual(TheatreLandingResult.Ignored, machine.ReportJumpInput(i * 0.273));
                Assert.IsFalse(machine.ReportStageFloor());
                Assert.IsFalse(machine.TryAutoLaunch(i));
                Assert.IsFalse(machine.AdvanceTraversal(10000));
                machine.AdvanceSliding(dt);
            }
            Assert.AreEqual(TheatreActOneState.ActComplete, machine.State);
            Assert.AreEqual(TheatreCurtainSlide.DurationSeconds, machine.SlidingElapsedSeconds);
            Assert.IsFalse(machine.AdvanceSliding(1f));
            Assert.AreEqual(1, completions);
        }

        [Test]
        public void RestoredDescentCheckpointAutomaticallyResumesAtTheTop()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            typeof(TheatreActOneMachine).GetProperty("RespawnJumpIndex").SetValue(machine, TheatreCurtainSlide.EntryIndex);
            var clock = new BeatClock(BeatGrid.Official);
            Assert.AreEqual(TheatreLandingResult.OffBeat, machine.ReportJumpInput(clock.TimeOfBeat(4) + 0.25));
            Assert.IsTrue(machine.ReportStageFloor());
            Assert.IsTrue(machine.AdvanceDisturbance(TheatreRhythmRules.DisturbanceSeconds));
            Assert.AreEqual(TheatreActOneState.Sliding, machine.State);
            Assert.AreEqual(TheatreCurtainSlide.EntryIndex, machine.JumpCount);
            Assert.AreEqual(0f, machine.SlidingElapsedSeconds);
        }

        [Test]
        public void PilotRequiresNoInputDuringTheCurtain()
        {
            var pilot = new TheatreActOneQaPilot();
            var observation = new TheatreActOneQaObservation(TheatreActOneState.Sliding, 50, 0, 0, false, false,
                TheatreCurtainSlide.EntryIndex, 1, false, true, false, 2f);
            Assert.IsFalse(pilot.Decide(observation, 0.016f).JumpPressed);
        }

        [Test]
        public void SceneHasExactly72SupportsNoRopeSlideSupportsAndOneContinuousCurtain()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Theatre_Gameplay.unity", OpenSceneMode.Single);
            try
            {
                Transform platforms = GameObject.Find("Platforms").transform;
                Assert.AreEqual(72, platforms.childCount);
                for (int i = 0; i < platforms.childCount; i++)
                {
                    Transform support = platforms.GetChild(i);
                    Assert.IsTrue(support.name.EndsWith("_" + i));
                    Assert.IsNotNull(support.GetComponent<BoxCollider2D>());
                    Assert.AreEqual(TheatreRhythmRoute.X(i), support.position.x, 0.0001f);
                    Assert.AreEqual(TheatreRhythmRoute.Top(i) - 0.14f, support.position.y, 0.0001f);
                }
                var transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
                Assert.IsFalse(Array.Exists(transforms, t => t.name == "SlideRope" || t.name == "SlideRopes"));
                foreach (Transform transform in transforms)
                {
                    string name = transform.name;
                    if (!name.Contains("Placeholder_"))
                    {
                        continue;
                    }
                    int separator = name.LastIndexOf('_');
                    if (int.TryParse(name.Substring(separator + 1), out int index))
                    {
                        Assert.LessOrEqual(index, 71, name);
                    }
                }
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<TheatreCurtainView>(FindObjectsSortMode.None).Length);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
