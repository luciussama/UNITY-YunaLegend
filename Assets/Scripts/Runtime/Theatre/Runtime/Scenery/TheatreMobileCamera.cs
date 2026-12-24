using UnityEngine;
using YunaLegend.Picnic.Core;
using YunaLegend.Theatre.Core;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Reuses the shared pure mobile framing, retaining the desktop stage composition.</summary>
    public sealed class TheatreMobileCamera : MonoBehaviour
    {
        [SerializeField] private Transform player;
        private Camera stageCamera;
        private bool snapped;

        public void Bind(Transform yuna)
        {
            player = yuna;
        }

        private void LateUpdate()
        {
            bool qaMobile = WebQaRuntime.Current.AutoPlay && Application.absoluteURL.Contains("qa_theatre_mobile=1");
            if (player == null || (!Application.isMobilePlatform && !qaMobile))
            {
                return;
            }
            if (stageCamera == null)
            {
                stageCamera = GetComponent<Camera>();
            }
            int next = TheatreRhythmRoute.NextIndex(player.position.x);
            float halfSupport = TheatreRhythmRoute.SupportWidth(next) * 0.5f;
            var landing = new PicnicCameraLanding(TheatreRhythmRoute.X(next) + 12f - halfSupport,
                TheatreRhythmRoute.X(next) + 12f + halfSupport, TheatreRhythmRoute.Top(next));
            PicnicMobileCameraFrame frame = PicnicMobileCameraFraming.Evaluate(
                player.position.x + 12f, 1.6f, 24f, stageCamera.aspect, 1, landing);
            float width = TheatreMobileCameraFraming.WorldWidth(stageCamera.aspect, frame.WorldWidth);
            stageCamera.orthographicSize = width / (2f * stageCamera.aspect);
            float targetY = TheatreMobileCameraFraming.TargetY(stageCamera.aspect, frame.TargetY, frame.WorldHeight);
            Vector3 target = new Vector3(frame.CenterX - 12f, targetY, transform.position.z);
            Vector3 position = snapped
                ? Vector3.Lerp(transform.position, target, TheatreMobileCameraFraming.SmoothingFactor(Time.deltaTime))
                : target;
            position.x = TheatreMobileCameraFraming.ConstrainCenter(position.x, player.position.x,
                TheatreRhythmRoute.X(next) + halfSupport, width);
            transform.position = position;
            snapped = true;
        }
    }
}
