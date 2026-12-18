using System.Collections.Generic;
using UnityEngine;

namespace YunaLegend.Shared.Runtime
{
    /// <summary>
    /// WebGL-safe access to Unity's built-in primitive meshes.
    /// GameObject.CreatePrimitive also adds a Collider component; on WebGL the
    /// collider classes can be stripped when nothing else references them, which
    /// breaks the primitive creation at runtime. Loading the built-in mesh
    /// directly avoids that: visuals are built from MeshFilter + MeshRenderer
    /// only, and colliders are added explicitly where gameplay needs them.
    ///
    /// The builtin Sphere/Capsule/Plane meshes have different bounds than the
    /// ones CreatePrimitive creates (Sphere builtin is 2x2x2, Capsule 2x4x2,
    /// Plane 1x1), so Get normalizes bounds to the classic CreatePrimitive
    /// sizes and CreateVisual applies the equivalent default material.
    /// </summary>
    public static class BuiltinMeshes
    {
        private static readonly Dictionary<PrimitiveType, Mesh> Cache = new Dictionary<PrimitiveType, Mesh>();
        private static Material cachedDefaultMaterial;

        public static Mesh Get(PrimitiveType type)
        {
            if (Cache.TryGetValue(type, out var cached) && cached != null)
            {
                return cached;
            }

            var source = Resources.GetBuiltinResource<Mesh>(BuiltinName(type));
            var mesh = NormalizeToPrimitiveBounds(type, source);
            Cache[type] = mesh;
            return mesh;
        }

        /// <summary>
        /// Default material equivalent to the one CreatePrimitive assigns
        /// (white Lit). Without it, primitives with no explicit material
        /// render magenta under URP.
        /// </summary>
        public static Material DefaultMaterial
        {
            get
            {
                if (cachedDefaultMaterial == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    cachedDefaultMaterial = new Material(shader) { name = "Lit" };
                    // CreatePrimitive's default material is mid-grey, not white.
                    var grey = new Color(0.5f, 0.5f, 0.5f, 1f);
                    if (cachedDefaultMaterial.HasProperty("_BaseColor"))
                    {
                        cachedDefaultMaterial.SetColor("_BaseColor", grey);
                    }
                    if (cachedDefaultMaterial.HasProperty("_Color"))
                    {
                        cachedDefaultMaterial.SetColor("_Color", grey);
                    }
                }

                return cachedDefaultMaterial;
            }
        }

        public static GameObject CreateVisual(string name, PrimitiveType type, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = Get(type);
            go.AddComponent<MeshRenderer>().sharedMaterial = DefaultMaterial;
            return go;
        }

        /// <summary>
        /// Bounds size GameObject.CreatePrimitive produced per type. The
        /// builtin Cylinder already matches (1x2x1); only its tessellation
        /// differs (124 vs 88 vertices), with identical silhouette and size.
        /// </summary>
        public static Vector3 PrimitiveBoundsSize(PrimitiveType type)
        {
            switch (type)
            {
                case PrimitiveType.Sphere:
                    return new Vector3(1f, 1f, 1f);
                case PrimitiveType.Capsule:
                    return new Vector3(1f, 2f, 1f);
                case PrimitiveType.Cylinder:
                    return new Vector3(1f, 2f, 1f);
                case PrimitiveType.Plane:
                    return new Vector3(10f, 0f, 10f);
                case PrimitiveType.Quad:
                    return new Vector3(1f, 1f, 0f);
                default:
                    return new Vector3(1f, 1f, 1f);
            }
        }

        private static Mesh NormalizeToPrimitiveBounds(PrimitiveType type, Mesh source)
        {
            if (source == null)
            {
                return null;
            }

            Vector3 target = PrimitiveBoundsSize(type);
            Vector3 size = source.bounds.size;
            if (Mathf.Abs(size.x - target.x) < 0.0001f &&
                Mathf.Abs(size.y - target.y) < 0.0001f &&
                Mathf.Abs(size.z - target.z) < 0.0001f)
            {
                return source;
            }

            var clone = Object.Instantiate(source);
            clone.name = type.ToString();
            var scale = new Vector3(
                size.x > 0f ? target.x / size.x : 1f,
                size.y > 0f ? target.y / size.y : 1f,
                size.z > 0f ? target.z / size.z : 1f);
            Vector3[] vertices = clone.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = Vector3.Scale(vertices[i], scale);
            }

            clone.vertices = vertices;
            clone.RecalculateBounds();
            return clone;
        }

        private static string BuiltinName(PrimitiveType type)
        {
            switch (type)
            {
                case PrimitiveType.Sphere:
                    return "Sphere.fbx";
                case PrimitiveType.Capsule:
                    return "Capsule.fbx";
                case PrimitiveType.Cylinder:
                    return "Cylinder.fbx";
                case PrimitiveType.Plane:
                    return "Plane.fbx";
                case PrimitiveType.Quad:
                    return "Quad.fbx";
                default:
                    return "Cube.fbx";
            }
        }
    }
}
