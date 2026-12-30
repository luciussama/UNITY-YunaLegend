using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine;
using UnityEngine.EventSystems;
using YunaLegend.Theatre.Runtime;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreDanceTests : InputTestFixture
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
            var chords = chart.notes.Where(n => n.directions == (TheatreDanceDirection)9 || n.directions == (TheatreDanceDirection)6).ToArray();
            Assert.That(chords.Length, Is.EqualTo(8));
            // Max 1 simultaneous chord per 8-beat phrase and never on consecutive beats
            var chordsPerPhrase = new System.Collections.Generic.Dictionary<int, int>();
            for (int i = 0; i < chords.Length; i++)
            {
                int phrase = chords[i].beat / TheatreDancePhraseCatalog.BeatsPerPhrase;
                chordsPerPhrase[phrase] = chordsPerPhrase.TryGetValue(phrase, out int count) ? count + 1 : 1;
                Assert.That(chordsPerPhrase[phrase], Is.LessThanOrEqualTo(1));
                if (i > 0)
                {
                    Assert.That(chords[i].beat - chords[i - 1].beat, Is.GreaterThanOrEqualTo(TheatreDancePhraseCatalog.BeatsPerPhrase));
                }
            }
            Assert.That(chart.scriptedBeats.Length, Is.InRange(2, 3));
            Assert.That(chart.CreateClock().TimeOfBeat(3), Is.EqualTo(1.472).Within(1e-9));
            Assert.That(Math.Abs(chart.beatTimes[3] - (0.192 + 3 * 60 / 119.98)), Is.GreaterThan(0.12));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExactWindowEdgesAreInclusiveAndLateInputBecomesOmission(bool touch)
        {
            double window = TheatreDanceFraming.ReceptorOverlapWindowSeconds();
            Assert.That(window, Is.GreaterThan(0.250));
            foreach (double sign in new[] { -1.0, 1.0 })
            {
                var run = new TheatreDanceRun(Chart(), touch);
                Assert.That(run.HitWindow, Is.EqualTo(window).Within(1e-9));
                Assert.That(TheatreDanceFraming.IsArrowOverlappingReceptor(run.NoteTime(0), run.NoteTime(0) + sign * window), Is.True);
                Assert.That(run.Press(run.Chart.notes[0].directions, run.NoteTime(0) + sign * window), Is.EqualTo(TheatreDanceJudgement.Hit));
                Assert.That(run.Hits, Is.EqualTo(1));
            }
            var early = new TheatreDanceRun(Chart(), touch);
            double beforeFrame = early.NoteTime(0) - window - 0.01;
            Assert.That(TheatreDanceFraming.IsArrowOverlappingReceptor(early.NoteTime(0), beforeFrame), Is.False);
            Assert.That(early.Press(early.Chart.notes[0].directions, beforeFrame), Is.EqualTo(TheatreDanceJudgement.Ignored));
            Assert.That(early.Hits, Is.Zero);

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
            partial.Advance(time + partial.HitWindow + 0.002);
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
        public void LegacyDirectionalMappingRemainsCompatibleAndTrioContinuesBetweenNotes()
        {
            var run = new TheatreDanceRun(Chart(), false);
            var choreography = new TheatreDanceChoreographyState(run.Chart);

            // Entrance beats (no notes): all three execute the opening 8-beat phrase in unison
            Assert.That(choreography.Sample(run, run.Chart.beatTimes[0] + 0.05, TheatreDanceDancerId.Yuna).Clip, Is.EqualTo(TheatreDancePhraseCatalog.PhraseClipAt(0, TheatreDanceDancerId.Yuna)));
            Assert.That(choreography.Sample(run, run.Chart.beatTimes[1] + 0.05, TheatreDanceDancerId.Azul).Clip, Is.EqualTo(TheatreDancePhraseCatalog.PhraseClipAt(1, TheatreDanceDancerId.Azul)));
            Assert.That(choreography.Sample(run, run.Chart.beatTimes[1] + 0.05, TheatreDanceDancerId.Amarela).Clip, Is.EqualTo(TheatreDancePhraseCatalog.PhraseClipAt(1, TheatreDanceDancerId.Amarela)));

            // Direct step-to-clip mapping
            Assert.That(TheatreDanceChoreographyState.MapDirectionToClip(TheatreDanceDirection.Up, 0), Is.EqualTo(TheatreDanceClipId.PassoCima));
            Assert.That(TheatreDanceChoreographyState.MapDirectionToClip(TheatreDanceDirection.Down, 0), Is.EqualTo(TheatreDanceClipId.PassoBaixo));
            Assert.That(TheatreDanceChoreographyState.MapDirectionToClip(TheatreDanceDirection.Left, 0), Is.EqualTo(TheatreDanceClipId.PassoEsquerda));
            Assert.That(TheatreDanceChoreographyState.MapDirectionToClip(TheatreDanceDirection.Right, 0), Is.EqualTo(TheatreDanceClipId.PassoDireita));
            Assert.That(TheatreDanceChoreographyState.MapDirectionToClip(TheatreDanceDirection.Down | TheatreDanceDirection.Up, 0), Is.EqualTo(TheatreDanceClipId.PassoCima));
            Assert.That(TheatreDanceChoreographyState.MapDirectionToClip(TheatreDanceDirection.Left | TheatreDanceDirection.Right, 0), Is.EqualTo(TheatreDanceClipId.PassoEsquerda));
            Assert.That(TheatreDanceChoreographyState.MapDirectionToClip(TheatreDanceDirection.Left | TheatreDanceDirection.Right, 1), Is.EqualTo(TheatreDanceClipId.PassoDireita));

            // On Hit judgement, Yuna executes the exact step of the judged note
            double note0Time = run.NoteTime(0);
            run.Advance(note0Time);
            choreography.OnJudged(0, TheatreDanceJudgement.Hit, note0Time, run.Clock);
            TheatreDanceAnimSample yunaHit = choreography.Sample(run, note0Time + 0.05, TheatreDanceDancerId.Yuna);
            TheatreDanceAnimSample azulStep = choreography.Sample(run, note0Time + 0.05, TheatreDanceDancerId.Azul);
            Assert.That(yunaHit.Clip, Is.EqualTo(azulStep.Clip));
            Assert.That(yunaHit.IsError, Is.False);

            // Empty beat inside Dancing (beat 3 has no note) continues the current 8-beat phrase
            double emptyBeatTime = run.Chart.beatTimes[3] + 0.05;
            run.Advance(emptyBeatTime);
            Assert.That(choreography.Sample(run, emptyBeatTime, TheatreDanceDancerId.Azul).Clip, Is.EqualTo(TheatreDancePhraseCatalog.PhraseClipAt(3, TheatreDanceDancerId.Azul)));
        }

        [Test]
        public void YunaErrorsPlayImprovisoOnlyForYunaWhileFriendsAlwaysExecuteCorrectStep()
        {
            var run = new TheatreDanceRun(Chart(), false);
            var choreography = new TheatreDanceChoreographyState(run.Chart);

            double firstTime = run.NoteTime(0) + 0.02;
            run.Advance(firstTime);
            choreography.OnJudged(0, TheatreDanceJudgement.WrongDirection, firstTime, run.Clock);
            TheatreDanceAnimSample err1 = choreography.Sample(run, firstTime + 0.05, TheatreDanceDancerId.Yuna);
            TheatreDanceAnimSample azul1 = choreography.Sample(run, firstTime + 0.05, TheatreDanceDancerId.Azul);
            TheatreDanceAnimSample amarela1 = choreography.Sample(run, firstTime + 0.05, TheatreDanceDancerId.Amarela);

            Assert.That(err1.IsError, Is.True);
            Assert.That((int)err1.Clip, Is.InRange((int)TheatreDanceClipId.ErrorSpin, (int)TheatreDanceClipId.ErrorCat));
            Assert.That(err1.StateName, Does.StartWith("error-"));
            Assert.That(azul1.IsError, Is.False);
            Assert.That(azul1.Clip, Is.Not.EqualTo(TheatreDanceClipId.Improviso));
            Assert.That(amarela1.Clip, Is.EqualTo(azul1.Clip));

            // After the improviso window, Yuna returns cleanly to choreography without interrupting the song
            Assert.That(choreography.ErrorEndTime, Is.EqualTo(run.Clock.NextBeatTime(firstTime)).Within(1e-9));
            double recoveredTime = choreography.ErrorEndTime + 0.02;
            run.Advance(recoveredTime);
            TheatreDanceAnimSample recovered = choreography.Sample(run, recoveredTime, TheatreDanceDancerId.Yuna);
            Assert.That(recovered.IsError, Is.False);
            Assert.That(recovered.Clip, Is.Not.EqualTo(TheatreDanceClipId.Improviso));

            // Omission also triggers Yuna improviso while friends stay on chart
            double secondTime = run.NoteTime(2) + 0.02;
            run.Advance(secondTime);
            choreography.OnJudged(2, TheatreDanceJudgement.Omission, secondTime, run.Clock);
            TheatreDanceAnimSample err2 = choreography.Sample(run, secondTime + 0.05, TheatreDanceDancerId.Yuna);
            Assert.That(err2.IsError, Is.True);
            Assert.That(err2.Clip, Is.Not.EqualTo(err1.Clip));
            Assert.That(err2.TriggerKey, Is.Not.EqualTo(err1.TriggerKey));
        }

        [Test]
        public void ScriptedImprovisationTriggersImprovisoForYunaOnly()
        {
            var run = new TheatreDanceRun(Chart(), false);
            var choreography = new TheatreDanceChoreographyState(run.Chart);

            double beat98 = run.Chart.beatTimes[98] + 0.05;
            double beat99 = run.Chart.beatTimes[99] + 0.05;
            run.Advance(beat98);
            TheatreDanceAnimSample y98 = choreography.Sample(run, beat98, TheatreDanceDancerId.Yuna);
            TheatreDanceAnimSample f98 = choreography.Sample(run, beat98, TheatreDanceDancerId.Amarela);
            run.Advance(beat99);
            TheatreDanceAnimSample y99 = choreography.Sample(run, beat99, TheatreDanceDancerId.Yuna);

            Assert.That(y98.IsImprov, Is.True);
            Assert.That(y99.IsImprov, Is.True);
            Assert.That(y98.Clip, Is.EqualTo(TheatreDanceClipId.Improviso));
            Assert.That(y99.Clip, Is.EqualTo(TheatreDanceClipId.Improviso));
            Assert.That(f98.IsImprov, Is.False);
            Assert.That(f98.Clip, Is.Not.EqualTo(TheatreDanceClipId.Improviso));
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
        public void CastUses3DHumanoidModelsWithAllSevenClipsTexturesFacingCameraAndSyncBow()
        {
            var root = new GameObject("Cast3D", typeof(TheatreDanceCast));
            try
            {
                var cast = root.GetComponent<TheatreDanceCast>();
                var run = new TheatreDanceRun(Chart(), false);
                cast.Build(run);

                Assert.That(root.GetComponentsInChildren<YunaLegend.Picnic.Runtime.PicnicYunaRigView>(true).Length, Is.Zero);
                Assert.That(cast.BackdropSprite, Is.Not.Null);
                Assert.That(cast.BackdropSprite.name, Is.EqualTo("palco-vazio"));

                // Verify all 3 Humanoid 3D dancers have distinct textured SkinnedMeshRenderers and all 7 Animator clips
                string[] expectedClips =
                {
                    "idle-sway", "passo-cima", "passo-baixo",
                    "passo-esquerda", "passo-direita", "improviso", "reverencia"
                };
                foreach (TheatreDanceDancerId id in new[] { TheatreDanceDancerId.Azul, TheatreDanceDancerId.Yuna, TheatreDanceDancerId.Amarela })
                {
                    Animator anim = cast.DancerAnimator(id);
                    SkinnedMeshRenderer smr = cast.DancerRenderer(id);
                    Assert.That(anim, Is.Not.Null);
                    Assert.That(anim.avatar, Is.Not.Null);
                    Assert.That(anim.avatar.isValid && anim.avatar.isHuman, Is.True);
                    Assert.That(anim.runtimeAnimatorController, Is.Not.Null);
                    string[] clipNames = anim.runtimeAnimatorController.animationClips.Select(c => c.name).ToArray();
                    foreach (string expected in TheatreDanceChoreographyState.AllClips.Select(TheatreDanceChoreographyState.ClipStateName))
                    {
                        Assert.That(clipNames, Has.Member(expected));
                    }

                    Assert.That(smr, Is.Not.Null);
                    Assert.That(smr.sharedMaterial, Is.Not.Null);
                    Assert.That(smr.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);

                    // Verify toes point toward camera (-Z) when rotated on stage
                    Transform foot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                    Transform toes = anim.GetBoneTransform(HumanBodyBones.LeftToes);
                    Assert.That(foot, Is.Not.Null);
                    Assert.That(toes, Is.Not.Null);
                    Assert.That(toes.position.z, Is.LessThan(foot.position.z));
                }

                // Mid-dance: Azul left of Yuna (center X=0) left of Amarela, in front of palco-vazio backdrop
                double danceTime = run.NoteTime(4) + 0.02;
                run.Advance(danceTime);
                cast.Present(run, danceTime);
                Transform azul = cast.DancerRoot(TheatreDanceDancerId.Azul).transform;
                Transform yuna = cast.DancerRoot(TheatreDanceDancerId.Yuna).transform;
                Transform amarela = cast.DancerRoot(TheatreDanceDancerId.Amarela).transform;
                Assert.That(Math.Abs(yuna.position.x), Is.LessThan(1.2f));
                Assert.That(azul.position.x, Is.LessThan(yuna.position.x));
                Assert.That(amarela.position.x, Is.GreaterThan(yuna.position.x));
                Assert.That(cast.BackdropTransform.position.z, Is.GreaterThan(yuna.position.z));
                float danceSpacing = yuna.position.x - azul.position.x;
                Assert.That(danceSpacing, Is.GreaterThan(2.0f));

                // Bow and Complete: synchronized reverencia clip and closer stage formation
                double bowStart = run.Chart.beatTimes[400];
                foreach (double t in new[] { bowStart + 0.1, (bowStart + run.Chart.duration) * 0.5, run.Chart.duration + 0.1 })
                {
                    run.Advance(t);
                    cast.Present(run, t);
                    Assert.That(cast.CurrentSample(TheatreDanceDancerId.Azul).Clip, Is.EqualTo(TheatreDanceClipId.Reverencia));
                    Assert.That(cast.CurrentSample(TheatreDanceDancerId.Yuna).Clip, Is.EqualTo(TheatreDanceClipId.Reverencia));
                    Assert.That(cast.CurrentSample(TheatreDanceDancerId.Amarela).Clip, Is.EqualTo(TheatreDanceClipId.Reverencia));
                    float bowSpacing = yuna.position.x - azul.position.x;
                    Assert.That(bowSpacing, Is.LessThan(danceSpacing));
                    Assert.That(amarela.position.x - yuna.position.x, Is.EqualTo(bowSpacing).Within(0.01f));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void FiftyPhrasesAreDistinctAndNeverRepeatAdjacentMotifs()
        {
            var phrases = new System.Collections.Generic.HashSet<string>();
            TheatreDanceClipId previous = (TheatreDanceClipId)(-1);
            var seen = new System.Collections.Generic.HashSet<TheatreDanceClipId>();
            for (int phrase = 0; phrase < 50; phrase++)
            {
                var signature = new System.Text.StringBuilder();
                for (int slot = 0; slot < 4; slot++)
                {
                    int beat = phrase * 8 + slot * 2;
                    TheatreDanceClipId step = TheatreDancePhraseCatalog.StepAt(beat);
                    Assert.That(step, Is.Not.EqualTo(previous));
                    Assert.That(TheatreDancePhraseCatalog.StepAt(beat + 1), Is.EqualTo(step));
                    seen.Add(step);
                    signature.Append((int)step).Append(',');
                    previous = step;
                }
                Assert.That(phrases.Add(signature.ToString()), Is.True);
            }
            Assert.That(seen.Count, Is.EqualTo(TheatreDancePhraseCatalog.DanceVocabulary.Length));
            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(24));
            Assert.That(seen, Does.Contain(TheatreDanceClipId.FloorTouch));
        }

        [Test]
        public void ChoreographyMixesUnisonCanonAndPerDancerRepertoireAcrossSong()
        {
            // IntroGroove & ChorusOne use crisp trio unison
            Assert.That(TheatreDancePhraseCatalog.FormationAt(4), Is.EqualTo(TheatreDanceFormationMode.Unison));
            Assert.That(TheatreDancePhraseCatalog.StepAt(4, TheatreDanceDancerId.Azul), Is.EqualTo(TheatreDancePhraseCatalog.StepAt(4, TheatreDanceDancerId.Yuna)));
            Assert.That(TheatreDancePhraseCatalog.StepAt(4, TheatreDanceDancerId.Amarela), Is.EqualTo(TheatreDancePhraseCatalog.StepAt(4, TheatreDanceDancerId.Yuna)));

            // PreChorusOne & Bridge use canon ripple across the trio
            Assert.That(TheatreDancePhraseCatalog.FormationAt(120), Is.EqualTo(TheatreDanceFormationMode.CanonRipple));
            Assert.That(TheatreDancePhraseCatalog.StepAt(120, TheatreDanceDancerId.Azul), Is.Not.EqualTo(TheatreDancePhraseCatalog.StepAt(120, TheatreDanceDancerId.Yuna)));
            Assert.That(TheatreDancePhraseCatalog.StepAt(120, TheatreDanceDancerId.Amarela), Is.Not.EqualTo(TheatreDancePhraseCatalog.StepAt(120, TheatreDanceDancerId.Yuna)));

            // VerseOne uses per-dancer complementary repertoire on slots 0..2 and reunites on slot 3
            Assert.That(TheatreDancePhraseCatalog.FormationAt(48), Is.EqualTo(TheatreDanceFormationMode.TrioVariation));
            Assert.That(TheatreDancePhraseCatalog.StepAt(48, TheatreDanceDancerId.Azul), Is.Not.EqualTo(TheatreDancePhraseCatalog.StepAt(48, TheatreDanceDancerId.Yuna)));
            Assert.That(TheatreDancePhraseCatalog.StepAt(48, TheatreDanceDancerId.Amarela), Is.Not.EqualTo(TheatreDancePhraseCatalog.StepAt(48, TheatreDanceDancerId.Yuna)));
            Assert.That(TheatreDancePhraseCatalog.StepAt(54, TheatreDanceDancerId.Azul), Is.EqualTo(TheatreDancePhraseCatalog.StepAt(54, TheatreDanceDancerId.Yuna)));
        }

        [Test]
        public void ReactionPoolCoversNineWithoutRepeatsAndRejoinsFriendsAtTheirPhase()
        {
            var run = new TheatreDanceRun(Chart(), false);
            var state = new TheatreDanceChoreographyState(run.Chart, 123);
            var seen = new System.Collections.Generic.HashSet<TheatreDanceClipId>();
            TheatreDanceClipId previous = (TheatreDanceClipId)(-1);
            for (int index = 0; index < 90; index++)
            {
                double time = run.Chart.beatTimes[index * 4 + 2] + 0.05;
                state.OnJudged(0, TheatreDanceJudgement.Omission, time, run.Clock);
                var reaction = state.Sample(run, time + 0.01, TheatreDanceDancerId.Yuna);
                Assert.That(reaction.IsError, Is.True);
                Assert.That(reaction.Clip, Is.Not.EqualTo(previous));
                Assert.That(state.ErrorEndTime, Is.EqualTo(run.Clock.NextBeatTime(time)).Within(1e-9));
                seen.Add(reaction.Clip);
                previous = reaction.Clip;
                double recovered = state.ErrorEndTime;
                int beat = run.Clock.BeatIndexAt(recovered);
                if (!run.Chart.scriptedBeats.Any(b => beat >= b && beat < b + 2))
                {
                    var yuna = state.Sample(run, recovered, TheatreDanceDancerId.Yuna);
                    var friend = state.Sample(run, recovered, TheatreDanceDancerId.Azul);
                    Assert.That(yuna.IsError, Is.False);
                    Assert.That(yuna.Clip, Is.EqualTo(TheatreDancePhraseCatalog.PhraseClipAt(beat, TheatreDanceDancerId.Yuna)));
                    Assert.That(yuna.Progress, Is.EqualTo(friend.Progress));
                }
            }
            Assert.That(seen.Count, Is.EqualTo(9));
        }

        [TestCase(Key.A, TheatreDanceDirection.Left)]
        [TestCase(Key.D, TheatreDanceDirection.Right)]
        [TestCase(Key.W, TheatreDanceDirection.Up)]
        [TestCase(Key.S, TheatreDanceDirection.Down)]
        public void ActualKeyboardDeviceMapsWasdEdges(Key key, TheatreDanceDirection direction)
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                InputSystem.Update();
                Assert.That(TheatreDanceController.ReadKeyboard(keyboard), Is.EqualTo(direction));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                Assert.That(TheatreDanceController.ReadKeyboard(keyboard), Is.EqualTo(TheatreDanceDirection.None));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [TestCase(Key.A, Key.D, 9)]
        [TestCase(Key.W, Key.S, 6)]
        public void WasdSimultaneousKeysHitExistingChordWithoutChangingWindow(Key first, Key second, int mask)
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(first, second));
                InputSystem.Update();
                var run = new TheatreDanceRun(Chart(), false);
                int note = Array.FindIndex(run.Chart.notes, n => (int)n.directions == mask);
                double time = run.NoteTime(note);
                run.Press(TheatreDanceController.ReadKeyboard(keyboard), time);
                Assert.That(run.Resolved(note), Is.True);
                Assert.That(run.Hits, Is.EqualTo(1));
                Assert.That(run.HitWindow, Is.EqualTo(TheatreDanceFraming.ReceptorOverlapWindowSeconds()).Within(1e-9));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [Test]
        public void MusicalSectionsSpanAllSevenSectionsWithDistinctEnergyAndRepertoire()
        {
            var sections = new System.Collections.Generic.HashSet<TheatreDanceSection>();
            for (int beat = 0; beat < 400; beat += 8)
            {
                sections.Add(TheatreDancePhraseCatalog.SectionAt(beat));
            }

            Assert.That(sections.Count, Is.EqualTo(7));
            Assert.That(
                TheatreDancePhraseCatalog.SectionEnergy(TheatreDanceSection.FinalChorus),
                Is.GreaterThan(TheatreDancePhraseCatalog.SectionEnergy(TheatreDanceSection.IntroGroove)));
            Assert.That(
                TheatreDancePhraseCatalog.SectionEnergy(TheatreDanceSection.ChorusOne),
                Is.GreaterThan(TheatreDancePhraseCatalog.SectionEnergy(TheatreDanceSection.VerseTwo)));
        }

        [Test]
        public void DancerStyleProvidesDistinctIndividualityOffsetsAndLivelyBeatExpression()
        {
            float azulOff = TheatreDanceDancerStyle.ClipPhaseOffset(TheatreDanceDancerId.Azul);
            float yunaOff = TheatreDanceDancerStyle.ClipPhaseOffset(TheatreDanceDancerId.Yuna);
            float amarelaOff = TheatreDanceDancerStyle.ClipPhaseOffset(TheatreDanceDancerId.Amarela);

            Assert.That(yunaOff, Is.EqualTo(0f));
            Assert.That(azulOff, Is.LessThan(0f));
            Assert.That(amarelaOff, Is.GreaterThan(0f));
            Assert.That(Math.Abs(azulOff), Is.LessThan(0.05f));
            Assert.That(Math.Abs(amarelaOff), Is.LessThan(0.05f));

            // Phase clamping keeps progress safe within clip bounds
            Assert.That(TheatreDanceDancerStyle.ApplyPhaseOffset(0.0, TheatreDanceDancerId.Azul, false, false), Is.InRange(0f, 0.995f));
            Assert.That(TheatreDanceDancerStyle.ApplyPhaseOffset(0.99, TheatreDanceDancerId.Amarela, false, false), Is.InRange(0f, 0.995f));

            // Each dancer produces distinct expressive head/neck/shoulder motion on the same beat (calm half-time phrasing)
            var azulExp = TheatreDanceDancerStyle.Evaluate(TheatreDanceDancerId.Azul, 24, 0.60, TheatreDanceSection.ChorusOne, false, false);
            var yunaExp = TheatreDanceDancerStyle.Evaluate(TheatreDanceDancerId.Yuna, 24, 0.60, TheatreDanceSection.ChorusOne, false, false);
            var amarelaExp = TheatreDanceDancerStyle.Evaluate(TheatreDanceDancerId.Amarela, 24, 0.60, TheatreDanceSection.ChorusOne, false, false);

            Assert.That(azulExp.HeadYawDeg, Is.Not.EqualTo(yunaExp.HeadYawDeg));
            Assert.That(amarelaExp.HeadYawDeg, Is.Not.EqualTo(yunaExp.HeadYawDeg));
            Assert.That(azulExp.HeadRollDeg, Is.Not.EqualTo(amarelaExp.HeadRollDeg));
            Assert.That(Math.Abs(yunaExp.HeadPitchDeg), Is.InRange(1.0f, 8.0f));

            // Bow dampens groove so the final bow remains serene and synchronized
            var bowExp = TheatreDanceDancerStyle.Evaluate(TheatreDanceDancerId.Yuna, 402, 0.60, TheatreDanceSection.FinalChorus, true, false);
            Assert.That(Math.Abs(bowExp.HeadPitchDeg), Is.LessThan(Math.Abs(yunaExp.HeadPitchDeg)));
        }

        [Test]
        public void FullBodyPhrasesCoverSongWithRecognizableChorusAndStageLocomotionWithoutOverlap()
        {
            var seenPhrases = new System.Collections.Generic.HashSet<TheatreDanceClipId>();
            int timberChorusCount = 0;
            for (int phrase = 0; phrase < TheatreDancePhraseCatalog.PhraseCount; phrase++)
            {
                int beat = phrase * TheatreDancePhraseCatalog.BeatsPerPhrase;
                TheatreDanceClipId yunaPhrase = TheatreDancePhraseCatalog.PhraseClipAt(beat, TheatreDanceDancerId.Yuna);
                seenPhrases.Add(yunaPhrase);
                if (yunaPhrase == TheatreDanceClipId.PhraseTimberLassoTravel)
                {
                    timberChorusCount++;
                }
            }

            // At least 12 distinct full-body phrases and recognizable repeated Timber chorus signature
            Assert.That(seenPhrases.Count, Is.GreaterThanOrEqualTo(12));
            Assert.That(timberChorusCount, Is.GreaterThanOrEqualTo(4));

            // Stage locomotion moves dancers across X, Z, and Yaw with zero overlap across all 400 beats
            float spacing = TheatreDanceFraming.DancerModelSpacing(16f / 9f, false);
            float maxXTravel = 0f;
            float maxZTravel = 0f;
            float maxYawTravel = 0f;
            for (int beat = 0; beat < 400; beat += 2)
            {
                var azul = TheatreDanceStageLocomotion.Evaluate(TheatreDanceDancerId.Azul, beat, 0.5, spacing, false);
                var yuna = TheatreDanceStageLocomotion.Evaluate(TheatreDanceDancerId.Yuna, beat, 0.5, spacing, false);
                var amarela = TheatreDanceStageLocomotion.Evaluate(TheatreDanceDancerId.Amarela, beat, 0.5, spacing, false);

                float xAzul = -spacing + azul.OffsetX;
                float xYuna = yuna.OffsetX;
                float xAmarela = spacing + amarela.OffsetX;

                Assert.That(xYuna - xAzul, Is.GreaterThan(1.4f), "Azul and Yuna must never overlap at beat " + beat);
                Assert.That(xAmarela - xYuna, Is.GreaterThan(1.4f), "Yuna and Amarela must never overlap at beat " + beat);

                maxXTravel = Math.Max(maxXTravel, Math.Abs(yuna.OffsetX));
                maxZTravel = Math.Max(maxZTravel, Math.Abs(yuna.OffsetZ));
                maxYawTravel = Math.Max(maxYawTravel, Math.Abs(yuna.FacingYawDeg));
            }

            Assert.That(maxXTravel, Is.GreaterThan(0.5f));
            Assert.That(maxZTravel, Is.GreaterThan(0.3f));
            Assert.That(maxYawTravel, Is.GreaterThan(10f));

            // Bow returns cleanly to centered formation
            var bowPose = TheatreDanceStageLocomotion.Evaluate(TheatreDanceDancerId.Yuna, 402, 0.2, spacing, true);
            Assert.That(bowPose.OffsetX, Is.EqualTo(0f));
            Assert.That(bowPose.OffsetZ, Is.EqualTo(0f));
        }

        [Test]
        public void MixamoManifestMappingAndAbSwitchPreserveProceduralErrorsAndBow()
        {
            var run = new TheatreDanceRun(Chart(), false);

            // Empty manifest (awaiting user clips) safely falls back to Procedural
            var emptyManifest = new TheatreDanceMixamoManifest();
            var awaiting = new TheatreDanceChoreographyState(run.Chart, 123, emptyManifest);
            Assert.That(awaiting.AnimationSource, Is.EqualTo(TheatreDanceAnimationSource.Procedural));
            Assert.That(awaiting.Sample(run, run.Chart.beatTimes[160] + 0.1, TheatreDanceDancerId.Yuna).StateName, Does.StartWith("phrase-"));

            // Populated manifest activates Mixamo by default, enforces unison on chorus & variation on verse
            var manifest = new TheatreDanceMixamoManifest
            {
                defaultSource = "Mixamo",
                status = "ready",
                clips = new[]
                {
                    new TheatreDanceMixamoClipEntry { stateName = "mixamo-chorus-hook", section = "ChorusOne", clipLengthSeconds = 4.2f },
                    new TheatreDanceMixamoClipEntry { stateName = "mixamo-verse-a", section = "VerseOne", clipLengthSeconds = 4.0f },
                    new TheatreDanceMixamoClipEntry { stateName = "mixamo-verse-b", section = "VerseOne", clipLengthSeconds = 4.0f },
                    new TheatreDanceMixamoClipEntry { stateName = "mixamo-verse-c", section = "VerseOne", clipLengthSeconds = 4.0f },
                }
            };

            var state = new TheatreDanceChoreographyState(run.Chart, 123, manifest);
            Assert.That(state.AnimationSource, Is.EqualTo(TheatreDanceAnimationSource.Mixamo));

            // ChorusOne (beat 160): unison on signature Mixamo clip
            double chorusTime = run.Chart.beatTimes[160] + 0.1;
            var yChorus = state.Sample(run, chorusTime, TheatreDanceDancerId.Yuna);
            var aChorus = state.Sample(run, chorusTime, TheatreDanceDancerId.Azul);
            var mChorus = state.Sample(run, chorusTime, TheatreDanceDancerId.Amarela);
            Assert.That(yChorus.StateName, Is.EqualTo("mixamo-chorus-hook"));
            Assert.That(aChorus.StateName, Is.EqualTo("mixamo-chorus-hook"));
            Assert.That(mChorus.StateName, Is.EqualTo("mixamo-chorus-hook"));
            Assert.That(yChorus.ClipLengthSeconds, Is.EqualTo(4.2f).Within(1e-4f));

            // VerseOne (beat 48): per-dancer variation across available Mixamo clips
            double verseTime = run.Chart.beatTimes[48] + 0.1;
            var yVerse = state.Sample(run, verseTime, TheatreDanceDancerId.Yuna);
            var aVerse = state.Sample(run, verseTime, TheatreDanceDancerId.Azul);
            Assert.That(yVerse.StateName, Does.StartWith("mixamo-verse-"));
            Assert.That(aVerse.StateName, Is.Not.EqualTo(yVerse.StateName));

            // A/B switch back to Procedural works cleanly without losing R6 phrases
            state.AnimationSource = TheatreDanceAnimationSource.Procedural;
            Assert.That(state.Sample(run, chorusTime, TheatreDanceDancerId.Yuna).StateName, Does.StartWith("phrase-"));

            // Error reactions & Bow remain preserved in Mixamo mode
            state.AnimationSource = TheatreDanceAnimationSource.Mixamo;
            state.OnJudged(0, TheatreDanceJudgement.WrongDirection, chorusTime, run.Clock);
            Assert.That(state.Sample(run, chorusTime + 0.05, TheatreDanceDancerId.Yuna).StateName, Does.StartWith("error-"));
            Assert.That(state.Sample(run, run.Chart.beatTimes[402], TheatreDanceDancerId.Yuna).StateName, Is.EqualTo("reverencia"));
        }

        [TestCase(2.1f)]
        [TestCase(2.4666667f)]
        [TestCase(2.6333333f)]
        public void ShortMixamoCyclesLoopAtNaturalSpeedWithoutClampingProgress(float length)
        {
            var run = new TheatreDanceRun(Chart(), false);
            var manifest = new TheatreDanceMixamoManifest
            {
                clips = new[] { new TheatreDanceMixamoClipEntry
                {
                    stateName = "mixamo-short", section = "ChorusOne", clipLengthSeconds = length
                } }
            };
            var state = new TheatreDanceChoreographyState(run.Chart, 123, manifest);
            double time = run.Chart.beatTimes[160] + 3.1;
            var sample = state.Sample(run, time, TheatreDanceDancerId.Yuna);
            Assert.That(sample.ClipLengthSeconds / sample.Duration, Is.EqualTo(1.0).Within(0.00001));
            Assert.That(sample.Progress, Is.EqualTo(3.1 / length).Within(0.00001));
            Assert.That(sample.Progress, Is.GreaterThan(1.0));
            foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
            {
                Assert.That(state.Sample(run, time, dancer).Progress, Is.EqualTo(sample.Progress));
            }
        }

        [TestCase("DancerYuna")]
        [TestCase("DancerAzul")]
        [TestCase("DancerAmarela")]
        public void DancerShoeSupportDataIsReadableInPlayer(string name)
        {
            var prefab = Resources.Load<GameObject>("TheatreDance/Models/" + name);
            Assert.That(prefab, Is.Not.Null);
            var renderer = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.That(renderer.sharedMesh.isReadable, Is.True,
                "Foot support reads bone weights in standalone players, where Editor-only access is unavailable.");
            Assert.That(TheatreDanceFootSupport.VertexIndices(renderer).Length, Is.GreaterThan(50));
        }

        [TestCase(0.5f, 0.9f)]
        [TestCase(1.05f, 1.05f)]
        [TestCase(2f, 1.1f)]
        public void MixamoAccentRateAndPhaseStayInsideNaturalMotionLimits(float requested, float expected)
        {
            var run = new TheatreDanceRun(Chart(), false);
            var manifest = new TheatreDanceMixamoManifest
            {
                clips = new[] { new TheatreDanceMixamoClipEntry
                {
                    stateName = "mixamo-accent", section = "ChorusOne",
                    clipLengthSeconds = 2f, playbackRate = requested, phaseOffset = 0.125f
                } }
            };
            var state = new TheatreDanceChoreographyState(run.Chart, 123, manifest);
            var sample = state.Sample(run, run.Chart.beatTimes[160] + 0.7, TheatreDanceDancerId.Yuna);
            Assert.That(sample.ClipLengthSeconds / sample.Duration, Is.EqualTo(expected).Within(0.00001));
            Assert.That(sample.Progress, Is.EqualTo(0.7 * expected / 2.0 + 0.125).Within(0.00001));
        }

        [Test]
        public void GroundSupportCurveWrapsContinuouslyAndSeparatesTheThreeRigs()
        {
            var entry = new TheatreDanceMixamoClipEntry
            {
                rootHeightOffset = 0.03f,
                groundOffsetsYuna = new[] { 0.02f, 0.04f, 0.02f },
                groundOffsetsAzul = new[] { -0.01f, 0.01f, -0.01f }
            };
            Assert.That(entry.GroundOffset(TheatreDanceDancerId.Yuna, 0.25), Is.EqualTo(0.03f).Within(0.00001));
            Assert.That(entry.GroundOffset(TheatreDanceDancerId.Yuna, 1.25), Is.EqualTo(0.03f).Within(0.00001));
            Assert.That(entry.GroundOffset(TheatreDanceDancerId.Yuna, 0.999999),
                Is.EqualTo(entry.GroundOffset(TheatreDanceDancerId.Yuna, 1.000001)).Within(0.00001));
            Assert.That(entry.GroundOffset(TheatreDanceDancerId.Azul, 0.25), Is.EqualTo(0f).Within(0.00001));
            Assert.That(entry.GroundOffset(TheatreDanceDancerId.Amarela, 0.25), Is.EqualTo(0.03f).Within(0.00001));
        }

        [Serializable]
        private sealed class SuppliedGrid
        {
            public double[] beat_times_s;
        }
    }
}
