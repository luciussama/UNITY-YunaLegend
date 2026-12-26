using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Textured cloth whose top vertices use the same pure curve as the rider.</summary>
    public sealed class TheatreCurtainView : MonoBehaviour
    {
        public const float ClothHeight = 2f;
        public const int Segments = 160;
        public Mesh ClothMesh => GetComponent<MeshFilter>().sharedMesh;
        public Texture VelvetTexture => GetComponent<MeshRenderer>().sharedMaterial.mainTexture;

        public static Mesh CreateClothMesh()
        {
            var vertices = new Vector3[(Segments + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[Segments * 6];
            float distance = 0f;
            Vector2 previous = default;
            for (int i = 0; i <= Segments; i++)
            {
                float t = i / (float)Segments;
                var sample = TheatreCurtainSlide.AtParameter(t);
                var top = new Vector2(sample.X, sample.Y);
                if (i > 0)
                {
                    distance += Vector2.Distance(previous, top);
                }
                previous = top;
                vertices[i * 2] = new Vector3(top.x, top.y, 0f);
                vertices[i * 2 + 1] = new Vector3(top.x, top.y - ClothHeight - 0.08f * Mathf.Sin(t * 48f), 0f);
                uv[i * 2] = new Vector2(distance / 2f, 1f);
                uv[i * 2 + 1] = new Vector2(distance / 2f, 0f);
                colors[i * 2] = Color.white;
                colors[i * 2 + 1] = Color.white;
                if (i < Segments)
                {
                    int v = i * 2;
                    int j = i * 6;
                    triangles[j] = v;
                    triangles[j + 1] = v + 2;
                    triangles[j + 2] = v + 1;
                    triangles[j + 3] = v + 1;
                    triangles[j + 4] = v + 2;
                    triangles[j + 5] = v + 3;
                }
            }
            var mesh = new Mesh { name = "TheatreCurtainCloth" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
