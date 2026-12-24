using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    [TestFixture]
    public sealed class TheatreActOneV2Tests
    {
        private const double Beat = BeatGrid.OfficialBeatPeriodSeconds;

        private static BeatClock CreateClock()
        {
            return new BeatClock(BeatGrid.Official);
        }

        [Test]
        public void SweepBeam_FollowsEightBeatCycle_OneWarningTwoSweepingFiveOff_AndIsOffInEntering()
        {
            BeatClock clock = CreateClock();

            // Entering nunca tem facho, mesmo em tempos onde o ciclo estaria varrendo.
            TheatreSweepSnapshot entering = TheatreActOneClockRules.EvaluateSweep(
                TheatreActOneState.Entering,
                clock,
                Beat * 1.5);
            Assert.AreEqual(TheatreSweepPhase.Off, entering.Phase);

            // Batida 0 do ciclo (0..1): Warning no canto esquerdo.
            TheatreSweepSnapshot warning = TheatreActOneClockRules.EvaluateSweep(
                TheatreActOneState.Traversal,
                clock,
                Beat * 0.5);
            Assert.AreEqual(TheatreSweepPhase.Warning, warning.Phase);
            Assert.AreEqual(0, warning.BeatInCycle);
            Assert.AreEqual(TheatreActOneClockRules.DefaultSweepStartX, warning.CenterX, 0.001f);

            // Batidas 1..2 do ciclo (1..3): Sweeping da esquerda para a direita.
            TheatreSweepSnapshot sweepStart = TheatreActOneClockRules.EvaluateSweep(
                TheatreActOneState.Traversal,
                clock,
                Beat * 1.0 + 0.001);
            TheatreSweepSnapshot sweepMid = TheatreActOneClockRules.EvaluateSweep(
                TheatreActOneState.Traversal,
                clock,
                Beat * 2.0);
            TheatreSweepSnapshot sweepEnd = TheatreActOneClockRules.EvaluateSweep(
                TheatreActOneState.Traversal,
                clock,
                Beat * 2.99);

            Assert.AreEqual(TheatreSweepPhase.Sweeping, sweepStart.Phase);
            Assert.AreEqual(TheatreSweepPhase.Sweeping, sweepMid.Phase);
            Assert.AreEqual(TheatreSweepPhase.Sweeping, sweepEnd.Phase);
            Assert.Less(sweepStart.CenterX, sweepMid.CenterX);
            Assert.Less(sweepMid.CenterX, sweepEnd.CenterX);

            float expectedMid = (TheatreActOneClockRules.DefaultSweepStartX + TheatreActOneClockRules.DefaultSweepEndX) * 0.5f;
            Assert.AreEqual(expectedMid, sweepMid.CenterX, 0.01f);

            // Batidas 3..7 do ciclo (3..8): 5 batidas apagado.
            for (int b = 3; b < 8; b++)
            {
                TheatreSweepSnapshot off = TheatreActOneClockRules.EvaluateSweep(
                    TheatreActOneState.Traversal,
                    clock,
                    Beat * (b + 0.4));
                Assert.AreEqual(TheatreSweepPhase.Off, off.Phase, "Batida " + b + " do ciclo deve estar Off");
            }

            // Proximo ciclo (batida 8 = Warning novamente, batida 9.5 = Sweeping).
            Assert.AreEqual(
                TheatreSweepPhase.Warning,
                TheatreActOneClockRules.EvaluateSweep(TheatreActOneState.Traversal, clock, Beat * 8.2).Phase);
            Assert.AreEqual(
                TheatreSweepPhase.Sweeping,
                TheatreActOneClockRules.EvaluateSweep(TheatreActOneState.Traversal, clock, Beat * 9.5).Phase);
        }

        [Test]
        public void SpottedDetection_CatchesFloorInsideSweep_ButProtectsFurnitureAirEnteringAndExitSpot()
        {
            BeatClock clock = CreateClock();
            double midSweepTime = Beat * 2.0; // Centro da varredura (~ -3.2)
            TheatreSweepSnapshot sweep = TheatreActOneClockRules.EvaluateSweep(
                TheatreActOneState.Traversal,
                clock,
                midSweepTime);

            // 1. No chao dentro da faixa varrida durante Sweeping => Vista!
            Assert.IsTrue(
                TheatreActOneClockRules.IsPlayerSpotted(
                    TheatreActOneState.Traversal,
                    clock,
                    midSweepTime,
                    playerX: sweep.CenterX,
                    isGroundedOnStageFloor: true,
                    isOnFurniture: false));

            // 2. Sobre a mobilia (mesmo X, durante a varredura!) => Seguro!
            Assert.IsFalse(
                TheatreActOneClockRules.IsPlayerSpotted(
                    TheatreActOneState.Traversal,
                    clock,
                    midSweepTime,
                    playerX: sweep.CenterX,
                    isGroundedOnStageFloor: false,
                    isOnFurniture: true));

            // 3. No ar (pulando sobre o facho) => Seguro!
            Assert.IsFalse(
                TheatreActOneClockRules.IsPlayerSpotted(
                    TheatreActOneState.Traversal,
                    clock,
                    midSweepTime,
                    playerX: sweep.CenterX,
                    isGroundedOnStageFloor: false,
                    isOnFurniture: false));

            // 4. Fase Entering => Seguro!
            Assert.IsFalse(
                TheatreActOneClockRules.IsPlayerSpotted(
                    TheatreActOneState.Entering,
                    clock,
                    midSweepTime,
                    playerX: sweep.CenterX,
                    isGroundedOnStageFloor: true,
                    isOnFurniture: false));

            // 5. Durante a batida de aviso (Warning) => ainda nao vista!
            Assert.IsFalse(
                TheatreActOneClockRules.IsPlayerSpotted(
                    TheatreActOneState.Traversal,
                    clock,
                    Beat * 0.5,
                    playerX: TheatreActOneClockRules.DefaultSweepStartX,
                    isGroundedOnStageFloor: true,
                    isOnFurniture: false));

            // 6. Dentro do lugar iluminado dela na saida => Seguro!
            Assert.IsFalse(
                TheatreActOneClockRules.IsPlayerSpotted(
                    TheatreActOneState.Traversal,
                    clock,
                    midSweepTime,
                    playerX: 10.8f,
                    isGroundedOnStageFloor: true,
                    isOnFurniture: false,
                    sweepStartX: 9.0f,
                    sweepEndX: 11.5f));
        }

        [Test]
        public void MaestrinaLookBack_OccursEveryFourBarsForTwoBeats_AndTimeoutFiresAtThirtyTwoBars()
        {
            BeatClock clock = CreateClock();

            // Compasso 0 (abertura) nao olha para tras.
            Assert.IsFalse(TheatreActOneClockRules.IsMaestrinaLookingBack(TheatreActOneState.Traversal, clock, clock.TimeOfBar(0) + 0.1));

            // Compasso 4: batidas 0 e 1 olha para tras; batidas 2 e 3 volta para o palco.
            Assert.IsTrue(TheatreActOneClockRules.IsMaestrinaLookingBack(TheatreActOneState.Traversal, clock, clock.TimeOfBar(4) + Beat * 0.3));
            Assert.IsTrue(TheatreActOneClockRules.IsMaestrinaLookingBack(TheatreActOneState.Traversal, clock, clock.TimeOfBar(4) + Beat * 1.5));
            Assert.IsFalse(TheatreActOneClockRules.IsMaestrinaLookingBack(TheatreActOneState.Traversal, clock, clock.TimeOfBar(4) + Beat * 2.1));
            Assert.IsFalse(TheatreActOneClockRules.IsMaestrinaLookingBack(TheatreActOneState.Traversal, clock, clock.TimeOfBar(5) + Beat * 0.3));
            Assert.IsTrue(TheatreActOneClockRules.IsMaestrinaLookingBack(TheatreActOneState.Traversal, clock, clock.TimeOfBar(8) + Beat * 0.5));

            // Timeout exatamente ao completar os 32 compassos do Traversal, retornando a ato1-musica (barra 0).
            Assert.IsFalse(TheatreActOneClockRules.HasTraversalTimedOut(TheatreActOneState.Traversal, clock, clock.TimeOfBar(31) + Beat * 3.9));
            Assert.IsTrue(TheatreActOneClockRules.HasTraversalTimedOut(TheatreActOneState.Traversal, clock, clock.TimeOfBar(32) + 0.001));

            ActOneCheckpoint retry = TheatreActOneClockRules.ResolveRetryCheckpoint();
            Assert.AreEqual("ato1-musica", retry.Id);
            Assert.AreEqual(0, retry.BarIndex);
        }

        [Test]
        public void QaPilot_CompletesTraversalUsingFurnitureSheltersWithoutGettingSpottedOrTimingOut()
        {
            BeatClock clock = CreateClock();
            var pilot = new TheatreActOneQaPilot(clock);

            const float dt = 1f / 60f;
            const float moveSpeed = 5f;
            const float jumpVel = 11f;
            const float gravity = 9.81f * 3f;

            float x = -10.6f;
            float y = 0f;
            float vy = 0f;
            double musicTime = 0.0;
            bool reachedExit = false;

            // Simula cinematica 2D simplificada com as faixas reais de mobilia do palco:
            // Mesa esq [-8.8..-6.2, y=1.1], Livros [-3.2..-1.8, y=1.35], Escadinha [1.7..5.3, y=1.2], Mesa dir [6.7..9.3, y=1.1].
            int maxTicks = (int)((clock.TimeOfBar(TheatreActOneCheckpoints.TraversalBars) / dt) + 10);
            for (int tick = 0; tick < maxTicks; tick++)
            {
                float furnitureTop = GetFurnitureTopAt(x);
                bool onFurniture = furnitureTop > 0f && y >= furnitureTop - 0.05f && vy <= 0f;
                if (onFurniture)
                {
                    y = furnitureTop;
                    vy = 0f;
                }

                bool onFloor = !onFurniture && y <= 0.001f && vy <= 0f;
                if (onFloor)
                {
                    y = 0f;
                    vy = 0f;
                }

                Assert.IsFalse(
                    TheatreActOneClockRules.IsPlayerSpotted(
                        TheatreActOneState.Traversal,
                        clock,
                        musicTime,
                        x,
                        onFloor,
                        onFurniture),
                    $"Piloto QA nao pode ser visto pelo facho (t={musicTime:F2}s, x={x:F2})");

                Assert.IsFalse(
                    TheatreActOneClockRules.HasTraversalTimedOut(
                        TheatreActOneState.Traversal,
                        clock,
                        musicTime),
                    "Piloto QA deve concluir antes do timeout de 32 compassos");

                var obs = new TheatreActOneQaObservation(
                    TheatreActOneState.Traversal,
                    musicTime,
                    x,
                    y,
                    onFloor,
                    onFurniture);

                TheatreActOneQaCommand cmd = pilot.Decide(obs, dt);
                if (cmd.JumpPressed && (onFloor || onFurniture))
                {
                    vy = jumpVel;
                }

                float prevY = y;
                x += cmd.MoveAxis * moveSpeed * dt;
                vy -= gravity * dt;
                y += vy * dt;

                float nextFurnitureTop = GetFurnitureTopAt(x);
                if (vy <= 0f && nextFurnitureTop > 0f && prevY >= nextFurnitureTop - 0.1f && y <= nextFurnitureTop)
                {
                    y = nextFurnitureTop;
                    vy = 0f;
                }
                else if (y < 0f)
                {
                    y = 0f;
                    vy = 0f;
                }

                musicTime += dt;

                if (x >= 11.2f)
                {
                    reachedExit = true;
                    break;
                }
            }

            Assert.IsTrue(reachedExit, "Piloto QA deve alcancar a zona de saida (x >= 11.2)");
        }

        private static float GetFurnitureTopAt(float x)
        {
            if (x >= -8.8f && x <= -6.2f)
            {
                return 1.1f;
            }

            if (x >= -3.2f && x <= -1.8f)
            {
                return 1.35f;
            }

            if (x >= 1.7f && x <= 5.3f)
            {
                return 1.2f;
            }

            if (x >= 6.7f && x <= 9.3f)
            {
                return 1.1f;
            }

            return 0f;
        }
    }
}
