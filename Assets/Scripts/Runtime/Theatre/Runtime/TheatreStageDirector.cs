using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Presentation;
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
        [SerializeField] private TheatreDrumView[] drums = new TheatreDrumView[0];
        [SerializeField] private AudioSource plof;
        [SerializeField] private AudioSource vaia;
        public const float StageFallX = -0.7f;
        public const float StageFallY = 2.6f;
        public const float StageMinX = -12f;
        public const float StageMaxX = 12f;
        private const float FadeOutSeconds = 0.15f;
        private const float FadeInSeconds = 0.2f;
        private bool handledFall;
        private float fallFadeAge = -1f;
        private bool fallTransferred;
        private Image fallFade;
        private bool complete;
        private bool reportedWaiting;
        private TheatreOpeningDialogueView dialogueView;
        private int presentedDialogueIndex = -1;
        private float qaDialogueAge;
        private Text murmurLabel;
        private AudioSource murmurSource;

        public event System.Action ActOneCompleted;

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
            player.JumpInput += OnJumpInput;
            player.TeleportToCheckpoint(musicCheckpointPosition);
            // v4.2: a música começa assim que ela aparece no topo — abertura
            // e diálogo já acontecem com a faixa tocando.
            actOne.BeginMusicAtAppearance();
            Camera sceneCamera = Camera.main;
            if (sceneCamera != null)
            {
                var cameraPresenter = sceneCamera.GetComponent<TheatreMobileCamera>();
                if (cameraPresenter != null)
                {
                    cameraPresenter.BindState(() => actOne.State, () => actOne.Machine.PhaseAge,
                        () => actOne.MusicTimeSeconds, () => actOne.MusicPlaying);
                }
            }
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
            bool hasTouch = TouchControlVisibility.HasTouch;
            int windowMs = (int)System.Math.Round(TheatreRhythmRules.LandingWindowFor(hasTouch) * 1000.0);
            WebQaRuntime.LogEvent("theatre_act1_started",
                "version=4.17;has_touch=" + (hasTouch ? "true" : "false") + ";input_window_ms=" + windowMs);
        }

        private void OnDestroy()
        {
            if (player != null)
            {
                player.Landed -= OnLanding;
                player.JumpInput -= OnJumpInput;
            }
        }

        private void Update()
        {
            if (actOne.State != TheatreActOneState.Traversal)
            {
                reportedWaiting = false;
            }
            if (actOne.State != TheatreActOneState.Falling)
            {
                handledFall = false;
            }
            switch (actOne.State)
            {
                case TheatreActOneState.Entering:
                case TheatreActOneState.Approach:
                    actOne.AdvanceOpening(Time.deltaTime);
                    break;
                case TheatreActOneState.Dialogue:
                    UpdateDialogue();
                    break;
                case TheatreActOneState.MusicStarts:
                    HideDialogue();
                    actOne.StartMusicPlayback();
                    break;
                case TheatreActOneState.Traversal:
                    if (actOne.Machine.IsWaiting && !reportedWaiting)
                    {
                        reportedWaiting = true;
                        WebQaRuntime.LogEvent("theatre_act1_waiting", "autowalk=false;x=" + player.transform.position.x.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
                    }
                    if (!actOne.Machine.IsWaiting)
                    {
                        reportedWaiting = false;
                    }
                    if (actOne.TryAutoLaunch())
                    {
                        player.ExecuteRhythmJump();
                        WebQaRuntime.LogEvent("theatre_act1_auto_launch", "destination=" + actOne.Machine.JumpCount);
                    }
                    actOne.AdvanceTraversalClock();
                    break;
                case TheatreActOneState.ActComplete:
                    if (player.CurtainLandingReady)
                    {
                        OnPlayerReachedExit();
                    }
                    break;
                case TheatreActOneState.Falling:
                    UpdateFalling();
                    break;
                case TheatreActOneState.Disturbance:
                    if (actOne.AdvanceDisturbance(Time.deltaTime))
                    {
                        HideMurmur();
                        // v4.2: respawn no último checkpoint alcançado
                        // (início, apoios18/36/54 ou topo da cortina).
                        int respawnIndex = actOne.Machine.RespawnJumpIndex;
                        Vector3 respawnPosition = musicCheckpointPosition;
                        if (respawnIndex > 0)
                        {
                            float footOffset = musicCheckpointPosition.y - TheatreRhythmRoute.Top(0);
                            respawnPosition = new Vector3(
                                TheatreCurtainSlide.IsEntry(respawnIndex) ? TheatreCurtainSlide.EntryX : TheatreRhythmRoute.X(respawnIndex),
                                (TheatreCurtainSlide.IsEntry(respawnIndex) ? TheatreCurtainSlide.EntryY : TheatreRhythmRoute.Top(respawnIndex)) + footOffset,
                                musicCheckpointPosition.z);
                        }
                        player.TeleportToCheckpoint(respawnPosition);
                        WebQaRuntime.LogEvent("theatre_act1_checkpoint", "checkpoint=" + TheatreRhythmRoute.CheckpointId(respawnIndex) + ";music_restart=" + actOne.CheckpointResetCount);
                    }
                    break;
            }
            UpdateFallFade();
        }

        private void UpdateFalling()
        {
            if (player.transform.position.y < -4f)
            {
                TransferFallToStage();
                return;
            }
            if (handledFall)
            {
                return;
            }
            handledFall = true;
            float x = player.transform.position.x;
            if (x >= StageMinX && x <= StageMaxX)
            {
                return;
            }
            EnsureFallFade();
            fallFadeAge = 0f;
            fallTransferred = false;
        }

        private void TransferFallToStage()
        {
            player.TeleportToStageFall(new Vector3(StageFallX, StageFallY, musicCheckpointPosition.z));
            fallTransferred = true;
            WebQaRuntime.LogEvent("theatre_act1_stage_fall", "x=" + StageFallX + ";y=" + StageFallY);
        }

        private void UpdateFallFade()
        {
            if (fallFadeAge < 0f)
            {
                return;
            }
            fallFadeAge += Time.deltaTime;
            if (!fallTransferred && fallFadeAge >= FadeOutSeconds)
            {
                TransferFallToStage();
            }
            float alpha = fallFadeAge < FadeOutSeconds
                ? fallFadeAge / FadeOutSeconds
                : 1f - (fallFadeAge - FadeOutSeconds) / FadeInSeconds;
            if (fallFade != null)
            {
                fallFade.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
            }
            if (fallFadeAge >= FadeOutSeconds + FadeInSeconds)
            {
                fallFadeAge = -1f;
            }
        }

        private void EnsureFallFade()
        {
            if (fallFade != null)
            {
                return;
            }
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }
            var go = new GameObject("StageFallFade", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            fallFade = go.GetComponent<Image>();
            fallFade.color = Color.clear;
            fallFade.raycastTarget = false;
        }

        private void UpdateDialogue()
        {
            EnsureDialogueView();
            int index = actOne.DialogueIndex;
            if (dialogueView != null && presentedDialogueIndex != index && index < TheatreOpeningDialogue.Count)
            {
                dialogueView.Present(TheatreOpeningDialogue.Text(index), TheatreOpeningDialogue.Voice(index));
                presentedDialogueIndex = index;
                qaDialogueAge = 0f;
                WebQaRuntime.LogEvent("theatre_act1_dialogue", "line=" + index);
            }

            bool qaAdvance = false;
            if (WebQaRuntime.Current.AutoPlay)
            {
                qaDialogueAge += Time.deltaTime;
                qaAdvance = qaDialogueAge >= 0.7f;
            }

            if (NarrativeCommandInput.Advance(TheatreOpeningDialogueView.Context, qaAdvance))
            {
                qaDialogueAge = 0f;
                actOne.AdvanceDialogueLine();
            }
        }

        private void EnsureDialogueView()
        {
            if (dialogueView != null)
            {
                return;
            }
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }
            var host = new GameObject("TheatreOpeningDialogueView");
            host.transform.SetParent(canvas.transform, false);
            dialogueView = host.AddComponent<TheatreOpeningDialogueView>();
            dialogueView.Bind(canvas.transform);
        }

        private void HideDialogue()
        {
            if (dialogueView != null)
            {
                dialogueView.Hide();
            }
            presentedDialogueIndex = -1;
        }

        private void OnJumpInput()
        {
            if (actOne.State != TheatreActOneState.Traversal)
            {
                return;
            }
            bool wasWaiting = actOne.Machine.IsWaiting;
            double pressTime = actOne.MusicTimeSeconds;
            bool hasTouch = TouchControlVisibility.HasTouch;
            int windowMs = (int)System.Math.Round(TheatreRhythmRules.LandingWindowFor(hasTouch) * 1000.0);
            TheatreLandingResult result = actOne.ReportJumpInput(hasTouch);
            double offsetMs = actOne.Clock != null
                ? actOne.Clock.SignedOffsetFromNearestBeat(pressTime) * 1000.0
                : 0.0;
            WebQaRuntime.LogEvent("theatre_act1_press", "result=" + result
                + ";time=" + pressTime.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                + ";offset_ms=" + offsetMs.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)
                + ";window_ms=" + windowMs
                + ";x=" + player.transform.position.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            if (result == TheatreLandingResult.OnBeat)
            {
                player.ExecuteRhythmJump();
                if (wasWaiting && actOne.Machine.JumpCount == actOne.Machine.RespawnJumpIndex + 1)
                {
                    WebQaRuntime.LogEvent("theatre_act1_traversal_started", "first_beat=" + actOne.Machine.FirstInputBeatIndex
                        + ";waited_seconds=" + pressTime.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
                }
            }
        }

        public void OnLanding(bool stageFloor)
        {
            double landingTime = actOne.MusicTimeSeconds;
            double offsetMs = actOne.Clock.SignedOffsetFromNearestBeat(landingTime) * 1000.0;
            TheatreLandingResult result = actOne.ReportLanding(stageFloor);
            if (result == TheatreLandingResult.Ignored)
            {
                if (!stageFloor && TheatreRhythmRoute.IsDrum(actOne.Machine.JumpCount))
                {
                    foreach (TheatreDrumView drum in drums)
                    {
                        if (drum != null && drum.SupportIndex == actOne.Machine.JumpCount)
                        {
                            drum.Bonk();
                        }
                    }
                }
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
            ShowMurmur();
            WebQaRuntime.LogEvent("theatre_act1_disturbance", "reason=" + result);
        }

        private void ShowMurmur()
        {
            EnsureMurmur();
            if (murmurLabel != null)
            {
                murmurLabel.transform.parent.gameObject.SetActive(true);
                murmurLabel.gameObject.SetActive(true);
            }
            if (murmurSource != null && murmurSource.clip != null && !murmurSource.isPlaying)
            {
                murmurSource.Play();
            }
        }

        private void HideMurmur()
        {
            if (murmurLabel != null)
            {
                murmurLabel.transform.parent.gameObject.SetActive(false);
                murmurLabel.gameObject.SetActive(false);
            }
        }

        private void EnsureMurmur()
        {
            if (murmurLabel != null)
            {
                return;
            }
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }
            var card = new GameObject("BurburinhoDialogue", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(canvas.transform, false);
            var go = new GameObject("BurburinhoAiNao", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(card.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.78f);
            rect.anchorMax = new Vector2(0.5f, 0.78f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(900f, 90f);
            murmurLabel = go.GetComponent<Text>();
            murmurLabel.text = "ai, não!!!";
            murmurLabel.font = HudTheme.DefaultFont;
            murmurLabel.fontSize = 44;
            murmurLabel.alignment = TextAnchor.MiddleCenter;
            murmurLabel.color = new Color(1f, 0.95f, 0.85f);
            murmurLabel.raycastTarget = false;
            DialoguePanelView.Bind(card.GetComponent<RectTransform>(), null, murmurLabel);
            go.SetActive(false);
            card.SetActive(false);

            murmurSource = gameObject.AddComponent<AudioSource>();
            murmurSource.clip = CreateMurmurPlaceholderClip();
            murmurSource.playOnAwake = false;
        }

        private static AudioClip CreateMurmurPlaceholderClip()
        {
            // Placeholder named per spec section 4: a soft crowd-murmur swell
            // synthesized from filtered noise until the final audio pass.
            const int sampleRate = 22050;
            const float seconds = 1.6f;
            int count = (int)(sampleRate * seconds);
            var samples = new float[count];
            float filtered = 0f;
            uint seed = 22222u;
            for (int i = 0; i < count; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 9) & 0xFFFF) / 32768f - 1f;
                filtered += 0.08f * (white - filtered);
                float t = i / (float)count;
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
                float bumps = 0.75f + 0.25f * Mathf.Sin(t * 22f) * Mathf.Sin(t * 7f + 1.3f);
                samples[i] = filtered * 2.4f * envelope * bumps;
            }
            var clip = AudioClip.Create("burburinho-placeholder", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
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
            if (complete || (!player.IsGroundedOnFurniture && !player.IsGroundedOnStageFloor)
                || (actOne.State != TheatreActOneState.ActComplete && !actOne.CompleteAct()))
            {
                return;
            }
            complete = true;
            HideMurmur();
            if (completionPanel != null && ActOneCompleted == null)
            {
                completionPanel.SetActive(true);
            }
            WebQaRuntime.LogEvent("theatre_act1_complete", "version=4.17;checkpoint=ato1-fim");
            ActOneCompleted?.Invoke();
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
