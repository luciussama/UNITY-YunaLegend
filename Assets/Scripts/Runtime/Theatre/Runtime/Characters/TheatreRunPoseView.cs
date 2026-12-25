using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreRunPoseView : MonoBehaviour
    {
        [SerializeField] private PicnicYunaRigView normalRig;
        [SerializeField] private SpriteRenderer runRenderer;
        private float displayHeight;
        private bool heightLocked;

        public Sprite RunSprite => runRenderer != null ? runRenderer.sprite : null;
        public bool IsShowingRun => runRenderer != null && runRenderer.enabled;
        public float DisplayHeight => displayHeight;

        public void Bind(PicnicYunaRigView rig, SpriteRenderer pose)
        {
            normalRig = rig;
            runRenderer = pose;
            runRenderer.enabled = false;
        }

        public void Present(bool running, bool standing, float feetY)
        {
            if (normalRig == null || runRenderer == null || runRenderer.sprite == null)
            {
                return;
            }
            if (!heightLocked && !running && standing && normalRig.IsBuilt)
            {
                CaptureNormalHeight();
            }
            if (running && displayHeight <= 0f)
            {
                CaptureNormalHeight();
            }
            if (running)
            {
                heightLocked = true;
                float scale = displayHeight / runRenderer.sprite.bounds.size.y;
                runRenderer.transform.localScale = Vector3.one * scale;
                Vector3 position = transform.position;
                position.y = feetY - runRenderer.sprite.bounds.min.y * scale;
                position.x -= runRenderer.sprite.bounds.center.x * scale;
                runRenderer.transform.position = position;
            }
            normalRig.gameObject.SetActive(!running);
            runRenderer.enabled = running;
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
            var group = normalRig.GetComponentInChildren<SortingGroup>(true);
            if (group != null)
            {
                runRenderer.sortingLayerID = group.sortingLayerID;
                runRenderer.sortingOrder = group.sortingOrder;
            }
        }
    }
}
