using UnityEngine;

namespace YunaLegend.Brinquedao.Runtime
{
    // Camera presentation only: never participates in physics or input.
    [DefaultExecutionOrder(31000)]
    internal sealed class PlaygroundBackdropView : MonoBehaviour
    {
        private const float Distance = 90f;
        private Camera view;
        private Transform panel;
        private Material material;
        private Mesh mesh;
        private float imageAspect;

        public void Build(Camera camera)
        {
            view = camera;
            Material source = Resources.Load<Material>("BrinquedaoBackdrop/ConservatoryBackdropV1");
            if (source == null || source.mainTexture == null)
            {
                Debug.LogError("Brinquedão: panorama ilustrado ausente.", this);
                return;
            }
            material = new Material(source);
            imageAspect = source.mainTexture.width / (float)source.mainTexture.height;
            mesh = new Mesh
            {
                name = "Fundo pintado sem colisores",
                vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
                },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                triangles = new[] { 0, 2, 1, 2, 3, 1 }
            };
            mesh.RecalculateBounds();
            var root = new GameObject("Salão ilustrado · fundo", typeof(MeshFilter), typeof(MeshRenderer));
            panel = root.transform;
            panel.SetParent(view.transform, false);
            panel.localPosition = Vector3.forward * Distance;
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            LateUpdate();
        }

        public void Sync()
        {
            if (panel == null || view == null) return;
            float halfHeight = view.orthographic ? view.orthographicSize
                : Distance * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * 0.5f);
            float height = 2f * halfHeight * Mathf.Max(1f, view.aspect / imageAspect) * 1.06f;
            panel.localScale = new Vector3(height * imageAspect, height, 1f);
            material.SetTextureOffset("_BaseMap", new Vector2(view.transform.position.x * 0.0015f + 0.25f, 0f));
        }

        private void LateUpdate() => Sync();

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (mesh != null) Destroy(mesh);
        }
    }
}
