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

        [SerializeField] private TheatreActOneController actOne;
        [SerializeField] private Transform audienceRoot;
        [SerializeField] private Transform footlightsRoot;
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private GameObject titleCard;
        [SerializeField] private float pulseScale = 0.35f;

        private Vector3[] footlightBaseScales;
        private float audienceRootBaseY;
        private bool hasAudienceBaseY;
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

        private void Awake()
        {
            CacheBaseTransforms();
        }

        private void Start()
        {
            CacheBaseTransforms();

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

        private void Update()
        {
            UpdateFootlights();
            UpdateAudience();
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

            if (completionPanel != null)
            {
                completionPanel.SetActive(true);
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
    }
}
