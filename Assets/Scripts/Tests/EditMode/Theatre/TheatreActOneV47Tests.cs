using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    /// <summary>
    /// v4.7 (decisão de Sérgio em 2026-12-25): a grade oficial é a MEDIDA
    /// da faixa (tabela de batidas reais do loop) e os checkpoints são a
    /// cada 18 apoios. Estes testes travam as duas decisões: o relógio
    /// julga pela batida ouvida, não pela grade constante; a emenda do
    /// loop é contínua; a geometria da rota não muda.
    /// </summary>
    public sealed class TheatreActOneV47Tests
    {
        private static BeatClock MeasuredClock()
        {
            return new BeatClock(BeatGrid.Official);
        }

        [Test]
        public void OfficialGridCarriesTheMeasuredLoopTable()
        {
            BeatGrid grid = BeatGrid.Official;

            Assert.That(grid.UsesMeasuredBeats, Is.True);
            Assert.That(grid.BeatTimesSeconds.Length, Is.EqualTo(228));
            Assert.That(grid.BeatTimesSeconds[0], Is.EqualTo(0.0500).Within(1e-9));
            Assert.That(grid.BeatTimesSeconds[227], Is.EqualTo(119.5630).Within(1e-9));
            Assert.That(grid.LoopDurationSeconds, Is.EqualTo(119.664).Within(1e-9));
            for (int i = 1; i < grid.BeatTimesSeconds.Length; i++)
            {
                Assert.That(grid.BeatTimesSeconds[i], Is.GreaterThan(grid.BeatTimesSeconds[i - 1]), "tabela crescente na batida " + i);
            }
        }

        [Test]
        public void MeasuredClockWrapsAroundTheLoop()
        {
            BeatClock clock = MeasuredClock();
            double loop = BeatGrid.OfficialLoopDurationSeconds;

            Assert.That(clock.TimeOfBeat(0), Is.EqualTo(0.0500).Within(1e-9));
            Assert.That(clock.TimeOfBeat(228), Is.EqualTo(loop + 0.0500).Within(1e-9));
            Assert.That(clock.TimeOfBeat(-1), Is.EqualTo(119.5630 - loop).Within(1e-9));
            Assert.That(clock.BeatIndexAt(clock.TimeOfBeat(228)), Is.EqualTo(228));
            Assert.That(clock.BeatIndexAt(clock.TimeOfBeat(-1)), Is.EqualTo(-1));
            Assert.That(clock.BeatIndexAt(0.0), Is.EqualTo(-1));
            Assert.That(clock.BeatIndexAt(0.0500), Is.EqualTo(0));
        }

        [Test]
        public void MeasuredClockIndexPhaseAndBarAgreeWithTheTable()
        {
            BeatClock clock = MeasuredClock();

            foreach (int k in new[] { 0, 5, 100, 112, 227 })
            {
                double t = clock.TimeOfBeat(k);
                Assert.That(clock.BeatIndexAt(t), Is.EqualTo(k), "indice na batida " + k);
                Assert.That(clock.PhaseInBeatAt(t), Is.EqualTo(0.0).Within(1e-9), "fase na batida " + k);
                Assert.That(clock.BeatPositionAt(t), Is.EqualTo((double)k).Within(1e-9), "posicao na batida " + k);
                Assert.That(clock.SignedOffsetFromNearestBeat(t), Is.EqualTo(0.0).Within(1e-9), "desvio na batida " + k);
            }

            Assert.That(clock.BarIndexAt(clock.TimeOfBeat(8)), Is.EqualTo(2));
            Assert.That(clock.BeatInBarAt(clock.TimeOfBeat(9)), Is.EqualTo(1));
            Assert.That(clock.TimeOfBar(52), Is.EqualTo(clock.TimeOfBeat(208)).Within(1e-9));
            Assert.That(clock.TimeOfBar(52), Is.LessThan(BeatGrid.OfficialLoopDurationSeconds));
        }

        [Test]
        public void MeasuredClockJudgesByTheHeardBeatNotTheConstantGrid()
        {
            BeatClock clock = MeasuredClock();

            // Uma batida medida bem distante da grade constante antiga (e
            // cujo tempo de grade também fica longe das vizinhas): tocar no
            // tempo da grade era erro certo; na batida real, é acerto.
            int worst = -1;
            double worstDeviation = 0.0;
            for (int k = 8; k < BeatGrid.OfficialBeatTimesSeconds.Length - 8; k++)
            {
                double gridTime = k * BeatGrid.OfficialBeatPeriodSeconds;
                double deviation = System.Math.Abs(clock.TimeOfBeat(k) - gridTime);
                if (deviation <= worstDeviation || deviation <= 0.215)
                {
                    continue;
                }

                if (System.Math.Abs(clock.SignedOffsetFromNearestBeat(gridTime)) <= 0.205)
                {
                    continue;
                }

                worstDeviation = deviation;
                worst = k;
            }

            Assert.That(worst, Is.GreaterThanOrEqualTo(0), "existe batida fora do alcance da grade constante");
            Assert.That(worstDeviation, Is.GreaterThan(0.215), "a faixa realmente foge da grade constante");
            Assert.That(TheatreRhythmRules.ClassifyInput(clock, clock.TimeOfBeat(worst)), Is.EqualTo(TheatreLandingResult.OnBeat));
            Assert.That(TheatreRhythmRules.ClassifyInput(clock, worst * BeatGrid.OfficialBeatPeriodSeconds), Is.EqualTo(TheatreLandingResult.OffBeat));
            Assert.That(TheatreRhythmRules.ClassifyInput(clock, clock.TimeOfBeat(worst) + 0.201), Is.EqualTo(TheatreLandingResult.OffBeat));
            Assert.That(TheatreRhythmRules.ClassifyInput(clock, clock.TimeOfBeat(worst) - 0.201), Is.EqualTo(TheatreLandingResult.OffBeat));
        }

        [Test]
        public void RouteGeometryIsUnchangedByTheNewCheckpoints()
        {
            Assert.AreEqual(72, TheatreRhythmRoute.Count);
            Assert.AreEqual(-10.6f, TheatreRhythmRoute.X(0), 0.001f);
            Assert.AreEqual(275.35f, TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds).X, 0.01f);
        }

        [Test]
        public void LandingOnFirstCheckpointMovesTheRespawnAnchor()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            BeatClock clock = MeasuredClock();
            int beat = 1;
            for (int jump = 0; jump < 18; jump++)
            {
                Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(beat)));
                machine.ReportJumpLanded();
                beat += 2;
            }

            Assert.AreEqual(18, machine.JumpCount);
            Assert.AreEqual(18, machine.RespawnJumpIndex);
            Assert.AreEqual("ato1-meio-1", TheatreRhythmRoute.CheckpointId(machine.RespawnJumpIndex));
            Assert.AreEqual(20, TheatreRhythmRoute.CheckpointBar(machine.RespawnJumpIndex));
        }
    }
}
