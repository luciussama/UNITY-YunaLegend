using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using YunaLegend.Theatre.Runtime;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreDanceTests
    {
        private static TheatreDanceChart Chart()
        {
            return JsonUtility.FromJson<TheatreDanceChart>(Resources.Load<TextAsset>("TheatreDance/chart-inc1").text);
        }

        [Test]
        public void VersionedChartUsesEverySuppliedTimestampAndExcludesEntranceAndFade()
        {
            TheatreDanceChart chart = Chart();
            chart.Validate();
            var supplied = JsonUtility.FromJson<SuppliedGrid>(Resources.Load<TextAsset>("TheatreDance/grade-de-batidas-grande-peca-pop-rock").text);
            CollectionAssert.AreEqual(supplied.beat_times_s, chart.beatTimes);
            Assert.That(chart.notes.Length, Is.EqualTo(295));
            Assert.That(chart.notes.All(n => n.beat >= 2 && n.beat < 400));
            Assert.That(chart.notes.Count(n => n.directions == (TheatreDanceDirection)9 || n.directions == (TheatreDanceDirection)6), Is.EqualTo(24));
            Assert.That(chart.scriptedBeats.Length, Is.InRange(2, 3));
            Assert.That(chart.CreateClock().TimeOfBeat(3), Is.EqualTo(1.472).Within(1e-9));
            Assert.That(Math.Abs(chart.beatTimes[3] - (0.192 + 3 * 60 / 119.98)), Is.GreaterThan(0.12));
        }

        [TestCase(false, 0.120)]
        [TestCase(true, 0.200)]
        public void ExactWindowEdgesAreInclusiveAndLateInputBecomesOmission(bool touch, double window)
        {
            foreach (double sign in new[] { -1.0, 1.0 })
            {
                var run = new TheatreDanceRun(Chart(), touch);
                Assert.That(run.HitWindow, Is.EqualTo(window));
                Assert.That(run.Press(run.Chart.notes[0].directions, run.NoteTime(0) + sign * window), Is.EqualTo(TheatreDanceJudgement.Hit));
                Assert.That(run.Hits, Is.EqualTo(1));
            }
            var late = new TheatreDanceRun(Chart(), touch);
            late.Press(late.Chart.notes[0].directions, late.NoteTime(0) + window + 0.001);
            Assert.That(late.Hits, Is.Zero);
            Assert.That(late.Mistakes, Is.EqualTo(1));
        }

        [Test]
        public void ChordRequiresBothDirectionsAndPartialChordCanBeMissed()
        {
            var run = new TheatreDanceRun(Chart(), false);
            int index = Array.FindIndex(run.Chart.notes, n => n.directions == (TheatreDanceDirection)9);
            double time = run.NoteTime(index);
            run.Advance(time);
            int hits = run.Hits;
            run.Press(TheatreDanceDirection.Left, time);
            Assert.That(run.Resolved(index), Is.False);
            run.Press(TheatreDanceDirection.Left, time);
            Assert.That(run.Hits, Is.EqualTo(hits));
            run.Press(TheatreDanceDirection.Right, time + 0.01);
            Assert.That(run.Resolved(index));
            Assert.That(run.Hits, Is.EqualTo(hits + 1));
            var partial = new TheatreDanceRun(Chart(), true);
            partial.Press(TheatreDanceDirection.Left, time);
            partial.Advance(time + 0.201);
            Assert.That(partial.Resolved(index));
            Assert.That(partial.Hits, Is.Zero);
        }

        [Test]
        public void WrongDirectionImprovisesOnlyOnNextBeatForTwoBeats()
        {
            var run = new TheatreDanceRun(Chart(), false);
            double time = run.NoteTime(0) + 0.01;
            TheatreDanceDirection wrong = (run.Chart.notes[0].directions & TheatreDanceDirection.Left) == 0
                ? TheatreDanceDirection.Left : TheatreDanceDirection.Right;
            float before = run.Warmth;
            Assert.That(run.Press(wrong, time), Is.EqualTo(TheatreDanceJudgement.WrongDirection));
            Assert.That(run.Warmth, Is.LessThan(before));
            Assert.That(run.ImprovisingAt(time), Is.False);
            Assert.That(run.ImprovisingAt(run.Chart.beatTimes[3]), Is.True);
            Assert.That(run.ImprovisingAt(run.Chart.beatTimes[4]), Is.True);
            Assert.That(run.ImprovisingAt(run.Chart.beatTimes[5]), Is.False);
        }

        [TestCase(30, false)]
        [TestCase(60, false)]
        [TestCase(120, false)]
        [TestCase(30, true)]
        [TestCase(60, true)]
        [TestCase(120, true)]
        public void QaPilotCompletesRealChartAtEveryFrameRate(int hz, bool errors)
        {
            var run = new TheatreDanceRun(Chart(), false);
            var pilot = new TheatreDanceQaPilot(errors);
            bool scripted = false;
            bool bow = false;
            for (int frame = 0; frame <= (int)((run.Chart.duration + 1) * hz); frame++)
            {
                double time = frame / (double)hz;
                run.Advance(time);
                TheatreDanceDirection input = pilot.Poll(run, time);
                if (input != TheatreDanceDirection.None)
                {
                    run.Press(input, time);
                }
                if (run.Clock.BeatIndexAt(time) == 98 && run.ImprovisingAt(time))
                {
                    scripted = true;
                }
                bow |= run.Phase == TheatreDancePhase.Bow;
            }
            Assert.That(run.Phase, Is.EqualTo(TheatreDancePhase.Complete));
            Assert.That(run.Hits + run.Mistakes, Is.EqualTo(run.Chart.notes.Length));
            Assert.That(scripted);
            Assert.That(bow);
            Assert.That(run.Warmth, Is.InRange(0f, 1f));
            Assert.That(run.Mistakes, errors ? Is.GreaterThan(0) : Is.EqualTo(0));
        }

        [Test]
        public void AllOmissionsStillBowAndFinishWithoutGameOver()
        {
            var run = new TheatreDanceRun(Chart(), true);
            run.Advance(run.Chart.beatTimes[400]);
            Assert.That(run.Phase, Is.EqualTo(TheatreDancePhase.Bow));
            Assert.That(run.Mistakes, Is.EqualTo(run.Chart.notes.Length));
            Assert.That(run.Warmth, Is.Zero);
            run.Advance(run.Chart.duration);
            Assert.That(run.Phase, Is.EqualTo(TheatreDancePhase.Complete));
        }

        [Test]
        public void StepMappingAndBetweenStepBounceMatchPaintedChoreographySpec()
        {
            var run = new TheatreDanceRun(Chart(), false);
            var poses = new TheatreDancePoseState(run.Chart);

            // Entrance beats (no notes): alternate Ready (1) <-> Bounce (2)
            Assert.That(poses.Sample(run, run.Chart.beatTimes[0] + 0.05, TheatreDanceDancerId.Yuna).Pose, Is.EqualTo(TheatreDancePoseId.Ready));
            Assert.That(poses.Sample(run, run.Chart.beatTimes[1] + 0.05, TheatreDanceDancerId.Yuna).Pose, Is.EqualTo(TheatreDancePoseId.Bounce));
            Assert.That(poses.Sample(run, run.Chart.beatTimes[1] + 0.05, TheatreDanceDancerId.Azul).Pose, Is.EqualTo(TheatreDancePoseId.Bounce));
            Assert.That(poses.Sample(run, run.Chart.beatTimes[1] + 0.05, TheatreDanceDancerId.Amarela).Pose, Is.EqualTo(TheatreDancePoseId.Bounce));

            // Direct step-to-pose mapping
            Assert.That(TheatreDancePoseState.SampleStepPose(TheatreDanceDirection.Up, 0, TheatreDanceDancerId.Yuna).Pose, Is.EqualTo(TheatreDancePoseId.Up));
            Assert.That(TheatreDancePoseState.SampleStepPose(TheatreDanceDirection.Down, 0, TheatreDanceDancerId.Yuna).Pose, Is.EqualTo(TheatreDancePoseId.Down));
            Assert.That(TheatreDancePoseState.SampleStepPose(TheatreDanceDirection.Left | TheatreDanceDirection.Right, 0, TheatreDanceDancerId.Yuna).Pose, Is.EqualTo(TheatreDancePoseId.Jump));
            Assert.That(TheatreDancePoseState.SampleStepPose(TheatreDanceDirection.Down | TheatreDanceDirection.Up, 0, TheatreDanceDancerId.Azul).Pose, Is.EqualTo(TheatreDancePoseId.Jump));

            // Laterals alternate Side (3) / Open (5) and mirror when needed
            TheatreDancePoseSample left0 = TheatreDancePoseState.SampleStepPose(TheatreDanceDirection.Left, 0, TheatreDanceDancerId.Yuna);
            TheatreDancePoseSample right0 = TheatreDancePoseState.SampleStepPose(TheatreDanceDirection.Right, 0, TheatreDanceDancerId.Yuna);
            TheatreDancePoseSample left1 = TheatreDancePoseState.SampleStepPose(TheatreDanceDirection.Left, 1, TheatreDanceDancerId.Yuna);
            Assert.That(left0.Pose, Is.EqualTo(TheatreDancePoseId.Side));
            Assert.That(left1.Pose, Is.EqualTo(TheatreDancePoseId.Open));
            Assert.That(left0.FlipX, Is.Not.EqualTo(right0.FlipX));

            // Empty beat inside Dancing (beat 3 has no note in first 16-beat even-only half) bounces Ready <-> Bounce
            double emptyBeatTime = run.Chart.beatTimes[3] + 0.05;
            run.Advance(emptyBeatTime);
            Assert.That(poses.Sample(run, emptyBeatTime, TheatreDanceDancerId.Yuna).Pose, Is.EqualTo(TheatreDancePoseId.Bounce));
        }

        [Test]
        public void YunaErrorsPickNonRepeatingErrorPoseForOneBeatWhileFriendsStaySynced()
        {
            var run = new TheatreDanceRun(Chart(), false);
            // Constant RNG returning 0 must still never repeat the previous error pose
            var poses = new TheatreDancePoseState(run.Chart, _ => 0);

            double firstTime = run.NoteTime(0) + 0.02;
            run.Advance(firstTime);
            poses.OnJudged(TheatreDanceJudgement.WrongDirection, firstTime, run.Clock);
            TheatreDancePoseSample err1 = poses.Sample(run, firstTime + 0.05, TheatreDanceDancerId.Yuna);
            TheatreDancePoseSample friend1 = poses.Sample(run, firstTime + 0.05, TheatreDanceDancerId.Azul);
            Assert.That(err1.IsError, Is.True);
            Assert.That(TheatreDancePoseState.ErrorPoses, Has.Member(err1.Pose));
            Assert.That(friend1.IsError, Is.False);
            Assert.That(TheatreDancePoseState.ErrorPoses, Has.No.Member(friend1.Pose));

            // After ~1 beat, Yuna returns seamlessly to the choreography
            double afterOneBeat = poses.ErrorEndTime + 0.01;
            run.Advance(afterOneBeat);
            TheatreDancePoseSample recovered = poses.Sample(run, afterOneBeat, TheatreDanceDancerId.Yuna);
            Assert.That(recovered.IsError, Is.False);
            Assert.That(TheatreDancePoseState.ErrorPoses, Has.No.Member(recovered.Pose));

            // Second mistake (Omission) must never repeat the previous error pose
            double secondTime = run.NoteTime(2) + 0.02;
            run.Advance(secondTime);
            poses.OnJudged(TheatreDanceJudgement.Omission, secondTime, run.Clock);
            TheatreDancePoseSample err2 = poses.Sample(run, secondTime + 0.05, TheatreDanceDancerId.Yuna);
            Assert.That(err2.IsError, Is.True);
            Assert.That(err2.Pose, Is.Not.EqualTo(err1.Pose));
            Assert.That(TheatreDancePoseState.ErrorPoses, Has.Member(err2.Pose));
        }

        [Test]
        public void ScriptedImprovisationAlternatesBothImprovPosesForYunaOnly()
        {
            var run = new TheatreDanceRun(Chart(), false);
            var poses = new TheatreDancePoseState(run.Chart);

            double beat98 = run.Chart.beatTimes[98] + 0.05;
            double beat99 = run.Chart.beatTimes[99] + 0.05;
            run.Advance(beat98);
            TheatreDancePoseSample y98 = poses.Sample(run, beat98, TheatreDanceDancerId.Yuna);
            TheatreDancePoseSample f98 = poses.Sample(run, beat98, TheatreDanceDancerId.Amarela);
            run.Advance(beat99);
            TheatreDancePoseSample y99 = poses.Sample(run, beat99, TheatreDanceDancerId.Yuna);

            Assert.That(y98.IsImprov, Is.True);
            Assert.That(y99.IsImprov, Is.True);
            Assert.That(y98.Pose, Is.EqualTo(TheatreDancePoseId.ImprovTongue));
            Assert.That(y99.Pose, Is.EqualTo(TheatreDancePoseId.ImprovCat));
            Assert.That(f98.IsImprov, Is.False);
        }

        [TestCase(390f / 844f)]
        [TestCase(844f / 390f)]
        [TestCase(16f / 9f)]
        public void CameraFitsCastAndControlsLeaveMiddleTwentyPercentClear(float aspect)
        {
            Assert.That(TheatreDanceFraming.OrthoSize(aspect) * aspect, Is.GreaterThanOrEqualTo(3.9f - 0.001));
            Assert.That(TheatreDanceFraming.LaneX(1) + 0.09f, Is.LessThanOrEqualTo(0.4f));
            Assert.That(TheatreDanceFraming.LaneX(2) - 0.09f, Is.GreaterThanOrEqualTo(0.6f));
        }

        [Test]
        public void InvalidBeatOrderOrHoldLikeTripleIsRejected()
        {
            TheatreDanceChart chart = Chart();
            chart.notes[0].directions = (TheatreDanceDirection)7;
            Assert.Throws<ArgumentException>(() => chart.Validate());
            chart = Chart();
            chart.beatTimes[3] = chart.beatTimes[2];
            Assert.Throws<ArgumentException>(() => chart.Validate());
        }

        [Test]
        public void TwoPointerIdsCanCompleteOneChordThroughIndependentTouchTargets()
        {
            var run = new TheatreDanceRun(Chart(), true);
            int note = Array.FindIndex(run.Chart.notes, n => n.directions == (TheatreDanceDirection)9);
            double time = run.NoteTime(note);
            var left = new GameObject("LeftTouch", typeof(TheatreDanceTapTarget));
            var right = new GameObject("RightTouch", typeof(TheatreDanceTapTarget));
            var eventObject = new GameObject("TestEventSystem", typeof(EventSystem));
            try
            {
                left.GetComponent<TheatreDanceTapTarget>().Direction = TheatreDanceDirection.Left;
                right.GetComponent<TheatreDanceTapTarget>().Direction = TheatreDanceDirection.Right;
                left.GetComponent<TheatreDanceTapTarget>().Pressed = direction => run.Press(direction, time);
                right.GetComponent<TheatreDanceTapTarget>().Pressed = direction => run.Press(direction, time);
                left.GetComponent<TheatreDanceTapTarget>().OnPointerDown(new PointerEventData(eventObject.GetComponent<EventSystem>()) { pointerId = 11 });
                Assert.That(run.Resolved(note), Is.False);
                right.GetComponent<TheatreDanceTapTarget>().OnPointerDown(new PointerEventData(eventObject.GetComponent<EventSystem>()) { pointerId = 22 });
                Assert.That(run.Resolved(note));
                Assert.That(run.Hits, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(left);
                UnityEngine.Object.DestroyImmediate(right);
                UnityEngine.Object.DestroyImmediate(eventObject);
            }
        }

        [Test]
        public void PaintedCastUsesPalcoVazioDistinctDancersNoBoneRigAndCloseBowPoses()
        {
            var root = new GameObject("PaintedCast", typeof(TheatreDanceCast));
            try
            {
                var cast = root.GetComponent<TheatreDanceCast>();
                var run = new TheatreDanceRun(Chart(), false);
                cast.Build(run);

                Assert.That(root.GetComponentsInChildren<YunaLegend.Picnic.Runtime.PicnicYunaRigView>(true).Length, Is.Zero);
                Assert.That(cast.BackdropSprite, Is.Not.Null);
                Assert.That(cast.BackdropSprite.name, Is.EqualTo("palco-vazio"));

                // Mid-dance: three distinct painted sprites, Azul left of Yuna left of Amarela
                double danceTime = run.NoteTime(4) + 0.02;
                run.Advance(danceTime);
                cast.Present(run, danceTime);
                SpriteRenderer azul = cast.DancerRenderer(TheatreDanceDancerId.Azul);
                SpriteRenderer yuna = cast.DancerRenderer(TheatreDanceDancerId.Yuna);
                SpriteRenderer amarela = cast.DancerRenderer(TheatreDanceDancerId.Amarela);
                Assert.That(azul.sprite, Is.Not.Null);
                Assert.That(yuna.sprite, Is.Not.Null);
                Assert.That(amarela.sprite, Is.Not.Null);
                Assert.That(azul.sprite, Is.Not.EqualTo(yuna.sprite));
                Assert.That(amarela.sprite, Is.Not.EqualTo(yuna.sprite));
                Assert.That(azul.sprite, Is.Not.EqualTo(amarela.sprite));
                float danceSpacing = yuna.transform.position.x - azul.transform.position.x;
                Assert.That(danceSpacing, Is.GreaterThan(2.0f));

                // Bow and Complete: close side-by-side bow poses held to the end
                double bowStart = run.Chart.beatTimes[400];
                foreach (double t in new[] { bowStart + 0.1, (bowStart + run.Chart.duration) * 0.5, run.Chart.duration + 0.1 })
                {
                    run.Advance(t);
                    cast.Present(run, t);
                    Assert.That(cast.CurrentSample(TheatreDanceDancerId.Azul).Pose, Is.EqualTo(TheatreDancePoseId.Bow));
                    Assert.That(cast.CurrentSample(TheatreDanceDancerId.Yuna).Pose, Is.EqualTo(TheatreDancePoseId.Bow));
                    Assert.That(cast.CurrentSample(TheatreDanceDancerId.Amarela).Pose, Is.EqualTo(TheatreDancePoseId.Bow));
                    Assert.That(azul.sprite.name, Is.EqualTo("dance_azul_bow"));
                    Assert.That(yuna.sprite.name, Is.EqualTo("dance_yuna_bow"));
                    Assert.That(amarela.sprite.name, Is.EqualTo("dance_amarela_bow"));
                    float bowSpacing = yuna.transform.position.x - azul.transform.position.x;
                    Assert.That(bowSpacing, Is.LessThan(danceSpacing));
                    Assert.That(amarela.transform.position.x - yuna.transform.position.x, Is.EqualTo(bowSpacing).Within(0.01f));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Serializable]
        private sealed class SuppliedGrid
        {
            public double[] beat_times_s;
        }
    }
}
