using UnityEngine;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Runtime
{
    [DefaultExecutionOrder(31001)]
    internal sealed class PlaygroundTrampolineView : MonoBehaviour
    {
        private PlaygroundTrampolineSpec spec;
        private Camera view;
        private Mesh mesh;
        private Material material;
        private Vector3[] rest;
        private Vector3[] vertices;
        private float[] weights;
        private float contactTime = float.NegativeInfinity;
        private bool touching;

        public void Build(PlaygroundTrampolineSpec description)
        {
            spec = description;
            Texture2D art = Resources.Load<Texture2D>("BrinquedaoTrampolines/trampoline-rectangular-v1");
            if (art == null)
            {
                Debug.LogError("Arte do trampolim retangular ausente.", this);
                return;
            }
            material = new Material(Shader.Find("Sprites/Default"));
            material.mainTexture = art;
            const int columns = 40;
            const int rows = 16;
            rest = new Vector3[(columns + 1) * (rows + 1)];
            vertices = new Vector3[rest.Length];
            weights = new float[rest.Length];
            var uv = new Vector2[rest.Length];
            var colors = new Color32[rest.Length];
            var indices = new int[columns * rows * 6];
            float scale = spec.Width / 753f;
            int index = 0;
            for (int row = 0; row <= rows; row++)
            for (int column = 0; column <= columns; column++)
            {
                int v = row * (columns + 1) + column;
                float x = 810f * column / columns;
                float y = 320f * row / rows;
                rest[v] = new Vector3((x - 400f) * scale, (94f - y) * scale, 0f);
                vertices[v] = rest[v];
                weights[v] = PlaygroundTrampolineSurface.MembraneWeight(x, y);
                uv[v] = new Vector2(column / (float)columns, 1f - row / (float)rows);
                colors[v] = new Color32(255, 255, 255, 255);
                if (row == rows || column == columns) continue;
                int next = v + columns + 1;
                indices[index++] = v;
                indices[index++] = v + 1;
                indices[index++] = next;
                indices[index++] = next;
                indices[index++] = v + 1;
                indices[index++] = next + 1;
            }
            mesh = new Mesh { name = "Trampolim ilustrado · lona flexível", vertices = vertices, uv = uv, colors32 = colors, triangles = indices };
            mesh.MarkDynamic();
            mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 6;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void BindCamera(Camera camera) => view = camera;

        public void Present(PlaygroundRun run)
        {
            if (mesh == null) return;
            float reach = spec.RollDegrees == 0f ? Mathf.Max(0.7f, spec.Width * 0.36f) : 0.8f;
            bool contact = Mathf.Abs(run.X - spec.Station) < reach &&
                Mathf.Abs(run.Y - PlaygroundCourse.Height(spec.Station)) < 0.4f;
            if (run.Time < contactTime || run.Time == 0f)
            {
                contactTime = float.NegativeInfinity;
                touching = false;
            }
            if (contact && !touching) contactTime = run.Time - PlaygroundRun.StepSeconds;
            touching = contact;
            float compression = PlaygroundTrampolineSurface.Compression(run.Time - contactTime);
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = rest[i] - Vector3.up * (compression * weights[i]);
            mesh.vertices = vertices;
        }

        private void LateUpdate()
        {
            if (view != null) transform.rotation = view.transform.rotation * Quaternion.Euler(0f, 0f, spec.RollDegrees);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
