using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    /// <summary>
    /// Balanceamento de dificuldade de 2026-12-20 (itens 2, 3 e 11 da auditoria):
    /// espinhos moderados no Normal e faceis de verdade no Easy, lama com margem de folego,
    /// checkpoints intermediarios (voo, besouros, fuga) e janela de seda maior no Easy.
    /// O intervalo de ~2,55s por par e alcancado com voo mais lento (58s Normal / 65s Easy)
    /// sobre o espacamento historico de 480u, sem deslocar a geometria da lama.
    /// </summary>
    public sealed class DreamWorldBalanceTests
    {
        private const float PilotDt = DreamWorldQaPilot.StepSeconds;

        private static DreamWorldSimulation StartAtCheckpoint(int checkpoint, bool easy = false)
        {
            var sim = new DreamWorldSimulation(easyMode: easy, skipOpening: true);
            typeof(DreamWorldSimulation).GetProperty(nameof(DreamWorldSimulation.CheckpointIndex)).SetValue(sim, checkpoint);
            sim.RetryFromCheckpoint();
            return sim;
        }

        private static void SetState(DreamWorldSimulation simulation, string property, object value)
        {
            typeof(DreamWorldSimulation).GetProperty(property).SetValue(simulation, value);
        }

        private static bool StepPilotUntil(DreamWorldSimulation sim, System.Func<DreamWorldSimulation, bool> done, float maxSeconds)
        {
            for (float elapsed = 0f; elapsed < maxSeconds && !done(sim); elapsed += PilotDt)
            {
                sim.Step(DreamWorldQaPilot.ComputeInput(sim), PilotDt);
            }

            return done(sim);
        }

        private static float UsableHalfWindow(float gap) => (gap * 0.5f) - (DreamWorldGlideContactProfile.Height * 0.5f);

        [Test]
        public void ThornWindowsSpacingAndCenterStepsMatchBalanceTargets()
        {
            DreamWorldLayoutSpec normal = DreamWorldLayout.Build(false);
            DreamWorldLayoutSpec easy = DreamWorldLayout.Build(true);
            Assert.AreEqual(21, normal.Thorns.Count);

            for (int i = 0; i < normal.Thorns.Count; i++)
            {
                Assert.AreEqual(i < 8 ? 360f : 400f, normal.Thorns[i].Gap, 0.01f,
                    $"Normal gap at pair {i}.");
                Assert.AreEqual(i < 8 ? 480f : 520f, easy.Thorns[i].Gap, 0.01f,
                    $"Easy gap at pair {i} (Normal + 120 bonus).");
                float normalFloor = i < 8 ? 109f : 129f;
                float easyFloor = i < 8 ? 169f : 189f;
                Assert.GreaterOrEqual(UsableHalfWindow(normal.Thorns[i].Gap), normalFloor,
                    $"Normal window at pair {i} should be at least ±{normalFloor}u.");
                Assert.GreaterOrEqual(UsableHalfWindow(easy.Thorns[i].Gap), easyFloor,
                    $"Easy window at pair {i} should be at least ±{easyFloor}u.");

                if (i > 0)
                {
                    Assert.AreEqual(480f, normal.Thorns[i].X - normal.Thorns[i - 1].X, 0.01f,
                        "Thorn spacing should stay 480u.");
                    Assert.LessOrEqual(
                        System.Math.Abs(normal.Thorns[i].CenterY - normal.Thorns[i - 1].CenterY), 260f,
                        $"Center step into pair {i} should be capped at 260u.");
                }
            }
        }

        private static float BangBangSeconds(float distance)
        {
            float accel = DreamWorldConfig.GlideVerticalAcceleration;
            float vmax = DreamWorldConfig.GlideMaxVertical;
            float triangularLimit = (vmax * vmax) / accel;
            return distance <= triangularLimit
                ? 2f * (float)System.Math.Sqrt(distance / accel)
                : (distance / vmax) + (vmax / accel);
        }

        [Test]
        public void WorstManeuverConsumesAtMost65PercentOfTheInterval()
        {
            DreamWorldLayoutSpec layout = DreamWorldLayout.Build(false);
            float spacing = layout.Thorns[1].X - layout.Thorns[0].X;
            float normalInterval = spacing / DreamWorldConfig.GlideForwardSpeedFor(false);
            float easyInterval = spacing / DreamWorldConfig.GlideForwardSpeedFor(true);
            Assert.GreaterOrEqual(normalInterval, 2.5f, "Normal time between thorn pairs should be at least 2.5s.");

            float worstNormal = 0f;
            for (int i = 1; i < layout.Thorns.Count; i++)
            {
                float step = System.Math.Abs(layout.Thorns[i].CenterY - layout.Thorns[i - 1].CenterY);
                float fraction = BangBangSeconds(step) / normalInterval;
                worstNormal = System.Math.Max(worstNormal, fraction);
                Assert.LessOrEqual(fraction, 0.65f,
                    $"Maneuver into pair {i} should consume at most 65% of the Normal interval.");
                Assert.LessOrEqual(BangBangSeconds(step) / easyInterval, 0.58f,
                    $"Maneuver into pair {i} should be clearly lighter in Easy.");
            }

            Assert.GreaterOrEqual(worstNormal, 0.60f, "The worst step should still be the intended 260u maneuver.");
        }

        [Test]
        public void GlideSpeedsAndDurationsMatchBalanceTargets()
        {
            float distance = DreamWorldConfig.GlideEndX - DreamWorldConfig.GlideStartX;
            Assert.AreEqual(10800f, distance, 0.01f);
            Assert.AreEqual(58f, DreamWorldConfig.GlideDurationFor(false), 0.01f);
            Assert.AreEqual(10800f / 58f, DreamWorldConfig.GlideForwardSpeedFor(false), 0.5f,
                "Normal forward speed should be 10800/58 ≈ 186.2 u/s.");
            Assert.AreEqual(65f, DreamWorldConfig.GlideDurationFor(true), 0.01f);
            Assert.AreEqual(10800f / 65f, DreamWorldConfig.GlideForwardSpeedFor(true), 0.5f,
                "Easy forward speed should be 10800/65 ≈ 166.2 u/s.");
            Assert.Less(DreamWorldConfig.GlideForwardSpeedFor(true), DreamWorldConfig.GlideForwardSpeedFor(false));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void QaPilotCrossesTheGlideWithoutFalls(bool easy)
        {
            var sim = new DreamWorldSimulation(easyMode: easy, initialCheckpointIndex: DreamWorldConfig.GlideCheckpointIndex);
            bool landed = StepPilotUntil(sim, s => s.Phase == DreamWorldPhase.NightmareIntro, 120f);
            Assert.IsTrue(landed, $"Pilot should finish the glide (phase={sim.Phase}, X={sim.X}).");
            Assert.AreEqual(0, sim.Falls, $"Pilot fell during the glide at X={sim.X}, Y={sim.Y}.");
        }

        private static void ForceGlideFallAndRetry(DreamWorldSimulation sim)
        {
            var dive = new DreamWorldInput(0f, -1f, false);
            for (float elapsed = 0f; elapsed < 6f && sim.Phase != DreamWorldPhase.GlideFalling; elapsed += 1f / 60f)
            {
                sim.Step(dive, 1f / 60f);
            }

            Assert.AreEqual(DreamWorldPhase.GlideFalling, sim.Phase, "Forced dive should leave the corridor or hit a thorn.");
            for (float elapsed = 0f; elapsed < 6f && sim.Phase != DreamWorldPhase.Gliding; elapsed += 1f / 60f)
            {
                sim.Step(DreamWorldInput.None, 1f / 60f);
            }

            Assert.AreEqual(DreamWorldPhase.Gliding, sim.Phase, "Retry should resume gliding from the mid-flight checkpoint.");
        }

        [Test]
        public void NormalGlideCheckpointResumesMidFlightAfterFall()
        {
            var sim = new DreamWorldSimulation(easyMode: false, initialCheckpointIndex: DreamWorldConfig.GlideCheckpointIndex);
            var reached = new List<int>();
            sim.GlideCheckpointReached += pair => reached.Add(pair);

            bool marked = StepPilotUntil(sim, s => s.GlideCheckpointPairIndex == DreamWorldConfig.GlideMidCheckpointPairNormal, 60f);
            Assert.IsTrue(marked, "Pilot should pass pair 10 and mark the mid-flight checkpoint.");
            Assert.AreEqual(0, sim.Falls);
            CollectionAssert.AreEqual(new[] { 10 }, reached);

            ForceGlideFallAndRetry(sim);
            Assert.AreEqual(1, sim.Falls);
            Assert.AreEqual(sim.Layout.Thorns[11].X - DreamWorldConfig.GlideCheckpointResumeLeadIn, sim.X, 1f,
                "Respawn should resume 240u before pair 11 (X ≈ 34268).");
            Assert.Greater(sim.X, sim.Layout.Thorns[10].X, "Respawn should be past pair 10.");
            Assert.AreEqual(sim.Layout.CorridorCenterAt(sim.X), sim.GliderCenterY, 1f,
                "Respawn should start aligned with the corridor center.");
            Assert.AreEqual(0f, sim.VelocityY, 0.01f, "Respawn should start with zero vertical velocity.");

            bool landed = StepPilotUntil(sim, s => s.Phase == DreamWorldPhase.NightmareIntro, 90f);
            Assert.IsTrue(landed, "Pilot should finish the glide after the mid-flight respawn.");
            Assert.AreEqual(1, sim.Falls, "No extra fall should happen after the respawn.");
        }

        [Test]
        public void EasyGlideCheckpointsEverySevenPairs()
        {
            var sim = new DreamWorldSimulation(easyMode: true, initialCheckpointIndex: DreamWorldConfig.GlideCheckpointIndex);
            var reached = new List<int>();
            sim.GlideCheckpointReached += pair => reached.Add(pair);

            bool markedFirst = StepPilotUntil(sim, s => s.GlideCheckpointPairIndex == DreamWorldConfig.GlideMidCheckpointPairEasyFirst, 90f);
            Assert.IsTrue(markedFirst, "Pilot should pass pair 6 in Easy.");
            Assert.AreEqual(0, sim.Falls);
            CollectionAssert.AreEqual(new[] { 6 }, reached);

            ForceGlideFallAndRetry(sim);
            Assert.AreEqual(1, sim.Falls);
            Assert.AreEqual(sim.Layout.Thorns[7].X - DreamWorldConfig.GlideCheckpointResumeLeadIn, sim.X, 1f,
                "A fall after pair 6 should resume 240u before pair 7.");

            bool markedSecond = StepPilotUntil(sim, s => s.GlideCheckpointPairIndex == DreamWorldConfig.GlideMidCheckpointPairEasySecond, 90f);
            Assert.IsTrue(markedSecond, "Pilot should pass pair 13 in Easy after the first respawn.");
            Assert.AreEqual(1, sim.Falls);
            CollectionAssert.AreEqual(new[] { 6, 13 }, reached);

            ForceGlideFallAndRetry(sim);
            Assert.AreEqual(2, sim.Falls);
            Assert.AreEqual(sim.Layout.Thorns[14].X - DreamWorldConfig.GlideCheckpointResumeLeadIn, sim.X, 1f,
                "A fall after pair 13 should resume 240u before pair 14.");

            bool landed = StepPilotUntil(sim, s => s.Phase == DreamWorldPhase.NightmareIntro, 90f);
            Assert.IsTrue(landed);
            Assert.AreEqual(2, sim.Falls);
        }

        [Test]
        public void BeetleCrossingsTakeNineToTenSeconds()
        {
            DreamWorldLayoutSpec layout = DreamWorldLayout.Build(false);
            float total = 0f;
            foreach (DreamWorldBeetleSpec beetle in layout.Beetles)
            {
                Assert.That(beetle.Duration, Is.InRange(9f, 10.5f), beetle.Id);
                total += beetle.Duration;
            }

            Assert.LessOrEqual(total, 40f, "Four crossings should total at most 40s (was 53s).");
        }

        private static void ForceFallToGameOverAndRetry(DreamWorldSimulation sim)
        {
            SetState(sim, nameof(sim.Phase), DreamWorldPhase.Airborne);
            SetState(sim, nameof(sim.Y), 2500f);
            sim.Step(DreamWorldInput.None, 1f / 60f);
            Assert.AreEqual(DreamWorldPhase.GameOver, sim.Phase);
            sim.Step(DreamWorldInput.None, 0.6f);
            sim.Step(new DreamWorldInput(0f, 0f, false, advancePressed: false, confirmPressed: true), 0.01f);
        }

        [Test]
        public void BeetleMidCheckpointRespawnsOnArrivedBeetle()
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.BeetleSectionEntryCheckpointIndex);
            bool marked = StepPilotUntil(sim, s => s.HasBeetleMidCheckpoint, 90f);
            Assert.IsTrue(marked, "Riding beetle-1 to its destination should mark the mid-section checkpoint.");
            Assert.AreEqual(0, sim.Falls);
            Assert.IsTrue(sim.IsBeetleArrived(DreamWorldConfig.BeetleMidCheckpointIndex));

            ForceFallToGameOverAndRetry(sim);
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            Assert.AreEqual(DreamWorldSupportKind.Beetle, sim.SupportKind);
            Assert.AreEqual(DreamWorldConfig.BeetleMidCheckpointIndex, sim.SupportIndex);
            Assert.IsTrue(sim.IsBeetleArrived(DreamWorldConfig.BeetleMidCheckpointIndex));

            bool reachedNext = StepPilotUntil(sim, s => s.CheckpointIndex > DreamWorldConfig.BeetleSectionEntryCheckpointIndex, 90f);
            Assert.IsTrue(reachedNext, "Pilot should continue from the beetle checkpoint to the next rest leaf.");
            Assert.AreEqual(1, sim.Falls);
        }

        [Test]
        public void MudBreathMarginOnTheBigPoolMatchesBalanceTargets()
        {
            Assert.AreEqual(7.5f, DreamWorldConfig.MudMaxBreathNormal, 0.01f);
            Assert.AreEqual(11.0f, DreamWorldConfig.MudMaxBreathEasy, 0.01f);

            DreamWorldMudPoolSpec bigPool = DreamWorldLayout.Build(false).MudPools[0];
            Assert.AreEqual(560f, bigPool.Width, 0.01f);
            float diveSpeed = DreamWorldConfig.WalkSpeed * DreamWorldConfig.MudDiveSwimSpeedFactor;
            float crossingSeconds = bigPool.Width / diveSpeed;
            Assert.GreaterOrEqual(DreamWorldConfig.MudMaxBreathNormal - crossingSeconds, 1.9f,
                "Normal breath margin on the 560u pool should be at least ~1.9s.");
            Assert.GreaterOrEqual(DreamWorldConfig.MudMaxBreathEasy - crossingSeconds, 5.4f,
                "Easy breath margin on the 560u pool should be generous.");
        }

        [Test]
        public void MudDiveCrossingKeepsBreathMarginInSimulation()
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.MudEscapeCheckpointIndex);
            DreamWorldMudPoolSpec pool = sim.Layout.MudPools[0];
            bool submerged = StepPilotUntil(sim,
                s => s.Phase == DreamWorldPhase.MudSubmerged && s.ActiveMudPoolIndex == 0, 60f);
            Assert.IsTrue(submerged, "Pilot should enter the big mud pool.");

            var diveAcross = new DreamWorldInput(1f, -1f, false);
            float minBreath = 1f;
            for (float elapsed = 0f; elapsed < 20f && !(sim.Phase == DreamWorldPhase.Grounded && sim.X > pool.Right); elapsed += 1f / 60f)
            {
                sim.Step(diveAcross, 1f / 60f);
                if (sim.Phase == DreamWorldPhase.MudSubmerged)
                {
                    minBreath = System.Math.Min(minBreath, sim.MudBreathNormalized);
                }
            }

            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            Assert.Greater(sim.X, pool.Right, "Diving across should reach the far bank.");
            Assert.AreEqual(0, sim.Falls);
            Assert.Greater(minBreath, 0.20f, "The dive crossing should keep at least 1.5s of breath in reserve (0.20 of 7.5s).");
        }

        [Test]
        public void MudMidCheckpointSitsAfterTheFourthCover()
        {
            DreamWorldLayoutSpec layout = DreamWorldLayout.Build(false);
            DreamWorldCoverRockSpec fourthCover = layout.CoverRocks[4];
            Assert.AreEqual("trunk-4", fourthCover.Id);
            Assert.Greater(DreamWorldConfig.MudCheckpointX, fourthCover.Right,
                "The mid-escape checkpoint should sit past the fourth cover (trunk-4).");
            Assert.That(DreamWorldConfig.MudCheckpointX, Is.InRange(42000f, 43500f));
            Assert.Less(DreamWorldConfig.MudCheckpointX, layout.MudPools[2].Left,
                "The checkpoint should sit before the third mud pool.");
        }

        [Test]
        public void MudMidCheckpointRespawnsAfterTheFourthCover()
        {
            var early = StartAtCheckpoint(DreamWorldConfig.MudEscapeCheckpointIndex);
            ForceFallToGameOverAndRetry(early);
            Assert.AreEqual(DreamWorldConfig.MudEscapeStartX + 138f, early.X, 0.01f,
                "Before the mid checkpoint, retry still starts at the escape entrance.");

            var sim = StartAtCheckpoint(DreamWorldConfig.MudEscapeCheckpointIndex);
            bool marked = StepPilotUntil(sim, s => s.HasMudMidCheckpoint, 120f);
            Assert.IsTrue(marked, "Pilot should pass the fourth cover and mark the mid-escape checkpoint.");
            Assert.AreEqual(0, sim.Falls);
            Assert.GreaterOrEqual(sim.X, DreamWorldConfig.MudCheckpointX);

            ForceFallToGameOverAndRetry(sim);
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            Assert.AreEqual(DreamWorldConfig.MudCheckpointX, sim.X, 0.01f);
            Assert.AreEqual(DreamWorldConfig.MudEscapeCheckpointIndex, sim.CheckpointIndex);

            bool finished = StepPilotUntil(sim, s => s.Phase == DreamWorldPhase.Finished, 180f);
            Assert.IsTrue(finished, "Pilot should finish the escape after the mid-checkpoint respawn.");
            Assert.AreEqual(1, sim.Falls);
        }

        private static float MeasureSilkSeconds(DreamWorldSpiderSpec spider)
        {
            const int hz = 240;
            float cycle = DreamWorldSpiderRhythm.CycleSecondsFor(spider.EasyMode);
            int silkFrames = 0;
            for (int frame = 0; frame < hz * cycle; frame++)
            {
                if (spider.HasSilkAt(frame / (float)hz))
                {
                    silkFrames++;
                }
            }

            return silkFrames / (float)hz;
        }

        [Test]
        public void EasySpiderSilkWindowGrowsBy1Point2Seconds()
        {
            DreamWorldSpiderSpec normal = DreamWorldLayout.Build(false).Spiders[0];
            DreamWorldSpiderSpec easy = DreamWorldLayout.Build(true).Spiders[0];
            Assert.AreEqual(1.2f, easy.SilkWindowSeconds - normal.SilkWindowSeconds, 0.01f);
            Assert.AreEqual(1.2f, MeasureSilkSeconds(easy) - MeasureSilkSeconds(normal), 0.05f,
                "Measured silk availability should grow by 1.2s per cycle in Easy.");
            Assert.AreEqual(DreamWorldSpiderRhythm.CycleSecondsFor(true), 10.2f, 0.01f);
        }

        // --- Checkpoints vitais + assistencia oculta (2026-12-20) ---

        [Test]
        public void OnlyVitalCheckpointsRemainAndIndicesAreRenumbered()
        {
            DreamWorldLayoutSpec layout = DreamWorldLayout.Build(false);
            Assert.AreEqual(3, DreamWorldConfig.GlideCheckpointIndex);
            Assert.AreEqual(4, DreamWorldConfig.MudEscapeCheckpointIndex);

            var checkpointIndices = new List<int>();
            foreach (DreamWorldPlatformSpec platform in layout.Platforms)
            {
                Assert.AreNotEqual("rest-3", platform.Id, "The rest-3 checkpoint platform should be gone.");
                if (platform.CheckpointIndex >= 0)
                {
                    checkpointIndices.Add(platform.CheckpointIndex);
                }
            }

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, checkpointIndices,
                "Only the vital checkpoints remain: rest-0, rest-1, rest-2, branch, mud.");
            Assert.AreEqual(DreamWorldPlatformKind.TakeoffBranch,
                layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex).Kind);
            Assert.AreEqual(DreamWorldPlatformKind.MudGround,
                layout.FindCheckpoint(DreamWorldConfig.MudEscapeCheckpointIndex).Kind);

            // A folha em 25960 continua como geometria de pouso (sem checkpoint):
            // o vao abelha->teia (~478u) excede o alcance do salto (~237u).
            DreamWorldPlatformSpec beeWebRest = layout.Platforms.Find(p => p.Id == DreamWorldConfig.BeeWebRestPlatformId);
            Assert.IsNotNull(beeWebRest);
            Assert.AreEqual(25960f, beeWebRest.Left, 0.01f);
            Assert.AreEqual(-1, beeWebRest.CheckpointIndex, "The bee/web leaf must not be a checkpoint.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void QaPilotCompletesEntireStageWithRenumberedCheckpoints(bool easy)
        {
            var sim = new DreamWorldSimulation(easyMode: easy);
            bool finished = StepPilotUntil(sim, s => s.Phase == DreamWorldPhase.Finished, 320f);
            Assert.IsTrue(finished, $"Pilot should finish the stage (phase={sim.Phase}, X={sim.X}).");
            Assert.AreEqual(0, sim.Falls, $"Pilot fell at X={sim.X}, Y={sim.Y}.");
            Assert.AreEqual(DreamWorldConfig.MudEscapeCheckpointIndex, sim.CheckpointIndex);
            Assert.IsFalse(sim.AssistActive, "A clean run should never trigger the hidden assist.");
            Assert.AreEqual(0, sim.SegmentFailCount);
        }

        private static void ForceGlideFallBeforeMidCheckpoint(DreamWorldSimulation sim)
        {
            bool gliding = StepPilotUntil(sim, s => s.Phase == DreamWorldPhase.Gliding, 30f);
            Assert.IsTrue(gliding, "Pilot should take off from the branch.");
            Assert.AreEqual(-1, sim.GlideCheckpointPairIndex, "Fall must happen before the mid-flight checkpoint.");

            int fallsBefore = sim.Falls;
            var dive = new DreamWorldInput(0f, -1f, false);
            for (float elapsed = 0f; elapsed < 6f && sim.Phase != DreamWorldPhase.GlideFalling; elapsed += 1f / 60f)
            {
                sim.Step(dive, 1f / 60f);
            }

            Assert.AreEqual(DreamWorldPhase.GlideFalling, sim.Phase, "Forced dive should fail the glide segment.");
            for (float elapsed = 0f; elapsed < 6f && sim.Phase == DreamWorldPhase.GlideFalling; elapsed += 1f / 60f)
            {
                sim.Step(DreamWorldInput.None, 1f / 60f);
            }

            Assert.AreEqual(fallsBefore + 1, sim.Falls);
            Assert.AreEqual(DreamWorldPhase.GlideApproach, sim.Phase,
                "Retry before the mid checkpoint should return to the branch approach.");
        }

        [Test]
        public void HiddenAssistActivatesOnFourthGlideAttemptAndClearsAtMidCheckpoint()
        {
            var sim = new DreamWorldSimulation(easyMode: false, initialCheckpointIndex: DreamWorldConfig.GlideCheckpointIndex);
            Assert.AreEqual(5, sim.CurrentSegmentIndex, "Branch..glide-mid is segment 5.");
            Assert.IsFalse(sim.AssistActive);
            Assert.AreEqual(DreamWorldConfig.GlideForwardSpeedFor(false), sim.GlideSpeed, 0.01f);

            ForceGlideFallBeforeMidCheckpoint(sim);
            Assert.AreEqual(1, sim.SegmentFailCount);
            Assert.IsFalse(sim.AssistActive, "1st retry stays Normal.");
            Assert.AreEqual(DreamWorldConfig.GlideForwardSpeedFor(false), sim.GlideSpeed, 0.01f);

            ForceGlideFallBeforeMidCheckpoint(sim);
            Assert.AreEqual(2, sim.SegmentFailCount);
            Assert.IsFalse(sim.AssistActive, "2nd retry stays Normal.");

            ForceGlideFallBeforeMidCheckpoint(sim);
            Assert.AreEqual(3, sim.SegmentFailCount);
            Assert.IsTrue(sim.AssistActive, "4th attempt should run with the hidden assist.");
            Assert.IsTrue(sim.EffectiveEasyMode);
            Assert.AreEqual(DreamWorldConfig.GlideForwardSpeedFor(true), sim.GlideSpeed, 0.01f,
                "Assisted glide should use the Easy forward speed (166.2 u/s).");
            Assert.AreEqual(sim.Layout.Thorns[0].Gap + DreamWorldConfig.EasyThornGapBonus,
                sim.EffectiveThornGap(sim.Layout.Thorns[0]), 0.01f,
                "Assisted glide should widen the effective thorn gap by the Easy bonus (360+120).");
            Assert.AreEqual(480f, sim.EffectiveThornGap(sim.Layout.Thorns[0]), 0.01f);

            bool marked = StepPilotUntil(sim, s => s.GlideCheckpointPairIndex == DreamWorldConfig.GlideMidCheckpointPairNormal, 90f);
            Assert.IsTrue(marked, "Pilot should pass pair 10 on the assisted attempt.");
            Assert.IsFalse(sim.AssistActive, "Reaching the mid-flight checkpoint ends the assist.");
            Assert.AreEqual(0, sim.SegmentFailCount, "Reaching the next respawn resets the fail counter.");
            Assert.AreEqual(6, sim.CurrentSegmentIndex);
            Assert.AreEqual(DreamWorldConfig.GlideForwardSpeedFor(false), sim.GlideSpeed, 0.01f,
                "Speed returns to Normal after the assisted segment.");
            Assert.AreEqual(sim.Layout.Thorns[0].Gap, sim.EffectiveThornGap(sim.Layout.Thorns[0]), 0.01f);

            bool landed = StepPilotUntil(sim, s => s.Phase == DreamWorldPhase.NightmareIntro, 90f);
            Assert.IsTrue(landed, "Pilot should finish the glide after the assist ends.");
            Assert.AreEqual(3, sim.Falls);
        }

        private static void ForceCockroachCaptureAndRetry(DreamWorldSimulation sim)
        {
            int fallsBefore = sim.Falls;
            var walkRight = new DreamWorldInput(1f, 0f, false);
            for (float elapsed = 0f; elapsed < 10f && sim.X < DreamWorldConfig.MudEscapeSafeEntryX + 40f; elapsed += 1f / 60f)
            {
                sim.Step(walkRight, 1f / 60f);
            }

            Assert.GreaterOrEqual(sim.X, DreamWorldConfig.MudEscapeSafeEntryX, "Yuna should leave the safe entry zone.");
            for (float elapsed = 0f; elapsed < 60f && sim.Phase != DreamWorldPhase.GameOver; elapsed += 1f / 60f)
            {
                sim.Step(DreamWorldInput.None, 1f / 60f);
            }

            Assert.AreEqual(DreamWorldPhase.GameOver, sim.Phase, "Standing exposed should end in a cockroach capture.");
            Assert.AreEqual(fallsBefore + 1, sim.Falls);
            sim.Step(DreamWorldInput.None, 0.6f);
            sim.Step(new DreamWorldInput(0f, 0f, false, advancePressed: false, confirmPressed: true), 0.01f);
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase, "Retry should respawn grounded in the mud.");
        }

        [Test]
        public void HiddenAssistActivatesOnFourthMudAttemptAndClearsAtMidCheckpoint()
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.MudEscapeCheckpointIndex);
            Assert.AreEqual(7, sim.CurrentSegmentIndex, "Mud..mud-mid is segment 7.");
            Assert.AreEqual(DreamWorldConfig.MudMaxBreathNormal, sim.MaxMudBreathSeconds, 0.01f);
            Assert.AreEqual(DreamWorldConfig.CockroachDetectSecondsNormal, sim.CockroachDetectSeconds, 0.01f);

            ForceCockroachCaptureAndRetry(sim);
            Assert.AreEqual(1, sim.SegmentFailCount);
            Assert.IsFalse(sim.AssistActive, "1st retry stays Normal.");

            ForceCockroachCaptureAndRetry(sim);
            Assert.AreEqual(2, sim.SegmentFailCount);
            Assert.IsFalse(sim.AssistActive, "2nd retry stays Normal.");
            Assert.AreEqual(DreamWorldConfig.MudMaxBreathNormal, sim.MaxMudBreathSeconds, 0.01f);

            ForceCockroachCaptureAndRetry(sim);
            Assert.AreEqual(3, sim.SegmentFailCount);
            Assert.IsTrue(sim.AssistActive, "4th mud attempt should run with the hidden assist.");
            Assert.AreEqual(DreamWorldConfig.MudMaxBreathEasy, sim.MaxMudBreathSeconds, 0.01f,
                "Assisted mud segment should use the Easy breath (11.0s).");
            Assert.AreEqual(DreamWorldConfig.CockroachDetectSecondsEasy, sim.CockroachDetectSeconds, 0.01f,
                "Assisted mud segment should use the Easy detection time (0.65s).");
            Assert.AreEqual(DreamWorldConfig.CockroachSweepPeriodEasy, sim.CockroachSweepPeriodSeconds, 0.01f);
            Assert.AreEqual(DreamWorldConfig.CockroachBeamHalfWidthEasy, sim.CockroachBeamHalfWidth, 0.01f);
            Assert.AreEqual(1f, sim.MudBreathNormalized, 0.01f, "Respawn refills breath to the assisted maximum.");

            bool marked = StepPilotUntil(sim, s => s.HasMudMidCheckpoint, 180f);
            Assert.IsTrue(marked, "Pilot should cross the mid-escape checkpoint on the assisted attempt.");
            Assert.IsFalse(sim.AssistActive, "Crossing 42800 ends the assist.");
            Assert.AreEqual(0, sim.SegmentFailCount);
            Assert.AreEqual(8, sim.CurrentSegmentIndex);
            Assert.AreEqual(DreamWorldConfig.MudMaxBreathNormal, sim.MaxMudBreathSeconds, 0.01f,
                "Breath returns to Normal after the assisted segment.");
            Assert.AreEqual(DreamWorldConfig.CockroachDetectSecondsNormal, sim.CockroachDetectSeconds, 0.01f);

            bool finished = StepPilotUntil(sim, s => s.Phase == DreamWorldPhase.Finished, 180f);
            Assert.IsTrue(finished, "Pilot should finish the escape after the assist ends.");
            Assert.AreEqual(3, sim.Falls);
        }

        [Test]
        public void HiddenAssistActivatesEasySpiderRhythmInWebSegment()
        {
            var sim = StartAtCheckpoint(DreamWorldConfig.GlideCheckpointIndex - 1);
            Assert.AreEqual(4, sim.CurrentSegmentIndex, "Rest-2..branch (bees+webs) is segment 4.");
            DreamWorldSpiderSpec spider = sim.Layout.Spiders[0];
            Assert.AreEqual(DreamWorldSpiderRhythm.SilkWindowSeconds(false), sim.SpiderSilkWindowSeconds, 0.01f);

            ForceFallToGameOverAndRetry(sim);
            ForceFallToGameOverAndRetry(sim);
            Assert.AreEqual(2, sim.SegmentFailCount);
            Assert.IsFalse(sim.AssistActive, "First retries stay Normal.");
            Assert.AreEqual(DreamWorldSpiderRhythm.SilkWindowSeconds(false), sim.SpiderSilkWindowSeconds, 0.01f);

            ForceFallToGameOverAndRetry(sim);
            Assert.AreEqual(3, sim.SegmentFailCount);
            Assert.IsTrue(sim.AssistActive, "4th attempt in the web segment should be assisted.");
            Assert.AreEqual(DreamWorldSpiderRhythm.SilkWindowSeconds(true), sim.SpiderSilkWindowSeconds, 0.01f,
                "Assisted web segment should use the Easy silk window (+1.2s).");
            Assert.AreEqual(DreamWorldConfig.SpiderLowY, sim.SpiderYAt(spider, 3.5f), 0.01f,
                "At t=3.5s the Easy rhythm is still Low (Normal would already be retracting).");
            Assert.Less(DreamWorldSpiderRhythm.YAt(3.5f, spider.TimeOffset, false), DreamWorldConfig.SpiderLowY,
                "Sanity: the Normal rhythm at t=3.5s is above Low.");
        }

        private static void DropOntoBeetleEdge(DreamWorldSimulation sim, float offsetBeyondRight)
        {
            DreamWorldPoint pose = sim.BeetlePosition(0);
            float offset = DreamWorldInsectSupport.Beetle.Right + offsetBeyondRight;
            float top = pose.Y + DreamWorldInsectSupport.Beetle.TopAt(offset);
            SetState(sim, nameof(sim.Phase), DreamWorldPhase.Airborne);
            SetState(sim, nameof(sim.X), pose.X + offset);
            SetState(sim, nameof(sim.Y), top - 2f);
            SetState(sim, nameof(sim.VelocityY), 200f);
            SetState(sim, nameof(sim.VelocityX), 0f);
            sim.Step(DreamWorldInput.None, 1f / 60f);
        }

        [Test]
        public void HiddenAssistWidensInsectLandingOnlyWhileActive()
        {
            var normal = StartAtCheckpoint(DreamWorldConfig.BeetleSectionEntryCheckpointIndex);
            DropOntoBeetleEdge(normal, 10f);
            Assert.AreNotEqual(DreamWorldSupportKind.Beetle, normal.SupportKind,
                "Without assist, landing 10u past the beetle edge should miss.");

            var sim = StartAtCheckpoint(DreamWorldConfig.BeetleSectionEntryCheckpointIndex);
            ForceFallToGameOverAndRetry(sim);
            ForceFallToGameOverAndRetry(sim);
            ForceFallToGameOverAndRetry(sim);
            Assert.IsTrue(sim.AssistActive, "4th beetle attempt should be assisted.");

            DropOntoBeetleEdge(sim, 10f);
            Assert.AreEqual(DreamWorldPhase.Grounded, sim.Phase);
            Assert.AreEqual(DreamWorldSupportKind.Beetle, sim.SupportKind,
                "Assisted landing should accept 10u past the authored edge (+18 bonus).");
            Assert.AreEqual(0, sim.SupportIndex);

            var easy = StartAtCheckpoint(DreamWorldConfig.BeetleSectionEntryCheckpointIndex, easy: true);
            DropOntoBeetleEdge(easy, 10f);
            Assert.AreNotEqual(DreamWorldSupportKind.Beetle, easy.SupportKind,
                "Explicit Easy keeps the authored insect profile (no landing bonus).");
        }

        [Test]
        public void ExplicitEasyNeverTriggersHiddenAssist()
        {
            var sim = new DreamWorldSimulation(easyMode: true, initialCheckpointIndex: DreamWorldConfig.GlideCheckpointIndex);
            Assert.IsTrue(sim.EasyMode);
            for (int attempt = 0; attempt < 5; attempt++)
            {
                SetState(sim, nameof(sim.Phase), DreamWorldPhase.Airborne);
                SetState(sim, nameof(sim.Y), 2500f);
                sim.Step(DreamWorldInput.None, 1f / 60f);
                Assert.IsFalse(sim.AssistActive, $"Explicit Easy must never assist (attempt {attempt + 1}).");
                Assert.AreEqual(DreamWorldConfig.GlideForwardSpeedFor(true), sim.GlideSpeed, 0.01f);
            }

            Assert.AreEqual(5, sim.Falls);
            Assert.IsFalse(sim.AssistActive);
        }
    }
}
