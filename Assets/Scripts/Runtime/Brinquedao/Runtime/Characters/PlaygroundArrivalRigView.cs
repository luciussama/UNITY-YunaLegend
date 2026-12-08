using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Brinquedao.Core;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.Brinquedao.Runtime
{
    // UI adapter over the existing illustrated skeletal rig, with a private render layer.
    internal sealed class PlaygroundArrivalRigView : MonoBehaviour
    {
        private GameObject world;
        private Camera cameraView;
        private RenderTexture target;
        private PicnicYunaRigView rig;
        private RawImage image;
        public float TravelDistance { get; private set; }
        public Vector3 FrontContact { get; private set; }
        public Vector3 BackContact { get; private set; }
        public bool FrontPlanted { get; private set; }
        public bool BackPlanted { get; private set; }

        public RawImage Build(RectTransform parent)
        {
            var display = new GameObject("Yuna · caminhada esqueletal", typeof(RectTransform), typeof(RawImage));
            display.transform.SetParent(parent, false);
            image = display.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            world = new GameObject("Preview isolado · caminhada da chegada");
            world.transform.position = new Vector3(-100f, -100f, 0f);
            var actor = new GameObject("Rig articulado da Yuna");
            actor.transform.SetParent(world.transform, false);
            rig = actor.AddComponent<PicnicYunaRigView>();
            if (!rig.TryBuild())
            {
                Debug.LogError("Falha ao carregar rig da chegada.", this);
                return image;
            }
            foreach (Transform part in world.GetComponentsInChildren<Transform>()) part.gameObject.layer = 31;
            rig.ApplyPose(PlaygroundArrivalMotion.Evaluate(0f), 1, 1f, 0f);
            Renderer[] parts = actor.GetComponentsInChildren<Renderer>();
            Bounds bounds = parts[0].bounds;
            foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
            var cameraObject = new GameObject("Câmera privada da caminhada", typeof(Camera));
            cameraObject.transform.SetParent(world.transform, false);
            cameraView = cameraObject.GetComponent<Camera>();
            cameraView.enabled = false;
            cameraView.clearFlags = CameraClearFlags.SolidColor;
            cameraView.backgroundColor = Color.clear;
            cameraView.cullingMask = 1 << 31;
            cameraView.orthographic = true;
            cameraView.orthographicSize = bounds.size.y * 0.58f;
            cameraView.transform.position = new Vector3(bounds.center.x, bounds.center.y, -3f);
            target = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32);
            target.Create();
            cameraView.targetTexture = target;
            image.texture = target;
            return image;
        }

        public void Present(float elapsed, bool visible, bool moving = true)
        {
            if (image == null) return;
            image.enabled = visible;
            if (!visible || rig == null || !rig.IsBuilt) return;
            var parent = (RectTransform)image.rectTransform.parent;
            float pixels = (image.rectTransform.anchorMin.x - 0.26f) * parent.rect.width;
            TravelDistance = PlaygroundFootPlant.DistanceInRigUnits(pixels, image.rectTransform.rect.height, cameraView.orthographicSize);
            var front = PlaygroundFootPlant.Target(TravelDistance, true);
            var back = PlaygroundFootPlant.Target(TravelDistance, false);
            FrontPlanted = front.Planted;
            BackPlanted = back.Planted;
            rig.ApplyPose(PlaygroundArrivalMotion.EvaluateDistance(TravelDistance, elapsed, moving), 1, 1f, Time.unscaledDeltaTime, exactPose: false);
            FrontContact = rig.FrontFootContactPosition - world.transform.position + Vector3.right * TravelDistance;
            BackContact = rig.BackFootContactPosition - world.transform.position + Vector3.right * TravelDistance;
            cameraView.Render();
        }

        private void OnDestroy()
        {
            if (world != null) Destroy(world);
            if (target != null)
            {
                target.Release();
                Destroy(target);
            }
        }
    }
}
