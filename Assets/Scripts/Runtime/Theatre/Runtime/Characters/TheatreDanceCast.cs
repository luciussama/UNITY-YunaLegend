using System;
using System.Collections.Generic;
using YunaLegend.Qa.Runtime;
using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>
    /// Thin 3D Humanoid adapter for palco-vazio backdrop, stage lighting, and the three rigged dancers
    /// (Azul left, Yuna center, Amarela right) driven by Animator states from TheatreDanceChoreographyState.
    /// </summary>
    public sealed class TheatreDanceCast : MonoBehaviour
    {
        private static readonly TheatreDanceDancerId[] DancerOrder =
        {
            TheatreDanceDancerId.Azul,
            TheatreDanceDancerId.Yuna,
            TheatreDanceDancerId.Amarela
        };

        private static readonly string[] DancerNames =
        {
            "AmigaAzul",
            "YunaDance",
            "AmigaAmarela"
        };

        private const float BackdropDepthZ = 4.0f;
        private const float DancerDepthZ = 0.0f;
        private const float DancerFacingYaw = 180.0f;

        private readonly GameObject[] dancerRoots = new GameObject[3];
        private readonly Animator[] animators = new Animator[3];
        private readonly SkinnedMeshRenderer[] meshRenderers = new SkinnedMeshRenderer[3];
        private readonly TheatreDanceAnimSample[] currentSamples = new TheatreDanceAnimSample[3];
        private readonly int[] lastTriggerKeys = { int.MinValue, int.MinValue, int.MinValue };
        private readonly TheatreDanceClipId[] lastClips =
        {
            (TheatreDanceClipId)(-1),
            (TheatreDanceClipId)(-1),
            (TheatreDanceClipId)(-1)
        };

        private readonly HashSet<string> verifiedStates = new HashSet<string>();
        private readonly float[] stateChangedAt = new float[3];
        private readonly bool[] mismatchReported = new bool[3];
        private SpriteRenderer backdropRenderer;
        private TheatreDanceChoreographyState choreography;
        private Camera stageCamera;

        public Sprite BackdropSprite => backdropRenderer != null ? backdropRenderer.sprite : null;
        public Transform BackdropTransform => backdropRenderer != null ? backdropRenderer.transform : null;
        public TheatreDanceChoreographyState Choreography => choreography;

        public TheatreDanceAnimSample CurrentSample(TheatreDanceDancerId dancer) => currentSamples[(int)dancer];

        public GameObject DancerRoot(TheatreDanceDancerId dancer) => dancerRoots[(int)dancer];

        public Animator DancerAnimator(TheatreDanceDancerId dancer) => animators[(int)dancer];

        public SkinnedMeshRenderer DancerRenderer(TheatreDanceDancerId dancer) => meshRenderers[(int)dancer];

        public void Build(TheatreDanceRun run, Camera camera = null)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            stageCamera = camera;
            choreography = new TheatreDanceChoreographyState(run.Chart, WebQaRuntime.Current.AutoPlay ? 123 : (int?)null);

            BuildBackdrop();
            BuildStageLighting();
            BuildDancers();
            Present(run, 0.0);
        }

        public void OnJudged(int noteIndex, TheatreDanceJudgement judgement, double musicTime, TheatreDanceRun run)
        {
            choreography?.OnJudged(noteIndex, judgement, musicTime, run?.Clock);
        }

        public void Present(TheatreDanceRun run, double time)
        {
            if (run == null || choreography == null)
            {
                return;
            }

            float aspect = ResolveAspect();
            bool bow = run.Phase == TheatreDancePhase.Bow
                || run.Phase == TheatreDancePhase.Complete
                || time >= run.Chart.beatTimes[400];

            float floorY = LayoutBackdrop(aspect);
            float spacing = TheatreDanceFraming.DancerModelSpacing(aspect, bow);
            float scale = TheatreDanceFraming.DancerModelScale(aspect);

            for (int i = 0; i < DancerOrder.Length; i++)
            {
                TheatreDanceDancerId dancer = DancerOrder[i];
                TheatreDanceAnimSample sample = choreography.Sample(run, time, dancer);
                currentSamples[i] = sample;

                GameObject root = dancerRoots[i];
                float x = (i - 1) * spacing;
                float yOffset = dancer == TheatreDanceDancerId.Yuna ? -0.06f : 0f;
                root.transform.position = new Vector3(x, floorY + yOffset, DancerDepthZ);
                root.transform.rotation = Quaternion.Euler(0f, DancerFacingYaw, 0f);
                root.transform.localScale = Vector3.one * scale;

                ApplyAnimatorSample(i, sample);
            }
        }

        private void ApplyAnimatorSample(int index, TheatreDanceAnimSample sample)
        {
            Animator animator = animators[index];
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null || !Application.isPlaying)
            {
                return;
            }

            // Audio is the authoritative clock. Re-entry after a reaction resumes the current
            // motif at its actual phase, rather than restarting and drifting from the friends.
            float clipLength = sample.IsError ? 0.5f : 1f;
            animator.speed = sample.IsBow ? 1f : clipLength / (float)sample.Duration;
            bool changed = lastClips[index] != sample.Clip || lastTriggerKeys[index] != sample.TriggerKey;
            lastClips[index] = sample.Clip;
            lastTriggerKeys[index] = sample.TriggerKey;
            if (changed)
            {
                stateChangedAt[index] = Time.unscaledTime;
                mismatchReported[index] = false;
                animator.SetInteger("Step", (int)sample.Clip);
                animator.SetBool("Reacting", sample.IsError);
                animator.CrossFade(sample.StateName, sample.IsError ? 0.025f : 0.06f, 0, (float)sample.Progress);
            }
            else if (!sample.IsBow && !animator.IsInTransition(0))
            {
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.IsName(sample.StateName) && Mathf.Abs(state.normalizedTime - (float)sample.Progress) > 0.04f)
                {
                    animator.Play(sample.StateName, 0, (float)sample.Progress);
                }
            }
        }

        private void LateUpdate()
        {
            if (!WebQaRuntime.Current.AutoPlay)
            {
                return;
            }
            for (int i = 0; i < animators.Length; i++)
            {
                Animator animator = animators[i];
                if (animator == null || !animator.isInitialized || Time.unscaledTime - stateChangedAt[i] < 0.06f)
                {
                    continue;
                }
                TheatreDanceAnimSample expected = currentSamples[i];
                AnimatorStateInfo actual = animator.GetCurrentAnimatorStateInfo(0);
                if (actual.IsName(expected.StateName))
                {
                    string key = DancerOrder[i] + ":" + expected.StateName;
                    if (verifiedStates.Add(key))
                    {
                        AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);
                        string clip = clips.Length > 0 ? clips[0].clip.name : "none";
                        WebQaRuntime.LogEvent("theatre_dance_animator_verified", "dancer=" + DancerOrder[i]
                            + ";state=" + expected.StateName + ";clip=" + clip + ";phase=" + actual.normalizedTime);
                    }
                }
                else if (!animator.IsInTransition(0) && !mismatchReported[i] && Time.unscaledTime - stateChangedAt[i] > 0.20f)
                {
                    mismatchReported[i] = true;
                    WebQaRuntime.LogEvent("theatre_dance_animator_mismatch", "dancer=" + DancerOrder[i]
                        + ";expected=" + expected.StateName + ";actual_hash=" + actual.shortNameHash);
                }
            }
        }

        private void BuildBackdrop()
        {
            string backdropPath = TheatreDanceChoreographyState.BackdropResourcePath();
            Sprite backdropSprite = Resources.Load<Sprite>(backdropPath);
            if (backdropSprite == null)
            {
                throw new InvalidOperationException("Dance stage backdrop sprite missing at Resources/" + backdropPath);
            }

            var backdropObject = new GameObject("DanceStageBackdrop", typeof(SpriteRenderer));
            backdropObject.transform.SetParent(transform, false);
            backdropRenderer = backdropObject.GetComponent<SpriteRenderer>();
            backdropRenderer.sprite = backdropSprite;
            backdropRenderer.sortingOrder = -20;
            backdropRenderer.color = Color.white;
        }

        private void BuildStageLighting()
        {
            // TheatreDanceFlow disables Act I roots (including any scene DirectionalLight),
            // so the 3D dancers bring dedicated warm stage spotlights matching palco-vazio.
            var keyObject = new GameObject("DanceStageKeyLight", typeof(Light));
            keyObject.transform.SetParent(transform, false);
            keyObject.transform.rotation = Quaternion.Euler(24f, -14f, 0f);
            Light key = keyObject.GetComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1.0f, 0.94f, 0.85f, 1f);
            key.intensity = 0.80f;
            key.shadows = LightShadows.None;

            var fillObject = new GameObject("DanceStageFillLight", typeof(Light));
            fillObject.transform.SetParent(transform, false);
            fillObject.transform.rotation = Quaternion.Euler(12f, 155f, 0f);
            Light fill = fillObject.GetComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.84f, 0.88f, 1.0f, 1f);
            fill.intensity = 0.22f;
            fill.shadows = LightShadows.None;
        }

        private void BuildDancers()
        {
            for (int i = 0; i < DancerOrder.Length; i++)
            {
                TheatreDanceDancerId dancer = DancerOrder[i];
                string prefabPath = TheatreDanceChoreographyState.DancerPrefabResourcePath(dancer);
                GameObject prefab = Resources.Load<GameObject>(prefabPath);
                if (prefab == null)
                {
                    throw new InvalidOperationException("3D dancer prefab missing at Resources/" + prefabPath);
                }

                GameObject actor = Instantiate(prefab, transform);
                actor.name = DancerNames[i];
                actor.transform.rotation = Quaternion.Euler(0f, DancerFacingYaw, 0f);

                Animator animator = actor.GetComponent<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
                {
                    throw new InvalidOperationException("3D dancer prefab missing valid Humanoid Animator: " + prefabPath);
                }

                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                SkinnedMeshRenderer smr = actor.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (smr == null)
                {
                    throw new InvalidOperationException("3D dancer prefab missing SkinnedMeshRenderer: " + prefabPath);
                }

                smr.updateWhenOffscreen = true;

                dancerRoots[i] = actor;
                animators[i] = animator;
                meshRenderers[i] = smr;
            }
        }

        private float LayoutBackdrop(float aspect)
        {
            if (backdropRenderer == null || backdropRenderer.sprite == null)
            {
                return -1.8f;
            }

            Vector2 size = backdropRenderer.sprite.bounds.size;
            float coverScale = TheatreDanceFraming.BackdropCoverScale(aspect, size.x, size.y);
            backdropRenderer.transform.position = new Vector3(0f, TheatreDanceFraming.CameraCenterY, BackdropDepthZ);
            backdropRenderer.transform.localScale = new Vector3(coverScale, coverScale, 1f);
            return TheatreDanceFraming.StageFloorY(aspect, size.x, size.y);
        }

        private float ResolveAspect()
        {
            if (stageCamera == null)
            {
                stageCamera = Camera.main;
            }

            if (stageCamera != null && stageCamera.aspect > 0.1f)
            {
                return stageCamera.aspect;
            }

            if (Screen.height > 0 && Screen.width > 0)
            {
                return Screen.width / (float)Screen.height;
            }

            return 16f / 9f;
        }
    }
}
