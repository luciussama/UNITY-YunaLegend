using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YunaLegend.City.Core;
using YunaLegend.FlowerHouse.Core;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Composition Root for the playable 2D illustrated "A Casa de Flores" herding stage
    /// (integrated directly at the 2nd door of City_Gameplay).
    /// Preserves Casa 2's warm nocturnal music and opening dialogue, displays Nanda's speech bubble
    /// on Call, and returns seamlessly to City_Gameplay toward the theater upon reaching the exit.
    /// </summary>
    public sealed class HerdingPhaseManager : MonoBehaviour
    {
        [SerializeField] private string nextStageSceneName = "City_Gameplay";

        // Folga além do raio do corpo da fada ao encolher o retângulo
        // visível da câmera: ela desliza pela borda do enquadramento sem
        // encostar o sprite na extremidade da tela.
        private const float FairyFrameMargin = 0.25f;

        // Coreografia de saída (refinamento 2026-12-20): a câmera abre por
        // 2 s centrando o jardim antes da caminhada pela porta.
        private const float ExitZoomDurationSeconds = 2.0f;
        private const float ExitZoomOrthoFactor = 1.35f;

        // Comentários poéticos da Yuna ao pular de flor em flor
        // (GirlCommented): barks curtos, rotativos, sem bloquear o jogo.
        private static readonly string[] GirlPoeticComments =
        {
            "Essa guarda o cheiro da chuva…",
            "Olha, essa sorriu para mim…",
            "Essa é mais linda ainda…",
            "Shh… ela está sonhando.",
            "Essa cheira a manhã de domingo…",
            "Você viu? Ela piscou para mim…",
            "Essa tem o coração amarelinho…",
            "Quero morar num jardim assim…",
            "Essa canta baixinho, ouviu?",
            "Cada uma é um segredo…"
        };

        private FlowerHouseSimulation _simulation;
        private FlowerHouseQaPilot _qaPilot;
        private FlowerHouseNavMeshBuilder _navMeshBuilder;
        private FlowerHouseSpriteLibrary _sprites;
        private FairyController _fairyController;
        private GirlAIController _girlController;
        private InsectPresenter _insectPresenter;
        private FlowerHouseAmbientLife _ambientLife;
        private FlowerHouseHudController _hudController;
        private FlowerHouseExitDoorView _exitDoorView;

        // Spike QA "grama se abrindo" (protótipo para julgamento de
        // Sérgio, 2026-12-21): materiais de distorção ótica dos dois
        // painéis, só criados no modo QA opt-in. Fora do QA os
        // painéis usam o material padrão de sprite, sem uniforme
        // algum — o caminho do jogador não muda.
        private Material _housePanelPartMaterial;
        private Material _gardenPanelPartMaterial;
        private bool _panelPartPrototypeActive;
        private const float PanelPartRadiusMeters = 0.85f;
        private const float PanelPartMaxStrengthMeters = 0.22f;

        private CityFlowerHouseCinematic _openingDialogue;
        private AudioSource _musicSource;
        private AudioSource _ambienceSource;
        private AudioSource _admireSfxSource;
        private AudioClip _admireFlowerClip;
        private AudioClip _fleeScreamClip;
        private readonly List<FlowerPOI> _pois = new List<FlowerPOI>();
        private Camera _mainCamera;
        private bool _exitSequenceActive;
        private float _exitSequenceTimer;
        private Vector3 _exitStartGirlPos;
        private Vector3 _exitCamStartPos;
        private Vector3 _exitCamTargetPos;
        private float _exitCamStartOrtho;
        private float _exitCamTargetOrtho;
        private ParticleSystem _exitPetals;
        private int _nextGirlCommentIndex;

        // Instrumentação QA do piso de progresso runtime (regressão
        // da ilha, 2026-12-20): a cada 5 s de jogo e no fim da fase,
        // emite [QA_EVENT] flowerhouse_regression com a regressão
        // máxima observada — a prova de que a Yuna não volta para
        // trás no caminho NavMesh. LogEvent é no-op sem o modo QA.
        private float _qaRegressionTimer;
        private const float QaRegressionIntervalSeconds = 5f;

        // Falas da fuga dos insetinhos (pedido de Sérgio): o grito "Ahhh!"
        // sai em TODA fuga, por 1,6 s; 0,8 s depois a Nanda acalma
        // ("Calma, Yuna, é só um bichinho.", 2,5 s). As falas engraçadas
        // rotativas continuam ocasionais (cooldown de 20 s): quando o
        // cooldown permite, uma delas entra ao fim do grito, substituindo
        // o "Ahhh!" no balão da Yuna.
        private const string FleeScreamLine = "Ahhh!";
        private const string FleeCalmLine = "Calma, Yuna, é só um bichinho.";
        private const float FleeScreamDurationSeconds = 1.6f;
        private const float FleeCalmDelaySeconds = 0.8f;
        private const float FleeCalmDurationSeconds = 2.5f;

        private static readonly string[] GirlFleeComments =
        {
            "Ai, ai, ai!",
            "Socorro, abelhinhas!",
            "Elas querem o meu perfume!",
            "Corre, corre, corre!"
        };

        private const float FleeBubbleCooldownSeconds = 20f;
        private int _nextFleeCommentIndex;
        private float _nextFleeBubbleTime;
        private float _fleeScreamEndsAt = -1f;
        private float _fleeCalmBubbleAt = -1f;
        private float _fleeFunnyBubbleAt = -1f;
        private string _pendingFleeFunnyLine;
        private bool _sceneLoadStarted;
        private float _musicStallTimer;
        private float _nextVolumeSyncTime;
        private bool _musicInitialSeekApplied;
        private bool _musicUsesCityFallback;
        private bool _wasAdmiringFlower;
        private bool _qaMusicLogged;

        public FlowerHouseSimulation Simulation => _simulation;

        private void Awake()
        {
            // Toggle global da tela de titulo (auditoria 2026-12-20, item 10).
            bool easyMode = PlayerPrefs.GetInt("YunaLegend.EasyMode", 0) == 1;
            _simulation = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault(), easyMode);
            _qaPilot = new FlowerHouseQaPilot();
            _sprites = new FlowerHouseSpriteLibrary();

            _openingDialogue = new CityFlowerHouseCinematic();
            _openingDialogue.Begin();

            _navMeshBuilder = new FlowerHouseNavMeshBuilder();
            _navMeshBuilder.Build(_simulation.Layout);

            Build2DConservatoryScenery(_simulation.Layout);
            EnsureCozyToyRoomCameraAndParticles();
            StartCasa2NocturnalMusic();

            var fairyGo = new GameObject("NandaFairyPlayer");
            fairyGo.transform.SetParent(transform, false);
            _fairyController = fairyGo.AddComponent<FairyController>();
            _fairyController.Initialize(_sprites);

            var girlGo = new GameObject("YunaAutonomousGirl");
            girlGo.transform.SetParent(transform, false);
            _girlController = girlGo.AddComponent<GirlAIController>();
            _girlController.Initialize(_simulation, _sprites);

            var insectGo = new GameObject("ComicBeeInsect");
            insectGo.transform.SetParent(transform, false);
            _insectPresenter = insectGo.AddComponent<InsectPresenter>();
            _insectPresenter.Initialize(_sprites);

            var ambientGo = new GameObject("ConservatoryAmbientLife");
            ambientGo.transform.SetParent(transform, false);
            _ambientLife = ambientGo.AddComponent<FlowerHouseAmbientLife>();
            _ambientLife.Initialize(_simulation.Layout, _sprites);

            _hudController = new FlowerHouseHudController(transform);
            if (!_openingDialogue.IsComplete)
            {
                _hudController.ShowOpeningLine(_openingDialogue.CurrentLine);
            }

            _simulation.FairyCalled += (_, __) =>
            {
                _fairyController.PlayCallFeedback();
                // O balão do chamado manda: cancela o "Calma, Yuna..."
                // agendado para ele não sobrescrever o chamado que encerrou
                // a perseguição.
                _fleeCalmBubbleAt = -1f;
                _hudController.ShowFairyCallBubble();
            };
            _simulation.GirlStateChanged += state =>
                WebQaRuntime.LogEvent("flowerhouse_girl_state", state.ToString());
            _simulation.GirlCommented += _ =>
            {
                // O comentário poético substitui o balão da Yuna: cancela o
                // fim agendado do grito/fala engraçada para não escondê-lo.
                _fleeScreamEndsAt = -1f;
                _fleeFunnyBubbleAt = -1f;
                _pendingFleeFunnyLine = null;
                string line = GirlPoeticComments[_nextGirlCommentIndex % GirlPoeticComments.Length];
                _nextGirlCommentIndex++;
                _hudController.ShowGirlCommentBubble(line);
            };
            _simulation.FlowerAwakened += (_, awakenedCount) =>
            {
                _hudController.SetAwakenedFlowers(awakenedCount, _simulation.TotalFlowerCount);
                if (_admireSfxSource != null && _admireFlowerClip != null)
                {
                    _admireSfxSource.pitch = 1.18f;
                    _admireSfxSource.PlayOneShot(_admireFlowerClip, 0.34f);
                }

                WebQaRuntime.LogEvent("flowerhouse_flower_awakened", $"n={awakenedCount}");
            };
            _simulation.ExitBlocked += (awakenedCount, required) =>
            {
                _hudController.ShowFairyBubble(FlowerHouseHudController.ExitBlockedLine, 2.5f);
                WebQaRuntime.LogEvent("flowerhouse_exit_blocked", $"n={awakenedCount}/{required}");
            };
            _simulation.InsectsReleased += poiIndex =>
            {
                _insectPresenter.PlayReleasePop();
                WebQaRuntime.LogEvent("flowerhouse_insects_released", $"poi={poiIndex}");
            };
            _simulation.GirlFleeing += (fromPoi, toPoi) =>
            {
                float now = _simulation.ElapsedSeconds;

                // Grito em toda fuga, com gritinho procedural junto.
                _hudController.ShowGirlCommentBubble(FleeScreamLine);
                _fleeScreamEndsAt = now + FleeScreamDurationSeconds;
                _fleeCalmBubbleAt = now + FleeCalmDelaySeconds;
                if (_admireSfxSource != null && _fleeScreamClip != null)
                {
                    _admireSfxSource.pitch = Random.Range(0.97f, 1.04f);
                    _admireSfxSource.PlayOneShot(_fleeScreamClip, 0.50f);
                }

                // Fala engraçada ocasional: entra ao fim do grito.
                _pendingFleeFunnyLine = null;
                _fleeFunnyBubbleAt = -1f;
                if (now >= _nextFleeBubbleTime)
                {
                    _nextFleeBubbleTime = now + FleeBubbleCooldownSeconds;
                    _pendingFleeFunnyLine = GirlFleeComments[_nextFleeCommentIndex % GirlFleeComments.Length];
                    _nextFleeCommentIndex++;
                    _fleeFunnyBubbleAt = _fleeScreamEndsAt;
                }

                WebQaRuntime.LogEvent("flowerhouse_girl_fleeing", $"from={fromPoi} to={toPoi}");
            };
            _simulation.InsectChaseEnded += poiIndex =>
                WebQaRuntime.LogEvent("flowerhouse_insect_chase_ended", $"poi={poiIndex}");
            _simulation.GoalReached += HandleGoalReached;
            _hudController.SetAwakenedFlowers(_simulation.AwakenedFlowerCount, _simulation.TotalFlowerCount);

            SnapCameraToYuna();
        }

        private void Update()
        {
            if (_sceneLoadStarted)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            SyncMasterVolume();
            EnsureNocturnalMusicPlaying(HasAnyUserAudioUnlockGesture(), dt);

            // Animated exit sequence: camera opens over the garden -> Yuna walks north through the trellis gate -> fade to City!
            if (_exitSequenceActive)
            {
                _hudController.SetTouchControlsVisible(false);
                TickExitSequence(dt);
                return;
            }

            // Step Casa 2 opening dialogue (3 lines — stop before the old auto-exit 4th line so gameplay begins!).
            bool inOpening = _openingDialogue != null && _openingDialogue.CurrentIndex < 3;
            if (inOpening)
            {
                _hudController.SetTouchControlsVisible(false);
                bool advance = _hudController.ConsumeAdvanceClick() || SampleDialogueAdvanceInput() || WebQaRuntime.Current.AutoPlay;
                _openingDialogue.Step(dt, advance);
                if (_openingDialogue.CurrentIndex < 3)
                {
                    _hudController.ShowOpeningLine(_openingDialogue.CurrentLine);
                }
                else
                {
                    _hudController.HideOpeningDialogue();
                }

                // Keep ambient butterflies, Yuna's gentle wonder, and Nanda's hover alive during the intro dialogue!
                _simulation.Step(new FlowerHouseInputFrame(0f, 0f, 0f, false), dt, driveGirlDirectly: false);
                _girlController.StepWithNavMesh(_simulation, dt);
                TickPanelGrassPart();
                UpdateCozyToyRoomCamera(dt);
                ClampFairyToCameraFrame();
                _fairyController.Sync(_simulation, dt);
                _insectPresenter?.Sync(_simulation, dt);
                _ambientLife?.Tick(_simulation, dt);
                TickFleeBubbles();
                _hudController?.TickGirlCommentBubble(_mainCamera, _girlController.transform.position, dt);
                TickFlowerPois(dt);
                return;
            }

            FlowerHouseInputFrame input = WebQaRuntime.Current.AutoPlay
                ? _qaPilot.Decide(_simulation, dt)
                : _fairyController.SamplePlayerInput();

            if (!WebQaRuntime.Current.AutoPlay)
            {
                _hudController.SetTouchControlsVisible(FlowerHouseHudController.ShouldShowTouchControls());
                input = MergeTouchInput(input);
            }

            _simulation.Step(input, dt, driveGirlDirectly: false);
            _girlController.StepWithNavMesh(_simulation, dt);
            TickPanelGrassPart();

            // Rodada B: a porta antiga é a passagem para o jardim — abre
            // por proximidade quando a Yuna se aproxima dela, sem esperar
            // o GoalReached (que agora acontece no portão de treliça).
            if (_simulation.GirlZ > 25.5f)
            {
                _exitDoorView?.BeginOpen();
            }

            _exitDoorView?.Tick(dt);

            // Camera first, then the framing limit, so the fairy sync below
            // already renders her inside this frame's visible window.
            UpdateCozyToyRoomCamera(dt);
            ClampFairyToCameraFrame();

            _fairyController.Sync(_simulation, dt);
            _insectPresenter?.Sync(_simulation, dt);
            _ambientLife?.Tick(_simulation, dt);
            _hudController?.TickBubble(
                _mainCamera,
                _fairyController.transform.position,
                dt,
                _simulation.CallCooldownRemaining,
                _simulation.EffectiveCallCooldownSeconds,
                _simulation.CallBeatWindowActive);
            TickFleeBubbles();
            _hudController?.TickGirlCommentBubble(_mainCamera, _girlController.transform.position, dt);

            TickFlowerPois(dt);

            _qaRegressionTimer += dt;
            if (_qaRegressionTimer >= QaRegressionIntervalSeconds)
            {
                _qaRegressionTimer = 0f;
                LogRegressionQaEvent();
            }

            if (_simulation.IsAdmiringFlower && !_wasAdmiringFlower && _admireSfxSource != null && _admireFlowerClip != null)
            {
                _admireSfxSource.pitch = Random.Range(0.97f, 1.05f);
                _admireSfxSource.PlayOneShot(_admireFlowerClip, 0.52f);
            }
            _wasAdmiringFlower = _simulation.IsAdmiringFlower;
        }

        private void TickFlowerPois(float dt)
        {
            for (int i = 0; i < _pois.Count; i++)
            {
                bool admired = _simulation.IsAdmiringFlower && _simulation.ActivePoiIndex == i;
                _pois[i].Sync(admired, _simulation.ElapsedSeconds, _simulation.GetFlowerBloomStage(i), dt);
            }
        }

        // Relógio das falas da fuga (tempos em ElapsedSeconds da simulação):
        // Nanda acalma 0,8 s após o grito; ao fim dos 1,6 s do "Ahhh!", a
        // fala engraçada agendada (se houver) assume o balão da Yuna, ou o
        // balão fecha. ShowGirlCommentBubble dura 2,8 s por padrão, então o
        // fechamento do grito é feito aqui, no tempo certo.
        private void TickFleeBubbles()
        {
            float now = _simulation.ElapsedSeconds;

            if (_fleeCalmBubbleAt >= 0f && now >= _fleeCalmBubbleAt)
            {
                _fleeCalmBubbleAt = -1f;
                _hudController.ShowFairyBubble(FleeCalmLine, FleeCalmDurationSeconds);
            }

            if (_fleeScreamEndsAt >= 0f && now >= _fleeScreamEndsAt)
            {
                _fleeScreamEndsAt = -1f;
                if (_fleeFunnyBubbleAt >= 0f && now >= _fleeFunnyBubbleAt && _pendingFleeFunnyLine != null)
                {
                    _fleeFunnyBubbleAt = -1f;
                    _hudController.ShowGirlCommentBubble(_pendingFleeFunnyLine);
                    _pendingFleeFunnyLine = null;
                }
                else
                {
                    _fleeFunnyBubbleAt = -1f;
                    _pendingFleeFunnyLine = null;
                    _hudController.HideGirlCommentBubble();
                }
            }
        }

        private FlowerHouseInputFrame MergeTouchInput(FlowerHouseInputFrame input)
        {
            float moveX = input.MoveX;
            float moveZ = input.MoveZ;
            Vector2 touchMove = _hudController.GetTouchMove();
            if (touchMove.sqrMagnitude > 0.01f)
            {
                moveX = touchMove.x;
                moveZ = touchMove.y;
            }

            bool call = input.CallPressed || _hudController.ConsumeTouchCall();
            return new FlowerHouseInputFrame(moveX, moveZ, input.AltitudeInput, call);
        }

        private static bool SampleDialogueAdvanceInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            {
                return true;
            }

            // AGENTS.md §17: pointer advances are processed on release, so exploratory
            // presses and drags never burn dialogue lines before they can be read.
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasReleasedThisFrame)
            {
                return true;
            }

            Touchscreen touch = Touchscreen.current;
            return touch != null && touch.primaryTouch.press.wasReleasedThisFrame;
        }

        private static bool HasAnyUserAudioUnlockGesture()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame))
            {
                return true;
            }

            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                return true;
            }

            Gamepad pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }

        private void SyncMasterVolume()
        {
            if (Time.unscaledTime < _nextVolumeSyncTime)
            {
                return;
            }

            _nextVolumeSyncTime = Time.unscaledTime + 0.5f;
            AudioListener.pause = false;
            float saved = Mathf.Clamp01(PlayerPrefs.GetFloat("YunaLegend.MasterVolume", 1f));
            if (WebQaRuntime.Current.Enabled && saved <= 0.05f)
            {
                saved = 1f;
            }

            AudioListener.volume = saved;
        }

        private void StartCasa2NocturnalMusic()
        {
            AudioListener.pause = false;
            float saved = Mathf.Clamp01(PlayerPrefs.GetFloat("YunaLegend.MasterVolume", 1f));
            if (WebQaRuntime.Current.Enabled && saved <= 0.05f)
            {
                saved = 1f;
            }

            AudioListener.volume = saved;

            var musicGo = new GameObject("Casa2NocturnalMusic");
            musicGo.transform.SetParent(transform, false);
            _musicSource = musicGo.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0.76f;

            var ambienceGo = new GameObject("ConservatoryWarmAmbience");
            ambienceGo.transform.SetParent(transform, false);
            _ambienceSource = ambienceGo.AddComponent<AudioSource>();
            _ambienceSource.loop = true;
            _ambienceSource.playOnAwake = false;
            _ambienceSource.spatialBlend = 0f;
            _ambienceSource.volume = 0.14f;
            _ambienceSource.clip = BuildConservatoryAmbienceClip();
            _ambienceSource.Play();

            var admireGo = new GameObject("FlowerAdmireSfx");
            admireGo.transform.SetParent(transform, false);
            _admireSfxSource = admireGo.AddComponent<AudioSource>();
            _admireSfxSource.playOnAwake = false;
            _admireSfxSource.spatialBlend = 0f;
            _admireSfxSource.volume = 0.55f;
            _admireFlowerClip = BuildFlowerAdmireChimeClip();
            _fleeScreamClip = BuildGirlFleeScreamClip();

            // FlowerHouse has its own baroque theme (Suno cover of the city theme, approved 2026-12-20);
            // fall back to the city theme if the asset is missing. The 4.8s seek skips the city theme's
            // fade-in tail and must not apply to the baroque theme, whose loop starts at full phrase level.
            AudioClip theme = Resources.Load<AudioClip>("FlowerHouseAudio/flower-house-baroque");
            _musicUsesCityFallback = theme == null;
            if (_musicUsesCityFallback)
            {
                theme = Resources.Load<AudioClip>("CityAudio/city-night-theme");
            }

            if (theme != null)
            {
                if (theme.loadState == AudioDataLoadState.Unloaded)
                {
                    theme.LoadAudioData();
                }

                _musicSource.clip = theme;
                if (theme.loadState == AudioDataLoadState.Loaded && theme.length > 10f)
                {
                    if (_musicUsesCityFallback)
                    {
                        // Skip the -41 dBFS 4.8s fade-in tail so the nocturnal melody is audible immediately on frame 0!
                        _musicSource.time = 4.8f;
                    }

                    _musicInitialSeekApplied = true;
                    _musicSource.Play();
                }
            }
        }

        private void EnsureNocturnalMusicPlaying(bool userGestureThisFrame, float dt)
        {
            if (_ambienceSource != null && _ambienceSource.clip != null && !_ambienceSource.isPlaying)
            {
                _ambienceSource.Play();
            }

            if (_musicSource == null || _musicSource.clip == null)
            {
                return;
            }

            AudioClip clip = _musicSource.clip;
            if (clip.loadState == AudioDataLoadState.Unloaded)
            {
                clip.LoadAudioData();
                return;
            }

            if (clip.loadState != AudioDataLoadState.Loaded)
            {
                return;
            }

            if (!_musicSource.isPlaying)
            {
                _musicStallTimer = 0f;
                if (!_musicInitialSeekApplied && clip.length > 10f)
                {
                    if (_musicUsesCityFallback)
                    {
                        _musicSource.time = 4.8f;
                    }

                    _musicInitialSeekApplied = true;
                }

                _musicSource.Play();
                return;
            }

            // If WebAudio rejected a pre-gesture Play() on an HTML5 MediaElement (staying at time 0),
            // re-trigger cleanly once on the user's click/key/touch gesture without interrupting normal playback.
            if (_musicSource.timeSamples <= 0 && _musicSource.time <= 0.001f)
            {
                _musicStallTimer += dt;
                if (userGestureThisFrame && _musicStallTimer >= 0.10f)
                {
                    _musicStallTimer = 0f;
                    _musicSource.Stop();
                    if (clip.length > 10f)
                    {
                        if (_musicUsesCityFallback)
                        {
                            _musicSource.time = 4.8f;
                        }

                        _musicInitialSeekApplied = true;
                    }

                    _musicSource.Play();
                }
            }
            else
            {
                _musicStallTimer = 0f;
                if (!_qaMusicLogged && _musicSource.time >= 0.15f)
                {
                    _qaMusicLogged = true;
                    WebQaRuntime.LogEvent("flowerhouse_music_playing", $"t={_musicSource.time:F2}");
                }
            }
        }

        private static AudioClip BuildConservatoryAmbienceClip()
        {
            const int sampleRate = 22050;
            const int samples = sampleRate * 4;
            float[] data = new float[samples];
            var rng = new System.Random(20261217);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float breath = 0.76f + 0.24f * Mathf.Sin(2f * Mathf.PI * t / 4f);
                // Warm nocturnal conservatory harmonic pad (C4 + G4 + E5 soft glass shimmer) + gentle breeze
                float pad = Mathf.Sin(2f * Mathf.PI * 261.63f * t) * 0.22f
                          + Mathf.Sin(2f * Mathf.PI * 392.00f * t) * 0.16f
                          + Mathf.Sin(2f * Mathf.PI * 659.25f * t) * 0.08f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.96f + white * 0.04f;
                data[i] = Mathf.Clamp((pad + lp * 0.18f) * breath * 0.45f, -0.7f, 0.7f);
            }

            var clip = AudioClip.Create("ConservatoryWarmAmbience", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildFlowerAdmireChimeClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.58f;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            float[] notes = { 659.25f, 783.99f, 987.77f, 1318.51f };
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - n * 0.055f;
                    if (nt >= 0f)
                    {
                        float env = Mathf.Exp(-nt * 7.2f) * Mathf.Clamp01(nt / 0.012f);
                        sum += Mathf.Sin(2f * Mathf.PI * notes[n] * nt) * env * 0.34f;
                    }
                }

                data[i] = Mathf.Clamp(sum, -0.85f, 0.85f);
            }

            var clip = AudioClip.Create("FlowerAdmireChime", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Gritinho cômico da fuga: glissando descendente com harmônicos e
        // um sopro de ruído, no mesmo espírito dos clips procedurais da
        // fase (chime de admiração, zumbido da abelhinha).
        private static AudioClip BuildGirlFleeScreamClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.55f;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            var rng = new System.Random(20261220);
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float norm = i / (float)samples;
                float freq = Mathf.Lerp(980f, 640f, norm) * (1f + 0.03f * Mathf.Sin(2f * Mathf.PI * 28f * t));
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Pow(1f - norm, 1.6f);
                float voice = Mathf.Sin(phase) * 0.55f
                            + Mathf.Sin(phase * 2f) * 0.22f
                            + Mathf.Sin(phase * 3f) * 0.10f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.72f + noise * 0.28f;
                data[i] = Mathf.Clamp((voice + lp * 0.16f) * env * 0.72f, -0.85f, 0.85f);
            }

            var clip = AudioClip.Create("GirlFleeScream", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void HandleGoalReached()
        {
            if (_exitSequenceActive)
            {
                return;
            }

            _exitSequenceActive = true;
            _exitSequenceTimer = 0f;
            _exitStartGirlPos = new Vector3(_simulation.GirlX, 0f, _simulation.GirlZ);
            _exitDoorView?.BeginOpen();
            _hudController?.HideGirlCommentBubble();

            // Coreografia: a câmera parte de onde está e abre centrando o
            // jardim inteiro; com todas as flores despertadas, pétalas caem
            // durante a abertura.
            if (_mainCamera != null)
            {
                _exitCamStartPos = _mainCamera.transform.position;
                _exitCamStartOrtho = _mainCamera.orthographicSize;
                float aspect = _mainCamera.aspect > 0.1f ? _mainCamera.aspect : (16f / 9f);
                float baseOrtho = aspect < 1.0f ? 5.15f : 4.35f;
                _exitCamTargetOrtho = baseOrtho * ExitZoomOrthoFactor;
                FlowerHouseLayout layout = _simulation.Layout;
                _exitCamTargetPos = ComputeCameraPositionForFocus(
                    (layout.MinX + layout.MaxX) * 0.5f,
                    (layout.MinZ + layout.MaxZ) * 0.5f);
            }

            if (_simulation.AwakenedFlowerCount >= _simulation.TotalFlowerCount && _simulation.TotalFlowerCount > 0)
            {
                BuildExitPetals();
            }

            WebQaRuntime.LogEvent("flowerhouse_complete", $"calls={_simulation.TotalCallsCount} t={_simulation.ElapsedSeconds:F1}");
            LogRegressionQaEvent();
        }

        private void LogRegressionQaEvent()
        {
            if (_girlController == null || _simulation == null)
            {
                return;
            }

            WebQaRuntime.LogEvent(
                "flowerhouse_regression",
                $"max={_girlController.MaxRegressionMeters:F2} draw={_girlController.MaxAnchorDrawdownMeters:F2} anchor={_girlController.ProgressAnchorZ:F2} rel={(_girlController.ProgressReleaseActive ? 1 : 0)} floor={_girlController.ProgressFloorZ:F2} maxz={_girlController.ProgressMaxZ:F2} t={_simulation.ElapsedSeconds:F1}");
        }

        private void BuildExitPetals()
        {
            FlowerHouseLayout layout = _simulation.Layout;
            var petalsGo = new GameObject("ExitCelebrationPetals");
            petalsGo.transform.SetParent(transform, false);
            petalsGo.transform.position = new Vector3(
                (layout.MinX + layout.MaxX) * 0.5f,
                4.5f,
                (layout.MinZ + layout.MaxZ) * 0.5f);

            _exitPetals = petalsGo.AddComponent<ParticleSystem>();
            var main = _exitPetals.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 4.6f);
            main.startSpeed = 0.35f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.20f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.78f, 0.86f, 0.85f),
                new Color(1.0f, 0.94f, 0.82f, 0.85f));
            main.gravityModifier = 0.10f;
            main.maxParticles = 320;

            var emission = _exitPetals.emission;
            emission.rateOverTime = 42f;

            var shape = _exitPetals.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(
                Mathf.Max(4f, layout.MaxX - layout.MinX - 2f),
                0.5f,
                Mathf.Max(4f, layout.MaxZ - layout.MinZ - 2f));

            var noise = _exitPetals.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 0.5f;

            var rotation = _exitPetals.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-90f, 90f);

            var renderer = petalsGo.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Shader particleShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (particleShader != null)
                {
                    var mat = new Material(particleShader);
                    mat.mainTexture = _sprites.SoftCircle.texture;
                    renderer.material = mat;
                }

                renderer.sortingOrder = 650;
            }

            _exitPetals.Play();
        }

        private void TickExitSequence(float dt)
        {
            _exitSequenceTimer += dt;
            _exitDoorView?.Tick(dt);
            _insectPresenter?.Sync(_simulation, dt);
            _ambientLife?.Tick(_simulation, dt);
            _hudController?.TickBubble(
                _mainCamera,
                _fairyController.transform.position,
                dt,
                _simulation.CallCooldownRemaining,
                _simulation.EffectiveCallCooldownSeconds,
                _simulation.CallBeatWindowActive);
            _hudController?.TickGirlCommentBubble(_mainCamera, _girlController.transform.position, dt);
            TickFlowerPois(dt);

            // Fase 1 da coreografia (0 -> 2 s): a câmera abre em zoom-out
            // suave centrando o jardim; Yuna espera admirando e a fada segue
            // dentro do enquadramento que se move.
            if (_exitSequenceTimer < ExitZoomDurationSeconds)
            {
                float zoomT = Mathf.SmoothStep(0f, 1f, _exitSequenceTimer / ExitZoomDurationSeconds);
                if (_mainCamera != null)
                {
                    _mainCamera.transform.position = Vector3.Lerp(_exitCamStartPos, _exitCamTargetPos, zoomT);
                    _mainCamera.orthographicSize = Mathf.Lerp(_exitCamStartOrtho, _exitCamTargetOrtho, zoomT);
                    _mainCamera.transform.rotation = FlowerHouseSpriteLibrary.CameraTilt;
                }

                ClampFairyToCameraFrame();
                _fairyController.Sync(_simulation, dt);
                _girlController.StepWithNavMesh(_simulation, dt);
                return;
            }

            // Fase 2: a transição existente (porta, caminhada, fade) segue
            // com o relógio deslocado pelo zoom.
            float walkElapsed = _exitSequenceTimer - ExitZoomDurationSeconds;

            // The camera is static during the walk and the fairy receives no
            // input; keep the framing limit applied for visual consistency.
            // Normally a no-op (she was clamped on the last gameplay frame),
            // so only re-sync her visual when the clamp actually moves her.
            if (ClampFairyToCameraFrame())
            {
                _fairyController.Sync(_simulation, dt);
            }

            // 0.30s -> 1.65s: Yuna walks smoothly north in Walk Up
            // through the trellis gate (ExitZ) into the golden light.
            float walkT = Mathf.Clamp01((walkElapsed - 0.30f) / 1.35f);
            Vector3 exitTarget = new Vector3(_simulation.Layout.ExitX, 0f, _simulation.Layout.ExitZ + 3.5f);
            Vector3 girlPos = Vector3.Lerp(_exitStartGirlPos, exitTarget, walkT);
            float girlAlpha = 1f - Mathf.Clamp01((walkT - 0.55f) / 0.45f);
            _girlController.StepExitWalk(girlPos, walkElapsed, girlAlpha);

            // Smooth night-blue fade curtain from 1.40s -> 1.95s
            float fade = Mathf.Clamp01((walkElapsed - 1.40f) / 0.55f);
            _hudController?.SetFadeAlpha(fade);

            if (walkElapsed >= 1.95f && !_sceneLoadStarted)
            {
                _sceneLoadStarted = true;
                PlayerPrefs.SetInt("YunaLegend.City.ReturnFromFlowerHouse", 1);
                PlayerPrefs.Save();
                if (!string.IsNullOrEmpty(nextStageSceneName) && Application.CanStreamedLevelBeLoaded(nextStageSceneName))
                {
                    SceneManager.LoadScene(nextStageSceneName);
                }
            }
        }

        private void SnapCameraToYuna()
        {
            if (_mainCamera == null)
            {
                return;
            }

            Vector3 pos = ComputeDesiredCameraPosition();
            _mainCamera.transform.position = pos;
            _mainCamera.transform.rotation = FlowerHouseSpriteLibrary.CameraTilt;
        }

        private void UpdateCozyToyRoomCamera(float dt)
        {
            if (_mainCamera == null)
            {
                return;
            }

            float aspect = _mainCamera.aspect > 0.1f ? _mainCamera.aspect : (16f / 9f);
            float targetOrtho = aspect < 1.0f ? 5.15f : 4.35f;
            _mainCamera.orthographicSize = Mathf.Lerp(_mainCamera.orthographicSize, targetOrtho, Mathf.Clamp01(dt * 4f));

            Vector3 desiredPos = ComputeDesiredCameraPosition();
            _mainCamera.transform.position = Vector3.Lerp(_mainCamera.transform.position, desiredPos, Mathf.Clamp01(dt * 5.2f));
            _mainCamera.transform.rotation = FlowerHouseSpriteLibrary.CameraTilt;
        }

        // Limite de enquadramento (Sérgio, 2026-12-20): a fada nunca sai da
        // janela visível da câmera, nos dois modos — por mais longe que ela
        // voe, o limite do voo é o enquadramento da fase. O retângulo
        // visível é projetado no plano de voo dela (FairyY) e encolhido
        // pelo raio do corpo + folga; a simulação continua dona da posição
        // (ApplyExternalFairyPosition ainda aplica os limites do layout).
        // Retorna true quando a posição da fada foi limitada neste frame.
        private bool ClampFairyToCameraFrame()
        {
            if (_mainCamera == null || _simulation == null)
            {
                return false;
            }

            float aspect = _mainCamera.aspect > 0.1f ? _mainCamera.aspect : (16f / 9f);
            FlowerHouseVisibleGroundRect rect = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                _mainCamera.transform.position,
                _mainCamera.transform.rotation,
                _mainCamera.orthographicSize,
                aspect,
                _simulation.FairyY);

            float margin = FlowerHouseSimulation.FairyRadius + FairyFrameMargin;
            if (!FlowerHouseCameraFraming.TryClampToRect(rect, margin, _simulation.FairyX, _simulation.FairyZ, out float clampedX, out float clampedZ))
            {
                return false;
            }

            _simulation.ApplyExternalFairyPosition(clampedX, clampedZ);
            return true;
        }

        private Vector3 ComputeDesiredCameraPosition()
        {
            float focusX = Mathf.Lerp(_simulation.GirlX, _simulation.FairyX, 0.20f);
            float focusZ = Mathf.Lerp(_simulation.GirlZ, _simulation.FairyZ, 0.20f) + 0.55f;

            focusX = Mathf.Clamp(focusX, -7.8f, 7.8f);
            // Rodada B: o foco acompanha a Yuna até o portão do jardim.
            focusZ = Mathf.Clamp(focusZ, 3.6f, _simulation.Layout.MaxZ - 1.5f);

            return ComputeCameraPositionForFocus(focusX, focusZ);
        }

        private static Vector3 ComputeCameraPositionForFocus(float focusX, float focusZ)
        {
            const float dist = 16.0f;
            float pitchRad = 55f * Mathf.Deg2Rad;
            return new Vector3(
                focusX,
                Mathf.Sin(pitchRad) * dist,
                focusZ - Mathf.Cos(pitchRad) * dist);
        }

        private void Build2DConservatoryScenery(FlowerHouseLayout layout)
        {
            var sceneryRoot = new GameObject("Conservatory2DScenery").transform;
            sceneryRoot.SetParent(transform, false);

            var mapGo = new GameObject("ConservatoryMap2D");
            mapGo.transform.SetParent(sceneryRoot, false);
            mapGo.transform.position = new Vector3(0f, 0f, 18.2f);
            mapGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var mapSr = mapGo.AddComponent<SpriteRenderer>();
            Sprite mapSprite = _sprites.MapSprite;
            mapSr.sprite = mapSprite;
            mapSr.sortingOrder = -200;

            if (mapSprite != null && mapSprite.bounds.size.x > 0.01f && mapSprite.bounds.size.y > 0.01f)
            {
                // Canonical painted map footprint: X in [-15.6, +15.6] (31.2m), Z in [-3.0, +39.4] (42.4m)
                const float mapWorldWidth = 31.2f;
                const float mapWorldDepth = 42.4f;
                mapGo.transform.localScale = new Vector3(
                    mapWorldWidth / mapSprite.bounds.size.x,
                    mapWorldDepth / mapSprite.bounds.size.y,
                    1f);
            }

            // 1b. Rodada B garden panel (flower_house_garden_2d.png):
            // same world width as the conservatory map, 47.0m deep,
            // centered at Z 51.5 so it covers Z 28–75 and meets the old
            // map at the door seam. sortingOrder -199 sits just above the
            // conservatory map (-200) so the seam stays clean.
            var gardenGo = new GameObject("GardenMap2D");
            gardenGo.transform.SetParent(sceneryRoot, false);
            gardenGo.transform.position = new Vector3(0f, 0f, 51.5f);
            gardenGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var gardenSr = gardenGo.AddComponent<SpriteRenderer>();
            Sprite gardenSprite = _sprites.GardenMapSprite;
            gardenSr.sprite = gardenSprite;
            gardenSr.sortingOrder = -199;

            if (gardenSprite != null && gardenSprite.bounds.size.x > 0.01f && gardenSprite.bounds.size.y > 0.01f)
            {
                const float gardenWorldWidth = 31.2f;
                const float gardenWorldDepth = 47.0f;
                gardenGo.transform.localScale = new Vector3(
                    gardenWorldWidth / gardenSprite.bounds.size.x,
                    gardenWorldDepth / gardenSprite.bounds.size.y,
                    1f);
            }

            // 1c. Passarelas elevadas sobre a volta do canteiro de
            // hortênsias (arte aprovada por Sérgio em 2026-12-21):
            // sprites PLANOS no padrão dos painéis (rotação 90°,
            // escala não uniforme para a pegada exata do tabuleiro:
            // 2,4 m × 4,6 m centrados em (±10.8, 55.9), eixo N-S),
            // sobre o painel do jardim (-199) e abaixo de tudo o que
            // caminha — sortingOrder -198. Os corrimãos pintados nas
            // bordas do prop alinham com os obstáculos
            // garden_walkway_rail_* do layout; a faixa do tabuleiro
            // É chão (canteiro partido na faixa, ver
            // FlowerHouseLayout). A passarela do leste é a mesma
            // arte espelhada (escala X negativa), como no mock
            // aprovado.
            CreateWalkwaySprite(sceneryRoot, -10.8f, mirrored: false);
            CreateWalkwaySprite(sceneryRoot, 10.8f, mirrored: true);

            // 1d. Passarelas horizontais do portão (arte aprovada
            // por Sérgio em 2026-12-21 16:14): o mesmo prop
            // rotacionado 90° no plano, tabuleiro de 9,8 × 2,4 m
            // centrado em (±7.4, 64.6) — do slot lateral à praça
            // da espinha central, sobre o canteiro do portão e
            // atrás dos bancos. sortingOrder -198, como o par
            // vertical; os corrimãos pintados alinham com os
            // obstáculos garden_gate_walkway_rail_* do layout e a
            // faixa do tabuleiro É chão (canteiro partido na
            // faixa, ver FlowerHouseLayout).
            CreateGateWalkwaySprite(sceneryRoot, -7.4f, mirrored: false);
            CreateGateWalkwaySprite(sceneryRoot, 7.4f, mirrored: true);

            // 2. Stylized cartoonish directional shadows fitted snugly under every obstacle footprint
            for (int i = 0; i < layout.Obstacles.Count; i++)
            {
                FlowerHouseObstacleSpec obs = layout.Obstacles[i];
                var shadowGo = new GameObject($"CartoonShadow_{obs.Id}");
                shadowGo.transform.SetParent(sceneryRoot, false);
                // Shift subtly south-east away from the warm upper-left lantern light without overhanging walkways
                shadowGo.transform.position = new Vector3(obs.CenterX + 0.22f, 0.018f, obs.CenterZ - 0.28f);
                shadowGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                shadowGo.transform.localScale = new Vector3(obs.HalfWidth * 2.04f, obs.HalfDepth * 2.02f, 1f);
                var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
                shadowSr.sprite = _sprites.CartoonShadow;
                shadowSr.color = new Color(0.14f, 0.08f, 0.12f, 0.32f);
                shadowSr.sortingOrder = -120;
            }

            // 3. REAL painted double door sliced directly from flower_house_map_2d.png
            var doorGo = new GameObject("TheaterExitDoubleDoor");
            doorGo.transform.SetParent(sceneryRoot, false);
            _exitDoorView = doorGo.AddComponent<FlowerHouseExitDoorView>();
            _exitDoorView.Initialize(_sprites);

            // 3b. Arco de transição casa/jardim (arte aprovada por
            // Sérgio em 2026-12-20): billboard vertical no padrão dos
            // personagens (tilt da câmera, pivot na base), centrado
            // em (0, 29.3) sobre a emenda dos painéis (borda sul do
            // jardim em Z 28, porta pintada em Z 27.98–33.66). Com
            // 8,0 m de largura (altura proporcional ~4,40 m), o
            // patamar de pedra pintado na base cobre a linha da
            // emenda na tela e os postes (obstáculos arch_post_w/e
            // no layout) emolduram a passagem da porta. (Até
            // 2026-12-21 a ordenação por Z desenhava a Yuna atrás do
            // arco ao norte dele; a decisão de Sérgio da camada
            // superior — FlowerHouseSortingPolicy — a mantém sempre
            // na frente, como todos os objetos da fase.) A porta
            // antiga segue atrás do arco:
            // fechada, lê-se como porta ao fundo do pórtico; aberta,
            // as folhas recuam para as ombreiras e o arco emoldura a
            // passagem — sem sobreposição nova (o portal estrelado
            // continua invisível sob o painel do jardim).
            var archGo = new GameObject("TransitionArch");
            archGo.transform.SetParent(sceneryRoot, false);
            archGo.transform.position = new Vector3(0f, 0f, 29.3f);
            archGo.transform.rotation = FlowerHouseSpriteLibrary.CameraTilt;
            var archSr = archGo.AddComponent<SpriteRenderer>();
            Sprite archSprite = _sprites.ArchTransitionSprite;
            archSr.sprite = archSprite;
            archSr.sortingOrder = FlowerHouseSpriteLibrary.SortingOrderForZ(29.3f);
            if (archSprite != null && archSprite.bounds.size.x > 0.01f)
            {
                const float archWorldWidth = 8.0f;
                float archScale = archWorldWidth / archSprite.bounds.size.x;
                archGo.transform.localScale = new Vector3(archScale, archScale, 1f);
            }

            // 4. Soft golden glow at the trellis-gate exit (layout.ExitX/ExitZ)
            var exitGlowGo = new GameObject("TheaterExitBeacon");
            exitGlowGo.transform.SetParent(sceneryRoot, false);
            exitGlowGo.transform.position = new Vector3(layout.ExitX, 0.03f, layout.ExitZ);
            exitGlowGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            exitGlowGo.transform.localScale = new Vector3(3.8f, 2.8f, 1f);
            var exitGlowSr = exitGlowGo.AddComponent<SpriteRenderer>();
            exitGlowSr.sprite = _sprites.SoftCircle;
            exitGlowSr.color = new Color(1.0f, 0.90f, 0.62f, 0.34f);
            exitGlowSr.sortingOrder = -55;

            for (int i = 0; i < layout.FlowerPois.Count; i++)
            {
                var poiGo = new GameObject($"FlowerPOI_{layout.FlowerPois[i].Id}");
                poiGo.transform.SetParent(sceneryRoot, false);
                FlowerPOI poi = poiGo.AddComponent<FlowerPOI>();
                poi.Initialize(layout.FlowerPois[i], i, _sprites);
                _pois.Add(poi);
            }

            InitializePanelPartPrototype(mapSr, gardenSr);
        }

        // Spike QA "grama se abrindo": troca o material dos painéis
        // pelo shader de distorção ótica SOMENTE no modo QA opt-in.
        // Os uniformes de retângulo seguem o mapeamento mundo<->uv da
        // máscara da auditoria (u = oeste->leste, v = sul->norte).
        private void InitializePanelPartPrototype(SpriteRenderer housePanel, SpriteRenderer gardenPanel)
        {
            if (!WebQaRuntime.Current.Enabled)
            {
                return;
            }

            Shader partShader = Shader.Find("YunaLegend/FlowerHouse/PanelGrassPart");
            if (partShader == null || housePanel == null || gardenPanel == null)
            {
                Debug.LogWarning("[FlowerHouse] Spike de distorção do painel desligado: shader/painéis ausentes.");
                return;
            }

            _housePanelPartMaterial = CreatePanelPartMaterial(partShader, -15.6f, -3.0f, 31.2f, 42.4f);
            _gardenPanelPartMaterial = CreatePanelPartMaterial(partShader, -15.6f, 28.0f, 31.2f, 47.0f);
            housePanel.material = _housePanelPartMaterial;
            gardenPanel.material = _gardenPanelPartMaterial;
            _panelPartPrototypeActive = true;
            WebQaRuntime.LogEvent("grass_part_ready", "panels=house+garden shader=PanelGrassPart");
        }

        private static Material CreatePanelPartMaterial(Shader shader, float minX, float minZ, float sizeX, float sizeZ)
        {
            var material = new Material(shader);
            material.SetVector("_PanelMin", new Vector4(minX, minZ, 0f, 0f));
            material.SetVector("_PanelSize", new Vector4(sizeX, sizeZ, 0f, 0f));
            material.SetFloat("_PartRadius", PanelPartRadiusMeters);
            material.SetFloat("_PartStrength", 0f);
            return material;
        }

        // Por frame (só QA): o centro do efeito são os pés dela e a
        // força é a intensidade do GirlGrassEffect dela — os dois
        // efeitos do protótipo nascem e morrem juntos, para a
        // captura mostrar a combinação que Sérgio vai julgar.
        private void TickPanelGrassPart()
        {
            if (!_panelPartPrototypeActive || _girlController == null || _simulation == null)
            {
                return;
            }

            float strength = _girlController.GrassEffectIntensity * PanelPartMaxStrengthMeters;
            var center = new Vector4(_simulation.GirlX, _simulation.GirlZ, 0f, 0f);
            if (_housePanelPartMaterial != null)
            {
                _housePanelPartMaterial.SetVector("_PartCenter", center);
                _housePanelPartMaterial.SetFloat("_PartStrength", strength);
            }

            if (_gardenPanelPartMaterial != null)
            {
                _gardenPanelPartMaterial.SetVector("_PartCenter", center);
                _gardenPanelPartMaterial.SetFloat("_PartStrength", strength);
            }
        }

        // Uma passarela elevada (ver o bloco 1c em
        // Build2DConservatoryScenery): sprite plano do prop aprovado,
        // pegada exata do tabuleiro do layout (2,4 × 4,6 m em
        // (±10.8, 55.9)). Espelhar com escala X negativa mantém a
        // mesma textura/resolução nas duas passagens.
        private void CreateWalkwaySprite(Transform parent, float centerX, bool mirrored)
        {
            var walkwayGo = new GameObject(mirrored ? "WalkwayEast" : "WalkwayWest");
            walkwayGo.transform.SetParent(parent, false);
            walkwayGo.transform.position = new Vector3(centerX, 0f, 55.9f);
            walkwayGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var walkwaySr = walkwayGo.AddComponent<SpriteRenderer>();
            Sprite walkwaySprite = _sprites.WalkwaySprite;
            walkwaySr.sprite = walkwaySprite;
            walkwaySr.sortingOrder = -198;

            if (walkwaySprite != null && walkwaySprite.bounds.size.x > 0.01f && walkwaySprite.bounds.size.y > 0.01f)
            {
                const float walkwayWorldWidth = 2.4f;
                const float walkwayWorldDepth = 4.6f;
                float scaleX = walkwayWorldWidth / walkwaySprite.bounds.size.x;
                walkwayGo.transform.localScale = new Vector3(
                    mirrored ? -scaleX : scaleX,
                    walkwayWorldDepth / walkwaySprite.bounds.size.y,
                    1f);
            }
        }

        // Uma passarela horizontal do portão (ver o bloco 1d em
        // Build2DConservatoryScenery): o mesmo prop do par
        // vertical, rotacionado 90° no plano do chão — a largura
        // da textura (2,4 m) passa a correr em Z e o comprimento
        // (9,8 m de tabuleiro, escala não uniforme para a pegada
        // exata do layout) em X, com os degraus de pedra das
        // pontas no slot e na praça da espinha. Espelhar com a
        // escala do comprimento negativa mantém a mesma
        // textura/resolução nos dois lados.
        private void CreateGateWalkwaySprite(Transform parent, float centerX, bool mirrored)
        {
            var walkwayGo = new GameObject(mirrored ? "GateWalkwayEast" : "GateWalkwayWest");
            walkwayGo.transform.SetParent(parent, false);
            walkwayGo.transform.position = new Vector3(centerX, 0f, FlowerHouseLayout.GateWalkwayCenterZ);
            walkwayGo.transform.rotation = Quaternion.Euler(90f, 0f, 90f);

            var walkwaySr = walkwayGo.AddComponent<SpriteRenderer>();
            Sprite walkwaySprite = _sprites.WalkwaySprite;
            walkwaySr.sprite = walkwaySprite;
            walkwaySr.sortingOrder = -198;

            if (walkwaySprite != null && walkwaySprite.bounds.size.x > 0.01f && walkwaySprite.bounds.size.y > 0.01f)
            {
                const float walkwayWorldDepth = 2.4f;
                float deckLength = FlowerHouseLayout.GateWalkwayDeckOuterX
                    - FlowerHouseLayout.GateWalkwayDeckInnerX;
                float scaleX = walkwayWorldDepth / walkwaySprite.bounds.size.x;
                walkwayGo.transform.localScale = new Vector3(
                    scaleX,
                    (mirrored ? -1f : 1f) * deckLength / walkwaySprite.bounds.size.y,
                    1f);
            }
        }

        private void EnsureCozyToyRoomCameraAndParticles()
        {
            _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                var camGo = new GameObject("FlowerHouse2DCamera");
                camGo.tag = "MainCamera";
                _mainCamera = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            else if (_mainCamera.GetComponent<AudioListener>() == null && FindFirstObjectByType<AudioListener>() == null)
            {
                _mainCamera.gameObject.AddComponent<AudioListener>();
            }

            _mainCamera.orthographic = true;
            _mainCamera.orthographicSize = 4.35f;
            _mainCamera.nearClipPlane = 0.1f;
            _mainCamera.farClipPlane = 80f;
            _mainCamera.clearFlags = CameraClearFlags.SolidColor;
            _mainCamera.backgroundColor = new Color(0.09f, 0.11f, 0.14f);
            _mainCamera.transform.rotation = FlowerHouseSpriteLibrary.CameraTilt;

            var pollenGo = new GameObject("FloatingPollenParticles");
            pollenGo.transform.SetParent(transform, false);
            // Rodada B: o pólen flutua sobre a fase inteira, jardim incluso.
            FlowerHouseLayout pollenLayout = _simulation.Layout;
            pollenGo.transform.position = new Vector3(
                (pollenLayout.MinX + pollenLayout.MaxX) * 0.5f,
                1.8f,
                (pollenLayout.MinZ + pollenLayout.MaxZ) * 0.5f);
            var ps = pollenGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 6.5f;
            main.startSpeed = 0.18f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.92f, 0.62f, 0.72f),
                new Color(0.68f, 0.92f, 1.0f, 0.58f));
            main.maxParticles = 120;
            var emission = ps.emission;
            emission.rateOverTime = 18f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 2.5f, pollenLayout.MaxZ - pollenLayout.MinZ);

            var renderer = pollenGo.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Shader particleShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (particleShader != null)
                {
                    var mat = new Material(particleShader);
                    mat.mainTexture = _sprites.SoftCircle.texture;
                    renderer.material = mat;
                }

                renderer.sortingOrder = 600;
            }
        }

        private void OnDestroy()
        {
            _navMeshBuilder?.Dispose();
        }
    }
}
