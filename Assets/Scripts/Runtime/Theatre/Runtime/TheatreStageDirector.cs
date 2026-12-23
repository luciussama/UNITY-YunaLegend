using UnityEngine;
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

        private const float HerSpotRingPulseMin = 1.0f;
        private const float HerSpotRingPulseMax = 1.06f;
        private const float HerSpotRingPulseSpeed = 2.2f;

        [SerializeField] private TheatreActOneController actOne;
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

        private Vector3[] footlightBaseScales;
        private float audienceRootBaseY;
        private bool hasAudienceBaseY;
        private float maestrinaBaseY;
        private bool hasMaestrinaBaseY;
        private Vector3 herSpotRingBaseScale = Vector3.one;
        private bool hasHerSpotRingBaseScale;

        private bool subscribedToMachine;
        private bool maestrinaCueActive;
        private float maestrinaCueStartTime;
        private bool completionTriggered;
        private float completionStartTime;

        public TheatreActOneController ActOne
        {
            get { return actOne; }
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

        private void Awake()
        {
            CacheBaseTransforms();
        }

        private void Start()
        {
            CacheBaseTransforms();
            SubscribeMachineIfAvailable();

            if (actOne != null)
            {
                actOne.StartMusic();
                actOne.BeginTraversal();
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
            UpdateFootlights();
            UpdateAudience();
            UpdateActresses();
            UpdateMaestrina();
            UpdateHerSpot();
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
            }

            LightUpHerSpotStrong();

            if (completionPanel != null)
            {
                completionPanel.SetActive(true);
            }
        }

        private void SubscribeMachineIfAvailable()
        {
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

            if (maestrina != null && !hasMaestrinaBaseY)
            {
                maestrinaBaseY = maestrina.localPosition.y;
                hasMaestrinaBaseY = true;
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
            float angle = Mathf.Sin(Time.time * ActressSwaySpeed) * ActressSwayDegrees;
            if (actressBlue != null)
            {
                actressBlue.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (actressGreen != null)
            {
                actressGreen.localRotation = Quaternion.Euler(0f, 0f, -angle);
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

            Vector3 pos = maestrina.localPosition;
            pos.y = maestrinaBaseY + dipOffset;
            maestrina.localPosition = pos;
        }

        private void UpdateHerSpot()
        {
            if (herSpotRing == null)
            {
                return;
            }

            CacheBaseTransforms();

            if (completionTriggered || (actOne != null && actOne.State == TheatreActOneState.ActComplete))
            {
                LightUpHerSpotStrong();
                return;
            }

            float t = 0.5f + 0.5f * Mathf.Sin(Time.time * HerSpotRingPulseSpeed);
            float scaleFactor = Mathf.Lerp(HerSpotRingPulseMin, HerSpotRingPulseMax, t);
            herSpotRing.transform.localScale = herSpotRingBaseScale * scaleFactor;
        }

        private void LightUpHerSpotStrong()
        {
            CacheBaseTransforms();

            if (herSpotCone != null)
            {
                herSpotCone.color = new Color(1f, 0.98f, 0.85f, 0.96f);
            }

            if (herSpotRing != null)
            {
                herSpotRing.color = new Color(1f, 0.99f, 0.88f, 1f);
                herSpotRing.transform.localScale = herSpotRingBaseScale * 1.10f;
            }
        }
    }
}
