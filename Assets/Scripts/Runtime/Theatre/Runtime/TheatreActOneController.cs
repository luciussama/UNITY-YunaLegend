using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>
    /// Adaptador fino do Ato I do Teatro: só fiação. Expõe a grade no
    /// Inspector, instancia o Core puro (<see cref="BeatClock"/> e
    /// <see cref="TheatreActOneMachine"/>), ancora o relógio no dspTime em
    /// que a música começa e traduz o tempo de áudio para o BeatClock.
    /// Nenhuma regra de gameplay vive aqui.
    /// </summary>
    public sealed class TheatreActOneController : MonoBehaviour
    {
        [Header("Grade oficial (medida da faixa aprovada)")]
        [SerializeField] private double beatPeriodSeconds = BeatGrid.OfficialBeatPeriodSeconds;

        [SerializeField] private int beatsPerBar = BeatGrid.OfficialBeatsPerBar;

        [Header("Música do ato (loop da Grande Peça)")]
        [SerializeField] private AudioSource musicSource;

        [Tooltip("Caminho Resources do clipe, sem extensão.")]
        [SerializeField] private string musicResourcePath = "TheatreAudio/a-grande-peca-tema-loop";

        private BeatClock clock;
        private double anchorDspTime;
        private bool musicStarted;

        public TheatreActOneMachine Machine { get; private set; }

        public TheatreActOneState State
        {
            get { return Machine != null ? Machine.State : TheatreActOneState.Entering; }
        }

        /// <summary>Tempo musical atual em segundos (0 antes de a música começar).</summary>
        public double MusicTimeSeconds
        {
            get { return musicStarted ? AudioSettings.dspTime - anchorDspTime : 0.0; }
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

        private void Awake()
        {
            Machine = new TheatreActOneMachine();
            clock = new BeatClock(new BeatGrid(beatPeriodSeconds, beatsPerBar, 0.0));

            if (musicSource == null)
            {
                musicSource = GetComponent<AudioSource>();
            }

            if (musicSource != null && musicSource.clip == null && !string.IsNullOrEmpty(musicResourcePath))
            {
                musicSource.clip = Resources.Load<AudioClip>(musicResourcePath);
                musicSource.loop = true;
            }
        }

        /// <summary>A maestrina levanta a batuta: começa a música e ancora a grade no dspTime.</summary>
        public bool StartMusic()
        {
            if (!Machine.TryStartMusic())
            {
                return false;
            }

            anchorDspTime = AudioSettings.dspTime;
            musicStarted = true;

            if (musicSource != null && musicSource.clip != null)
            {
                musicSource.Play();
            }

            return true;
        }

        public bool BeginTraversal()
        {
            return Machine.TryBeginTraversal();
        }

        public bool CompleteAct()
        {
            return Machine.TryComplete();
        }

        /// <summary>Consulta de janela de acerto já traduzida para o relógio musical.</summary>
        public bool IsWithinHitWindow(int targetBeatIndex, TheatreDifficulty difficulty)
        {
            return musicStarted && clock.IsWithinHitWindow(MusicTimeSeconds, targetBeatIndex, difficulty);
        }
    }
}
