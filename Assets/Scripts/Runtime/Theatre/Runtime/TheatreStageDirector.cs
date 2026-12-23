using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreStageDirector : MonoBehaviour
    {
        private const float TitleCardDurationSeconds = 3.5f;

        [SerializeField] private TheatreActOneController actOne;
        [SerializeField] private Transform audienceRoot;
        [SerializeField] private Transform footlightsRoot;
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private GameObject titleCard;
        [SerializeField] private float pulseScale = 0.35f;

        private Vector3[] footlightBaseScales;
        private float[] audienceBaseY;

        public TheatreActOneController ActOne
        {
            get { return actOne; }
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

            if (audienceRoot != null && (audienceBaseY == null || audienceBaseY.Length != audienceRoot.childCount))
            {
                audienceBaseY = new float[audienceRoot.childCount];
                for (int i = 0; i < audienceBaseY.Length; i++)
                {
                    audienceBaseY[i] = audienceRoot.GetChild(i).localPosition.y;
                }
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
            float amplitude = complete ? 0.18f : 0.05f;
            float speed = complete ? 6f : 2f;

            for (int i = 0; i < audienceRoot.childCount; i++)
            {
                Transform child = audienceRoot.GetChild(i);
                Vector3 pos = child.localPosition;
                pos.y = audienceBaseY[i] + Mathf.Sin(Time.time * speed + i) * amplitude;
                child.localPosition = pos;
            }
        }
    }
}
