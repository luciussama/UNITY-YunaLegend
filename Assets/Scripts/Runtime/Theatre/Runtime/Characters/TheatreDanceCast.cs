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
        private readonly string[] lastStateNames = { string.Empty, string.Empty, string.Empty };
        private readonly TheatreDanceClipId[] lastClips =
        {
            (TheatreDanceClipId)(-1),
            (TheatreDanceClipId)(-1),
            (TheatreDanceClipId)(-1)
        };

        [SerializeField] private bool forceProceduralFallback;

        private readonly HashSet<string> verifiedStates = new HashSet<string>();
        private readonly float[] stateChangedAt = new float[3];
        private readonly bool[] mismatchReported = new bool[3];
        private readonly TheatreDanceExpressionDelta[] expressionDeltas = new TheatreDanceExpressionDelta[3];
        private SpriteRenderer backdropRenderer;
        private TheatreDanceChoreographyState choreography;
        private Camera stageCamera;
        private float stageFloorY;
        private readonly Dictionary<int, TheatreDanceMixamoClipEntry> mixamoEntries = new Dictionary<int, TheatreDanceMixamoClipEntry>();
        private readonly HashSet<int> clumsyStates = new HashSet<int>();
        private readonly float[] stageRootY = new float[3];
        private readonly TheatreDanceFootSupport[] footSupports = new TheatreDanceFootSupport[3];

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
            TheatreDanceMixamoManifest manifest = LoadMixamoManifest();
            if (manifest != null && manifest.HasClips)
            {
                foreach (var entry in manifest.clips)
                {
                    mixamoEntries[Animator.StringToHash(entry.stateName)] = entry;
                }
            }
            TheatreDanceAnimationSource? sourceOverride = ResolveSourceOverride();
            TheatreDanceClumsyCatalog clumsy = LoadClumsyCatalog();
            if (clumsy != null && clumsy.HasClips)
            {
                foreach (var entry in clumsy.clips)
                {
                    clumsyStates.Add(Animator.StringToHash(entry.stateName));
                }
            }
            choreography = new TheatreDanceChoreographyState(
                run.Chart,
                WebQaRuntime.Current.AutoPlay ? 123 : (int?)null,
                manifest,
                sourceOverride,
                clumsy);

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
            stageFloorY = floorY;
            float spacing = TheatreDanceFraming.DancerModelSpacing(aspect, bow);
            float scale = TheatreDanceFraming.DancerModelScale(aspect);

            int beatIndex = Math.Max(0, run.Clock.BeatIndexAt(time));
            double beatPhase = run.Clock.PhaseInBeatAt(time);
            TheatreDanceSection section = TheatreDancePhraseCatalog.SectionAt(beatIndex);

            for (int i = 0; i < DancerOrder.Length; i++)
            {
                TheatreDanceDancerId dancer = DancerOrder[i];
                TheatreDanceAnimSample sample = choreography.Sample(run, time, dancer);
                currentSamples[i] = sample;
                expressionDeltas[i] = TheatreDanceDancerStyle.Evaluate(
                    dancer,
                    beatIndex,
                    beatPhase,
                    section,
                    sample.IsBow,
                    sample.IsError);

                GameObject root = dancerRoots[i];
                bool mixamoDance = sample.StateName.StartsWith("mixamo-", StringComparison.Ordinal)
                    || (TheatreDanceClumsyCatalog.IsClumsyState(sample.StateName)
                        && choreography.AnimationSource == TheatreDanceAnimationSource.Mixamo);
                TheatreDanceStagePose stagePose = mixamoDance
                    ? new TheatreDanceStagePose(0f, 0f, 0f)
                    : TheatreDanceStageLocomotion.Evaluate(
                    dancer,
                    beatIndex,
                    beatPhase,
                    spacing,
                    bow);
                float x = (i - 1) * spacing + stagePose.OffsetX;
                float yOffset = !mixamoDance && dancer == TheatreDanceDancerId.Yuna ? -0.06f : 0f;
                stageRootY[i] = floorY + yOffset;
                root.transform.position = new Vector3(x, floorY + yOffset, DancerDepthZ + stagePose.OffsetZ);
                root.transform.rotation = Quaternion.Euler(0f, DancerFacingYaw + stagePose.FacingYawDeg, 0f);
                root.transform.localScale = Vector3.one * scale;

                ApplyAnimatorSample(i, dancer, sample);
            }
        }

        private void ApplyAnimatorSample(int index, TheatreDanceDancerId dancer, TheatreDanceAnimSample sample)
        {
            Animator animator = animators[index];
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null || !Application.isPlaying)
            {
                return;
            }

            // Audio is the authoritative clock. Re-entry after a reaction resumes the current
            // motif at its actual phase, rather than restarting and drifting from the friends.
            // Mixamo cycles run at natural speed and share one clock in unison sections.
            float clipLength = sample.ClipLengthSeconds > 0f ? sample.ClipLengthSeconds : (sample.IsError ? 0.5f : 1f);
            bool mixamoDance = IsMocap(sample.StateName);
            bool isClumsyState = TheatreDanceClumsyCatalog.IsClumsyState(sample.StateName);
            float targetProgress = mixamoDance ? (float)sample.Progress : TheatreDanceDancerStyle.ApplyPhaseOffset(
                sample.Progress,
                dancer,
                sample.IsBow,
                sample.IsError);
            animator.speed = sample.IsBow || isClumsyState ? 1f : clipLength / (float)sample.Duration;
            bool changed = lastClips[index] != sample.Clip
                || lastTriggerKeys[index] != sample.TriggerKey
                || !string.Equals(lastStateNames[index], sample.StateName, StringComparison.Ordinal);
            bool wasClumsyState = TheatreDanceClumsyCatalog.IsClumsyState(lastStateNames[index]);
            bool clumsyBlend = isClumsyState || wasClumsyState;
            string previousStateName = lastStateNames[index];
            lastClips[index] = sample.Clip;
            lastTriggerKeys[index] = sample.TriggerKey;
            lastStateNames[index] = sample.StateName;
            if (changed)
            {
                stateChangedAt[index] = Time.unscaledTime;
                mismatchReported[index] = false;
                bool isMixamoState = IsMocap(sample.StateName);
                animator.SetInteger("Step", isMixamoState ? -1 : (int)sample.Clip);
                animator.SetBool("Reacting", sample.IsError);
                float fadeSeconds = clumsyBlend ? 0.5f : sample.IsError ? 0.04f : 0.14f;
                animator.CrossFadeInFixedTime(sample.StateName, fadeSeconds, 0, targetProgress * clipLength);
                if (WebQaRuntime.Current.AutoPlay && isClumsyState)
                {
                    WebQaRuntime.LogEvent("theatre_dance_clumsy_start", "dancer=" + dancer
                        + ";state=" + sample.StateName + ";duration=" + sample.Duration.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)
                        + ";clip_len=" + clipLength.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)
                        + ";speed=" + animator.speed.ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
                }
                else if (WebQaRuntime.Current.AutoPlay && wasClumsyState)
                {
                    WebQaRuntime.LogEvent("theatre_dance_clumsy_end", "dancer=" + dancer
                        + ";prev_state=" + previousStateName + ";next_state=" + sample.StateName
                        + ";reentry_phase=" + targetProgress.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)
                        + ";fade=" + fadeSeconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
                }
            }
            else if (!sample.IsBow && !animator.IsInTransition(0))
            {
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.IsName(sample.StateName) && Mathf.Abs(state.normalizedTime - targetProgress) > 0.06f)
                {
                    animator.Play(sample.StateName, 0, targetProgress);
                }
            }
        }

        private void LateUpdate()
        {
            ApplyExpressiveLayer();
            ApplyGrounding();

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

        public void ApplyGrounding()
        {
            if (choreography == null)
            {
                return;
            }
            for (int i = 0; i < animators.Length; i++)
            {
                Animator animator = animators[i];
                if (animator == null || !animator.isInitialized)
                {
                    continue;
                }
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
                bool clumsyContact = clumsyStates.Contains(state.shortNameHash)
                    || (animator.IsInTransition(0)
                        && clumsyStates.Contains(animator.GetNextAnimatorStateInfo(0).shortNameHash));
                if (clumsyContact && footSupports[i] != null)
                {
                    // A fallen body contacts the stage with its back/hands, not its raised shoes.
                    // Measure the blended pose, including entry and recovery, before solving Y.
                    Vector3 contactPosition = dancerRoots[i].transform.position;
                    contactPosition.y = stageRootY[i];
                    dancerRoots[i].transform.position = contactPosition;
                    contactPosition.y += stageFloorY - footSupports[i].LowestSurfaceY();
                    dancerRoots[i].transform.position = contactPosition;
                    continue;
                }
                if (choreography.AnimationSource != TheatreDanceAnimationSource.Mixamo
                    || !currentSamples[i].StateName.StartsWith("mixamo-", StringComparison.Ordinal))
                {
                    continue;
                }
                float offset = GroundOffset(state, DancerOrder[i]);
                float flight = FlightHeight(state);
                if (animator.IsInTransition(0))
                {
                    AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
                    float blend = Mathf.Clamp01(animator.GetAnimatorTransitionInfo(0).normalizedTime);
                    offset = Mathf.Lerp(offset, GroundOffset(next, DancerOrder[i]), blend);
                    flight = Mathf.Lerp(flight, FlightHeight(next), blend);
                }
                Vector3 position = dancerRoots[i].transform.position;
                position.y = stageRootY[i] + offset * dancerRoots[i].transform.localScale.y;
                dancerRoots[i].transform.position = position;
                if (animator.IsInTransition(0) && footSupports[i] != null)
                {
                    float target = stageRootY[i] + flight * dancerRoots[i].transform.localScale.y;
                    position.y += target - footSupports[i].LowestSoleY();
                    dancerRoots[i].transform.position = position;
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var support in footSupports)
            {
                support?.Dispose();
            }
        }

        private float FlightHeight(AnimatorStateInfo state)
        {
            return mixamoEntries.TryGetValue(state.shortNameHash, out var entry)
                ? TheatreDanceMixamoClipEntry.SampleCurve(entry.flightHeights, state.normalizedTime) : 0f;
        }

        private float GroundOffset(AnimatorStateInfo state, TheatreDanceDancerId dancer)
        {
            return mixamoEntries.TryGetValue(state.shortNameHash, out var entry)
                ? entry.GroundOffset(dancer, state.normalizedTime) : 0f;
        }

        private void ApplyExpressiveLayer()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            // Real Mixamo mocap clips already carry authentic full-body & head motion
            if (choreography != null && choreography.AnimationSource == TheatreDanceAnimationSource.Mixamo)
            {
                return;
            }

            for (int i = 0; i < animators.Length; i++)
            {
                Animator animator = animators[i];
                if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized)
                {
                    continue;
                }

                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
                if (clumsyStates.Contains(state.shortNameHash)
                    || (animator.IsInTransition(0)
                        && clumsyStates.Contains(animator.GetNextAnimatorStateInfo(0).shortNameHash)))
                {
                    continue;
                }

                TheatreDanceExpressionDelta delta = expressionDeltas[i];
                ApplyAdditiveBoneRotation(animator, HumanBodyBones.UpperChest, delta.ChestPitchDeg, 0f, delta.ChestRollDeg);
                ApplyAdditiveBoneRotation(animator, HumanBodyBones.Neck, delta.NeckPitchDeg, 0f, delta.NeckRollDeg);
                ApplyAdditiveBoneRotation(animator, HumanBodyBones.Head, delta.HeadPitchDeg, delta.HeadYawDeg, delta.HeadRollDeg);
                ApplyAdditiveBoneRotation(animator, HumanBodyBones.LeftShoulder, 0f, 0f, delta.LeftShoulderRollDeg);
                ApplyAdditiveBoneRotation(animator, HumanBodyBones.RightShoulder, 0f, 0f, delta.RightShoulderRollDeg);
            }
        }

        private static void ApplyAdditiveBoneRotation(Animator animator, HumanBodyBones boneId, float pitch, float yaw, float roll)
        {
            Transform bone = animator.GetBoneTransform(boneId);
            if (bone == null)
            {
                return;
            }

            bone.localRotation *= Quaternion.Euler(pitch, yaw, roll);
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
                footSupports[i] = new TheatreDanceFootSupport(smr);
                int dancerIndex = i;
                TheatreDanceFootIkAdapter ikAdapter = actor.GetComponent<TheatreDanceFootIkAdapter>()
                    ?? actor.AddComponent<TheatreDanceFootIkAdapter>();
                ikAdapter.Bind(animator, () => QueryFootIkState(dancerIndex));
            }
        }

        public void SetFootIkEnabled(bool enabled)
        {
            for (int i = 0; i < dancerRoots.Length; i++)
            {
                TheatreDanceFootIkAdapter adapter = dancerRoots[i] != null
                    ? dancerRoots[i].GetComponent<TheatreDanceFootIkAdapter>() : null;
                if (adapter != null)
                {
                    adapter.Enabled = enabled;
                }
            }
        }

        public void SetMixamoFlightCurve(string stateName, float[] flight)
        {
            int hash = Animator.StringToHash(stateName);
            if (mixamoEntries.TryGetValue(hash, out TheatreDanceMixamoClipEntry entry))
            {
                entry.flightHeights = flight;
            }
        }

        private (float flightMeters, bool isClumsy, bool isMixamoDance) QueryFootIkState(int index)
        {
            Animator animator = animators[index];
            if (choreography == null || animator == null || !animator.isInitialized)
            {
                return (0f, false, false);
            }

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            bool isClumsy = clumsyStates.Contains(state.shortNameHash)
                || (animator.IsInTransition(0)
                    && clumsyStates.Contains(animator.GetNextAnimatorStateInfo(0).shortNameHash));
            if (isClumsy)
            {
                return (0f, true, false);
            }

            bool isMixamo = choreography.AnimationSource == TheatreDanceAnimationSource.Mixamo
                && mixamoEntries.ContainsKey(state.shortNameHash);
            if (!isMixamo)
            {
                return (0f, false, false);
            }

            float flight = FlightHeight(state);
            if (animator.IsInTransition(0))
            {
                AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
                float blend = Mathf.Clamp01(animator.GetAnimatorTransitionInfo(0).normalizedTime);
                flight = Mathf.Lerp(flight, FlightHeight(next), blend);
            }

            return (flight, false, true);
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

        private static bool IsMocap(string stateName)
        {
            return stateName.StartsWith("mixamo-", StringComparison.Ordinal)
                || TheatreDanceClumsyCatalog.IsClumsyState(stateName);
        }

        private static TheatreDanceClumsyCatalog LoadClumsyCatalog()
        {
            TextAsset asset = Resources.Load<TextAsset>("TheatreDance/clumsy-catalog");
            return asset != null ? JsonUtility.FromJson<TheatreDanceClumsyCatalog>(asset.text) : null;
        }

        private TheatreDanceMixamoManifest LoadMixamoManifest()
        {
            TextAsset asset = Resources.Load<TextAsset>(TheatreDanceMixamoManifest.ResourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                return null;
            }
            return JsonUtility.FromJson<TheatreDanceMixamoManifest>(asset.text);
        }

        private TheatreDanceAnimationSource? ResolveSourceOverride()
        {
            if (forceProceduralFallback)
            {
                return TheatreDanceAnimationSource.Procedural;
            }
            string env = Environment.GetEnvironmentVariable("YUNA_DANCE_SOURCE");
            if (string.Equals(env, "procedural", StringComparison.OrdinalIgnoreCase))
            {
                return TheatreDanceAnimationSource.Procedural;
            }
            if (string.Equals(env, "mixamo", StringComparison.OrdinalIgnoreCase))
            {
                return TheatreDanceAnimationSource.Mixamo;
            }
            return null;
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
