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
            // Desde o v4.7 a grade oficial é a medida; as regras de varredura
            // do v2 são testadas na grade constante, construída explicitamente.
            return new BeatClock(new BeatGrid(BeatGrid.OfficialBeatPeriodSeconds, BeatGrid.OfficialBeatsPerBar, 0.0));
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

    }
}
