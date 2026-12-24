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
        private TheatreActOneState previousPhase = TheatreActOneState.Entering;
        private float nextReport;

        public void Bind(Transform yuna)
        {
            player = yuna;
        }

        public void BindState(System.Func<TheatreActOneState> getState, System.Func<float> getAge)
        {
            state = getState;
            age = getAge;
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
            Vector3 closeTarget = new Vector3(player.position.x + TheatreMobileCameraFraming.TraversalLookAhead,
                TheatreRhythmRoute.Top(0) + 1.25f, -10f);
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
                view.orthographicSize = Mathf.Lerp(view.orthographicSize, size, ease);
                transform.position = Vector3.Lerp(transform.position, target, ease);
            }
            else
            {
                view.orthographicSize = closeSize;
                bool snap = phase == TheatreActOneState.Dialogue || previousPhase != phase;
                transform.position = snap ? closeTarget : Vector3.Lerp(transform.position, closeTarget, ease);
            }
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
    }
}
