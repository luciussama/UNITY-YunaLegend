using UnityEngine;
using YunaLegend.Qa.Runtime;
namespace YunaLegend.Theatre.Runtime
{
    [DefaultExecutionOrder(-100)]
    public sealed class TheatreDanceAudio : MonoBehaviour
    {
        [SerializeField] private string musicResourcePath = "TheatreAudio/grande-peca-pop-rock-v2";
        private AudioSource source;
        private double anchor;
        private double pausedAt = -1;
        public double MusicTime => System.Math.Max(0, (pausedAt >= 0 ? pausedAt : AudioSettings.dspTime) - anchor);
        public void Begin()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.clip = Resources.Load<AudioClip>(musicResourcePath);
            if (source.clip == null)
            {
                throw new System.InvalidOperationException("Dance music is missing.");
            }
            source.playOnAwake = false;
            source.loop = false;
            anchor = AudioSettings.dspTime + 0.25;
            source.PlayScheduled(anchor);
            WebQaRuntime.LogEvent("theatre_dance_audio", "resource=" + musicResourcePath
                + ";duration=" + source.clip.length + ";loop=false;scheduled=true");
        }
        private void Update()
        {
            if (source == null)
            {
                return;
            }
            if (Time.timeScale == 0 && pausedAt < 0)
            {
                pausedAt = AudioSettings.dspTime;
                source.Pause();
            }
            else if (Time.timeScale > 0 && pausedAt >= 0)
            {
                anchor += AudioSettings.dspTime - pausedAt;
                pausedAt = -1;
                source.UnPause();
            }
        }
    }
}
