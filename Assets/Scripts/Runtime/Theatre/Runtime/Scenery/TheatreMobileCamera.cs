using UnityEngine;
using YunaLegend.Theatre.Core;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreMobileCamera : MonoBehaviour
    {
        [SerializeField] private Transform player;
        private Camera view;
        private System.Func<TheatreActOneState> state;
        private System.Func<float> age;
        private System.Func<double> musicTime;
        private System.Func<bool> musicPlaying;
        private readonly BeatClock pulseClock = new BeatClock(BeatGrid.Official);
        private TheatreActOneState previousPhase = TheatreActOneState.Entering;
        private float nextReport;

        public void Bind(Transform yuna)
        {
            player = yuna;
        }

        public void BindState(System.Func<TheatreActOneState> getState, System.Func<float> getAge)
        {
            BindState(getState, getAge, null, null);
        }

        public void BindState(System.Func<TheatreActOneState> getState, System.Func<float> getAge,
            System.Func<double> getMusicTime, System.Func<bool> getMusicPlaying)
        {
            state = getState;
            age = getAge;
            musicTime = getMusicTime;
            musicPlaying = getMusicPlaying;
        }

        private void LateUpdate()
        {
            if (player == null)
            {
                return;
            }
            if (view == null)
            {
                view = GetComponent<Camera>();
            }
            TheatreActOneState phase = state != null ? state() : TheatreActOneState.Entering;
            float wideSize = Mathf.Max(7f, 12.5f / view.aspect);
            float closeSize = TheatreMobileCameraFraming.TraversalOrthoSize(view.aspect);
            Vector3 wideTarget = new Vector3(0f, 4.8f, -10f);
            // v4.2: a câmera fechada acompanha a altura do próximo apoio da
            // rota longa (antes era fixa no Top(0)); o enquadramento relativo
            // (topo + 1,25) é o mesmo do v4.1.
            int destination = TheatreRhythmRoute.NextIndex(player.position.x);
            Vector3 closeTarget = new Vector3(player.position.x + TheatreMobileCameraFraming.TraversalLookAhead,
                TheatreRhythmRoute.Top(destination) + 1.25f, -10f);
            if (phase == TheatreActOneState.Sliding || phase == TheatreActOneState.ActComplete)
            {
                closeTarget.y = player.position.y + 1.25f;
            }
            float ease = TheatreMobileCameraFraming.SmoothingFactor(Time.deltaTime);
            if (phase == TheatreActOneState.Entering)
            {
                view.orthographicSize = wideSize;
                transform.position = wideTarget;
            }
            else if (phase == TheatreActOneState.Approach)
            {
                float t = TheatreMobileCameraFraming.ApproachProgress(age != null ? age() : 0f);
                view.orthographicSize = Mathf.Lerp(wideSize, closeSize, t);
                transform.position = Vector3.Lerp(wideTarget, closeTarget, t);
            }
            else if (phase == TheatreActOneState.Falling || phase == TheatreActOneState.Disturbance)
            {
                bool mobile = Application.isMobilePlatform || (WebQaRuntime.Current.AutoPlay && Application.absoluteURL.Contains("qa_theatre_mobile=1"));
                float size = Mathf.Max(5.4f, (mobile ? 8.5f : 14f) / (2f * view.aspect));
                float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((7.9f - player.position.y) / 7f));
                Vector3 target = new Vector3(player.position.x + 1.1f, Mathf.Lerp(closeTarget.y, 2.2f, fall), -10f);
                if (Mathf.Abs(player.position.x) <= 12f)
                {
                    target = new Vector3(4.9f, 2.2f, -10f);
                    size = Mathf.Max(size, 7.6f / view.aspect);
                }
                view.orthographicSize = Mathf.Lerp(view.orthographicSize, size, ease);
                transform.position = Vector3.Lerp(transform.position, target, ease);
            }
            else
            {
                view.orthographicSize = closeSize;
                bool snap = phase == TheatreActOneState.Dialogue
                    || (previousPhase != phase && phase != TheatreActOneState.Sliding && phase != TheatreActOneState.ActComplete);
                transform.position = snap ? closeTarget : Vector3.Lerp(transform.position, closeTarget, ease);
            }
            if (phase == TheatreActOneState.Sliding && WebQaRuntime.Current.AutoPlay
                && Application.absoluteURL.Contains("qa_theatre_curtain_overview=1"))
            {
                var start = TheatreCurtainSlide.AtParameter(0f);
                var end = TheatreCurtainSlide.AtParameter(1f);
                view.orthographicSize = Mathf.Max(7f, (end.X - start.X + 6f) / (2f * view.aspect));
                transform.position = new Vector3((start.X + end.X) * 0.5f, (start.Y + end.Y) * 0.5f - 2f, -10f);
            }
            ApplyBeatPulse(phase);
            previousPhase = phase;
            if (phase == TheatreActOneState.Traversal && WebQaRuntime.Current.AutoPlay && Time.unscaledTime >= nextReport)
            {
                nextReport = Time.unscaledTime + 0.5f;
                int next = TheatreRhythmRoute.NextIndex(player.position.x);
                float ahead = transform.position.x + view.orthographicSize * view.aspect - player.position.x;
                float required = TheatreRhythmRoute.X(next) + TheatreRhythmRoute.SupportWidth(next) * 0.5f - player.position.x;
                WebQaRuntime.LogEvent("theatre_act1_camera", "ahead=" + ahead.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                    + ";required=" + required.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                    + ";width=" + (view.orthographicSize * 2f * view.aspect).ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                    + ";player_x=" + player.position.x.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        // v4.2: a tela inteira pulsa com a batida enquanto a música toca
        // (punch de zoom de até ~2% + balançada lateral sutil). Quando a
        // música para (queda/interrupção), o pulso some junto.
        private void ApplyBeatPulse(TheatreActOneState phase)
        {
            if (musicTime == null || musicPlaying == null || !musicPlaying())
            {
                return;
            }
            if (phase == TheatreActOneState.Disturbance || phase == TheatreActOneState.ActComplete)
            {
                return;
            }
            double t = musicTime();
            view.orthographicSize *= TheatreBeatPulse.OrthoScale(pulseClock, t);
            Vector3 position = transform.position;
            position.x += TheatreBeatPulse.SwayX(pulseClock, t);
            transform.position = position;
        }
    }
}
