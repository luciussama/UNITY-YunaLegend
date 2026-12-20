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

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        [TestCase(3, 3)]
        [TestCase(0, 1)]
        public void CheckpointHeal_NormalRestoresOnlyOneHp(int currentHp, int expectedHp)
        {
            Assert.That(PicnicSimulation.CheckpointHealedHp(currentHp, PicnicDifficulty.Normal), Is.EqualTo(expectedHp));
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(6)]
        public void CheckpointHeal_EasyKeepsFullHeal(int currentHp)
        {
            Assert.That(PicnicSimulation.CheckpointHealedHp(currentHp, PicnicDifficulty.Easy), Is.EqualTo(6));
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
