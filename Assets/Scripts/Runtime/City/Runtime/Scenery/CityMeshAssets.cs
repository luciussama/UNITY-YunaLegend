using UnityEngine;
using UnityEngine.Rendering;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// WebGL-safe mesh & URP material factory for Phase 08 (City_Gameplay).
    /// Avoids GameObject.CreatePrimitive to prevent WebGL collider stripping errors.
    /// </summary>
    public static class CityMeshAssets
    {
        private static Mesh _cubeMesh;
        private static Mesh _sphereMesh;
        private static Mesh _cylinderMesh;
        private static Mesh _capsuleMesh;
        private static Mesh _quadMesh;

        public static Mesh Cube => _cubeMesh != null ? _cubeMesh : (_cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx"));
        public static Mesh Sphere => _sphereMesh != null ? _sphereMesh : (_sphereMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"));
        public static Mesh Cylinder => _cylinderMesh != null ? _cylinderMesh : (_cylinderMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"));
        public static Mesh Capsule => _capsuleMesh != null ? _capsuleMesh : (_capsuleMesh = Resources.GetBuiltinResource<Mesh>("Capsule.fbx"));
        public static Mesh Quad => _quadMesh != null ? _quadMesh : (_quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx"));

        public static GameObject CreateMeshPart(
            string name,
            Transform parent,
            Mesh mesh,
            Material material,
            Vector3 localPosition,
            Vector3 localScale,
            Quaternion? localRotation = null,
            bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            go.transform.localScale = localScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        public static Material CreateLitMaterial(
            Color color,
            Texture2D mainTex = null,
            float smoothness = 0.25f,
            Color? emission = null,
            Texture2D normalMap = null,
            float bumpScale = 1.0f,
            Vector2? tiling = null,
            float metallic = 0f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Sprites/Default");

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
            }

            if (normalMap != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normalMap);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
            }

            if (tiling.HasValue)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
                if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", tiling.Value);
                if (mat.HasProperty("_BumpMap")) mat.SetTextureScale("_BumpMap", tiling.Value);
            }

            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (emission.HasValue && emission.Value.maxColorComponent > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", emission.Value);
                }
            }

            return mat;
        }

        public static Material LoadCityPbrMaterial(
            string slug,
            Color tint,
            Vector2 tiling,
            float smoothness = 0.30f,
            float bumpScale = 1.20f)
        {
            Texture2D albedo = Resources.Load<Texture2D>("CityMaterials/city_" + slug + "_albedo");
            Texture2D normal = Resources.Load<Texture2D>("CityMaterials/city_" + slug + "_normal");
            return CreateLitMaterial(
                tint,
                mainTex: albedo,
                smoothness: smoothness,
                normalMap: normal,
                bumpScale: bumpScale,
                tiling: tiling);
        }

        public static GameObject TryInstantiatePropModel(
            string slug,
            Transform parent,
            float scale,
            Color tint,
            float smoothness = 0.24f,
            float yawOffsetDegrees = 0f,
            Color? emission = null)
        {
            GameObject prefab = Resources.Load<GameObject>("CityProps/" + slug);
            if (prefab == null)
            {
                return null;
            }

            Texture2D albedo = Resources.Load<Texture2D>("CityProps/" + slug + "_albedo");
            Material mat = CreateLitMaterial(tint, mainTex: albedo, smoothness: smoothness, emission: emission);

            GameObject instance = Object.Instantiate(prefab, parent);
            instance.name = slug;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(0f, yawOffsetDegrees, 0f);
            instance.transform.localScale = Vector3.one * scale;

            var renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = mat;
            }

            return instance;
        }

        public static Material CreateTransparentMaterial(Color color, Texture2D mainTex = null, bool unlit = true)
        {
            Shader shader = unlit
                ? (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"))
                : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

            var mat = new Material(shader);
            ConfigureTransparent(mat, color);
            if (mainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
            }

            return mat;
        }

        public static void SetMaterialAlpha(Material mat, float alpha)
        {
            if (mat == null) return;

            bool transparent = alpha < 0.98f;
            if (transparent)
            {
                ConfigureTransparent(mat, GetBaseColorWithAlpha(mat, alpha));
            }
            else
            {
                ConfigureOpaque(mat, GetBaseColorWithAlpha(mat, 1f));
            }
        }

        private static Color GetBaseColorWithAlpha(Material mat, float alpha)
        {
            Color c = mat.HasProperty("_BaseColor")
                ? mat.GetColor("_BaseColor")
                : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);
            c.a = alpha;
            return c;
        }

        private static void ConfigureTransparent(Material mat, Color color)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        private static void ConfigureOpaque(Material mat, Color color)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Geometry;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }
    }
}
