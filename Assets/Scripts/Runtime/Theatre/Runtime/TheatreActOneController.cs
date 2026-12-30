using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>
    /// Adaptador fino do Ato I do Teatro: instancia o Core puro (<see cref="BeatClock"/>
    /// e <see cref="TheatreActOneMachine"/>), ancora o relógio no dspTime da faixa,
    /// avalia o pouso e reinicia a faixa existente no checkpoint ato1-musica.
    /// </summary>
    public sealed class TheatreActOneController : MonoBehaviour
    {
        public const float TraversalLowPassCutoffHz = 22000f;
        public const float OpenLowPassCutoffHz = 22000f;

        [Header("Grade oficial (medida da faixa aprovada)")]
        [SerializeField] private double beatPeriodSeconds = BeatGrid.OfficialBeatPeriodSeconds;

        [SerializeField] private int beatsPerBar = BeatGrid.OfficialBeatsPerBar;

        [Header("Música do ato (loop da Grande Peça)")]
        [SerializeField] private AudioSource musicSource;

        [SerializeField] private AudioLowPassFilter lowPassFilter;

        [Tooltip("Caminho Resources do clipe, sem extensão.")]
        [SerializeField] private string musicResourcePath = "TheatreAudio/a-grande-peca-tema-loop";

        private BeatClock clock;
        private double anchorDspTime;
        private bool musicStarted;

        public TheatreActOneMachine Machine { get; private set; }

        public BeatClock Clock
        {
            get { return clock; }
        }

        public AudioLowPassFilter LowPassFilter
        {
            get { return lowPassFilter; }
        }

        public int CheckpointResetCount { get; private set; }

        public TheatreActOneState State
        {
            get { return Machine != null ? Machine.State : TheatreActOneState.Entering; }
        }

        /// <summary>Tempo musical atual em segundos (0 antes de a música começar).</summary>
        public double MusicTimeSeconds
        {
            get { return musicStarted ? AudioSettings.dspTime - anchorDspTime : 0.0; }
        }

        /// <summary>Verdadeiro enquanto a faixa está ancorada e tocando (do aparecimento até a interrupção).</summary>
        public bool MusicPlaying
        {
            get { return musicStarted; }
        }

        public int CurrentBeat
        {
            get { return musicStarted ? clock.BeatIndexAt(MusicTimeSeconds) : -1; }
        }

        public int CurrentBar
        {
            get { return musicStarted ? clock.BarIndexAt(MusicTimeSeconds) : -1; }
        }

        public double CurrentPhaseInBeat
        {
            get { return musicStarted ? clock.PhaseInBeatAt(MusicTimeSeconds) : 0.0; }
        }

        public void EnsureInitialized()
        {
            if (Machine == null)
            {
                Machine = new TheatreActOneMachine();
            }

            if (clock == null)
            {
                // v4.7: o relógio do ato usa a grade MEDIDA oficial (tabela
                // de batidas reais da faixa); período e compassos seguem os
                // campos serializados, que são os nominais da grade.
                clock = new BeatClock(new BeatGrid(beatPeriodSeconds, beatsPerBar, 0.0, BeatGrid.OfficialBeatTimesSeconds, BeatGrid.OfficialLoopDurationSeconds));
            }

            if (musicSource == null)
            {
                musicSource = GetComponent<AudioSource>();
            }

            if (lowPassFilter == null)
            {
                lowPassFilter = GetComponent<AudioLowPassFilter>();
            }

            if (musicSource != null && musicSource.clip == null && !string.IsNullOrEmpty(musicResourcePath))
            {
                musicSource.clip = Resources.Load<AudioClip>(musicResourcePath);
                musicSource.loop = true;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
            ApplyLowPassCutoff(TraversalLowPassCutoffHz);
        }

        /// <summary>A maestrina levanta a batuta: começa a música e ancora a grade no dspTime.</summary>
        public bool StartMusic()
        {
            EnsureInitialized();

            if (!Machine.TryStartMusic())
            {
                return false;
            }

            anchorDspTime = AudioSettings.dspTime;
            musicStarted = true;
            ApplyLowPassCutoff(TraversalLowPassCutoffHz);

            if (musicSource != null && musicSource.clip != null)
            {
                musicSource.time = 0f;
                musicSource.Play();
            }

            return true;
        }

        public bool BeginTraversal()
        {
            EnsureInitialized();

            if (!Machine.TryBeginTraversal())
            {
                return false;
            }

            ApplyLowPassCutoff(TraversalLowPassCutoffHz);
            return true;
        }

        /// <summary>
        /// v4.2: a música começa assim que ela aparece no topo — a abertura e
        /// o diálogo com a fadinha já acontecem com a faixa tocando. Ancora a
        /// grade no dspTime e toca do início, sem tocar na máquina de estados.
        /// </summary>
        public bool BeginMusicAtAppearance()
        {
            EnsureInitialized();

            if (musicStarted)
            {
                return true;
            }

            anchorDspTime = AudioSettings.dspTime;
            musicStarted = true;
            ApplyLowPassCutoff(TraversalLowPassCutoffHz);

            if (musicSource != null && musicSource.clip != null)
            {
                musicSource.time = 0f;
                musicSource.Play();
            }

            return true;
        }

        /// <summary>
        /// Quando a maquina alcanca MusicStarts (fim do dialogo), comeca a
        /// travessia. Desde o v4.2 a faixa ja esta tocando desde o
        /// aparecimento: nao reancora nem recomeca a musica — so ancora e
        /// toca se ela ainda nao estiver tocando (fluxo legado).
        /// </summary>
        public bool StartMusicPlayback()
        {
            EnsureInitialized();

            if (State != TheatreActOneState.MusicStarts)
            {
                return false;
            }

            if (!musicStarted)
            {
                anchorDspTime = AudioSettings.dspTime;
                musicStarted = true;
                ApplyLowPassCutoff(TraversalLowPassCutoffHz);

                if (musicSource != null && musicSource.clip != null)
                {
                    musicSource.time = 0f;
                    musicSource.Play();
                }
            }

            return Machine.TryBeginTraversal();
        }

        public int DialogueIndex
        {
            get { EnsureInitialized(); return Machine.DialogueIndex; }
        }

        public void AdvanceOpening(float dt)
        {
            EnsureInitialized();
            Machine.AdvanceOpening(dt);
        }

        public bool AdvanceDialogueLine()
        {
            EnsureInitialized();
            return Machine.AdvanceDialogue();
        }

        /// <summary>Classifica o aperto do pulo contra a grade (v4.17: janela por capacidade de toque).</summary>
        public TheatreLandingResult ReportJumpInput()
        {
            return ReportJumpInput(YunaLegend.Presentation.TouchControlVisibility.HasTouch);
        }

        public TheatreLandingResult ReportJumpInput(bool hasTouch)
        {
            EnsureInitialized();
            return Machine.ReportJumpInput(MusicTimeSeconds, TheatreRhythmRules.LandingWindowFor(hasTouch));
        }

        public bool TryAutoLaunch()
        {
            EnsureInitialized();
            return Machine.TryAutoLaunch(MusicTimeSeconds);
        }

        /// <summary>Compatibilidade: esperar entre pulos nunca gera falha.</summary>
        public bool AdvanceTraversalClock()
        {
            EnsureInitialized();
            return Machine.AdvanceTraversal(MusicTimeSeconds);
        }

        public bool CompleteAct()
        {
            EnsureInitialized();

            if (!Machine.TryComplete())
            {
                return false;
            }

            ApplyLowPassCutoff(OpenLowPassCutoffHz);
            return true;
        }

        /// <summary>
        /// Retorna sem game over ao checkpoint ato1-musica: reseta a máquina de estados,
        /// reancora o relógio na barra do checkpoint e busca esse ponto no AudioSource.
        /// </summary>
        public bool RestartFromMusicCheckpoint()
        {
            EnsureInitialized();

            if (!Machine.TryReset())
            {
                return false;
            }

            if (!Machine.TryStartMusic() || !Machine.TryBeginTraversal())
            {
                return false;
            }

            ActOneCheckpoint checkpoint = TheatreActOneClockRules.ResolveRetryCheckpoint();
            double targetMusicTime = clock.TimeOfBar(checkpoint.BarIndex);
            anchorDspTime = AudioSettings.dspTime - targetMusicTime;
            musicStarted = true;
            CheckpointResetCount++;

            ApplyLowPassCutoff(TraversalLowPassCutoffHz);

            if (musicSource != null && musicSource.clip != null)
            {
                float maxTime = Mathf.Max(0f, musicSource.clip.length - 0.01f);
                musicSource.time = Mathf.Clamp((float)targetMusicTime, 0f, maxTime);
                if (!musicSource.isPlaying)
                {
                    musicSource.Play();
                }
            }

            return true;
        }

        public TheatreLandingResult ReportLanding(bool stageFloor)
        {
            EnsureInitialized();
            TheatreLandingResult result = Machine.ReportLanding(MusicTimeSeconds, stageFloor);
            if (State == TheatreActOneState.Disturbance)
            {
                musicStarted = false;
                if (musicSource != null)
                {
                    musicSource.Stop();
                }
            }

            return result;
        }

        public bool AdvanceDisturbance(float dt)
        {
            if (!Machine.AdvanceDisturbance(dt))
            {
                return false;
            }

            RestartAudioAtCheckpoint();
            return true;
        }

        private void RestartAudioAtCheckpoint()
        {
            // v4.2: o respawn retoma no compasso do checkpoint alcançado
            // (apoios18/36/54; cortina → compasso52).
            double target = clock.TimeOfBar(TheatreRhythmRoute.CheckpointBar(Machine.RespawnJumpIndex));
            anchorDspTime = AudioSettings.dspTime - target;
            musicStarted = true;
            CheckpointResetCount++;
            if (musicSource != null && musicSource.clip != null)
            {
                musicSource.time = Mathf.Clamp((float)target, 0f, musicSource.clip.length - 0.01f);
                musicSource.Play();
            }
        }

        /// <summary>Consulta de janela de acerto já traduzida para o relógio musical.</summary>
        public bool IsWithinHitWindow(int targetBeatIndex, TheatreDifficulty difficulty)
        {
            return musicStarted && clock.IsWithinHitWindow(MusicTimeSeconds, targetBeatIndex, difficulty);
        }

        private void ApplyLowPassCutoff(float cutoffHz)
        {
            if (lowPassFilter == null)
            {
                lowPassFilter = GetComponent<AudioLowPassFilter>();
            }

            if (lowPassFilter != null)
            {
                lowPassFilter.enabled = false;
                lowPassFilter.cutoffFrequency = cutoffHz;
            }
        }
    }
}
