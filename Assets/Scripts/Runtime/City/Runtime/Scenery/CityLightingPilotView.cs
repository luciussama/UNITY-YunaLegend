using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.City.Runtime
{
    /// <summary>Opt-in review adapter. No scene or production lighting is changed without the QA flag.</summary>
    public sealed class CityLightingPilotView
    {
        private sealed class FadingSurface
        {
            public MeshRenderer Renderer;
            public int LightmapIndex;
            public bool Transparent;
        }

        private const int BakedLayer = 30;
        private readonly List<FadingSurface> _fadingSurfaces = new List<FadingSurface>();
        private readonly List<Renderer> _actors = new List<Renderer>();
        private readonly List<Light> _sources = new List<Light>();
        private readonly List<Light> _accents = new List<Light>();
        private readonly List<float> _baseIntensities = new List<float>();

        private CityLightingPilotView()
        {
        }

        public static CityLightingPilotView TryApply(Transform stage)
        {
            if (!CityLightingPilotPolicy.IsRequested(WebQaRuntime.Current.Enabled, Application.absoluteURL))
            {
                return null;
            }

            CityLightingPilotData data = Resources.Load<CityLightingPilotData>("CityLightingPilot");
            if (data == null || data.Lightmaps == null || data.Lightmaps.Length == 0)
            {
                Debug.LogError("[QA_EVENT] city_lighting_pilot missing_bake_data");
                return null;
            }

            var maps = new LightmapData[data.Lightmaps.Length];
            for (int i = 0; i < maps.Length; i++)
            {
                maps[i] = new LightmapData { lightmapColor = data.Lightmaps[i] };
            }

            LightmapSettings.lightmapsMode = LightmapsMode.NonDirectional;
            LightmapSettings.lightmaps = maps;
            LightmapSettings.lightProbes = data.ProbeAsset;
            LightProbes.Tetrahedralize();
            var view = new CityLightingPilotView();
            var bindings = new Dictionary<string, Queue<MeshRenderer>>();
            foreach (MeshRenderer candidate in stage.GetComponentsInChildren<MeshRenderer>())
            {
                if (!IsBakedCandidate(stage, candidate))
                {
                    continue;
                }

                string path = GetPath(stage, candidate.transform);
                if (!bindings.TryGetValue(path, out Queue<MeshRenderer> queue))
                {
                    queue = new Queue<MeshRenderer>();
                    bindings.Add(path, queue);
                }

                queue.Enqueue(candidate);
            }

            int applied = 0;
            foreach (CityLightingPilotData.Surface surface in data.Surfaces)
            {
                if (!bindings.TryGetValue(surface.Path, out Queue<MeshRenderer> queue) || queue.Count == 0)
                {
                    Debug.LogError("[QA_EVENT] city_lighting_pilot missing_surface=" + surface.Path);
                    continue;
                }

                MeshRenderer renderer = queue.Dequeue();
                Transform target = renderer.transform;
                MeshFilter filter = target.GetComponent<MeshFilter>();
                target.gameObject.layer = BakedLayer;
                filter.sharedMesh = surface.Mesh;
                renderer.lightmapIndex = surface.LightmapIndex;
                renderer.lightmapScaleOffset = surface.ScaleOffset;
                if (surface.Path.Contains("/Buildings/"))
                {
                    view._fadingSurfaces.Add(new FadingSurface
                    {
                        Renderer = renderer,
                        LightmapIndex = surface.LightmapIndex
                    });
                }

                applied++;
            }

            foreach (string path in data.LightPaths)
            {
                Light source = stage.Find(path).GetComponent<Light>();
                source.cullingMask &= ~(1 << BakedLayer);
                var go = new GameObject("BakedRouteAccent");
                go.transform.SetParent(source.transform, false);
                Light accent = go.AddComponent<Light>();
                accent.type = source.type;
                accent.range = source.range;
                accent.color = source.color;
                accent.shadows = LightShadows.None;
                accent.cullingMask = 1 << BakedLayer;
                accent.intensity = 0f;
                accent.enabled = false;
                view._sources.Add(source);
                view._accents.Add(accent);
                view._baseIntensities.Add(source.intensity);
            }

            foreach (Renderer renderer in stage.GetComponentsInChildren<Renderer>())
            {
                if (renderer.lightmapIndex >= 0 && renderer.lightmapIndex < maps.Length)
                {
                    continue;
                }

                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                string path = GetPath(stage, renderer.transform);
                if (path.StartsWith("Yuna_5Anos_3D/") || path.StartsWith("CityPedestrians/")
                    || path.StartsWith("Nanda_BlueFairy/") || path.Contains("StreetBlockers/"))
                {
                    view._actors.Add(renderer);
                }
            }
            Debug.Log("[QA_EVENT] city_lighting_pilot surfaces=" + applied + " maps=" + maps.Length);
            return view;
        }

        public void Sync()
        {
            foreach (FadingSurface surface in _fadingSurfaces)
            {
                Material material = surface.Renderer.sharedMaterial;
                bool transparent = material.HasProperty("_Surface") && material.GetFloat("_Surface") > 0.5f;
                if (transparent == surface.Transparent)
                {
                    continue;
                }

                surface.Transparent = transparent;
                surface.Renderer.lightmapIndex = transparent ? -1 : surface.LightmapIndex;
                surface.Renderer.gameObject.layer = transparent ? 0 : BakedLayer;
                surface.Renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            }

            foreach (Renderer actor in _actors)
            {
                if (actor == null)
                {
                    continue;
                }

                Vector3 p = actor.bounds.center;
                bool inside = CityLightingPilotPolicy.Contains(p.x, p.z);
                int layer = inside ? BakedLayer : 0;
                if (actor.gameObject.layer != layer)
                {
                    actor.gameObject.layer = layer;
                    actor.lightProbeUsage = inside
                        ? UnityEngine.Rendering.LightProbeUsage.BlendProbes
                        : UnityEngine.Rendering.LightProbeUsage.Off;
                }
            }

            for (int i = 0; i < _sources.Count; i++)
            {
                float intensity = Mathf.Max(0f, _sources[i].intensity - _baseIntensities[i]);
                if (_accents[i].intensity != intensity || _accents[i].color != _sources[i].color)
                {
                    _accents[i].enabled = intensity > 0.001f;
                    _accents[i].intensity = intensity;
                    _accents[i].color = _sources[i].color;
                }
            }
        }

        public static bool IsBakedCandidate(Transform stage, MeshRenderer renderer)
        {
            string path = GetPath(stage, renderer.transform);
            if (path.Contains("CityStreetBlockers/") || path.Contains("OrganicPlazaEnclosure/"))
            {
                return false;
            }

            Material material = renderer.sharedMaterial;
            bool opaque = material != null && (!material.HasProperty("_Surface") || material.GetFloat("_Surface") == 0f);
            Vector3 center = renderer.bounds.center;
            return opaque && (renderer.name == "CobblestoneGround" || CityLightingPilotPolicy.Contains(center.x, center.z));
        }

        public static string GetPath(Transform root, Transform target)
        {
            string path = target.name;
            while (target.parent != null && target.parent != root)
            {
                target = target.parent;
                path = target.name + "/" + path;
            }

            return path;
        }
    }
}
