using UnityEngine;

namespace YunaLegend.City.Runtime
{
    /// <summary>Warm lenses and road illumination anchored to the approved vintage car mesh.</summary>
    public sealed class CityCarLightsView
    {
        private static Mesh _lensMesh;
        private readonly Light[] _lights = new Light[2];

        public CityCarLightsView(Transform parent, float modelScale)
        {
            var root = new GameObject("CarHeadlights").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * modelScale;
            Texture2D albedo = Resources.Load<Texture2D>("CityProps/prop_vintage_car_albedo");
            Material glass = CityMeshAssets.CreateLitMaterial(
                new Color(0.32f, 0.30f, 0.25f),
                mainTex: albedo,
                smoothness: 0.7f,
                emission: new Color(1f, 0.90f, 0.70f));
            glass.SetTexture("_EmissionMap", albedo);

            for (int i = 0; i < _lights.Length; i++)
            {
                // OBJ front is +Z; the car's +90 degree rotation maps it to parent +X.
                float side = i == 0 ? -1f : 1f;
                Vector3 lensPosition = new Vector3(0.934f, 0.443f, side * 0.394f);
                CityMeshAssets.CreateMeshPart(
                    "HeadlightLens_" + i, root, GetLensMesh(), glass,
                    lensPosition, Vector3.one, castShadows: false);

                var lightRoot = new GameObject("HeadlightBeam_" + i).transform;
                lightRoot.SetParent(root, false);
                lightRoot.localPosition = lensPosition + Vector3.right * 0.08f;
                lightRoot.localRotation = Quaternion.Euler(12f, 90f, 0f);
                Light light = lightRoot.gameObject.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.88f, 0.58f);
                light.range = 7.75f * modelScale;
                light.spotAngle = 54f;
                light.innerSpotAngle = 28f;
                light.shadows = LightShadows.None;
                _lights[i] = light;
            }

            SetIntensity(10.5f);
        }

        private static Mesh GetLensMesh()
        {
            if (_lensMesh != null)
            {
                return _lensMesh;
            }

            const int segments = 32;
            const float radius = 0.0525f;
            // Reuse the painted headlamp glass and rim already present in the approved car atlas.
            Vector2 uvCenter = new Vector2(717f / 1024f, 1f - 325f / 1024f);
            var vertices = new Vector3[segments + 1];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 3];
            vertices[0] = new Vector3(0.012f, 0f, 0f);
            uv[0] = uvCenter;

            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float y = Mathf.Cos(angle);
                float z = Mathf.Sin(angle);
                vertices[i + 1] = new Vector3(0f, y * radius, z * radius);
                uv[i + 1] = uvCenter + new Vector2(z, y) * 0.0165f;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % segments + 1;
            }

            _lensMesh = new Mesh
            {
                name = "VintageCarPaintedHeadlampGlass"
            };
            _lensMesh.vertices = vertices;
            _lensMesh.uv = uv;
            _lensMesh.triangles = triangles;
            _lensMesh.RecalculateNormals();
            _lensMesh.RecalculateBounds();
            return _lensMesh;
        }

        public void SetIntensity(float intensity)
        {
            foreach (Light light in _lights)
            {
                light.intensity = intensity * 0.5f;
            }
        }
    }
}
