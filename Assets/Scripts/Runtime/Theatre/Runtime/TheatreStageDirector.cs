using UnityEngine;
using YunaLegend.Qa.Runtime;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreStageDirector : MonoBehaviour
    {
        private const float TitleCardDurationSeconds = 3.5f;
        private const float IdleAudienceSwayAmplitude = 0.05f;
        private const float IdleAudienceSwaySpeed = 1.6f;
        private const float CompletionAudienceRise = 0.15f;
        private const float CompletionRiseReturnDuration = 0.9f;

        private const float ActressSwayDegrees = 1.2f;
        private const float ActressSwaySpeed = 1.7f;

        private const float MaestrinaBeatDipUnits = 0.06f;
        private const float MaestrinaSingleBeatDuration = 0.18f;
        private const int MaestrinaBeatCount = 2;
        private const float MaestrinaLookBackTiltDegrees = -6f;

        [SerializeField] private TheatreActOneController actOne;
        [SerializeField] private TheatrePlayerController player;
        [SerializeField] private Transform audienceRoot;
        [SerializeField] private Transform footlightsRoot;
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private GameObject titleCard;
        [SerializeField] private float pulseScale = 0.35f;
        [SerializeField] private Transform actressBlue;
        [SerializeField] private Transform actressGreen;
        [SerializeField] private Transform maestrina;
        [SerializeField] private SpriteRenderer herSpotCone;
        [SerializeField] private SpriteRenderer herSpotRing;
        [SerializeField] private SpriteRenderer frontSweepCone;
        [SerializeField] private SpriteRenderer frontSweepPool;
        [SerializeField] private Vector3 musicCheckpointPosition = new Vector3(-10.6f, 1.0f, 0f);

        private Vector3[] footlightBaseScales;
        private float audienceRootBaseY;
        private bool hasAudienceBaseY;
        private float maestrinaBaseY;
        private float maestrinaBaseScaleX = 1f;
        private bool hasMaestrinaBase;
        private Transform actressBlueVisual;
        private float actressBlueBaseScaleX = 1f;
        private Transform actressGreenVisual;
        private float actressGreenBaseScaleX = 1f;
        private bool hasActressVisualBases;
        private Vector3 herSpotRingBaseScale = Vector3.one;
        private bool hasHerSpotRingBaseScale;

        private bool subscribedToMachine;
        private bool maestrinaCueActive;
        private float maestrinaCueStartTime;
        private float actressAlertRemainingSeconds;
        private float spotBlackoutRemainingSeconds;
        private bool completionTriggered;
        private float completionStartTime;

        public TheatreActOneController ActOne
        {
            get { return actOne; }
        }

        public TheatrePlayerController Player
        {
            get { return player; }
        }

        public Transform AudienceRoot
        {
            get { return audienceRoot; }
        }

        public Transform ActressBlue
        {
            get { return actressBlue; }
        }

        public Transform ActressGreen
        {
            get { return actressGreen; }
        }

        public Transform Maestrina
        {
            get { return maestrina; }
        }

        public SpriteRenderer HerSpotCone
        {
            get { return herSpotCone; }
        }

        public SpriteRenderer HerSpotRing
        {
            get { return herSpotRing; }
        }

        public SpriteRenderer FrontSweepCone
        {
            get { return frontSweepCone; }
        }

        public SpriteRenderer FrontSweepPool
        {
            get { return frontSweepPool; }
        }

        public float ActressAlertRemainingSeconds
        {
            get { return actressAlertRemainingSeconds; }
        }

        public float SpotBlackoutRemainingSeconds
        {
            get { return spotBlackoutRemainingSeconds; }
        }

        private void Awake()
        {
            CacheBaseTransforms();
            ApplyFrontSweepVisual(
                new TheatreSweepSnapshot(
                    TheatreSweepPhase.Off,
                    0,
                    0.0,
                    TheatreActOneClockRules.DefaultSweepStartX,
                    TheatreActOneClockRules.DefaultSweepStartX - TheatreActOneClockRules.DefaultSweepHalfWidth,
                    TheatreActOneClockRules.DefaultSweepStartX + TheatreActOneClockRules.DefaultSweepHalfWidth));
        }

        private void Start()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<TheatrePlayerController>();
            }

            CacheBaseTransforms();
            SubscribeMachineIfAvailable();

            if (actOne != null)
            {
                actOne.StartMusic();
                actOne.BeginTraversal();
                WebQaRuntime.LogEvent("theatre_act1_started");
            }

            if (titleCard != null)
            {
                Invoke(nameof(HideTitleCard), TitleCardDurationSeconds);
            }
        }

        private void OnDestroy()
        {
            if (subscribedToMachine && actOne != null && actOne.Machine != null)
            {
                actOne.Machine.StateChanged -= HandleActStateChanged;
                subscribedToMachine = false;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (actressAlertRemainingSeconds > 0f)
            {
                actressAlertRemainingSeconds = Mathf.Max(0f, actressAlertRemainingSeconds - dt);
            }

            if (spotBlackoutRemainingSeconds > 0f)
            {
                spotBlackoutRemainingSeconds = Mathf.Max(0f, spotBlackoutRemainingSeconds - dt);
            }

            EvaluateClockAndSweepConsequences();
            UpdateFootlights();
            UpdateAudience();
            UpdateActresses();
            UpdateMaestrina();
            UpdateHerSpot();
            UpdateFrontSweepBeam();
        }

        public void OnPlayerReachedExit()
        {
            if (actOne != null)
            {
                actOne.CompleteAct();
            }

            if (!completionTriggered)
            {
                completionTriggered = true;
                completionStartTime = Time.time;
                WebQaRuntime.LogEvent("theatre_act1_complete");
            }

            actressAlertRemainingSeconds = 0f;
            spotBlackoutRemainingSeconds = 0f;
            LightUpHerSpotStrong();
            UpdateFrontSweepBeam();

            if (completionPanel != null)
            {
                completionPanel.SetActive(true);
            }
        }

        private void EvaluateClockAndSweepConsequences()
        {
            if (actOne == null || actOne.Clock == null || actOne.State != TheatreActOneState.Traversal)
            {
                return;
            }

            double musicTime = actOne.MusicTimeSeconds;

            if (TheatreActOneClockRules.HasTraversalTimedOut(actOne.State, actOne.Clock, musicTime))
            {
                TriggerTimeoutReturn();
                return;
            }

            if (player != null && TheatreActOneClockRules.IsPlayerSpotted(
                    actOne.State,
                    actOne.Clock,
                    musicTime,
                    player.transform.position.x,
                    player.IsGroundedOnStageFloor,
                    player.IsGroundedOnFurniture))
            {
                TriggerSpottedReturn();
            }
        }

        public void TriggerTimeoutReturn()
        {
            if (actOne != null && actOne.Clock != null)
            {
                spotBlackoutRemainingSeconds = (float)actOne.Clock.Grid.BeatPeriodSeconds;
                actOne.RestartFromMusicCheckpoint();
            }

            if (player != null)
            {
                player.TeleportToCheckpoint(musicCheckpointPosition);
            }

            WebQaRuntime.LogEvent("theatre_act1_timeout_reset", "checkpoint=ato1-musica");
        }

        public void TriggerSpottedReturn()
        {
            if (actOne != null && actOne.Clock != null)
            {
                actressAlertRemainingSeconds = (float)actOne.Clock.Grid.BarDurationSeconds;
                actOne.RestartFromMusicCheckpoint();
            }

            if (player != null)
            {
                player.TeleportToCheckpoint(musicCheckpointPosition);
            }

            WebQaRuntime.LogEvent("theatre_act1_spotted_reset", "checkpoint=ato1-musica");
        }

        private void SubscribeMachineIfAvailable()
        {
            if (actOne != null)
            {
                actOne.EnsureInitialized();
            }

            if (!subscribedToMachine && actOne != null && actOne.Machine != null)
            {
                actOne.Machine.StateChanged += HandleActStateChanged;
                subscribedToMachine = true;
            }
        }

        private void HandleActStateChanged(TheatreActOneState previous, TheatreActOneState current)
        {
            if (current == TheatreActOneState.MusicStarts)
            {
                maestrinaCueActive = true;
                maestrinaCueStartTime = Time.time;
            }
            else if (current == TheatreActOneState.ActComplete)
            {
                if (!completionTriggered)
                {
                    completionTriggered = true;
                    completionStartTime = Time.time;
                }

                LightUpHerSpotStrong();
            }
        }

        private void HideTitleCard()
        {
            if (titleCard != null)
            {
                titleCard.SetActive(false);
            }
        }

        private void CacheBaseTransforms()
        {
            if (footlightsRoot != null && (footlightBaseScales == null || footlightBaseScales.Length != footlightsRoot.childCount))
            {
                footlightBaseScales = new Vector3[footlightsRoot.childCount];
                for (int i = 0; i < footlightBaseScales.Length; i++)
                {
                    footlightBaseScales[i] = footlightsRoot.GetChild(i).localScale;
                }
            }

            if (audienceRoot != null && !hasAudienceBaseY)
            {
                audienceRootBaseY = audienceRoot.localPosition.y;
                hasAudienceBaseY = true;
            }

            if (maestrina != null && !hasMaestrinaBase)
            {
                maestrinaBaseY = maestrina.localPosition.y;
                float absX = Mathf.Abs(maestrina.localScale.x);
                maestrinaBaseScaleX = absX > 0.0001f ? absX : 1f;
                hasMaestrinaBase = true;
            }

            if (!hasActressVisualBases && (actressBlue != null || actressGreen != null))
            {
                if (actressBlue != null)
                {
                    SpriteRenderer sr = actressBlue.GetComponentInChildren<SpriteRenderer>();
                    actressBlueVisual = sr != null ? sr.transform : actressBlue;
                    float absX = Mathf.Abs(actressBlueVisual.localScale.x);
                    actressBlueBaseScaleX = absX > 0.0001f ? absX : 1f;
                }

                if (actressGreen != null)
                {
                    SpriteRenderer sr = actressGreen.GetComponentInChildren<SpriteRenderer>();
                    actressGreenVisual = sr != null ? sr.transform : actressGreen;
                    float absX = Mathf.Abs(actressGreenVisual.localScale.x);
                    actressGreenBaseScaleX = absX > 0.0001f ? absX : 1f;
                }

                hasActressVisualBases = true;
            }

            if (herSpotRing != null && !hasHerSpotRingBaseScale)
            {
                herSpotRingBaseScale = herSpotRing.transform.localScale;
                hasHerSpotRingBaseScale = true;
            }
        }

        private void UpdateFootlights()
        {
            if (actOne == null || footlightsRoot == null)
            {
                return;
            }

            CacheBaseTransforms();

            if (actOne.CurrentBeat >= 0 && actOne.CurrentPhaseInBeat >= 0.0)
            {
                float phase = Mathf.Clamp01((float)actOne.CurrentPhaseInBeat);
                float pulse = 1f + pulseScale * (1f - phase);

                for (int i = 0; i < footlightsRoot.childCount; i++)
                {
                    footlightsRoot.GetChild(i).localScale = footlightBaseScales[i] * pulse;
                }
            }
        }

        private void UpdateAudience()
        {
            if (audienceRoot == null)
            {
                return;
            }

            CacheBaseTransforms();

            bool complete = actOne != null && actOne.State == TheatreActOneState.ActComplete;
            if (complete && !completionTriggered)
            {
                completionTriggered = true;
                completionStartTime = Time.time;
            }

            float offsetY;
            if (completionTriggered)
            {
                float elapsed = Mathf.Max(0f, Time.time - completionStartTime);
                if (elapsed < CompletionRiseReturnDuration)
                {
                    float t = elapsed / CompletionRiseReturnDuration;
                    offsetY = Mathf.Sin(t * Mathf.PI) * CompletionAudienceRise;
                }
                else
                {
                    float postElapsed = elapsed - CompletionRiseReturnDuration;
                    offsetY = Mathf.Sin(postElapsed * IdleAudienceSwaySpeed) * IdleAudienceSwayAmplitude;
                }
            }
            else
            {
                offsetY = Mathf.Sin(Time.time * IdleAudienceSwaySpeed) * IdleAudienceSwayAmplitude;
            }

            Vector3 pos = audienceRoot.localPosition;
            pos.y = audienceRootBaseY + offsetY;
            audienceRoot.localPosition = pos;
        }

        private void UpdateActresses()
        {
            CacheBaseTransforms();

            if (actressAlertRemainingSeconds > 0f)
            {
                float targetX = player != null ? player.transform.position.x : musicCheckpointPosition.x;

                if (actressBlue != null)
                {
                    actressBlue.localRotation = Quaternion.identity;
                    if (actressBlueVisual != null)
                    {
                        Vector3 s = actressBlueVisual.localScale;
                        // actress_blue.png olha para a direita (+X) por padrao.
                        s.x = (targetX < actressBlue.position.x ? -1f : 1f) * actressBlueBaseScaleX;
                        actressBlueVisual.localScale = s;
                    }
                }

                if (actressGreen != null)
                {
                    actressGreen.localRotation = Quaternion.identity;
                    if (actressGreenVisual != null)
                    {
                        Vector3 s = actressGreenVisual.localScale;
                        // actress_green.png olha para a esquerda (-X) por padrao.
                        s.x = (targetX > actressGreen.position.x ? -1f : 1f) * actressGreenBaseScaleX;
                        actressGreenVisual.localScale = s;
                    }
                }

                return;
            }

            float angle = Mathf.Sin(Time.time * ActressSwaySpeed) * ActressSwayDegrees;
            if (actressBlue != null)
            {
                actressBlue.localRotation = Quaternion.Euler(0f, 0f, angle);
                if (actressBlueVisual != null)
                {
                    Vector3 s = actressBlueVisual.localScale;
                    s.x = actressBlueBaseScaleX;
                    actressBlueVisual.localScale = s;
                }
            }

            if (actressGreen != null)
            {
                actressGreen.localRotation = Quaternion.Euler(0f, 0f, -angle);
                if (actressGreenVisual != null)
                {
                    Vector3 s = actressGreenVisual.localScale;
                    s.x = actressGreenBaseScaleX;
                    actressGreenVisual.localScale = s;
                }
            }
        }

        private void UpdateMaestrina()
        {
            if (maestrina == null)
            {
                return;
            }

            CacheBaseTransforms();

            float dipOffset = 0f;
            if (maestrinaCueActive)
            {
                float totalDuration = MaestrinaSingleBeatDuration * MaestrinaBeatCount;
                float elapsed = Mathf.Max(0f, Time.time - maestrinaCueStartTime);
                if (elapsed < totalDuration)
                {
                    float cyclePhase = (elapsed % MaestrinaSingleBeatDuration) / MaestrinaSingleBeatDuration;
                    dipOffset = -MaestrinaBeatDipUnits * Mathf.Sin(cyclePhase * Mathf.PI);
                }
                else
                {
                    maestrinaCueActive = false;
                }
            }

            bool lookingBack = actOne != null
                && actOne.Clock != null
                && TheatreActOneClockRules.IsMaestrinaLookingBack(actOne.State, actOne.Clock, actOne.MusicTimeSeconds);

            Vector3 pos = maestrina.localPosition;
            pos.y = maestrinaBaseY + dipOffset;
            maestrina.localPosition = pos;

            Vector3 scale = maestrina.localScale;
            scale.x = lookingBack ? -maestrinaBaseScaleX : maestrinaBaseScaleX;
            maestrina.localScale = scale;

            maestrina.localRotation = lookingBack
                ? Quaternion.Euler(0f, 0f, MaestrinaLookBackTiltDegrees)
                : Quaternion.identity;
        }

        private void UpdateHerSpot()
        {
            if (herSpotRing == null && herSpotCone == null)
            {
                return;
            }

            CacheBaseTransforms();

            if (completionTriggered || (actOne != null && actOne.State == TheatreActOneState.ActComplete))
            {
                LightUpHerSpotStrong();
                return;
            }

            if (spotBlackoutRemainingSeconds > 0f)
            {
                if (herSpotCone != null)
                {
                    herSpotCone.color = new Color(1f, 0.95f, 0.76f, 0f);
                }

                if (herSpotRing != null)
                {
                    herSpotRing.color = new Color(1f, 0.96f, 0.78f, 0f);
                }

                return;
            }

            float beatPulse = 0.5f;
            if (actOne != null && actOne.CurrentBeat >= 0)
            {
                beatPulse = 1f - Mathf.Clamp01((float)actOne.CurrentPhaseInBeat);
            }

            if (herSpotCone != null)
            {
                float coneAlpha = Mathf.Lerp(0.45f, 0.88f, beatPulse);
                herSpotCone.color = new Color(1f, 0.95f, 0.76f, coneAlpha);
            }

            if (herSpotRing != null)
            {
                float ringAlpha = Mathf.Lerp(0.64f, 0.98f, beatPulse);
                herSpotRing.color = new Color(1f, 0.96f, 0.78f, ringAlpha);
                float scaleFactor = Mathf.Lerp(1.0f, 1.09f, beatPulse);
                herSpotRing.transform.localScale = herSpotRingBaseScale * scaleFactor;
            }
        }

        private void UpdateFrontSweepBeam()
        {
            if (actOne == null || actOne.Clock == null)
            {
                return;
            }

            TheatreSweepSnapshot sweep = TheatreActOneClockRules.EvaluateSweep(
                actOne.State,
                actOne.Clock,
                actOne.MusicTimeSeconds);
            ApplyFrontSweepVisual(sweep);
        }

        private void ApplyFrontSweepVisual(TheatreSweepSnapshot sweep)
        {
            float coneAlpha = 0f;
            float poolAlpha = 0f;

            if (sweep.Phase == TheatreSweepPhase.Warning)
            {
                float flicker = 0.5f + 0.5f * Mathf.Sin((float)sweep.PhaseProgress * Mathf.PI * 6f);
                coneAlpha = Mathf.Lerp(0.22f, 0.48f, flicker);
                poolAlpha = Mathf.Lerp(0.28f, 0.58f, flicker);
            }
            else if (sweep.Phase == TheatreSweepPhase.Sweeping)
            {
                coneAlpha = 0.86f;
                poolAlpha = 0.94f;
            }

            if (frontSweepCone != null)
            {
                Vector3 p = frontSweepCone.transform.position;
                p.x = sweep.CenterX;
                frontSweepCone.transform.position = p;
                frontSweepCone.color = new Color(1f, 0.89f, 0.58f, coneAlpha);
            }

            if (frontSweepPool != null)
            {
                Vector3 p = frontSweepPool.transform.position;
                p.x = sweep.CenterX;
                frontSweepPool.transform.position = p;
                frontSweepPool.color = new Color(1f, 0.91f, 0.62f, poolAlpha);
            }
        }

        private void LightUpHerSpotStrong()
        {
            CacheBaseTransforms();

            if (herSpotCone != null)
            {
                herSpotCone.color = new Color(1f, 0.98f, 0.85f, 1f);
            }

            if (herSpotRing != null)
            {
                herSpotRing.color = new Color(1f, 0.99f, 0.88f, 1f);
                herSpotRing.transform.localScale = herSpotRingBaseScale * 1.12f;
            }
        }
    }
}
