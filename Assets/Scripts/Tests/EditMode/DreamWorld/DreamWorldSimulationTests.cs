using NUnit.Framework;
using YunaLegend.DreamWorld.Core;
using YunaLegend.Picnic.Core;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldSimulationTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(DreamWorldConfig.GlideCheckpointIndex)]
        [TestCase(DreamWorldConfig.MudEscapeCheckpointIndex)]
        public void ResumedCheckpointRestoresPlayableSupportAndCanFinish(int index)
        {
            var sim = new DreamWorldSimulation(easyMode: true, initialCheckpointIndex: index);
            var leaf = sim.Layout.FindCheckpoint(index);
            Assert.IsTrue(sim.Opening.IsFinished);
            Assert.AreEqual(index, sim.CheckpointIndex);
            Assert.AreSame(leaf, sim.Layout.Platforms[sim.SupportIndex]);
            float expectedY = leaf.Kind == DreamWorldPlatformKind.MudGround
                ? DreamWorldLayout.MudTerrainTopAt(sim.X)
                : leaf.Top;
            Assert.AreEqual(expectedY, sim.Y, 0.01f);
            Assert.AreEqual(index == DreamWorldConfig.GlideCheckpointIndex
                ? DreamWorldPhase.GlideApproach : DreamWorldPhase.Grounded, sim.Phase);

            for (int frame = 0; frame < 320f / DreamWorldQaPilot.StepSeconds && sim.Phase != DreamWorldPhase.Finished; frame++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), DreamWorldQaPilot.StepSeconds);
            }

            Assert.AreEqual(DreamWorldPhase.Finished, sim.Phase);
            Assert.AreEqual(0, sim.Falls);
        }

        [Test]
        public void UnknownSavedCheckpointFallsBackToOpening()
        {
            var sim = new DreamWorldSimulation(initialCheckpointIndex: 999);
            Assert.AreEqual(-1, sim.CheckpointIndex);
            Assert.AreEqual(DreamWorldPhase.Opening, sim.Phase);
        }

        [TestCase(false, DreamWorldPhase.GameOver)]
        [TestCase(true, DreamWorldPhase.Grounded)]
        public void CameraDrivenFallWaitsForFullViewportExit(bool easy, DreamWorldPhase expected)
        {
            var sim = new DreamWorldSimulation(easyMode: easy, skipOpening: true)
            {
                UsesCameraFallBoundary = true
            };

            for (int i = 0; i < 360; i++)
            {
                sim.Step(new DreamWorldInput(-1f, 0f, false), 1f / 60f);
            }

            Assert.IsTrue(sim.IsDropping);
            Assert.Greater(sim.Y, DreamWorldConfig.FallLimit);
            Assert.AreEqual(0, sim.Falls);
            sim.ResolveFallBoundary(false);
            Assert.AreEqual(DreamWorldPhase.Airborne, sim.Phase);
            sim.ResolveFallBoundary(true);
            Assert.AreEqual(expected, sim.Phase);
            Assert.AreEqual(1, sim.Falls);
            sim.ResolveFallBoundary(true);
            Assert.AreEqual(1, sim.Falls);
        }

        [Test]
        public void YunaRigUsesGardenJumpAndDistinctClimbAndGlidePoses()
        {
            var rising = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Airborne, 180f, -460f, 0f, 0f);
            var falling = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Airborne, 180f, 380f, 0f, 0f);
            Assert.AreEqual(PicnicYunaMotionKind.JumpRise, rising.Motion);
            Assert.AreEqual(PicnicYunaMotionKind.Fall, falling.Motion);

            var planted = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Climbing, 0f, 0f, 4f, 0f);
            var climbing = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Climbing, 0f, -220f, 4f, 18f);
            var gliding = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Gliding, 0f, 0f, 4f, 0f);
            Assert.Greater(climbing.FrontArmDeg, planted.FrontArmDeg);
            Assert.Less(climbing.BackArmDeg, planted.BackArmDeg);
            Assert.Greater(gliding.FrontArmDeg, climbing.FrontArmDeg);
        }

        [Test]
        public void ClimbRigHoldsTheStalkAsymmetricallyWhenStopped()
        {
            var pose = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Climbing, 0f, 0f, 0f, 14f);

            Assert.AreEqual(14f, pose.TorsoLeanDeg, 0.01f);
            Assert.AreEqual(14f, pose.HeadTiltDeg, 0.01f);
            Assert.AreEqual(82f, pose.FrontArmDeg, 0.01f);
            Assert.AreEqual(156f, pose.BackArmDeg, 0.01f);
            Assert.AreEqual(78f, pose.FrontLegDeg, 0.01f);
            Assert.AreEqual(-104f, pose.FrontKneeDeg, 0.01f);
            Assert.AreEqual(96f, pose.BackLegDeg, 0.01f);
            Assert.AreEqual(-124f, pose.BackKneeDeg, 0.01f);
            Assert.AreEqual(PicnicYunaExpression.Happy, pose.Expression);
        }

        [TestCase(-220f, 14f)]
        [TestCase(-220f, 42f)]
        [TestCase(220f, 14f)]
        [TestCase(220f, 42f)]
        public void ClimbRigAlternatesWithoutFoldingTheHandsBehindTheHead(float velocity, float distance)
        {
            var pose = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Climbing, 0f, velocity, 0f, distance);

            Assert.LessOrEqual(pose.FrontArmDeg + pose.FrontElbowDeg, 160f);
            Assert.LessOrEqual(pose.BackArmDeg, 160f);
            Assert.LessOrEqual(pose.BackArmDeg + pose.BackElbowDeg, 164f);
            Assert.AreEqual(distance == 14f ? 108f : 56f, pose.FrontArmDeg, 0.001f);
            Assert.AreEqual(distance == 14f ? 138f : 160f, pose.BackArmDeg, 0.001f);
        }

        [Test]
        public void ClimbContactsAlternatePlantedSupportWithDoubleSupportBridgeAndClearRestSeparation()
        {
            var rest = DreamWorldYunaMotion.EvaluateClimbContacts(14f, 0f, 0f);
            Assert.IsTrue(rest.FrontHandPlanted && rest.BackHandPlanted);
            Assert.Greater(rest.BackHandHeight - rest.FrontHandHeight, 0.25f,
                "High and low hands must have unmistakable vertical separation at rest.");

            // Phase 0.15 (climb up): back hand planted while front hand reaches
            var phaseA = DreamWorldYunaMotion.EvaluateClimbContacts(DreamWorldYunaMotion.ClimbCycleStride * 0.15f, -200f, 0f);
            Assert.IsTrue(phaseA.BackHandPlanted);
            Assert.IsFalse(phaseA.FrontHandPlanted);

            // Phase 0.42 (double support bridge before releasing planted hand)
            var bridge = DreamWorldYunaMotion.EvaluateClimbContacts(DreamWorldYunaMotion.ClimbCycleStride * 0.42f, -200f, 0f);
            Assert.IsTrue(bridge.FrontHandPlanted && bridge.BackHandPlanted);

            // Phase 0.65 (climb up): front hand planted while back hand reaches higher
            var phaseB = DreamWorldYunaMotion.EvaluateClimbContacts(DreamWorldYunaMotion.ClimbCycleStride * 0.65f, -200f, 0f);
            Assert.IsTrue(phaseB.FrontHandPlanted);
            Assert.IsFalse(phaseB.BackHandPlanted);
        }

        [Test]
        public void StalkProfileTracksBladeWidthAndStemCurvatureFromTopToBottom()
        {
            DreamWorldStalkSlice upperBlade = DreamWorldStalkProfile.Evaluate(0.75f);
            DreamWorldStalkSlice lowerStem = DreamWorldStalkProfile.Evaluate(-0.80f);

            Assert.Greater(upperBlade.HalfDepthZ, lowerStem.HalfDepthZ * 1.5f,
                "Upper leaf blade must be significantly wider/deeper than the lower skinny stem.");
            Assert.Greater(System.Math.Abs(upperBlade.CenterX - lowerStem.CenterX), 0.05f,
                "Stalk profile must capture real horizontal curvature between lower stem and upper blade.");
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void OpeningEndsOnClearingAndFirstStalkRemainsReachable(int rate)
        {
            var sim = new DreamWorldSimulation();
            float dt = 1f / rate;
            for (int i = 0; i < rate * 40 && sim.Phase == DreamWorldPhase.Opening; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
            }

            Assert.IsTrue(sim.Opening.IsFinished);
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            Assert.AreEqual(0, sim.SupportIndex);
            Assert.AreEqual(sim.Layout.Platforms[0].Top, sim.Y);

            for (int i = 0; i < rate * 6 && sim.Phase != DreamWorldPhase.Climbing; i++)
            {
                bool jump = sim.Phase == DreamWorldPhase.Grounded && sim.X >= 355f;
                sim.Step(new DreamWorldInput(1f, 0f, jump), dt);
            }

            Assert.AreEqual("grass-0-0", sim.CurrentClimber?.Id);
        }

        [Test]
        public void OpeningTimelineUsesGlobalReadingPolicyAndAuthoredSilentActions()
        {
            Assert.AreEqual(7, DreamWorldOpeningTimeline.Beats.Count);
            float expectedDuration = 0f;
            foreach (DreamWorldBeat beat in DreamWorldOpeningTimeline.Beats)
            {
                expectedDuration += beat.HasDialogue ? DialogueCommandContract.ReadingSeconds(beat.Text) : beat.Duration;
            }
            Assert.AreEqual(expectedDuration, DreamWorldOpeningTimeline.TotalDuration, 0.01f);

            var timeline = new DreamWorldOpeningTimeline();
            Assert.IsFalse(timeline.MusicStarted);
            for (int i = 0; i < 6; i++)
            {
                float hold = timeline.Current.HasDialogue ? DialogueCommandContract.MinimumAdvanceSeconds : timeline.Current.Duration;
                timeline.Tick(hold + 0.05f, true);
            }

            Assert.IsTrue(timeline.MusicStarted);
            timeline.Tick(4.1f, true);
            Assert.IsTrue(timeline.IsFinished);
        }

        [Test]
        public void JumpCannotAdvanceDialogueButDedicatedAdvanceCan()
        {
            var sim = new DreamWorldSimulation();
            sim.Step(DreamWorldInput.None, DreamWorldOpeningTimeline.Beats[0].Duration + 0.01f);
            int firstDialogue = sim.Opening.BeatIndex;
            sim.Step(new DreamWorldInput(0f, 0f, true), 0.21f);
            Assert.AreEqual(firstDialogue, sim.Opening.BeatIndex);
            sim.Step(new DreamWorldInput(0f, 0f, false, advancePressed: true), 0.01f);
            Assert.AreEqual(firstDialogue + 1, sim.Opening.BeatIndex);
            Assert.AreEqual(DreamWorldPhase.Opening, sim.Phase);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void OpeningAdvancesAutomaticallyAfterGlobalReadingTime(int rate)
        {
            var timeline = new DreamWorldOpeningTimeline();
            timeline.Tick(timeline.Current.Duration + 0.01f, false);
            float reading = DialogueCommandContract.ReadingSeconds(timeline.Current.Text);
            float dt = 1f / rate;
            while (timeline.BeatElapsed + dt < reading)
            {
                Assert.IsFalse(timeline.Tick(dt, false));
            }
            Assert.IsTrue(timeline.Tick(dt + 0.001f, false));
            Assert.AreEqual(2, timeline.BeatIndex);
        }

        [Test]
        public void WakeScreamCannotBeSkippedAndRejectedCommandsDoNotFreezeItsClock()
        {
            var timeline = new DreamWorldNightmareWakeTimeline();
            float dt = 1f / 120f;
            while (timeline.BeatElapsed + dt < DreamWorldNightmareWakeTimeline.MandatoryScreamHoldSeconds)
            {
                Assert.IsFalse(timeline.Step(dt, true));
                Assert.AreEqual(0, timeline.BeatIndex);
            }
            timeline.Step(dt + 0.001f, true);
            Assert.AreEqual(1, timeline.BeatIndex);
            timeline.Step(0.1f, true);
            Assert.AreEqual(1, timeline.BeatIndex, "Every new dialogue also respects the shared minimum.");
        }

        [Test]
        public void RetryRequiresDedicatedConfirmationInsteadOfJumpOrAdvance()
        {
            var sim = new DreamWorldSimulation(skipOpening: true) { UsesCameraFallBoundary = true };
            for (int i = 0; i < 360; i++)
            {
                sim.Step(new DreamWorldInput(-1f, 0f, false), 1f / 60f);
            }
            sim.ResolveFallBoundary(true);
            Assert.AreEqual(DreamWorldPhase.GameOver, sim.Phase);
            sim.Step(new DreamWorldInput(0f, 0f, true, advancePressed: true), 0.6f);
            Assert.AreEqual(DreamWorldPhase.GameOver, sim.Phase);
            sim.Step(new DreamWorldInput(0f, 0f, false, advancePressed: false, confirmPressed: true), 0.01f);
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            Assert.AreEqual(0f, sim.VelocityY, "Retry must not also jump on the restored checkpoint.");
        }

        [Test]
        public void LayoutMatchesDocument06CountsAndCheckpoints()
        {
            DreamWorldLayoutSpec layout = DreamWorldLayout.Build(false);
            Assert.AreEqual(9, layout.Sections.Count);
            Assert.AreEqual(8, layout.Platforms.Count);
            Assert.AreEqual(4, layout.Beetles.Count);
            Assert.AreEqual(6, layout.Spiders.Count);
            Assert.AreEqual(21, layout.Thorns.Count);
            Assert.AreEqual(8, layout.CoverRocks.Count);
            Assert.AreEqual(4, layout.MudPools.Count);
            Assert.AreEqual(360f, layout.Thorns[0].Gap, 0.01f);
            Assert.AreEqual(360f, layout.Thorns[7].Gap, 0.01f);
            Assert.AreEqual(400f, layout.Thorns[8].Gap, 0.01f);
            Assert.AreEqual(DreamWorldPlatformKind.TakeoffBranch,
                layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex).Kind);
            Assert.AreEqual(DreamWorldPlatformKind.MudGround,
                layout.FindCheckpoint(DreamWorldConfig.MudEscapeCheckpointIndex).Kind);

            DreamWorldLayoutSpec easy = DreamWorldLayout.Build(true);
            Assert.AreEqual(480f, easy.Thorns[0].Gap, 0.01f);
            Assert.AreEqual(520f, easy.Thorns[8].Gap, 0.01f);
        }

        [Test]
        public void ThornCorridorMatchesBalancedWaveAndHasNoInvisibleBounds()
        {
            DreamWorldLayoutSpec layout = DreamWorldLayout.Build();
            Assert.AreEqual(21, layout.Thorns.Count);

            for (int i = 0; i < layout.Thorns.Count; i++)
            {
                DreamWorldThornPairSpec current = layout.Thorns[i];
                Assert.AreEqual(29228f + (i * 480f), current.X, 0.01f);
                Assert.GreaterOrEqual(current.UpperLength, 1200f);
                Assert.GreaterOrEqual(current.LowerLength, 1200f);
                Assert.LessOrEqual(current.UpperHalfThickness, 30f);
                Assert.LessOrEqual(current.LowerHalfThickness, 30f);

                if (i > 0)
                {
                    DreamWorldThornPairSpec previous = layout.Thorns[i - 1];
                    Assert.LessOrEqual(System.Math.Abs(current.CenterY - previous.CenterY), 260f,
                        "Balanced roller-coaster corridor caps center steps at 260u so the maneuver stays near 63% of the interval.");
                }
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void LastSpiderLeapLandsOnTakeoffBranchBeforeLeafGlide(int rate)
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.GlideCheckpointIndex - 1, easy: true);
            DreamWorldSpiderSpec lastSpider = sim.Layout.Spiders[^1];
            bool leftLastWebByJump = false;
            bool leafHintRaised = false;
            sim.MessageRaised += message =>
            {
                if (message == DreamWorldSimulation.LeafHint)
                {
                    leafHintRaised = true;
                }
            };

            float dt = 1f / rate;
            for (int i = 0; i < rate * 45 && sim.CheckpointIndex < DreamWorldConfig.GlideCheckpointIndex && sim.Falls == 0; i++)
            {
                bool jumpingFromLastWeb = sim.Phase == DreamWorldPhase.Climbing
                    && sim.ClimberIndex == lastSpider.ClimberIndex;
                DreamWorldInput input = DreamWorldQaPilot.ComputeInput(sim);
                sim.Step(input, dt);
                if (jumpingFromLastWeb && input.JumpPressed && sim.Phase == DreamWorldPhase.Airborne)
                {
                    leftLastWebByJump = true;
                }
            }

            DreamWorldPlatformSpec branch = sim.Layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex);
            Assert.IsTrue(leftLastWebByJump, "Yuna should jump away from the final spider toward the branch.");
            Assert.AreEqual(DreamWorldConfig.GlideCheckpointIndex, sim.CheckpointIndex);
            Assert.AreEqual(DreamWorldPlatformKind.TakeoffBranch, branch.Kind);
            Assert.AreEqual(DreamWorldSupportKind.Platform, sim.SupportKind);
            Assert.AreEqual(sim.Layout.Platforms.IndexOf(branch), sim.SupportIndex);
            Assert.That(sim.X, Is.InRange(branch.Left, branch.Right));
            Assert.AreEqual(DreamWorldPhase.GlideApproach, sim.Phase);
            Assert.IsTrue(leafHintRaised, "Landing on the branch should introduce the nearby glider leaf.");

            for (int i = 0; i < rate * 10 && sim.Phase == DreamWorldPhase.GlideApproach; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), dt);
            }

            Assert.AreEqual(DreamWorldPhase.GlideGust, sim.Phase);
            Assert.LessOrEqual(System.Math.Abs(sim.X - DreamWorldConfig.GlideApproachTipX), 55f);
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
        public void WebQaPilotCompletesTheEntireStageWithoutFalls()
        {
            var sim = new DreamWorldSimulation(easyMode: true);
            const float dt = DreamWorldQaPilot.StepSeconds;
            for (int i = 0; i < 320f / dt && sim.Falls == 0 && sim.Phase != DreamWorldPhase.Finished; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), dt);
            }

            Assert.AreEqual(0, sim.Falls, $"Fall at X={sim.X}, Y={sim.Y}.");
            Assert.AreEqual(DreamWorldPhase.Finished, sim.Phase);
            Assert.AreEqual(DreamWorldConfig.MudEscapeCheckpointIndex, sim.CheckpointIndex);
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

        [TestCase(30, false)]
        [TestCase(60, false)]
        [TestCase(120, false)]
        [TestCase(30, true)]
        [TestCase(60, true)]
        [TestCase(120, true)]
        public void QaPilotCrossesEveryBreakingStalkAndReachesTheSecondPlatform(int rate, bool easyMode)
        {
            var sim = new DreamWorldSimulation(easyMode: easyMode, skipOpening: true);
            float dt = 1f / rate;
            for (int i = 0; i < rate * 60 && sim.CheckpointIndex < 0 && sim.Falls == 0; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), dt);
            }

            Assert.AreEqual(0, sim.Falls, $"Fall at X={sim.X}, Y={sim.Y}.");
            Assert.AreEqual(0, sim.CheckpointIndex);
            Assert.AreEqual(DreamWorldSupportKind.Platform, sim.SupportKind);
            Assert.AreEqual("rest-0", sim.Layout.Platforms[sim.SupportIndex].Id);
            for (int i = 0; i < sim.Layout.Climbers.Count; i++)
            {
                Assert.AreEqual(sim.Layout.Climbers[i].BreaksOnGrab, sim.ClimberBreakAge(i) >= 0f,
                    sim.Layout.Climbers[i].Id);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void JumpRemainsAvailableOnTheLastVisibleFrameOfAFallingStalk(int rate)
        {
            var sim = new DreamWorldSimulation(skipOpening: true) { UsesCameraFallBoundary = true };
            float dt = 1f / rate;
            ReachFirstBreakingStalk(sim, dt);
            int index = sim.ClimberIndex;
            for (int i = 0; i < rate * 2; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                sim.ResolveFallBoundary(false);
            }

            Assert.IsTrue(sim.IsOnFallingClimber);
            Assert.AreEqual(index, sim.ClimberIndex);
            Assert.Greater(sim.ClimberDrop(index), 0f);
            sim.Step(new DreamWorldInput(1f, 0f, true), dt);
            sim.ResolveFallBoundary(true);

            Assert.AreEqual(DreamWorldPhase.Airborne, sim.Phase);
            Assert.AreEqual(-1, sim.ClimberIndex);
            Assert.Less(sim.VelocityY, 0f);
            Assert.AreEqual(0, sim.Falls);
        }

        [TestCase(false, DreamWorldPhase.GameOver)]
        [TestCase(true, DreamWorldPhase.Grounded)]
        public void FallingStalkEndsTheAttemptWhenItLeavesTheFrame(bool easy, DreamWorldPhase expected)
        {
            var sim = new DreamWorldSimulation(easyMode: easy, skipOpening: true) { UsesCameraFallBoundary = true };
            ReachFirstBreakingStalk(sim, 1f / 60f);
            sim.ResolveFallBoundary(false);
            Assert.IsTrue(sim.IsOnFallingClimber);
            sim.ResolveFallBoundary(true);
            Assert.AreEqual(expected, sim.Phase);
            Assert.AreEqual(1, sim.Falls);
        }

        private static void ReachFirstBreakingStalk(DreamWorldSimulation sim, float dt)
        {
            for (int i = 0; i < 40f / dt && !sim.IsOnFallingClimber && sim.Falls == 0; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), dt);
            }

            Assert.IsTrue(sim.IsOnFallingClimber);
        }

        [Test]
        public void MissingTheJumpDropsYunaAndRetryRestoresTheStalk()
        {
            var sim = new DreamWorldSimulation(skipOpening: true);
            const float dt = 1f / 60f;
            ReachFirstBreakingStalk(sim, dt);
            int index = sim.ClimberIndex;
            float yAtGrab = sim.Y;
            float leanAtGrab = sim.ClimberLean(index);

            for (int i = 0; i < 24; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
            }

            Assert.AreEqual(index, sim.ClimberIndex);
            Assert.AreEqual(sim.ClimberDrop(index), sim.Y - yAtGrab, 0.01f);
            Assert.Greater(sim.ClimberLean(index), leanAtGrab);
            Assert.AreEqual(sim.ClimberXAt(index, sim.Y), sim.X, 0.01f);

            for (int i = 0; i < 240 && sim.Falls == 0; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
            }

            Assert.AreEqual(DreamWorldPhase.GameOver, sim.Phase);
            Assert.AreEqual(-1, sim.ClimberIndex);
            Assert.Greater(sim.ClimberDrop(index), 0f);
            sim.RetryFromCheckpoint();
            Assert.AreEqual(0f, sim.ClimberDrop(index));
            Assert.Less(sim.ClimberBreakAge(index), 0f);
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
        }

        [Test]
        public void SilkFollowsTheSpiderAndRetractsAtTheCeiling()
        {
            var layout = DreamWorldLayout.Build();
            var spider = layout.Spiders[0];
            var web = layout.Climbers[spider.ClimberIndex];
            Assert.AreEqual(DreamWorldConfig.SpiderHighY, spider.YAt(8f));
            Assert.Greater(web.Top, spider.YAt(8f), "Climb limit must stay below the hidden silk anchor.");
            Assert.IsFalse(spider.HasSilkAt(8f));
            Assert.IsTrue(spider.HasSilkAt(0.9f));
            Assert.Greater(spider.YAt(1.4f), spider.YAt(0.9f));
            Assert.AreEqual(spider.YAt(1.8f), spider.YAt(DreamWorldSpiderRhythm.RetractionStart), 0.01f);
            Assert.Less(spider.YAt(3.75f), spider.YAt(3.4f));

            var launchPlatform = layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex);
            var finalWeb = layout.Climbers[layout.Spiders[^1].ClimberIndex];
            Assert.GreaterOrEqual(launchPlatform.Left - finalWeb.BaseX, 150f);
            Assert.Less(DreamWorldConfig.GlideApproachTipX, launchPlatform.Right);
        }

        [Test]
        public void YunaStopsClimbingAtTheVisibleLimitWhileTheSilkIsStillExtended()
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.GlideCheckpointIndex - 1, time: 2f);
            var spider = sim.Layout.Spiders[0];
            var web = sim.Layout.Climbers[spider.ClimberIndex];
            float highestFeet = web.Top + DreamWorldConfig.YunaBodyHeight;
            SetState(sim, nameof(sim.X), web.BaseX);
            SetState(sim, nameof(sim.Y), highestFeet + 15f);
            SetState(sim, nameof(sim.Phase), DreamWorldPhase.Airborne);
            sim.Step(DreamWorldInput.None, 1f / 60f);
            Assert.AreEqual(spider.ClimberIndex, sim.ClimberIndex);

            for (int i = 0; i < 30; i++)
            {
                sim.Step(new DreamWorldInput(0f, 1f, false), 1f / 60f);
            }

            Assert.AreEqual(DreamWorldPhase.Climbing, sim.Phase);
            Assert.AreEqual(highestFeet, sim.Y, 0.01f);
            Assert.IsTrue(spider.HasSilkAt(sim.Time));
        }

        [Test]
        public void LeafWaitsForPickupAndGustLiftsYunaFromThePlatform()
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.GlideCheckpointIndex);
            const float dt = 1f / 60f;
            var platform = sim.Layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex);
            for (int i = 0; i < 60; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
            }

            Assert.AreEqual(DreamWorldPhase.GlideApproach, sim.Phase);
            Assert.AreEqual(platform.Top, sim.Y);

            for (int i = 0; i < 100; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
            }

            Assert.AreEqual(DreamWorldPhase.GlideApproach, sim.Phase);
            sim.Step(new DreamWorldInput(0f, 0f, true), dt);
            Assert.AreEqual(DreamWorldPhase.GlideGust, sim.Phase);
            float pickupX = sim.X;
            sim.Step(DreamWorldInput.None, 0.5f);
            Assert.Greater(sim.X, pickupX);
            Assert.Less(sim.Y, platform.Top);
            sim.Step(DreamWorldInput.None, 0.7f);
            Assert.AreEqual(DreamWorldPhase.Gliding, sim.Phase);
            Assert.AreEqual(DreamWorldConfig.GlideStartX, sim.X);
        }

        [TestCase(30, false, 0f)]
        [TestCase(60, false, 3f)]
        [TestCase(120, false, 6f)]
        [TestCase(30, true, 6f)]
        [TestCase(60, true, 0f)]
        [TestCase(120, true, 3f)]
        public void QaCrossesRetractingSilkAndFinishesTheGlide(int rate, bool easy, float initialTime)
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.GlideCheckpointIndex - 1, easy, initialTime);
            // Orcamento de 230s: o voo Easy balanceado dura 65s e o ponto de partida
            // recuou para o rest-2 (checkpoint nao-vital removido), somando as abelhas;
            // as assercoes nao mudam.
            for (int i = 0; i < rate * 230 && sim.Falls == 0 && sim.Phase != DreamWorldPhase.Finished; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), 1f / rate);
            }

            Assert.AreEqual(0, sim.Falls, $"Fall at X={sim.X}, Y={sim.Y}, t={sim.Time}.");
            Assert.AreEqual(DreamWorldPhase.Finished, sim.Phase);
        }

        private static DreamWorldSimulation StartAtCheckpoint(int checkpoint, bool easy = false, float time = 0f)
        {
            var sim = new DreamWorldSimulation(easyMode: easy, skipOpening: true);
            sim.Step(DreamWorldInput.None, time);
            typeof(DreamWorldSimulation).GetProperty(nameof(DreamWorldSimulation.CheckpointIndex)).SetValue(sim, checkpoint);
            sim.RetryFromCheckpoint();
            return sim;
        }

        [TestCase(DreamWorldSupportKind.Beetle, 30)]
        [TestCase(DreamWorldSupportKind.Beetle, 60)]
        [TestCase(DreamWorldSupportKind.Beetle, 120)]
        [TestCase(DreamWorldSupportKind.Bee, 30)]
        [TestCase(DreamWorldSupportKind.Bee, 60)]
        [TestCase(DreamWorldSupportKind.Bee, 120)]
        public void InsectLandingAndWalkingFollowThePaintedBack(DreamWorldSupportKind kind, int rate)
        {
            var sim = new DreamWorldSimulation(skipOpening: true);
            bool beetle = kind == DreamWorldSupportKind.Beetle;
            var profile = beetle ? DreamWorldInsectSupport.Beetle : DreamWorldInsectSupport.Bee;
            DreamWorldPoint pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
            float offset = profile.Left + 8f;
            SetState(sim, nameof(sim.X), pose.X + offset);
            SetState(sim, nameof(sim.Y), pose.Y + profile.TopAt(offset) - 20f);
            SetState(sim, nameof(sim.Phase), DreamWorldPhase.Airborne);

            float dt = 1f / rate;
            for (int i = 0; i < rate && sim.Phase == DreamWorldPhase.Airborne; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
            }

            Assert.AreEqual(kind, sim.SupportKind);
            pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
            Assert.AreEqual(pose.Y + profile.TopAt(sim.X - pose.X), sim.Y, 0.01f);

            for (int i = 0; i < rate; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
            }

            pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
            Assert.AreEqual(offset, sim.X - pose.X, 0.015f);
            Assert.AreEqual(pose.Y + profile.TopAt(offset), sim.Y, 0.015f);

            float firstHeight = sim.Y - pose.Y;
            float highestContact = firstHeight;
            while (sim.Phase == DreamWorldPhase.Grounded)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
                if (sim.Phase == DreamWorldPhase.Grounded)
                {
                    pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
                    Assert.AreEqual(pose.Y + profile.TopAt(sim.X - pose.X), sim.Y, 0.01f);
                    highestContact = System.Math.Min(highestContact, sim.Y - pose.Y);
                }
            }

            Assert.Greater(firstHeight - highestContact, 5f);
            Assert.AreEqual(DreamWorldSupportKind.None, sim.SupportKind);
        }

        private static void SetState(DreamWorldSimulation simulation, string property, object value)
        {
            typeof(DreamWorldSimulation).GetProperty(property).SetValue(simulation, value);
        }

        [Test]
        public void BeetlesMaintainFairJumpSpacingWithoutOverlap()
        {
            DreamWorldLayoutSpec layout = DreamWorldLayout.Build(false);
            Assert.AreEqual(4, layout.Beetles.Count);

            float maxLevelJump = DreamWorldConfig.WalkSpeed * (2f * DreamWorldConfig.GroundJumpImpulse / DreamWorldConfig.Gravity);
            for (int i = 0; i < layout.Beetles.Count - 1; i++)
            {
                float centerGap = layout.Beetles[i + 1].StartX - layout.Beetles[i].EndX;
                var profile = DreamWorldInsectSupport.Beetle;
                float edgeGap = centerGap + profile.Left - profile.Right;
                Assert.GreaterOrEqual(edgeGap, 100f, $"Beetle {i} and {i + 1} should not overlap or crowd each other.");
                Assert.LessOrEqual(edgeGap, maxLevelJump * 0.80f, $"Beetle {i} to {i + 1} gap should remain a fair jump.");
            }
        }

        [Test]
        public void MobileCameraFraming_PortraitPullsBackToKeepNextSupportVisible()
        {
            float portraitAspect = 390f / 844f;
            float landscapeAspect = 844f / 390f;

            DreamWorldMobileCameraFrame portraitClimb = DreamWorldMobileCameraFraming.Evaluate(
                DreamWorldPhase.Climbing, 2.8f, 1.2f, -12.0f, portraitAspect);
            DreamWorldMobileCameraFrame landscapeClimb = DreamWorldMobileCameraFraming.Evaluate(
                DreamWorldPhase.Climbing, 2.8f, 1.2f, -12.0f, landscapeAspect);

            Assert.Less(portraitClimb.DistanceZ, landscapeClimb.DistanceZ,
                "Portrait mobile camera should pull further back than landscape to keep next grass stalk visible.");
            Assert.GreaterOrEqual(portraitClimb.VisibleWorldWidth, 7.2f);
            Assert.IsTrue(float.IsFinite(portraitClimb.LookAheadX) && float.IsFinite(portraitClimb.OffsetY));

            DreamWorldMobileCameraFrame portraitGlide = DreamWorldMobileCameraFraming.Evaluate(
                DreamWorldPhase.Gliding, 4.2f, 0.6f, -13.5f, portraitAspect);
            Assert.Less(portraitGlide.DistanceZ, -13.5f,
                "Portrait glide framing should widen view for upcoming thorn pairs.");
        }

        private static void LandOnInsectForTest(DreamWorldSimulation sim, bool beetle, float offset, float dt)
        {
            var profile = beetle ? DreamWorldInsectSupport.Beetle : DreamWorldInsectSupport.Bee;
            DreamWorldPoint pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
            SetState(sim, nameof(DreamWorldSimulation.Phase), DreamWorldPhase.Airborne);
            SetState(sim, nameof(DreamWorldSimulation.SupportKind), DreamWorldSupportKind.None);
            SetState(sim, nameof(DreamWorldSimulation.X), pose.X + offset);
            SetState(sim, nameof(DreamWorldSimulation.Y), pose.Y + profile.TopAt(offset) - 8f);
            SetState(sim, nameof(DreamWorldSimulation.VelocityX), 0f);
            SetState(sim, nameof(DreamWorldSimulation.VelocityY), 160f);

            for (int i = 0; i < 20 && sim.Phase == DreamWorldPhase.Airborne; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
            }

            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            Assert.AreEqual(beetle ? DreamWorldSupportKind.Beetle : DreamWorldSupportKind.Bee, sim.SupportKind);
        }

        [TestCase(true, 128f)]
        [TestCase(false, 132f)]
        public void YunaLandsDirectlyOnInsectHeadBeyondLegacyLimit(bool beetle, float headOffsetFromArt)
        {
            var sim = new DreamWorldSimulation(false, true);
            const float dt = 1f / 60f;
            LandOnInsectForTest(sim, beetle, headOffsetFromArt, dt);

            // Remains supported at rest on the head
            for (int i = 0; i < 15; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            }
        }

        [TestCase(true, 128f)]
        [TestCase(false, 132f)]
        public void YunaWalksRearToHeadStopsReversesAndNeverLosesSupport(bool beetle, float targetHeadOffset)
        {
            var sim = new DreamWorldSimulation(false, true);
            const float dt = 1f / 60f;
            var profile = beetle ? DreamWorldInsectSupport.Beetle : DreamWorldInsectSupport.Bee;
            float startOffset = profile.Left + 8f;
            LandOnInsectForTest(sim, beetle, startOffset, dt);

            // Walk forward to head beyond legacy limit
            DreamWorldPoint pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
            int guard = 0;
            while (guard++ < 300)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
                pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
                Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase, "Lost support walking forward across body-head junction.");
                float offset = sim.X - pose.X;
                Assert.AreEqual(pose.Y + profile.TopAt(offset), sim.Y, 0.05f);
                if (offset >= targetHeadOffset)
                {
                    break;
                }
            }

            Assert.GreaterOrEqual(sim.X - pose.X, targetHeadOffset);

            // Stop on the head, then reverse back across the junction to the rear
            for (int i = 0; i < 10; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            }

            guard = 0;
            while (guard++ < 300)
            {
                sim.Step(new DreamWorldInput(-1f, 0f, false), dt);
                pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
                Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase, "Lost support walking backward across head-body junction.");
                float offset = sim.X - pose.X;
                Assert.AreEqual(pose.Y + profile.TopAt(offset), sim.Y, 0.05f);
                if (offset <= startOffset)
                {
                    break;
                }
            }

            Assert.LessOrEqual(sim.X - pose.X, startOffset);
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void BothInsectEdgesSupportAndAllowJumpInsideAndFallImmediatelyOutside(bool beetle, bool frontEdge)
        {
            const float dt = 1f / 60f;
            var profile = beetle ? DreamWorldInsectSupport.Beetle : DreamWorldInsectSupport.Bee;
            float insideOffset = frontEdge ? profile.Right - 1f : profile.Left + 1f;
            float dir = frontEdge ? 1f : -1f;

            // 1. Inside edge: remains grounded and can jump from the last valid support point
            var simJump = new DreamWorldSimulation(false, true);
            LandOnInsectForTest(simJump, beetle, insideOffset, dt);
            simJump.Step(DreamWorldInput.None, dt);
            Assert.AreEqual(DreamWorldPhase.Grounded, simJump.Phase);
            simJump.Step(new DreamWorldInput(0f, 0f, true), dt);
            Assert.AreEqual(DreamWorldPhase.Airborne, simJump.Phase);
            Assert.Less(simJump.VelocityY, 0f);

            // 2. Stepping past edge without jumping: immediately begins falling
            var simFall = new DreamWorldSimulation(false, true);
            LandOnInsectForTest(simFall, beetle, insideOffset, dt);
            simFall.Step(new DreamWorldInput(dir, 0f, false), dt);
            Assert.AreEqual(DreamWorldPhase.Airborne, simFall.Phase);
            Assert.AreEqual(DreamWorldSupportKind.None, simFall.SupportKind);
        }

        [TestCase(true, 158f)]
        [TestCase(false, 160f)]
        [TestCase(false, -72f)]
        public void AntennaeAndAppendagesOutsideBodyDoNotSupportYuna(bool beetle, float appendageOffset)
        {
            var sim = new DreamWorldSimulation(false, true);
            const float dt = 1f / 60f;
            DreamWorldPoint pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);

            SetState(sim, nameof(DreamWorldSimulation.Phase), DreamWorldPhase.Airborne);
            SetState(sim, nameof(DreamWorldSimulation.SupportKind), DreamWorldSupportKind.None);
            SetState(sim, nameof(DreamWorldSimulation.X), pose.X + appendageOffset);
            SetState(sim, nameof(DreamWorldSimulation.Y), pose.Y + 20f);
            SetState(sim, nameof(DreamWorldSimulation.VelocityX), 0f);
            SetState(sim, nameof(DreamWorldSimulation.VelocityY), 180f);

            for (int i = 0; i < 30; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                Assert.AreEqual(DreamWorldSupportKind.None, sim.SupportKind,
                    "Transparent area, antenna, or rear appendage must not support Yuna.");
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void JumpingUpThroughInsectPreservesOneWayPassThrough(bool beetle)
        {
            var sim = new DreamWorldSimulation(false, true);
            const float dt = 1f / 60f;
            var profile = beetle ? DreamWorldInsectSupport.Beetle : DreamWorldInsectSupport.Bee;
            DreamWorldPoint pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);

            SetState(sim, nameof(DreamWorldSimulation.Phase), DreamWorldPhase.Airborne);
            SetState(sim, nameof(DreamWorldSimulation.SupportKind), DreamWorldSupportKind.None);
            SetState(sim, nameof(DreamWorldSimulation.X), pose.X + 20f);
            SetState(sim, nameof(DreamWorldSimulation.Y), pose.Y + profile.TopAt(20f) + 40f);
            SetState(sim, nameof(DreamWorldSimulation.VelocityX), 0f);
            SetState(sim, nameof(DreamWorldSimulation.VelocityY), -420f);

            for (int i = 0; i < 12; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                Assert.AreEqual(DreamWorldPhase.Airborne, sim.Phase);
                Assert.AreEqual(DreamWorldSupportKind.None, sim.SupportKind);
            }
        }

        [TestCase(true, 30)]
        [TestCase(true, 60)]
        [TestCase(true, 120)]
        [TestCase(false, 30)]
        [TestCase(false, 60)]
        [TestCase(false, 120)]
        public void MovingInsectCarriesStandingAndWalkingYunaWithoutDroppingFrames(bool beetle, int rate)
        {
            var sim = new DreamWorldSimulation(false, true);
            float dt = 1f / rate;
            var profile = beetle ? DreamWorldInsectSupport.Beetle : DreamWorldInsectSupport.Bee;
            float startOffset = profile.Left + 15f;
            LandOnInsectForTest(sim, beetle, startOffset, dt);
            DreamWorldPoint pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);

            // Stand still long enough for beetle flight takeoff and bee oscillation
            int standFrames = (int)(rate * 2.0f);
            for (int i = 0; i < standFrames; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
                Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
                Assert.AreEqual(startOffset, sim.X - pose.X, 0.05f);
                Assert.AreEqual(pose.Y + profile.TopAt(startOffset), sim.Y, 0.05f);
            }

            // Walk across the moving insect all the way onto its head without dropping a frame
            float targetOffset = beetle ? 128f : 132f;
            int guard = 0;
            while (guard++ < rate * 4)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
                pose = beetle ? sim.BeetlePosition(0) : sim.BeePosition(0);
                Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
                float offset = sim.X - pose.X;
                Assert.AreEqual(pose.Y + profile.TopAt(offset), sim.Y, 0.05f);
                if (offset >= targetOffset)
                {
                    break;
                }
            }

            Assert.GreaterOrEqual(sim.X - pose.X, targetOffset);
        }

        [Test]
        public void CockroachEscape_RockCoverProtectsYunaFromSpotlight()
        {
            var sim = new DreamWorldSimulation(easyMode: false, skipOpening: true, initialCheckpointIndex: DreamWorldConfig.MudEscapeCheckpointIndex);
            DreamWorldCoverRockSpec firstRock = sim.Layout.CoverRocks[0];
            const float dt = 1f / 60f;

            // Walk to the center of the first boulder.
            for (int i = 0; i < 300 && sim.X < firstRock.CenterX; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
            }

            Assert.IsTrue(sim.IsHiddenBehindRock, "Yuna should be hidden behind the first boulder.");

            // Wait through two full spotlight sweeps behind the boulder: must never be spotted.
            bool beamPassedOverRock = false;
            for (int i = 0; i < 60 * 12; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                if (System.Math.Abs(sim.X - sim.CockroachBeamX) <= sim.CockroachBeamHalfWidth)
                {
                    beamPassedOverRock = true;
                }

                Assert.AreEqual(0f, sim.CockroachDetectionLevel, "Rock cover must block cockroach detection.");
                Assert.AreEqual(0, sim.Falls);
            }

            Assert.IsTrue(beamPassedOverRock, "Spotlight must sweep across the boulder position.");
        }

        [Test]
        public void CockroachEscape_ExposedYunaInSpotlightGetsSpottedAndTriggersGameOver()
        {
            var sim = new DreamWorldSimulation(easyMode: false, skipOpening: true, initialCheckpointIndex: DreamWorldConfig.MudEscapeCheckpointIndex);
            float exposedGapX = sim.Layout.CoverRocks[0].Right + 110f;
            const float dt = 1f / 60f;

            for (int i = 0; i < 600 && sim.X < exposedGapX && sim.Phase != DreamWorldPhase.GameOver; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
            }

            for (int i = 0; i < 60 * 10 && sim.Phase != DreamWorldPhase.GameOver; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
            }

            Assert.AreEqual(DreamWorldPhase.GameOver, sim.Phase, "Standing exposed in the mud gap should be spotted by the cockroach.");
            Assert.GreaterOrEqual(sim.Falls, 1);
        }

        [Test]
        public void CockroachEscape_MudPoolDiveProtectsFromSpotlightAndConsumesBreath()
        {
            var sim = new DreamWorldSimulation(easyMode: false, skipOpening: true, initialCheckpointIndex: DreamWorldConfig.MudEscapeCheckpointIndex);
            DreamWorldMudPoolSpec firstPool = sim.Layout.MudPools[0];
            const float dt = 1f / 60f;

            // Use QA pilot to reach and enter the first mud pool safely (mandatory MudEnter -> splash -> MudSubmerged).
            int splashesBefore = sim.MudSplashCount;
            bool sawMudEnter = false;
            bool sawSubmerged = false;
            for (int i = 0; i < 60 * 45 && sim.X < firstPool.CenterX; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), dt);
                if (sim.Phase == DreamWorldPhase.MudEnter)
                {
                    sawMudEnter = true;
                }
            }

            Assert.AreEqual(0, sim.ActiveMudPoolIndex, "Yuna should be inside the first mud pool.");
            Assert.IsTrue(sawMudEnter, "Entering mud pool should play MudEnter leap animation.");
            Assert.Greater(sim.MudSplashCount, splashesBefore, "Entering mud pool should trigger a mud splash.");

            // Hold Down inside the mud pool to dive deeper, stay hidden from spotlight, and consume breath.
            float initialBreath = sim.MudBreathNormalized;
            for (int i = 0; i < 90; i++)
            {
                sim.Step(new DreamWorldInput(0f, -1f, false), dt);
                if (sim.Phase == DreamWorldPhase.MudSubmerged)
                {
                    sawSubmerged = true;
                    Assert.IsTrue(sim.IsDivingUnderMud);
                    Assert.IsTrue(sim.IsHiddenFromCockroach);
                    Assert.AreEqual(0f, sim.CockroachDetectionLevel);
                }
            }

            Assert.IsTrue(sawSubmerged, "Holding Down in mud pool should stay MudSubmerged and hidden.");
            Assert.Less(sim.MudBreathNormalized, initialBreath, "Diving under mud should consume breath.");

            // Releasing Down in the middle of the pool keeps Yuna swimming (never walking on water);
            // swimming to the right bank climbs out via MudExit -> Grounded!
            bool sawMudExit = false;
            for (int i = 0; i < 60 * 12 && sim.Phase != DreamWorldPhase.Grounded; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), dt);
                if (sim.Phase == DreamWorldPhase.MudExit)
                {
                    sawMudExit = true;
                }
            }

            Assert.IsTrue(sawMudExit, "Swimming to the mud bank must trigger MudExit climb-out.");
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
        }

        [Test]
        public void CockroachEscape_IrregularTerrainFootstepsAndFearAnimationsWork()
        {
            var sim = new DreamWorldSimulation(easyMode: false, skipOpening: true, initialCheckpointIndex: DreamWorldConfig.MudEscapeCheckpointIndex);
            const float dt = 1f / 60f;

            // Terrain has real elevations and mud pool depressions (not flat).
            float yEntry = DreamWorldLayout.MudTerrainTopAt(DreamWorldConfig.MudEscapeStartX + 20f);
            float yMid = DreamWorldLayout.MudTerrainTopAt(40500f);
            float yPool = DreamWorldLayout.MudTerrainTopAt(sim.Layout.MudPools[1].CenterX);
            Assert.AreNotEqual(yEntry, yMid, "Mud terrain should have irregular undulations.");
            Assert.Greater(yPool, yEntry, "Mud pool should sit in a natural depression (larger Y-down).");

            // Cockroach footsteps trigger periodic impact impulses and patrol laterally.
            float startRoachX = sim.CockroachX;
            bool sawImpact = false;
            for (int i = 0; i < 150; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                if (sim.CockroachFootstepImpact > 0.5f)
                {
                    sawImpact = true;
                }
            }

            Assert.GreaterOrEqual(sim.CockroachFootstepCount, 2, "Colossal cockroach should take heavy footsteps.");
            Assert.IsTrue(sawImpact, "Cockroach footsteps should produce screen-shake impact.");
            Assert.AreNotEqual(startRoachX, sim.CockroachX, "Cockroach should patrol continuously across the background.");

            // Verify crouched fear walk and ear-covering hiding pose.
            var fearWalk = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Grounded, 150f, 0f, 1f, 0f, inCockroachZone: true, hidingBehindRock: false);
            var fearIdle = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Grounded, 0f, 0f, 0f, 0f, inCockroachZone: true, hidingBehindRock: false);
            var hidingPose = DreamWorldYunaMotion.Evaluate(DreamWorldPhase.Grounded, 0f, 0f, 1f, 0f, inCockroachZone: true, hidingBehindRock: true);
            Assert.AreEqual(YunaLegend.Picnic.Core.PicnicYunaExpression.Scared, fearWalk.Expression);
            Assert.AreEqual(YunaLegend.Picnic.Core.PicnicYunaExpression.Panic, hidingPose.Expression);
            Assert.Less(fearIdle.HipsBobY, -0.10f, "Crouched idle should lower hips into a real squat.");
            Assert.GreaterOrEqual(fearWalk.ScaleY, 0.97f, "Crouch should not rely on artificial vertical squashing.");
            Assert.Less(fearWalk.TorsoLeanDeg, -18f, "Crouch should lean torso naturally forward.");
            Assert.Greater(fearWalk.HeadTiltDeg, 16f, "Head must lift positively to counter torso lean instead of drooping.");
            Assert.Greater(fearWalk.FrontLegDeg, 40f, "Front thigh should remain flexed forward during crouch walk.");
            Assert.Less(fearWalk.FrontKneeDeg, -80f, "Front knee should stay deeply flexed during crouch walk.");
            Assert.Less(fearWalk.FrontArmDeg, 35f, "Arms should pass along sides of torso rather than held stiffly up in front.");
            Assert.Greater(hidingPose.FrontArmDeg, 110f, "Hiding behind rock should raise hands to cover ears.");
            Assert.Greater(hidingPose.BackArmDeg, 110f, "Hiding behind rock should raise both hands to cover ears.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CockroachEscape_QaPilotCompletesMudAndRocksSectionWithoutDetection(bool easyMode)
        {
            var sim = new DreamWorldSimulation(easyMode: easyMode, skipOpening: true, initialCheckpointIndex: DreamWorldConfig.MudEscapeCheckpointIndex);
            const float dt = DreamWorldQaPilot.StepSeconds;
            bool sawSubmerged = false;

            for (int i = 0; i < 140f / dt && sim.Falls == 0 && sim.Phase != DreamWorldPhase.Finished; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), dt);
                if (sim.Phase == DreamWorldPhase.MudSubmerged)
                {
                    sawSubmerged = true;
                }
            }

            Assert.AreEqual(0, sim.Falls, $"Spotted at X={sim.X}, BeamX={sim.CockroachBeamX}.");
            Assert.AreEqual(DreamWorldPhase.Finished, sim.Phase);
            Assert.IsTrue(sawSubmerged, "QA pilot should dive into mud pools during the mud section.");
        }

        [Test]
        public void CockroachEscape_TransitionCinematicPlaysLegacyDialogueAndRevealBeforeGameplay()
        {
            var sim = new DreamWorldSimulation(easyMode: true, initialCheckpointIndex: DreamWorldConfig.GlideCheckpointIndex);
            const float dt = DreamWorldQaPilot.StepSeconds;

            bool sawNightmareIntro = false;
            bool sawBeat0 = false;
            bool sawBeat1 = false;
            bool sawNightmareReveal = false;
            bool reachedGameplayAfterReveal = false;

            for (int i = 0; i < 120f / dt && !reachedGameplayAfterReveal && sim.Falls == 0; i++)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), dt);
                if (sim.Phase == DreamWorldPhase.NightmareIntro)
                {
                    sawNightmareIntro = true;
                    DreamWorldBeat beat = sim.NightmareIntro.Current;
                    if (beat != null && beat.Voice == YunaLegend.Dialogue.Core.DialogueVoice.Yuna
                        && beat.Text.Contains("bichos foram embora"))
                    {
                        sawBeat0 = true;
                    }
                    else if (beat != null && beat.Voice == YunaLegend.Dialogue.Core.DialogueVoice.Narrator
                        && beat.Text.Contains("cheiro repugnante")
                        && string.IsNullOrEmpty(beat.Speaker))
                    {
                        sawBeat1 = true;
                    }
                }
                else if (sim.Phase == DreamWorldPhase.NightmareReveal)
                {
                    sawNightmareReveal = true;
                }
                else if (sawNightmareReveal && sim.Phase == DreamWorldPhase.Grounded)
                {
                    reachedGameplayAfterReveal = true;
                }
            }

            Assert.AreEqual(0, sim.Falls);
            Assert.IsTrue(sawNightmareIntro, "GlideLanding must transition into NightmareIntro cinematic.");
            Assert.IsTrue(sawBeat0, "NightmareIntro must display Yuna's legacy dialogue beat.");
            Assert.IsTrue(sawBeat1, "NightmareIntro must display the implicit Narrator legacy beat without a speaker label.");
            Assert.IsTrue(sawNightmareReveal, "NightmareIntro must transition into NightmareReveal cockroach approach.");
            Assert.IsTrue(reachedGameplayAfterReveal, "NightmareReveal must hand control cleanly to Grounded stealth gameplay.");
        }

        [Test]
        public void CockroachAttack_FullLifecycleFreezesYunaFiresFootstepsStrikesAndResets()
        {
            var sim = new DreamWorldSimulation(easyMode: false, skipOpening: true, initialCheckpointIndex: DreamWorldConfig.MudEscapeCheckpointIndex);
            float exposedGapX = sim.Layout.CoverRocks[0].Right + 110f;
            const float dt = 1f / 60f;

            // Walk into exposed gap between cover rocks.
            for (int i = 0; i < 600 && sim.X < exposedGapX && sim.Phase == DreamWorldPhase.Grounded; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
            }

            // Wait for spotlight detection to trigger CockroachAttack (must NOT jump straight to GameOver).
            for (int i = 0; i < 60 * 8 && sim.Phase != DreamWorldPhase.CockroachAttack; i++)
            {
                sim.Step(DreamWorldInput.None, dt);
                Assert.AreNotEqual(DreamWorldPhase.GameOver, sim.Phase, "Detection must enter CockroachAttack before GameOver.");
            }

            Assert.AreEqual(DreamWorldPhase.CockroachAttack, sim.Phase);
            Assert.IsTrue(sim.IsYunaInCockroachPanic);

            float frozenX = sim.X;
            int footstepsAtStart = sim.CockroachFootstepCount;
            bool sawAdvanceIncrease = false;
            bool sawFootstepImpactPeak = false;
            bool sawStrikePeak = false;
            float maxAdvance = 0f;
            float minRoachDistanceToYuna = float.MaxValue;

            // Step through the entire CockroachAttack while trying to move/jump (Yuna must stay frozen).
            for (int i = 0; i < 60 * 4 && sim.Phase == DreamWorldPhase.CockroachAttack; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, true), dt);
                if (sim.Phase == DreamWorldPhase.CockroachAttack)
                {
                    Assert.AreEqual(frozenX, sim.X, 0.001f, "Yuna must remain frozen in place during CockroachAttack.");
                    Assert.AreEqual(0f, sim.VelocityX, 0.001f);
                    Assert.AreEqual(0f, sim.VelocityY, 0.001f);
                    Assert.AreEqual(frozenX, sim.CockroachBeamX, 0.001f, "Cockroach beam must stay locked onto Yuna.");
                    Assert.IsTrue(sim.IsYunaInCockroachPanic);

                    if (sim.CockroachAttackAdvance > maxAdvance)
                    {
                        maxAdvance = sim.CockroachAttackAdvance;
                        sawAdvanceIncrease = true;
                    }

                    if (sim.CockroachFootstepImpact >= 0.95f)
                    {
                        sawFootstepImpactPeak = true;
                    }

                    if (sim.CockroachStrikeImpact >= 0.95f)
                    {
                        sawStrikePeak = true;
                    }

                    minRoachDistanceToYuna = System.Math.Min(minRoachDistanceToYuna, System.Math.Abs(sim.CockroachX - sim.X));
                }
            }

            Assert.AreEqual(DreamWorldPhase.GameOver, sim.Phase, "CockroachAttack must end in GameOver after duration.");
            Assert.GreaterOrEqual(sim.Falls, 1);
            Assert.IsTrue(sawAdvanceIncrease && maxAdvance >= 0.99f, "CockroachAttackAdvance must progress from 0 to 1.");
            Assert.AreEqual(footstepsAtStart + 3, sim.CockroachFootstepCount, "CockroachAttack must fire exactly 3 accelerating footsteps.");
            Assert.IsTrue(sawFootstepImpactPeak, "Attack footsteps must trigger footstep impact spikes.");
            Assert.AreEqual(1, sim.CockroachStrikeCount, "CockroachAttack must trigger 1 strike at t=1.62s.");
            Assert.IsTrue(sawStrikePeak, "Strike must trigger CockroachStrikeImpact peak.");
            Assert.Less(minRoachDistanceToYuna, 5f, "CockroachX must converge onto Yuna's X during advance.");

            // RetryFromCheckpoint must cleanly reset all attack state.
            sim.RetryFromCheckpoint();
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            Assert.IsFalse(sim.IsYunaInCockroachPanic);
            Assert.AreEqual(0f, sim.CockroachAttackProgress);
            Assert.AreEqual(0f, sim.CockroachAttackAdvance);
            Assert.AreEqual(0f, sim.CockroachStrikeImpact);
            Assert.AreEqual(0, sim.CockroachStrikeCount);
        }

        [Test]
        public void PassingFinalRockTriggersNightmareFinalCaptureThenWakeScreamAndFinished()
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.MudEscapeCheckpointIndex, easy: true);
            const float dt = 1f / 30f;
            bool enteredCapture = false;
            bool enteredWake = false;

            for (int i = 0; i < 30 * 90 && sim.Phase != DreamWorldPhase.Finished; i++)
            {
                DreamWorldInput input = DreamWorldQaPilot.ComputeInput(sim);
                sim.Step(input, dt);
                if (sim.Phase == DreamWorldPhase.NightmareFinalCapture)
                {
                    enteredCapture = true;
                }
                else if (sim.Phase == DreamWorldPhase.NightmareWake)
                {
                    enteredWake = true;
                }
            }

            Assert.IsTrue(enteredCapture, "Passing the final cover rock must enter NightmareFinalCapture.");
            Assert.IsTrue(enteredWake, "NightmareFinalCapture strike must cut directly to NightmareWake.");
            Assert.AreEqual(1, sim.WakeScreamCount, "Cutting to NightmareWake must fire WakeScreamCount.");
            Assert.GreaterOrEqual(sim.CockroachStrikeCount, 1, "Final capture must land the final strike before waking.");
            Assert.AreEqual(DreamWorldPhase.Finished, sim.Phase, "Finishing NightmareWake must conclude the stage.");
        }

        [Test]
        public void WalkingIntoMudPoolForcesSubmersionSwimmingAndBankClimbOut()
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.MudEscapeCheckpointIndex, easy: true);
            DreamWorldMudPoolSpec firstPool = sim.Layout.MudPools[0];
            const float dt = 1f / 60f;
            bool enteredMud = false;
            bool swamInsideMud = false;
            bool climbedOutBank = false;
            float swimStartX = 0f;

            // Walk straight right with ZERO downward input — Yuna MUST NOT walk on water!
            for (int i = 0; i < 60 * 15 && sim.X < firstPool.Right + 40f; i++)
            {
                sim.Step(new DreamWorldInput(1f, 0f, false), dt);
                if (sim.Phase == DreamWorldPhase.MudEnter)
                {
                    enteredMud = true;
                }
                else if (sim.Phase == DreamWorldPhase.MudSubmerged)
                {
                    if (swimStartX == 0f)
                    {
                        swimStartX = sim.X;
                    }
                    else if (sim.X > swimStartX + 40f)
                    {
                        swamInsideMud = true;
                    }
                }
                else if (sim.Phase == DreamWorldPhase.MudExit)
                {
                    climbedOutBank = true;
                }
            }

            Assert.IsTrue(enteredMud, "Walking into a mud pool must automatically enter MudEnter (no walking on water).");
            Assert.IsTrue(swamInsideMud, "Yuna must swim horizontally across the mud pool while submerged.");
            Assert.IsTrue(climbedOutBank, "Reaching the far edge of the mud pool must trigger MudExit bank climb-out.");
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase, "After climbing out onto the dry bank, Yuna must be Grounded.");
            Assert.Greater(sim.X, firstPool.Right, "Yuna must finish on the dry bank past the mud pool.");
        }
    }
}
