using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.BearChase.Core;

namespace YunaLegend.BearChase.Tests
{
    /// <summary>
    /// Balanceamento aprovado em 2026-12-20 (auditoria, item 6):
    /// Normal com intervalo final de arremesso de 0,80 s e mira de 75% na faixa
    /// da Yuna; Easy de 10,2 a 13,0 m/s, multiplicador de intervalo de 1,45
    /// e mira preservada em 62%.
    /// </summary>
    public sealed class BearChaseBalanceTests
    {
        [Test]
        public void NormalTuning_UsesFinalThrowIntervalOfPointEightSeconds()
        {
            var tuning = BearChaseTuningSpec.Default;

            Assert.AreEqual(0.80f, tuning.ThrowIntervalEnd, 0.0001f);
            Assert.AreEqual(1.50f, tuning.EvaluateThrowInterval(0f), 0.0001f);
            Assert.AreEqual(0.80f, tuning.EvaluateThrowInterval(1f), 0.0001f);
            Assert.AreEqual(1.15f, tuning.EvaluateThrowInterval(0.5f), 0.0001f);
        }

        [Test]
        public void NormalTuning_AimsAtYunaLaneSeventyFivePercentOfTheTime()
        {
            Assert.AreEqual(0.75f, BearChaseTuningSpec.Default.ThrowAimAtYunaChance, 0.0001f);
        }

        [Test]
        public void NormalTuning_KeepsForwardSpeedCurve()
        {
            var tuning = BearChaseTuningSpec.Default;

            Assert.AreEqual(11.4f, tuning.EvaluateForwardSpeed(0f), 0.0001f);
            Assert.AreEqual(15.2f, tuning.EvaluateForwardSpeed(1f), 0.0001f);
        }

        [Test]
        public void EasyTuning_RunsFromTenPointTwoToThirteenMetersPerSecond()
        {
            var easy = BearChaseTuningSpec.Default.WithEasyMode();

            Assert.AreEqual(10.2f, easy.BaseForwardSpeed, 0.0001f);
            Assert.AreEqual(13.0f, easy.MaxForwardSpeed, 0.0001f);
            Assert.AreEqual(10.2f, easy.EvaluateForwardSpeed(0f), 0.0001f);
            Assert.AreEqual(11.6f, easy.EvaluateForwardSpeed(0.5f), 0.0001f);
            Assert.AreEqual(13.0f, easy.EvaluateForwardSpeed(1f), 0.0001f);
        }

        [Test]
        public void EasyTuning_SpacesThrowsByOnePointFortyFiveAndKeepsAimAtSixtyTwoPercent()
        {
            var easy = BearChaseTuningSpec.Default.WithEasyMode();

            Assert.AreEqual(1.45f, easy.EasyModeThrowMultiplier, 0.0001f);
            Assert.AreEqual(0.62f, easy.ThrowAimAtYunaChance, 0.0001f);
            Assert.AreEqual(0.80f * 1.45f, easy.EvaluateThrowInterval(1f), 0.0001f);
            Assert.AreEqual(1.50f * 1.45f, easy.EvaluateThrowInterval(0f), 0.0001f);
        }

        [Test]
        public void EasySimulation_StartsAtTenPointTwoMetersPerSecond()
        {
            var sim = new BearChaseSimulation(easyMode: true);
            sim.ResetFullStage(skipEntrance: true, useEasyMode: true);
            sim.Step(0.1f);

            Assert.AreEqual(sim.TuningSpec.EvaluateForwardSpeed(sim.NormalizedProgress), sim.CurrentForwardSpeed, 0.001f);
            Assert.Less(sim.CurrentForwardSpeed, 10.3f, "O Easy deve comecar perto de 10,2 m/s, abaixo do Normal.");
        }

        [Test]
        public void ThrowScheduler_WithFullAimChance_AlwaysTargetsYunaLane()
        {
            var tuning = new BearChaseTuningSpec(throwAimAtYunaChance: 1f);
            List<BearChaseThrownToyState> spawned = CollectThrows(tuning, yunaLaneX: 1.85f, steps: 1200, wrap: false);

            Assert.GreaterOrEqual(spawned.Count, 8);
            for (int i = 0; i < spawned.Count; i++)
            {
                Assert.AreEqual(1.85f, spawned[i].TargetLaneX, 0.0001f,
                    "Com mira de 100%, todo arremesso deve mirar a faixa atual da Yuna.");
            }
        }

        [Test]
        public void ThrowScheduler_WithZeroAimChance_RarelyTargetsYunaLane()
        {
            var tuning = new BearChaseTuningSpec(throwAimAtYunaChance: 0f);
            List<BearChaseThrownToyState> spawned = CollectThrows(tuning, yunaLaneX: -1.85f);

            Assert.GreaterOrEqual(spawned.Count, 25);
            Assert.Less(YunaLaneRate(spawned, -1.85f), 0.6f,
                "Com mira de 0%, a faixa da Yuna so deve ser escolhida pelo sorteio uniforme.");
        }

        [Test]
        public void ThrowScheduler_NormalAimTargetsYunaLaneMostOfTheTime()
        {
            List<BearChaseThrownToyState> spawned = CollectThrows(BearChaseTuningSpec.Default, yunaLaneX: -1.85f);

            Assert.GreaterOrEqual(spawned.Count, 25);
            Assert.That(YunaLaneRate(spawned, -1.85f), Is.InRange(0.6f, 1.0f),
                "A mira de 75% do Normal deve mirar a faixa da Yuna na maioria dos arremessos.");
        }

        [Test]
        public void ThrowScheduler_EasyThrowsLessOftenThanNormalAtFinaleProgress()
        {
            int normalCount = CountThrowsAtProgress(BearChaseTuningSpec.Default, 1f);
            int easyCount = CountThrowsAtProgress(BearChaseTuningSpec.Default.WithEasyMode(), 1f);

            Assert.Greater(normalCount, 10);
            Assert.Less(easyCount, normalCount);
            Assert.GreaterOrEqual(easyCount, normalCount * 0.5f);
        }

        private static List<BearChaseThrownToyState> CollectThrows(
            BearChaseTuningSpec tuning, float yunaLaneX, int steps = 3600, bool wrap = true)
        {
            var scheduler = new BearChaseThrowScheduler(seed: 20261220);
            var track = BearChaseTrackSpec.Default;
            var spawned = new List<BearChaseThrownToyState>();
            float yunaZ = 20f;
            const float dt = 1f / 60f;
            const float speed = 20f;
            for (int i = 0; i < steps; i++)
            {
                yunaZ += speed * dt;
                if (wrap && yunaZ >= 520f)
                {
                    yunaZ = 20f;
                }
                scheduler.Step(
                    dt,
                    yunaZ,
                    yunaLaneX,
                    speed,
                    yunaZ + 12f,
                    0f,
                    yunaZ / track.TrackLength,
                    tuning,
                    track,
                    null,
                    toy => spawned.Add(toy),
                    null);
            }

            return spawned;
        }

        private static int CountThrowsAtProgress(BearChaseTuningSpec tuning, float normalizedProgress)
        {
            var scheduler = new BearChaseThrowScheduler(seed: 777);
            var track = BearChaseTrackSpec.Default;
            int count = 0;
            float yunaZ = 20f;
            const float dt = 1f / 60f;
            for (int i = 0; i < 3600; i++)
            {
                yunaZ += 12f * dt;
                if (yunaZ >= track.TrackLength - 30f)
                {
                    yunaZ = 20f;
                }

                scheduler.Step(
                    dt,
                    yunaZ,
                    0f,
                    12f,
                    yunaZ + 12f,
                    0f,
                    normalizedProgress,
                    tuning,
                    track,
                    null,
                    _ => count++,
                    null);
            }

            return count;
        }

        [Test]
        public void Assist_TwoDefeatsStillNormal_ThirdDefeatActivatesEasyTuningOnFourthRun()
        {
            var sim = new BearChaseSimulation(seed: 42019);

            for (int attempt = 1; attempt <= 3; attempt++)
            {
                sim.RetryChase(activateEasyMode: false);
                Assert.IsFalse(sim.AssistActive, "Assistencia so liga na 4a corrida.");
                Assert.AreEqual(3, sim.MaxHearts);
                Assert.AreEqual(11.4f, sim.TuningSpec.BaseForwardSpeed, 0.0001f);

                LoseRunByAimingAtToys(sim);
                Assert.AreEqual(attempt, sim.ConsecutiveDefeats);
            }

            // 4a corrida: tuning Easy completo, sem aviso e sem Easy explicito
            sim.RetryChase(activateEasyMode: false);
            Assert.IsTrue(sim.AssistActive);
            Assert.IsFalse(sim.EasyMode, "Assistencia oculta nao e Easy explicito.");
            Assert.AreEqual(6, sim.MaxHearts);
            Assert.AreEqual(6, sim.Hearts);
            Assert.AreEqual(10.2f, sim.TuningSpec.BaseForwardSpeed, 0.0001f);
            Assert.AreEqual(13.0f, sim.TuningSpec.MaxForwardSpeed, 0.0001f);
            Assert.AreEqual(1.45f, sim.TuningSpec.EasyModeThrowMultiplier, 0.0001f);
            Assert.AreEqual(0.62f, sim.TuningSpec.ThrowAimAtYunaChance, 0.0001f);
        }

        [Test]
        public void Assist_VictoryResetsCounterAndDisablesAssist()
        {
            var sim = new BearChaseSimulation(seed: 42019);

            for (int attempt = 0; attempt < 3; attempt++)
            {
                sim.RetryChase(activateEasyMode: false);
                LoseRunByAimingAtToys(sim);
            }

            sim.RetryChase(activateEasyMode: false);
            Assert.IsTrue(sim.AssistActive);

            // Vence a corrida assistida desviando dos brinquedos
            for (int i = 0; i < 6000 && sim.Phase != BearChasePhase.Victory; i++)
            {
                SteerAwayFromNearestToy(sim);
                sim.Step(1f / 60f);
            }

            Assert.AreEqual(BearChasePhase.Victory, sim.Phase);
            Assert.AreEqual(0, sim.ConsecutiveDefeats, "Vencer zera o contador de derrotas.");
            Assert.IsFalse(sim.AssistActive, "Vencer desliga a assistencia.");

            sim.RetryChase(activateEasyMode: false);
            Assert.IsFalse(sim.AssistActive);
            Assert.AreEqual(3, sim.MaxHearts, "A corrida seguinte volta ao Normal.");
        }

        [Test]
        public void Assist_ExplicitEasyMode_NeverActivates()
        {
            var sim = new BearChaseSimulation(seed: 42019);

            for (int attempt = 0; attempt < 3; attempt++)
            {
                sim.RetryChase(activateEasyMode: false);
                LoseRunByAimingAtToys(sim);
            }

            // Jogador aceita a oferta explicita: Easy de verdade, sem assistencia
            sim.RetryChase(activateEasyMode: true);
            Assert.IsTrue(sim.EasyMode);
            Assert.IsFalse(sim.AssistActive);
            Assert.AreEqual(6, sim.MaxHearts);
        }

        private static void LoseRunByAimingAtToys(BearChaseSimulation sim)
        {
            for (int i = 0; i < 3600; i++)
            {
                AimAtNearestUpcomingToy(sim);
                sim.Step(1f / 60f);
                if (sim.Phase == BearChasePhase.RetryModal)
                {
                    break;
                }
            }

            Assert.AreEqual(0, sim.Hearts, "A corrida deveria terminar em derrota.");
        }

        private static void AimAtNearestUpcomingToy(BearChaseSimulation sim)
        {
            float bestDist = float.MaxValue;
            float targetLane = 0f;
            var toys = sim.ActiveThrownToys;
            for (int i = 0; i < toys.Count; i++)
            {
                BearChaseThrownToyState t = toys[i];
                if (t.Phase == BearChaseThrownToyPhase.Deflected || t.Phase == BearChaseThrownToyPhase.Expired)
                {
                    continue;
                }

                float dz = t.CurrentZ - sim.YunaZ;
                if (dz >= -0.2f && dz < bestDist)
                {
                    bestDist = dz;
                    targetLane = t.Phase == BearChaseThrownToyPhase.InFlight ? t.TargetLaneX : t.CurrentLaneX;
                }
            }

            float diff = targetLane - sim.YunaLaneOffsetX;
            sim.SetLateralInput(System.Math.Abs(diff) < 0.05f ? 0f : System.Math.Sign(diff));
        }

        private static void SteerAwayFromNearestToy(BearChaseSimulation sim)
        {
            float[] lanes = { -1.85f, 0f, 1.85f };
            float bestSafeLane = 0f;
            float bestClearance = -1f;

            for (int l = 0; l < lanes.Length; l++)
            {
                float candidate = lanes[l];
                float minDz = float.MaxValue;
                var toys = sim.ActiveThrownToys;
                for (int i = 0; i < toys.Count; i++)
                {
                    BearChaseThrownToyState t = toys[i];
                    if (t.Phase == BearChaseThrownToyPhase.Deflected || t.Phase == BearChaseThrownToyPhase.Expired)
                    {
                        continue;
                    }

                    float lane = t.Phase == BearChaseThrownToyPhase.InFlight ? t.TargetLaneX : t.CurrentLaneX;
                    if (System.Math.Abs(lane - candidate) < 0.5f)
                    {
                        float dz = t.CurrentZ - sim.YunaZ;
                        if (dz > -0.5f && dz < minDz)
                        {
                            minDz = dz;
                        }
                    }
                }

                if (minDz > bestClearance)
                {
                    bestClearance = minDz;
                    bestSafeLane = candidate;
                }
            }

            float diff = bestSafeLane - sim.YunaLaneOffsetX;
            sim.SetLateralInput(System.Math.Abs(diff) < 0.05f ? 0f : System.Math.Sign(diff));
        }

        private static float YunaLaneRate(List<BearChaseThrownToyState> throws, float yunaLaneX)
        {
            if (throws.Count == 0)
            {
                return 0f;
            }

            int hits = 0;
            for (int i = 0; i < throws.Count; i++)
            {
                if (System.Math.Abs(throws[i].TargetLaneX - yunaLaneX) < 0.001f)
                {
                    hits++;
                }
            }

            return (float)hits / throws.Count;
        }
    }
}
