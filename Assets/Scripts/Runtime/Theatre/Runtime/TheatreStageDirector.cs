using UnityEngine;
using YunaLegend.Qa.Runtime;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Connects landing events, the pure act machine and scene presentation.</summary>
    public sealed class TheatreStageDirector : MonoBehaviour
    {
        [SerializeField] private TheatreActOneController actOne;
        [SerializeField] private TheatrePlayerController player;
        [SerializeField] private Transform audienceRoot;
        [SerializeField] private Transform actressBlue;
        [SerializeField] private Transform actressGreen;
        [SerializeField] private Transform maestrina;
        [SerializeField] private Transform footlightsRoot;
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private GameObject titleCard;
        [SerializeField] private SpriteRenderer herSpotCone;
        [SerializeField] private SpriteRenderer herSpotRing;
        [SerializeField] private SpriteRenderer frontSweepCone;
        [SerializeField] private SpriteRenderer frontSweepPool;
        [SerializeField] private Vector3 musicCheckpointPosition;
        [SerializeField] private TheatreFacepalmView[] reactions;
        [SerializeField] private AudioSource plof;
        [SerializeField] private AudioSource vaia;
        private bool complete;

        public TheatreActOneController ActOne => actOne;
        public TheatrePlayerController Player => player;
        public Transform AudienceRoot => audienceRoot;
        public Transform ActressBlue => actressBlue;
        public Transform ActressGreen => actressGreen;
        public Transform Maestrina => maestrina;
        public SpriteRenderer HerSpotCone => herSpotCone;
        public SpriteRenderer HerSpotRing => herSpotRing;
        public SpriteRenderer FrontSweepCone => frontSweepCone;
        public SpriteRenderer FrontSweepPool => frontSweepPool;
        public float ActressAlertRemainingSeconds => actOne.State == TheatreActOneState.Disturbance ? 1.4f : 0f;
        public float SpotBlackoutRemainingSeconds => 0f;

        private void Start()
        {
            player.Landed += OnLanding;
            player.TeleportToCheckpoint(musicCheckpointPosition);
            actOne.StartMusic();
            actOne.BeginTraversal();
            if (frontSweepCone != null)
            {
                frontSweepCone.gameObject.SetActive(false);
            }
            if (frontSweepPool != null)
            {
                frontSweepPool.gameObject.SetActive(false);
            }
            if (titleCard != null)
            {
                Invoke(nameof(HideTitle), 3.5f);
            }
            WebQaRuntime.LogEvent("theatre_act1_started", "version=3;landing_window_ms=150");
        }

        private void OnDestroy()
        {
            if (player != null)
            {
                player.Landed -= OnLanding;
            }
        }

        private void Update()
        {
            if (actOne.State != TheatreActOneState.Disturbance)
            {
                return;
            }
            if (actOne.AdvanceDisturbance(Time.deltaTime))
            {
                player.TeleportToCheckpoint(musicCheckpointPosition);
                WebQaRuntime.LogEvent("theatre_act1_checkpoint", "checkpoint=ato1-musica;music_restart=1");
            }
        }

        public void OnLanding(bool stageFloor)
        {
            double landingTime = actOne.MusicTimeSeconds;
            double offsetMs = actOne.Clock.SignedOffsetFromNearestBeat(landingTime) * 1000.0;
            TheatreLandingResult result = actOne.ReportLanding(stageFloor);
            if (result == TheatreLandingResult.Ignored)
            {
                return;
            }
            WebQaRuntime.LogEvent("theatre_act1_landing", "result=" + result + ";time=" + landingTime.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                + ";offset_ms=" + offsetMs.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)
                + ";x=" + player.transform.position.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            if (result == TheatreLandingResult.OnBeat)
            {
                return;
            }
            if (plof != null && plof.clip != null)
            {
                plof.Play();
            }
            if (vaia != null && vaia.clip != null)
            {
                vaia.PlayDelayed(0.12f);
            }
            foreach (TheatreFacepalmView reaction in reactions)
            {
                reaction.Play();
            }
            WebQaRuntime.LogEvent("theatre_act1_disturbance", "reason=" + result);
        }

        // Compatibility for scene tools from v2; no clock or sweep invokes these.
        public void TriggerTimeoutReturn()
        {
        }
        public void TriggerSpottedReturn()
        {
        }

        public void OnPlayerReachedExit()
        {
            if (complete || !player.IsGroundedOnFurniture || !actOne.CompleteAct())
            {
                return;
            }
            complete = true;
            if (completionPanel != null)
            {
                completionPanel.SetActive(true);
            }
            WebQaRuntime.LogEvent("theatre_act1_complete", "version=3");
        }

        private void HideTitle()
        {
            if (titleCard != null)
            {
                titleCard.SetActive(false);
            }
        }
    }
}
