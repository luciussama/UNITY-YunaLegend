using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreDanceClumsyTests
    {
        private static TheatreDanceClumsyCatalog Catalog()
        {
            return new TheatreDanceClumsyCatalog
            {
                clips = new[]
                {
                    new TheatreDanceClumsyEntry { stateName = "clumsy-stumble-backwards", clipLengthSeconds = 200f / 30f },
                    new TheatreDanceClumsyEntry { stateName = "clumsy-falling-down", clipLengthSeconds = 136f / 30f },
                    new TheatreDanceClumsyEntry { stateName = "clumsy-falling-flat-impact", clipLengthSeconds = 94f / 30f }
                }
            };
        }

        [TestCase(112.35)]
        [TestCase(119.76)]
        public void WholeBeatWindowsKeepAllFallsAtNaturalSpeed(double bpm)
        {
            var clock = new BeatClock(new BeatGrid(60.0 / bpm, 4, 0.0));
            foreach (TheatreDanceClumsyEntry entry in Catalog().clips)
            {
                int beats = TheatreDanceClumsyCatalog.WindowBeats(clock, clock.TimeOfBeat(20), entry.clipLengthSeconds);
                double span = clock.TimeOfBeat(20 + beats) - clock.TimeOfBeat(20);
                Assert.That(entry.clipLengthSeconds / span, Is.InRange(0.9, 1.1));
            }
        }

        [Test]
        public void ReactionBagIncludesNineOriginalsAndThreeFallsWithoutConsecutiveRepeats()
        {
            var chart = JsonUtility.FromJson<TheatreDanceChart>(Resources.Load<TextAsset>("TheatreDance/chart-inc1").text);
            var run = new TheatreDanceRun(chart, false);
            var state = new TheatreDanceChoreographyState(chart, 123, clumsy: Catalog());
            var seen = new HashSet<string>();
            string previous = null;
            double time = run.Clock.TimeOfBeat(2) + 0.01;
            for (int i = 0; i < 24; i++)
            {
                state.OnJudged(i, TheatreDanceJudgement.Omission, time, run.Clock);
                double start = run.Clock.NextBeatTime(time);
                var sample = state.Sample(run, start + 0.01, TheatreDanceDancerId.Yuna);
                Assert.That(sample.IsError, Is.True);
                Assert.That(sample.StateName, Is.Not.EqualTo(previous));
                Assert.That(state.Sample(run, time, TheatreDanceDancerId.Yuna).IsError, Is.False);
                Assert.That(state.Sample(run, start + 0.01, TheatreDanceDancerId.Azul).IsError, Is.False);
                if (TheatreDanceClumsyCatalog.IsClumsyState(sample.StateName))
                {
                    Assert.That(sample.Duration, Is.EqualTo(sample.ClipLengthSeconds).Within(1e-6),
                        "Clumsy fall+rewind must run at exact natural 1.0x speed without beat compression.");
                    Assert.That(sample.ClipLengthSeconds / sample.Duration, Is.EqualTo(1.0).Within(1e-6));
                }
                else
                {
                    Assert.That(Math.Abs(run.Clock.SignedOffsetFromNearestBeat(state.ErrorEndTime)), Is.LessThan(1e-7));
                }
                seen.Add(sample.StateName);
                previous = sample.StateName;
                time = state.ErrorEndTime + 0.01;
            }
            Assert.That(seen.Count, Is.EqualTo(12));
        }

        [Test]
        public void ClumsyRecoveryReentersCurrentSectionPhaseWithoutDesyncingOtherDancers()
        {
            var chart = JsonUtility.FromJson<TheatreDanceChart>(Resources.Load<TextAsset>("TheatreDance/chart-inc1").text);
            var run = new TheatreDanceRun(chart, false);
            var manifest = JsonUtility.FromJson<TheatreDanceMixamoManifest>(Resources.Load<TextAsset>("TheatreDance/mixamo-manifest").text);
            var state = new TheatreDanceChoreographyState(chart, 123, manifest: manifest, clumsy: Catalog());
            double time = run.Clock.TimeOfBeat(2) + 0.01;
            for (int i = 0; i < 12; i++)
            {
                state.OnJudged(i, TheatreDanceJudgement.Omission, time, run.Clock);
                double start = run.Clock.NextBeatTime(time);
                var sample = state.Sample(run, start + 0.01, TheatreDanceDancerId.Yuna);
                if (TheatreDanceClumsyCatalog.IsClumsyState(sample.StateName))
                {
                    double end = state.ErrorEndTime;
                    Assert.That(end - start, Is.EqualTo(sample.ClipLengthSeconds).Within(1e-6));
                    // Other dancers stay on the section clock during the fall
                    var azulDuring = state.Sample(run, start + 1.0, TheatreDanceDancerId.Azul);
                    var amarelaDuring = state.Sample(run, start + 1.0, TheatreDanceDancerId.Amarela);
                    Assert.That(azulDuring.IsError, Is.False);
                    Assert.That(amarelaDuring.IsError, Is.False);
                    // Right after standing back up, Yuna re-enters the current section phase smoothly
                    var yunaAfter = state.Sample(run, end + 0.005, TheatreDanceDancerId.Yuna);
                    Assert.That(yunaAfter.IsError, Is.False);
                    Assert.That(yunaAfter.StateName, Does.StartWith("mixamo-"));
                    return;
                }
                time = state.ErrorEndTime + 0.01;
            }
            Assert.Fail("Bag did not contain a fall.");
        }

        [Test]
        public void LateMissNeverStartsFallWhoseRecoveryWouldBeCutByFinalBow()
        {
            var chart = JsonUtility.FromJson<TheatreDanceChart>(Resources.Load<TextAsset>("TheatreDance/chart-inc1").text);
            var run = new TheatreDanceRun(chart, false);
            double time = run.Clock.TimeOfBeat(397) + 0.01;
            for (int seed = 0; seed < 100; seed++)
            {
                var state = new TheatreDanceChoreographyState(chart, seed, clumsy: Catalog());
                state.OnJudged(0, TheatreDanceJudgement.Omission, time, run.Clock);
                var sample = state.Sample(run, run.Clock.NextBeatTime(time) + 0.01, TheatreDanceDancerId.Yuna);
                Assert.That(TheatreDanceClumsyCatalog.IsClumsyState(sample.StateName), Is.False);
                Assert.That(state.ErrorEndTime, Is.LessThanOrEqualTo(chart.beatTimes[400]));
                Assert.That(state.Sample(run, chart.beatTimes[400], TheatreDanceDancerId.Yuna).IsBow, Is.True);
            }
        }

        [Test]
        public void NewErrorsCannotTruncateFallAndRewindAndBowStillTakesPriority()
        {
            var chart = JsonUtility.FromJson<TheatreDanceChart>(Resources.Load<TextAsset>("TheatreDance/chart-inc1").text);
            var run = new TheatreDanceRun(chart, false);
            var state = new TheatreDanceChoreographyState(chart, 123, clumsy: Catalog());
            double time = run.Clock.TimeOfBeat(2) + 0.01;
            for (int i = 0; i < 12; i++)
            {
                state.OnJudged(i, TheatreDanceJudgement.WrongDirection, time, run.Clock);
                double start = run.Clock.NextBeatTime(time);
                var sample = state.Sample(run, start + 0.01, TheatreDanceDancerId.Yuna);
                if (TheatreDanceClumsyCatalog.IsClumsyState(sample.StateName))
                {
                    double end = state.ErrorEndTime;
                    state.OnJudged(i + 1, TheatreDanceJudgement.Omission, start + 0.1, run.Clock);
                    Assert.That(state.ErrorEndTime, Is.EqualTo(end));
                    Assert.That(state.Sample(run, start + 0.2, TheatreDanceDancerId.Yuna).TriggerKey, Is.EqualTo(sample.TriggerKey));
                    Assert.That(state.Sample(run, end + 0.01, TheatreDanceDancerId.Yuna).IsError, Is.False);
                    Assert.That(state.Sample(run, chart.beatTimes[400], TheatreDanceDancerId.Yuna).IsBow, Is.True);
                    return;
                }
                time = state.ErrorEndTime + 0.01;
            }
            Assert.Fail("Bag did not contain a fall.");
        }
    }
}
