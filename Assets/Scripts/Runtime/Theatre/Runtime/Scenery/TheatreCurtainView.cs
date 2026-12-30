using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Approved folded rope border and tiled velvet share the rider's fixed curve.</summary>
    public sealed class TheatreCurtainView : MonoBehaviour
    {
        public const float ClothBottomY = -12f;
        public const float TopTileWidth = 8f;
        public const float TopHeight = TopTileWidth * 512f / 1600f;
        public const float RopeFromTop = TopHeight * 0.225f;
        public const int Segments = 320;
        public const int Rows = 8;
        public Mesh ClothMesh => GetComponent<MeshFilter>().sharedMesh;
        public Texture VelvetTexture => GetComponent<MeshRenderer>().sharedMaterial.mainTexture;

        public static Mesh CreateClothMesh() => CreateMesh(false);
        public static Mesh CreateTopMesh() => CreateMesh(true);

        private static Mesh CreateMesh(bool border)
        {
            const int rows = Rows;
            var vertices = new Vector3[(Segments + 1) * (rows + 1)];
            var uv = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[Segments * rows * 6];
            float distance = 0f;
            Vector2 previous = default;
            for (int i = 0; i <= Segments; i++)
            {
                float t = i / (float)Segments;
                var sample = TheatreCurtainSlide.AtParameter(t);
                var grip = new Vector2(sample.X, sample.Y);
                if (i > 0)
                {
                    distance += Vector2.Distance(previous, grip);
                }
                previous = grip;
                float top = grip.y + (border ? RopeFromTop : 0f);
                float bottom = border ? top - TopHeight : ClothBottomY;
                for (int row = 0; row <= rows; row++)
                {
                    float v = row / (float)rows;
                    int index = i * (rows + 1) + row;
                    float y = Mathf.Lerp(top, bottom, v);
                    vertices[index] = new Vector3(grip.x, y, 0f);
                    uv[index] = border ? new Vector2(distance / TopTileWidth, 1f - v)
                        : new Vector2(distance / TopTileWidth, 1f - v);
                    float alpha = border ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, v)) : 1f;
                    colors[index] = new Color(1f, 1f, 1f, alpha);
                    if (i == Segments || row == rows)
                    {
                        continue;
                    }
                    int next = index + rows + 1;
                    int j = (i * rows + row) * 6;
                    triangles[j] = index;
                    triangles[j + 1] = next;
                    triangles[j + 2] = index + 1;
                    triangles[j + 3] = index + 1;
                    triangles[j + 4] = next;
                    triangles[j + 5] = next + 1;
                }
            }
            var mesh = new Mesh { name = border ? "TheatreCurtainFoldedRope" : "TheatreCurtainCloth" };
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
