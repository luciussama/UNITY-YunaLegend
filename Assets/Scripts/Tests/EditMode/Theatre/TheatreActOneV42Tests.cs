using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV42Tests
    {
        private static TheatreActOneMachine Waiting()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            return machine;
        }

        private static void JumpAndLand(TheatreActOneMachine machine, BeatClock clock, ref int beat)
        {
            Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(beat)));
            machine.ReportJumpLanded();
            beat += 2;
        }

        [Test]
        public void RouteIsLongCreativeAndEveryStepIsJumpable()
        {
            Assert.AreEqual(108, TheatreRhythmRoute.Count);
            var kinds = new HashSet<TheatreSupportKind>();
            float apex = TheatreRhythmRules.JumpVelocity * TheatreRhythmRules.JumpVelocity / (2f * TheatreRhythmRules.Gravity);
            for (int i = 0; i < TheatreRhythmRoute.Count; i++)
            {
                kinds.Add(TheatreRhythmRoute.Kind(i));
                if (i == 0)
                {
                    continue;
                }
                float dx = TheatreRhythmRoute.X(i) - TheatreRhythmRoute.X(i - 1);
                float dy = TheatreRhythmRoute.Top(i) - TheatreRhythmRoute.Top(i - 1);
                Assert.GreaterOrEqual(dx, 2.40f - 0.001f, "dx minimo no apoio " + i);
                Assert.LessOrEqual(dx, 2.95f + 0.001f, "dx maximo no apoio " + i);
                Assert.LessOrEqual(dy, 1.55f + 0.001f, "subida no apoio " + i);
                Assert.Less(dy, apex - 0.4f, "subida com margem do apice no apoio " + i);
                Assert.GreaterOrEqual(dy, -2.20f - 0.001f, "descida no apoio " + i);
            }
            Assert.AreEqual(9, kinds.Count, "a rota inclui os oito tipos originais e o tambor aprovado");
        }

        [Test]
        public void RouteDurationEstimateFitsOneToTwoMinutes()
        {
            // Um toque a cada 2 batidas, como o piloto de QA e um jogador
            // humano confortável: 107 pulos ≈ 114 s na grade de 0,5341 s.
            double seconds = (TheatreRhythmRoute.Count - 1) * 2 * BeatGrid.OfficialBeatPeriodSeconds;
            Assert.GreaterOrEqual(seconds, 90.0);
            Assert.LessOrEqual(seconds, 130.0);
        }

        [Test]
        public void CheckpointsAreWideAndMappedToTrackBars()
        {
            // v4.7: checkpoints a cada 18 apoios (18, 36, 54, 72, 90), com
            // retomada nas fronteiras de seção do mapa da música.
            Assert.IsTrue(TheatreRhythmRoute.IsCheckpoint(18));
            Assert.IsTrue(TheatreRhythmRoute.IsCheckpoint(36));
            Assert.IsTrue(TheatreRhythmRoute.IsCheckpoint(54));
            Assert.IsTrue(TheatreRhythmRoute.IsCheckpoint(72));
            Assert.IsTrue(TheatreRhythmRoute.IsCheckpoint(90));
            Assert.IsFalse(TheatreRhythmRoute.IsCheckpoint(17));
            Assert.IsFalse(TheatreRhythmRoute.IsCheckpoint(35));
            Assert.IsFalse(TheatreRhythmRoute.IsCheckpoint(91));
            Assert.AreEqual(3.2f, TheatreRhythmRoute.SupportWidth(18), 0.001f);
            Assert.AreEqual(3.2f, TheatreRhythmRoute.SupportWidth(36), 0.001f);
            Assert.AreEqual(3.2f, TheatreRhythmRoute.SupportWidth(54), 0.001f);
            Assert.AreEqual(3.2f, TheatreRhythmRoute.SupportWidth(72), 0.001f);
            Assert.AreEqual(3.2f, TheatreRhythmRoute.SupportWidth(90), 0.001f);
            Assert.AreEqual(0, TheatreRhythmRoute.CheckpointBar(0));
            Assert.AreEqual(20, TheatreRhythmRoute.CheckpointBar(18));
            Assert.AreEqual(28, TheatreRhythmRoute.CheckpointBar(36));
            Assert.AreEqual(36, TheatreRhythmRoute.CheckpointBar(54));
            Assert.AreEqual(52, TheatreRhythmRoute.CheckpointBar(72));
            Assert.AreEqual(52, TheatreRhythmRoute.CheckpointBar(90));
            Assert.AreEqual("ato1-musica", TheatreRhythmRoute.CheckpointId(0));
            Assert.AreEqual("ato1-meio-1", TheatreRhythmRoute.CheckpointId(18));
            Assert.AreEqual("ato1-meio-2", TheatreRhythmRoute.CheckpointId(36));
            Assert.AreEqual("ato1-meio-3", TheatreRhythmRoute.CheckpointId(54));
            Assert.AreEqual("ato1-meio-4", TheatreRhythmRoute.CheckpointId(72));
            Assert.AreEqual("ato1-meio-5", TheatreRhythmRoute.CheckpointId(90));
        }

        [Test]
        public void LandingOnCheckpointMovesTheRespawnAnchor()
        {
            var machine = Waiting();
            var clock = new BeatClock(BeatGrid.Official);
            int beat = 1;
            for (int jump = 0; jump < 36; jump++)
            {
                JumpAndLand(machine, clock, ref beat);
            }
            Assert.AreEqual(36, machine.JumpCount);
            Assert.AreEqual(36, machine.RespawnJumpIndex);

            // Cai depois do checkpoint: o respawn volta ao apoio 36.
            Assert.AreEqual(TheatreLandingResult.OffBeat, machine.ReportJumpInput(clock.TimeOfBeat(beat) + 0.25));
            Assert.IsTrue(machine.ReportStageFloor());
            Assert.IsTrue(machine.AdvanceDisturbance(TheatreRhythmRules.DisturbanceSeconds));
            Assert.AreEqual(36, machine.JumpCount);
            Assert.IsTrue(machine.IsWaiting);

            // Retry completo do ato volta a âncora ao início.
            Assert.IsTrue(machine.TryReset());
            Assert.AreEqual(0, machine.RespawnJumpIndex);
        }

        [Test]
        public void BeatPulsePeaksOnTheBeatAndAccentsTheBarStart()
        {
            var clock = new BeatClock(BeatGrid.Official);
            float onBeat = TheatreBeatPulse.Envelope(clock, clock.TimeOfBeat(5));
            float onBar = TheatreBeatPulse.Envelope(clock, clock.TimeOfBeat(8));
            float midBeat = TheatreBeatPulse.Envelope(clock, clock.TimeOfBeat(5) + BeatGrid.OfficialBeatPeriodSeconds * 0.5);
            Assert.AreEqual(1f, onBeat, 0.001f);
            Assert.AreEqual(TheatreBeatPulse.Accent, onBar, 0.001f);
            Assert.Less(midBeat, 0.2f);
            Assert.AreEqual(1f - TheatreBeatPulse.MaxOrthoReduction, TheatreBeatPulse.OrthoScale(clock, clock.TimeOfBeat(8)), 0.001f);
            Assert.AreEqual(1f, TheatreBeatPulse.OrthoScale(clock, clock.TimeOfBeat(5) + (clock.TimeOfBeat(6) - clock.TimeOfBeat(5)) * 0.999), 0.002f);
            Assert.AreEqual(0f, TheatreBeatPulse.SwayX(clock, clock.TimeOfBeat(3)), 0.001f);
        }
    }
}
