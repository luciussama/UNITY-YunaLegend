using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YunaLegend.Picnic.Core;

namespace YunaLegend.Picnic.Tests
{
    /// <summary>
    /// Balanceamento aprovado em 2026-12-20 (auditoria, item 7):
    /// Normal com checkpoint curando +1, nuvem de 2,6 s, windup da lagarta
    /// angry de 0,38 s e cooldown da abelha de 1,5 s; Easy com nuvem de 4,2 s,
    /// windup angry de 0,45 s, cooldown da abelha de 2,6 s e resgate sem
    /// derrota preservado.
    /// </summary>
    public sealed class PicnicBalanceTests
    {
        [Test]
        public void CloudDuration_IsTwoPointSixNormalAndFourPointTwoEasy()
        {
            Assert.That(PicnicLevelData.CloudDurationFor(PicnicDifficulty.Normal), Is.EqualTo(2.6f));
            Assert.That(PicnicLevelData.CloudDurationFor(PicnicDifficulty.Easy), Is.EqualTo(4.2f));
        }

        [Test]
        public void CloudStatus_NormalDissolvesAtTwoPointSixAndEasyAtFourPointTwo()
        {
            var clouds = new Dictionary<string, float> { { "nuvem-teste", 0f } };

            Assert.That(PicnicLevelData.GetCloudStatus("nuvem-teste", clouds, PicnicDifficulty.Normal, 2.59f).Solid, Is.True);
            Assert.That(PicnicLevelData.GetCloudStatus("nuvem-teste", clouds, PicnicDifficulty.Normal, 2.6f).Solid, Is.False);
            Assert.That(PicnicLevelData.GetCloudStatus("nuvem-teste", clouds, PicnicDifficulty.Normal, 6.6f).Solid, Is.True,
                "A nuvem deve reaparecer apos a janela de dissolucao.");

            Assert.That(PicnicLevelData.GetCloudStatus("nuvem-teste", clouds, PicnicDifficulty.Easy, 2.6f).Solid, Is.True);
            Assert.That(PicnicLevelData.GetCloudStatus("nuvem-teste", clouds, PicnicDifficulty.Easy, 4.19f).Solid, Is.True);
            Assert.That(PicnicLevelData.GetCloudStatus("nuvem-teste", clouds, PicnicDifficulty.Easy, 4.2f).Solid, Is.False);
        }

        // Bandeiras + assistencia oculta (regras do jogador, 2026-12-20):
        // checkpoint de posicao nao cura no Normal e cura +1 no Easy;
        // bandeira restaura o HP cheio nos dois modos.
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(0, 1)]
        public void CheckpointHeal_PositionNormalHealsZero(int currentHp, int expectedHp)
        {
            Assert.That(
                PicnicSimulation.CheckpointHealedHp(currentHp, PicnicDifficulty.Normal, isFlagCheckpoint: false),
                Is.EqualTo(expectedHp));
        }

        [TestCase(1, 2)]
        [TestCase(5, 6)]
        [TestCase(6, 6)]
        public void CheckpointHeal_PositionEasyHealsOne(int currentHp, int expectedHp)
        {
            Assert.That(
                PicnicSimulation.CheckpointHealedHp(currentHp, PicnicDifficulty.Easy, isFlagCheckpoint: false),
                Is.EqualTo(expectedHp));
        }

        [TestCase(PicnicDifficulty.Normal, 1, 3)]
        [TestCase(PicnicDifficulty.Normal, 2, 3)]
        [TestCase(PicnicDifficulty.Easy, 1, 6)]
        [TestCase(PicnicDifficulty.Easy, 5, 6)]
        public void CheckpointHeal_FlagRestoresFullHp(PicnicDifficulty difficulty, int currentHp, int expectedHp)
        {
            Assert.That(
                PicnicSimulation.CheckpointHealedHp(currentHp, difficulty, isFlagCheckpoint: true),
                Is.EqualTo(expectedHp));
        }

        [Test]
        public void FlagCheckpoints_AreExactlyAerialExitAndFinalRiverRegionStart()
        {
            var level = PicnicLevelData.Default;

            Assert.That(level.Checkpoints.Count, Is.EqualTo(10));
            Assert.That(level.FlagCheckpointIndices.Count, Is.EqualTo(2), "Apenas 2 bandeiras na fase.");
            Assert.That(level.IsFlagCheckpoint(5), Is.True, "Saida do trecho aereo e bandeira.");
            Assert.That(level.IsFlagCheckpoint(8), Is.True, "Inicio da regiao do rio final e bandeira.");
            for (int i = 0; i < level.Checkpoints.Count; i++)
            {
                if (i != 5 && i != 8)
                {
                    Assert.That(level.IsFlagCheckpoint(i), Is.False, $"Checkpoint {i} deve ser so posicao.");
                }
            }

            var sim = new PicnicSimulation();
            Assert.That(sim.IsFlagCheckpoint(5), Is.True);
            Assert.That(sim.IsFlagCheckpoint(8), Is.True);
            Assert.That(sim.IsFlagCheckpoint(1), Is.False);
        }

        [Test]
        public void ReachingFlagCheckpoint_RestoresFullHp()
        {
            var sim = new PicnicSimulation(initialCheckpoint: 7);
            bool flagReached = false;
            sim.CheckpointReached += index => flagReached |= index == 8;

            float accumulatedTime = 0f;
            for (int frame = 0; frame < 60 * 180 && !flagReached && sim.Stage == PicnicStage.Running; frame++)
            {
                PicnicQaPilot.Advance(sim, 1f / 60f, ref accumulatedTime);
            }

            Assert.That(flagReached, Is.True, $"Stopped at x={sim.PlayerX}, stage={sim.Stage}");
            Assert.That(sim.Hp, Is.EqualTo(3), "Alcancar a bandeira restaura o HP cheio.");
        }

        [Test]
        public void Assist_ThreeDefeatsInSegment_ActivatesEasyParameters_AndAdvanceDisables()
        {
            var sim = new PicnicSimulation();

            for (int defeat = 1; defeat <= 3; defeat++)
            {
                WalkIntoRiverUntilDefeat(sim);
                Assert.That(sim.Stage, Is.EqualTo(PicnicStage.GameOver));
                Assert.That(sim.SegmentDefeatCount, Is.EqualTo(defeat));
                Assert.That(sim.Retry(), Is.True);
                Assert.That(sim.Hp, Is.EqualTo(3), "Respawn continua com HP cheio.");
                if (defeat < 3)
                {
                    Assert.That(sim.AssistActive, Is.False, "Assistencia so liga na 4a tentativa.");
                }
            }

            Assert.That(sim.AssistActive, Is.True);

            // Parametro comportamental: windup angry do trecho assistido e o do Easy (0,45 s)
            PicnicEnemyRuntime caterpillar = sim.Enemies.First(
                e => e.Spec.Kind == PicnicEnemyKind.Caterpillar && e.Spec.Route == null);
            caterpillar.Hp = 1;
            caterpillar.AttackPhase = "windup";
            caterpillar.AttackAge = 0f;
            for (int i = 0; i < 48; i++)
            {
                caterpillar.X = sim.PlayerX + 300f;
                sim.Step(PicnicLevelData.FixedStep, default);
            }

            Assert.That(caterpillar.AttackPhase, Is.EqualTo("windup"),
                "Com assistencia, 0,40 s ainda e windup (Easy 0,45 s; Normal ja teria investido).");

            // Alcancar o proximo checkpoint desliga a assistencia e zera o contador
            bool advanced = false;
            sim.CheckpointReached += _ => advanced = true;
            float accumulatedTime = 0f;
            for (int frame = 0; frame < 60 * 180 && !advanced && sim.Stage == PicnicStage.Running; frame++)
            {
                PicnicQaPilot.Advance(sim, 1f / 60f, ref accumulatedTime);
            }

            Assert.That(advanced, Is.True, $"Stopped at x={sim.PlayerX}, stage={sim.Stage}");
            Assert.That(sim.AssistActive, Is.False);
            Assert.That(sim.SegmentDefeatCount, Is.EqualTo(0));
        }

        [Test]
        public void Assist_ExplicitEasyMode_NeverActivates()
        {
            var sim = new PicnicSimulation(easyMode: true, initialCheckpoint: 1);

            // No Easy, cair no rio vira resgate (sem derrota): nunca conta nem assiste
            for (int frame = 0; frame < 60 * 60; frame++)
            {
                sim.Step(PicnicLevelData.FixedStep, new PicnicInput(1f, false));
            }

            Assert.That(sim.SegmentDefeatCount, Is.EqualTo(0));
            Assert.That(sim.AssistActive, Is.False);
        }

        private static void WalkIntoRiverUntilDefeat(PicnicSimulation sim)
        {
            // Piloto ate a margem do primeiro riacho (x=2440) e depois anda sem pular: cai na agua.
            float accumulatedTime = 0f;
            for (int frame = 0; frame < 60 * 120 && sim.PlayerX < 2250f && sim.Stage != PicnicStage.GameOver; frame++)
            {
                PicnicQaPilot.Advance(sim, 1f / 60f, ref accumulatedTime);
            }

            for (int frame = 0; frame < 60 * 30 && sim.Stage != PicnicStage.GameOver; frame++)
            {
                sim.Step(PicnicLevelData.FixedStep, new PicnicInput(1f, false));
            }
        }

        [Test]
        public void MaxHp_IsThreeNormalAndSixEasy()
        {
            Assert.That(PicnicSimulation.MaxHpFor(PicnicDifficulty.Normal), Is.EqualTo(3));
            Assert.That(PicnicSimulation.MaxHpFor(PicnicDifficulty.Easy), Is.EqualTo(6));
            Assert.That(new PicnicSimulation().MaxHp, Is.EqualTo(3));
            Assert.That(new PicnicSimulation(easyMode: true).MaxHp, Is.EqualTo(6));
        }

        [Test]
        public void RespawnAtCheckpoint_StillStartsWithFullHp()
        {
            var normal = new PicnicSimulation(initialCheckpoint: 1);
            Assert.That(normal.Hp, Is.EqualTo(3));

            var easy = new PicnicSimulation(easyMode: true, initialCheckpoint: 1);
            Assert.That(easy.Hp, Is.EqualTo(6));
        }

        [Test]
        public void ReachingCheckpoint_InEasyKeepsFullHp()
        {
            var level = PicnicLevelData.Default;
            int startCheckpoint = level.Checkpoints.Count - 3;
            var sim = new PicnicSimulation(easyMode: true, initialCheckpoint: startCheckpoint);
            bool checkpointReached = false;
            sim.CheckpointReached += _ => checkpointReached = true;

            float accumulatedTime = 0f;
            for (int frame = 0; frame < 60 * 120 && !checkpointReached && sim.Stage == PicnicStage.Running; frame++)
            {
                PicnicQaPilot.Advance(sim, 1f / 60f, ref accumulatedTime);
            }

            Assert.That(checkpointReached, Is.True, $"Stopped at x={sim.PlayerX}, stage={sim.Stage}");
            Assert.That(sim.Hp, Is.EqualTo(6));
        }

        [Test]
        public void AngryCaterpillarWindup_IsPointThreeEightNormalAndPointFourFiveEasy()
        {
            Assert.That(PicnicSimulation.AngryCaterpillarWindupSeconds, Is.EqualTo(0.38f));
            Assert.That(PicnicSimulation.EasyAngryCaterpillarWindupSeconds, Is.EqualTo(0.45f));
            Assert.That(PicnicSimulation.AngryCaterpillarWindupFor(PicnicDifficulty.Normal), Is.EqualTo(0.38f));
            Assert.That(PicnicSimulation.AngryCaterpillarWindupFor(PicnicDifficulty.Easy), Is.EqualTo(0.45f));
        }

        [Test]
        public void AngryCaterpillar_StaysInWindupUntilPointThreeEightSeconds()
        {
            var sim = new PicnicSimulation(initialCheckpoint: 1);
            PicnicEnemyRuntime caterpillar = sim.Enemies.First(
                e => e.Spec.Kind == PicnicEnemyKind.Caterpillar && e.Spec.Route == null);
            caterpillar.Hp = 1;
            caterpillar.X = sim.PlayerX + 300f;
            caterpillar.AttackPhase = "windup";
            caterpillar.AttackAge = 0f;

            // 0,30 s de windup: ainda nao investiu (o limite antigo era 0,26 s).
            // Reposiciona a lagarta perto da Yuna a cada passo para ela seguir
            // sendo simulada (a simulacao so atualiza inimigos a menos de 1100 u).
            for (int i = 0; i < 36; i++)
            {
                caterpillar.X = sim.PlayerX + 300f;
                sim.Step(PicnicLevelData.FixedStep, default);
            }

            Assert.That(caterpillar.AttackPhase, Is.EqualTo("windup"));

            // Ultrapassando 0,38 s, a investida comeca.
            for (int i = 0; i < 24 && caterpillar.AttackPhase == "windup"; i++)
            {
                caterpillar.X = sim.PlayerX + 300f;
                sim.Step(PicnicLevelData.FixedStep, default);
            }

            Assert.That(caterpillar.AttackPhase, Is.EqualTo("charge"));
        }

        [Test]
        public void BeeCooldown_IsOnePointFiveNormalAndTwoPointSixEasy()
        {
            Assert.That(PicnicEncountersState.BeeCooldownFor(PicnicDifficulty.Normal), Is.EqualTo(1.5f));
            Assert.That(PicnicEncountersState.BeeCooldownFor(PicnicDifficulty.Easy), Is.EqualTo(2.6f));
        }

        [TestCase(PicnicDifficulty.Normal, 1.5f)]
        [TestCase(PicnicDifficulty.Easy, 2.6f)]
        public void Bee_AfterDiveWaitsModeCooldown(PicnicDifficulty difficulty, float expectedCooldown)
        {
            var level = PicnicLevelData.Default;
            PicnicBeeState bee = new PicnicEncountersState(level).Bees
                .First(b => b.SupportId.StartsWith("trecho-8-gramado"));
            var ground = level.PlatformById[bee.SupportId];
            float center = (bee.HomeX + bee.OtherX) * 0.5f;
            float surface = PicnicLevelData.SurfaceY(ground, center);

            float landingCooldown = -1f;
            PicnicBeePhase previous = bee.Phase;
            for (int step = 0; step < 720 && landingCooldown < 0f; step++)
            {
                PicnicEncountersState.TickBee(bee, level, center, surface, PicnicLevelData.FixedStep, difficulty, out _, out _);
                if (previous == PicnicBeePhase.Dive && bee.Phase == PicnicBeePhase.Patrol)
                {
                    landingCooldown = bee.Cooldown;
                }

                previous = bee.Phase;
            }

            Assert.That(landingCooldown, Is.EqualTo(expectedCooldown).Within(0.0001f));
        }
    }
}
