using System.Collections.Generic;
using UnityEngine;

namespace YunaLegend.Brinquedao.Runtime
{
    internal static class PlaygroundProceduralAssets
    {
        private static readonly Dictionary<PrimitiveType, Mesh> BuiltinMeshes = new Dictionary<PrimitiveType, Mesh>();

        public static Mesh GetBuiltinMesh(PrimitiveType primitive)
        {
            if (BuiltinMeshes.TryGetValue(primitive, out Mesh cached) && cached != null)
            {
                return cached;
            }

            string asset = primitive == PrimitiveType.Sphere ? "New-Sphere.fbx"
                : primitive == PrimitiveType.Cylinder ? "New-Cylinder.fbx"
                : primitive == PrimitiveType.Capsule ? "New-Capsule.fbx"
                : "Cube.fbx";
            Mesh mesh = Resources.GetBuiltinResource<Mesh>(asset);
            if (mesh == null)
            {
                mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            }

            BuiltinMeshes[primitive] = mesh;
            return mesh;
        }

        public static Texture2D CreateRadialDiscTexture(float falloff, int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(1f - d, falloff);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }
    }
}
