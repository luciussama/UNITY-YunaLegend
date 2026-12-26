using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Approved hanging pose: hand grip is the transform anchor, never the feet.</summary>
    public sealed class TheatreCurtainPoseView : MonoBehaviour
    {
        // Closed fists in the supplied image: midpoint near the upper-right edge.
        public static readonly Vector2 HandAnchorNormalized = new Vector2(0.875f, 0.975f);
        public const float HeadToFeetFraction = 0.92f;
        [SerializeField] private PicnicYunaRigView normalRig;
        [SerializeField] private SpriteRenderer poseRenderer;
        private float displayHeight;
        private bool heightLocked;
        public Sprite PoseSprite => poseRenderer != null ? poseRenderer.sprite : null;
        public bool IsShowing => poseRenderer != null && poseRenderer.enabled;
        public float DisplayBodyHeight => displayHeight;
        public Vector3 HandPosition => poseRenderer.transform.TransformPoint(LocalHandAnchor());

        public void Bind(PicnicYunaRigView rig, SpriteRenderer pose)
        {
            normalRig = rig;
            poseRenderer = pose;
            poseRenderer.enabled = false;
        }

        public void Present(bool hanging, bool standing, Vector2 grip, Vector2 tangent)
        {
            if (!heightLocked && standing && normalRig.IsBuilt)
            {
                CaptureNormalHeight();
            }
            if (hanging)
            {
                if (displayHeight <= 0f)
                {
                    CaptureNormalHeight();
                }
                heightLocked = true;
                float scale = displayHeight / (poseRenderer.sprite.bounds.size.y * HeadToFeetFraction);
                poseRenderer.transform.localScale = Vector3.one * scale;
                float angle = Mathf.Clamp(Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg * 0.6f, -30f, 30f);
                poseRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                Vector3 offset = poseRenderer.transform.TransformVector(LocalHandAnchor());
                poseRenderer.transform.position = new Vector3(grip.x, grip.y, 0f) - offset;
            }
            normalRig.gameObject.SetActive(!hanging);
            poseRenderer.enabled = hanging;
        }

        private Vector3 LocalHandAnchor()
        {
            Bounds bounds = poseRenderer.sprite.bounds;
            return new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, HandAnchorNormalized.x),
                Mathf.Lerp(bounds.min.y, bounds.max.y, HandAnchorNormalized.y), 0f);
        }

        private void CaptureNormalHeight()
        {
            bool found = false;
            Bounds bounds = default;
            foreach (Renderer renderer in normalRig.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy
                    || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                {
                    continue;
                }
                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            if (found)
            {
                displayHeight = bounds.size.y;
            }
        }
    }
}
