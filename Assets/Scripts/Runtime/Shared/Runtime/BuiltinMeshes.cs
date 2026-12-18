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
    /// </summary>
    public static class BuiltinMeshes
    {
        private static readonly Dictionary<PrimitiveType, Mesh> Cache = new Dictionary<PrimitiveType, Mesh>();

        public static Mesh Get(PrimitiveType type)
        {
            if (Cache.TryGetValue(type, out var cached) && cached != null)
            {
                return cached;
            }

            var mesh = Resources.GetBuiltinResource<Mesh>(BuiltinName(type));
            Cache[type] = mesh;
            return mesh;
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
            go.AddComponent<MeshRenderer>();
            return go;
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
