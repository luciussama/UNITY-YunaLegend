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
        public void AllThreeUseIdenticalBasePoseWithOppositeLegsAndYunaOnlyImprovises()
        {
            var run = new TheatreDanceRun(Chart(), false);
            double time = run.Chart.beatTimes[98] + 0.12;
            var friend = TheatreDancePose.Sample(run, time, false);
            var yuna = TheatreDancePose.Sample(run, time, true);
            Assert.That(friend.FrontLegDeg, Is.EqualTo(-friend.BackLegDeg));
            Assert.That(yuna.FrontLegDeg, Is.Not.EqualTo(friend.FrontLegDeg));
            time = run.Chart.beatTimes[100] + 0.12;
            friend = TheatreDancePose.Sample(run, time, false);
            yuna = TheatreDancePose.Sample(run, time, true);
            Assert.That(yuna.FrontLegDeg, Is.EqualTo(friend.FrontLegDeg));
            Assert.That(yuna.FrontArmDeg, Is.EqualTo(friend.FrontArmDeg));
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
        public void BowKeepsNeighbouringRenderedHandsTogetherThroughoutTheBend()
        {
            var root = new GameObject("BowCast", typeof(TheatreDanceCast));
            try
            {
                var cast = root.GetComponent<TheatreDanceCast>();
                cast.Build();
                var run = new TheatreDanceRun(Chart(), false);
                double start = run.Chart.beatTimes[400];
                foreach (double fraction in new[] { 0.01, 0.25, 0.5, 0.75, 0.99 })
                {
                    double time = start + (run.Chart.duration - start) * fraction;
                    run.Advance(time);
                    cast.Present(run, time);
                    for (int pair = 0; pair < 2; pair++)
                    {
                        Transform left = root.transform.GetChild(pair);
                        Transform right = root.transform.GetChild(pair + 1);
                        Vector3 leftHand = RenderedWrist(left, "Part_ArmBack");
                        Vector3 rightHand = RenderedWrist(right, "Part_ArmFront");
                        Assert.That(Vector3.Distance(leftHand, rightHand), Is.LessThan(0.10f),
                            "Rendered wrist separation at bow fraction " + fraction + ", pair " + pair);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Vector3 RenderedWrist(Transform actor, string part)
        {
            MeshFilter filter = actor.GetComponentsInChildren<MeshFilter>().First(mesh => mesh.name == part);
            Mesh mesh = filter.sharedMesh;
            Vector2[] uv = mesh.uv;
            Vector3[] vertices = mesh.vertices;
            int lower = -1;
            int upper = -1;
            for (int i = 0; i < uv.Length; i++)
            {
                if (Mathf.Abs(uv[i].x - 0.5f) > 0.001f)
                {
                    continue;
                }
                if (uv[i].y < 0.001f)
                {
                    lower = i;
                }
                else if (upper < 0 || uv[i].y < uv[upper].y)
                {
                    upper = i;
                }
            }
            Assert.That(lower, Is.GreaterThanOrEqualTo(0));
            Assert.That(upper, Is.GreaterThanOrEqualTo(0));
            // The shared arm mesh's wrist is at v=.02 (0.246 units below its shoulder).
            Vector3 point = Vector3.Lerp(vertices[lower], vertices[upper], 0.02f / uv[upper].y);
            return filter.transform.TransformPoint(point);
        }

        [Serializable]
        private sealed class SuppliedGrid
        {
            public double[] beat_times_s;
        }
    }
}
