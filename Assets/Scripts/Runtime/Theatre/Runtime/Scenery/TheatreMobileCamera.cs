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
            bool wide = phase == TheatreActOneState.Entering;
            bool falling = phase == TheatreActOneState.Falling || phase == TheatreActOneState.Disturbance;
            bool mobile = Application.isMobilePlatform || (WebQaRuntime.Current.AutoPlay && Application.absoluteURL.Contains("qa_theatre_mobile=1"));
            float width = mobile ? 8.5f : 14f;
            float size = wide ? Mathf.Max(7f, 12.5f / view.aspect) : Mathf.Max(5.4f, width / (2f * view.aspect));
            float centerY = falling ? Mathf.Lerp(4.8f, 2.2f, Mathf.Clamp01((7.9f - player.position.y) / 7f)) : 4.8f;
            Vector3 target = new Vector3(wide ? 0f : Mathf.Clamp(player.position.x + 1.2f, -7f, 7f), centerY, -10f);
            float ease = 1f - Mathf.Exp(-5f * Time.deltaTime);
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, size, ease);
            transform.position = Vector3.Lerp(transform.position, target, ease);
        }
    }
}
