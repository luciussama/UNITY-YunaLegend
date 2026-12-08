using UnityEngine;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Runtime
{
    // Painted shoe/sole strokes stay behind the real legs and disappear outside a grounded run.
    internal sealed class PlaygroundSpeedFeetView : MonoBehaviour
    {
        private const int Segments = 28;
        private const int StrokeCount = 4;
        private Mesh mesh;
        private Material material;
        private MeshRenderer view;
        private Vector3[] vertices;
        private Color[] colors;
        private int facing = 1;

        public void Build(Transform actor)
        {
            transform.SetParent(actor, false);
            transform.localPosition = new Vector3(0f, 0f, 0.035f);
            vertices = new Vector3[StrokeCount * (Segments + 1) * 2];
            colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[StrokeCount * Segments * 6];
            int triangle = 0;
            for (int stroke = 0; stroke < StrokeCount; stroke++)
            for (int segment = 0; segment <= Segments; segment++)
            {
                int v = (stroke * (Segments + 1) + segment) * 2;
                uv[v] = new Vector2(segment / (float)Segments, 0f);
                uv[v + 1] = new Vector2(segment / (float)Segments, 1f);
                if (segment == Segments) continue;
                indices[triangle++] = v;
                indices[triangle++] = v + 2;
                indices[triangle++] = v + 1;
                indices[triangle++] = v + 1;
                indices[triangle++] = v + 2;
                indices[triangle++] = v + 3;
            }
            mesh = new Mesh { name = "Pinceladas dos sapatinhos · corrida em oito" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.uv = uv;
            mesh.triangles = indices;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = gameObject.AddComponent<MeshRenderer>();
            material = new Material(Shader.Find("Sprites/Default"));
            view.sharedMaterial = material;
            view.sortingOrder = 9;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.enabled = false;
        }

        public void Present(PlaygroundRun run, float signedDistance, bool traversal)
        {
            if (view == null) return;
            float weight = PlaygroundSpeedFeet.Weight(run.Speed, run.Grounded, traversal, run.Lost);
            view.enabled = weight > 0.001f;
            if (!view.enabled) return;
            facing = PlaygroundMomentum.Facing(run.Speed, facing);
            float phase = PlaygroundSpeedFeet.Phase(signedDistance);
            for (int stroke = 0; stroke < StrokeCount; stroke++)
            {
                bool sole = stroke >= 2;
                int shoe = stroke % 2;
                Color paint = sole ? new Color(1f, 0.89f, 0.73f) : new Color(0.76f, 0.27f, 0.40f);
                for (int segment = 0; segment <= Segments; segment++)
                {
                    float t = segment / (float)Segments;
                    float envelope = Mathf.Sin(t * Mathf.PI);
                    float p = phase + shoe * 0.5f - 0.60f * (1f - t);
                    PlaygroundSpeedFeetSample sample = PlaygroundSpeedFeet.Sample(p, facing);
                    float width = (sole ? 0.012f : 0.039f) * envelope * Mathf.Lerp(0.65f, 1f, weight);
                    var point = new Vector3(sample.X, sample.Y, sole ? -0.002f : 0f);
                    var normal = new Vector3(-sample.TangentY, sample.TangentX, 0f);
                    if (sole) point -= normal * 0.012f;
                    int index = (stroke * (Segments + 1) + segment) * 2;
                    vertices[index] = point - normal * width;
                    vertices[index + 1] = point + normal * width;
                    paint.a = weight * envelope * (sole ? 0.47f : 0.43f);
                    colors[index] = paint;
                    colors[index + 1] = paint;
                }
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
