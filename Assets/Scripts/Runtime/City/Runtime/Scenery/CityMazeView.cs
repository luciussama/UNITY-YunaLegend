using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders the nocturnal 3D isometric city labyrinth using the user's 10 converted .glb/.obj buildings,
    /// warm street lanterns, expanding cerulean silence wave, luminous path ribbon, and Diablo-style occlusion fading.
    /// </summary>
    public sealed class CityMazeView
    {
        private sealed class BuildingEntry
        {
            public CityBuildingPlacement Spec;
            public Material Material;
            public float CurrentAlpha;
        }

        private readonly Transform _root;
        private readonly List<BuildingEntry> _buildings = new List<BuildingEntry>();
        private readonly List<Material> _pathSegmentMaterials = new List<Material>();
        private readonly List<Transform> _plazaFireflies = new List<Transform>();
        private readonly Transform _silenceWaveRing;
        private readonly Material _silenceWaveMat;
        private readonly Material _plazaSanctuaryMat;
        private readonly CityNoiseBarriersView _noiseBarriersView;

        public CityMazeView(Transform parent, CityMazeCatalog catalog)
        {
            _root = new GameObject("CityMazeScenery").transform;
            _root.SetParent(parent, false);

            BuildGroundAndPlaza(catalog);
            BuildRaisedSidewalksAndCurbs(catalog);
            BuildBuildings(catalog);
            BuildStreetLanterns(catalog);
            new CityStreetPropsView(_root, catalog);
            _noiseBarriersView = new CityNoiseBarriersView(_root, catalog);
            BuildLuminousPath(catalog);
            BuildPlazaFireflies(catalog);

            // Expanding silence pulse ring around Yuna
            _silenceWaveMat = CityMeshAssets.CreateTransparentMaterial(new Color(0.32f, 0.78f, 1.0f, 0.0f));
            var waveGo = CityMeshAssets.CreateMeshPart(
                "SilenceWaveRing",
                _root,
                CityMeshAssets.Cylinder,
                _silenceWaveMat,
                new Vector3(catalog.StartX, 0.155f, catalog.StartZ),
                new Vector3(0.5f, 0.015f, 0.5f),
                castShadows: false);
            _silenceWaveRing = waveGo.transform;

            _plazaSanctuaryMat = CityMeshAssets.CreateTransparentMaterial(new Color(0.40f, 0.84f, 1.0f, 0.18f));
            CityMeshAssets.CreateMeshPart(
                "PlazaSanctuaryGlow",
                _root,
                CityMeshAssets.Cylinder,
                _plazaSanctuaryMat,
                new Vector3(catalog.GoalX, 0.145f, catalog.GoalZ),
                new Vector3(catalog.GoalRadius * 2.15f, 0.012f, catalog.GoalRadius * 2.15f),
                castShadows: false);
        }

        public void Sync(CityRun run, CityCameraPose cameraPose, float dt)
        {
            // 1. Diablo-style occlusion fading for 3D buildings between camera and Yuna
            for (int i = 0; i < _buildings.Count; i++)
            {
                BuildingEntry entry = _buildings[i];
                bool occluding = CityCameraFraming.IsBuildingOccludingPlayer(
                    entry.Spec,
                    run.PlayerX,
                    run.PlayerZ,
                    cameraPose);

                float targetAlpha = occluding ? 0.34f : 1.0f;
                entry.CurrentAlpha = Mathf.MoveTowards(entry.CurrentAlpha, targetAlpha, dt * 4.5f);
                CityMeshAssets.SetMaterialAlpha(entry.Material, entry.CurrentAlpha);
            }

            // 2. Luminous cerulean path visibility & gentle traveling shimmer
            float pulse = 0.85f + 0.15f * Mathf.Sin(run.ElapsedSeconds * 3.8f);
            float pathAlpha = Mathf.Clamp01(run.PathVisibility * 0.82f * pulse);
            for (int i = 0; i < _pathSegmentMaterials.Count; i++)
            {
                float wave = 0.82f + 0.18f * Mathf.Sin(run.ElapsedSeconds * 4.2f - i * 0.65f);
                Color c = new Color(0.32f, 0.82f, 1.0f, Mathf.Clamp01(pathAlpha * wave));
                if (_pathSegmentMaterials[i].HasProperty("_BaseColor")) _pathSegmentMaterials[i].SetColor("_BaseColor", c);
                if (_pathSegmentMaterials[i].HasProperty("_Color")) _pathSegmentMaterials[i].SetColor("_Color", c);
            }

            // 3. Expanding silence wave ring
            bool showWave = run.SilenceWaveRadius > 0.6f && run.IsEarmuffActive;
            _silenceWaveRing.gameObject.SetActive(showWave);
            if (showWave)
            {
                _silenceWaveRing.position = new Vector3(run.PlayerX, 0.155f, run.PlayerZ);
                float d = run.SilenceWaveRadius * 0.72f;
                _silenceWaveRing.localScale = new Vector3(d, 0.015f, d);
                float fade = Mathf.Clamp01(1f - (run.SilenceWaveRadius / CityRun.MaxSilenceWaveRadius)) * 0.42f;
                Color wc = new Color(0.35f, 0.82f, 1.0f, fade);
                if (_silenceWaveMat.HasProperty("_BaseColor")) _silenceWaveMat.SetColor("_BaseColor", wc);
                if (_silenceWaveMat.HasProperty("_Color")) _silenceWaveMat.SetColor("_Color", wc);
            }

            // 4. Gentle plaza fireflies orbiting PREFEITURA square
            for (int i = 0; i < _plazaFireflies.Count; i++)
            {
                Transform fly = _plazaFireflies[i];
                float angle = run.ElapsedSeconds * (0.65f + (i % 3) * 0.22f) + i * 1.15f;
                float radius = 2.8f + (i % 4) * 1.15f;
                float y = 1.2f + Mathf.Sin(run.ElapsedSeconds * 2.1f + i) * 0.48f;
                fly.localPosition = new Vector3(
                    run.Catalog.GoalX + Mathf.Cos(angle) * radius,
                    y,
                    run.Catalog.GoalZ + Mathf.Sin(angle) * radius);
            // 5. Sensory noise barrier walls (closed without earmuffs, dissolve open with earmuffs)
            _noiseBarriersView.Sync(run);
        }

        private void BuildGroundAndPlaza(CityMazeCatalog catalog)
        {
            float width = (catalog.MaxX - catalog.MinX) + 28f;
            float depth = (catalog.MaxZ - catalog.MinZ) + 28f;
            float centerX = (catalog.MinX + catalog.MaxX) * 0.5f;
            float centerZ = (catalog.MinZ + catalog.MaxZ) * 0.5f;

            // Nocturnal European wet cobblestone street (approved road_cobble PBR + Normal Map)
            Material groundMat = CityMeshAssets.LoadCityPbrMaterial(
                "road_cobble",
                new Color(0.64f, 0.70f, 0.86f, 1f),
                new Vector2(width / 3.4f, depth / 3.4f),
                smoothness: 0.42f,
                bumpScale: 1.35f);

            CityMeshAssets.CreateMeshPart(
                "CobblestoneGround",
                _root,
                CityMeshAssets.Cube,
                groundMat,
                new Vector3(centerX, -0.25f, centerZ),
                new Vector3(width, 0.5f, depth),
                castShadows: false);

            // Ornamental PREFEITURA sanctuary courtyard (approved plaza_stone PBR + carved curb ring)
            Material plazaStoneMat = CityMeshAssets.LoadCityPbrMaterial(
                "plaza_stone",
                new Color(0.88f, 0.90f, 0.98f, 1f),
                new Vector2(3.6f, 3.2f),
                smoothness: 0.34f,
                bumpScale: 1.15f);
            Material plazaCurbMat = CityMeshAssets.LoadCityPbrMaterial(
                "curb_stone",
                new Color(0.82f, 0.84f, 0.92f, 1f),
                new Vector2(8.0f, 0.4f),
                smoothness: 0.28f,
                bumpScale: 1.30f);

            CityMeshAssets.CreateMeshPart(
                "TownHallPlazaCurb",
                _root,
                CityMeshAssets.Cylinder,
                plazaCurbMat,
                new Vector3(catalog.GoalX, 0.05f, catalog.GoalZ + 1.0f),
                new Vector3(13.2f, 0.055f, 11.4f),
                castShadows: false);

            CityMeshAssets.CreateMeshPart(
                "TownHallPlazaStone",
                _root,
                CityMeshAssets.Cylinder,
                plazaStoneMat,
                new Vector3(catalog.GoalX, 0.065f, catalog.GoalZ + 1.0f),
                new Vector3(12.4f, 0.055f, 10.6f),
                castShadows: false);
        }

        private void BuildRaisedSidewalksAndCurbs(CityMazeCatalog catalog)
        {
            var swRoot = new GameObject("RaisedSidewalks").transform;
            swRoot.SetParent(_root, false);

            for (int i = 0; i < catalog.Sidewalks.Count; i++)
            {
                CitySidewalkSegment seg = catalog.Sidewalks[i];

                // Carved stone curb apron slightly wider & lower for a crisp beveled step edge
                Material curbMat = CityMeshAssets.LoadCityPbrMaterial(
                    "curb_stone",
                    new Color(0.80f, 0.82f, 0.90f, 1f),
                    new Vector2(Mathf.Max(1f, seg.Width / 2.2f), Mathf.Max(1f, seg.Depth / 2.2f)),
                    smoothness: 0.26f,
                    bumpScale: 1.35f);

                CityMeshAssets.CreateMeshPart(
                    seg.Id + "_Curb",
                    swRoot,
                    CityMeshAssets.Cube,
                    curbMat,
                    new Vector3(seg.CenterX, 0.045f, seg.CenterZ),
                    new Vector3(seg.Width + 0.52f, 0.09f, seg.Depth + 0.52f),
                    castShadows: false);

                // Raised warm brick/flagstone sidewalk clearly marking where Yuna walks
                Material brickMat = CityMeshAssets.LoadCityPbrMaterial(
                    "sidewalk_brick",
                    new Color(0.86f, 0.84f, 0.88f, 1f),
                    new Vector2(Mathf.Max(1f, seg.Width / 2.8f), Mathf.Max(1f, seg.Depth / 2.8f)),
                    smoothness: 0.28f,
                    bumpScale: 1.25f);

                CityMeshAssets.CreateMeshPart(
                    seg.Id + "_Walkway",
                    swRoot,
                    CityMeshAssets.Cube,
                    brickMat,
                    new Vector3(seg.CenterX, 0.065f, seg.CenterZ),
                    new Vector3(seg.Width, 0.09f, seg.Depth),
                    castShadows: false);
            // 5. Sensory noise barrier walls (closed without earmuffs, dissolve open with earmuffs)
            _noiseBarriersView.Sync(run);
        }

        private void BuildBuildings(CityMazeCatalog catalog)
        {
            var buildingsRoot = new GameObject("Buildings").transform;
            buildingsRoot.SetParent(_root, false);

            for (int i = 0; i < catalog.Buildings.Count; i++)
            {
                CityBuildingPlacement spec = catalog.Buildings[i];
                Texture2D albedo = Resources.Load<Texture2D>("CityBuildings/" + spec.ResourceSlug + "_albedo");
                GameObject modelPrefab = Resources.Load<GameObject>("CityBuildings/" + spec.ResourceSlug);

                // Slight nocturnal moonlight tint so hand-painted daytime models sit naturally at night
                Color tint = spec.Kind == CityBuildingKind.CityHall
                    ? new Color(0.92f, 0.94f, 1.0f, 1f)
                    : new Color(0.76f, 0.80f, 0.92f, 1f);

                Color? emission = spec.Kind == CityBuildingKind.CityHall
                    ? new Color(0.10f, 0.14f, 0.22f, 1f)
                    : (Color?)null;

                Material buildingMat = CityMeshAssets.CreateLitMaterial(tint, albedo, smoothness: 0.18f, emission: emission);

                GameObject instance;
                if (modelPrefab != null)
                {
                    instance = Object.Instantiate(modelPrefab, buildingsRoot);
                    instance.name = spec.Id;
                    instance.transform.localPosition = new Vector3(spec.CenterX, 0f, spec.CenterZ);
                    instance.transform.localRotation = Quaternion.Euler(0f, spec.YawDegrees, 0f);
                    instance.transform.localScale = Vector3.one * spec.Scale;

                    var renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
                    for (int r = 0; r < renderers.Length; r++)
                    {
                        renderers[r].sharedMaterial = buildingMat;
                    }
                }
                else
                {
                    // Fallback silhouette block (never happens when Resources OBJ assets are present)
                    instance = CityMeshAssets.CreateMeshPart(
                        spec.Id,
                        buildingsRoot,
                        CityMeshAssets.Cube,
                        buildingMat,
                        new Vector3(spec.CenterX, spec.Height * 0.5f, spec.CenterZ),
                        new Vector3(spec.HalfWidth * 2f, spec.Height, spec.HalfDepth * 2f),
                        Quaternion.Euler(0f, spec.YawDegrees, 0f));
                }

                _buildings.Add(new BuildingEntry
                {
                    Spec = spec,
                    Material = buildingMat,
                    CurrentAlpha = 1f
                });
            // 5. Sensory noise barrier walls (closed without earmuffs, dissolve open with earmuffs)
            _noiseBarriersView.Sync(run);
        }

        private void BuildStreetLanterns(CityMazeCatalog catalog)
        {
            var lanternsRoot = new GameObject("StreetLanterns").transform;
            lanternsRoot.SetParent(_root, false);

            Material plinthMat = CityMeshAssets.LoadCityPbrMaterial(
                "curb_stone",
                new Color(0.84f, 0.86f, 0.94f, 1f),
                new Vector2(0.8f, 0.6f),
                smoothness: 0.26f,
                bumpScale: 1.25f);
            Material ironMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.11f, 0.13f, 0.18f, 1f),
                smoothness: 0.58f,
                metallic: 0.70f);
            Material warmBulbMat = CityMeshAssets.CreateLitMaterial(
                new Color(1.0f, 0.86f, 0.52f, 1f),
                emission: new Color(1.0f, 0.72f, 0.28f, 1f) * 1.9f);
            Material plazaBulbMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.68f, 0.92f, 1.0f, 1f),
                emission: new Color(0.42f, 0.84f, 1.0f, 1f) * 2.0f);

            for (int i = 0; i < catalog.StreetLanterns.Count; i++)
            {
                CityWaypoint wp = catalog.StreetLanterns[i];
                bool isPlaza = wp.District == CityDistrict.TownHallPlaza;

                var lantern = new GameObject("Lantern_" + i).transform;
                lantern.SetParent(lanternsRoot, false);
                lantern.localPosition = new Vector3(wp.X, 0.08f, wp.Z);

                // Carved stone base plinth
                CityMeshAssets.CreateMeshPart("StonePlinth", lantern, CityMeshAssets.Cube, plinthMat, new Vector3(0f, 0.20f, 0f), new Vector3(0.56f, 0.40f, 0.56f));
                CityMeshAssets.CreateMeshPart("PlinthCap", lantern, CityMeshAssets.Cube, plinthMat, new Vector3(0f, 0.44f, 0f), new Vector3(0.44f, 0.12f, 0.44f));

                // Tapered dark wrought-iron lamp post + decorative collar
                CityMeshAssets.CreateMeshPart("PoleLower", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 1.25f, 0f), new Vector3(0.14f, 0.78f, 0.14f));
                CityMeshAssets.CreateMeshPart("PoleCollar", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 2.02f, 0f), new Vector3(0.22f, 0.07f, 0.22f));
                CityMeshAssets.CreateMeshPart("PoleUpper", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 2.68f, 0f), new Vector3(0.095f, 0.65f, 0.095f));

                // Ornate iron lantern cage + glowing glass core + pointed finial cap
                CityMeshAssets.CreateMeshPart("CageBase", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 3.30f, 0f), new Vector3(0.46f, 0.06f, 0.46f));
                CityMeshAssets.CreateMeshPart("LampGlass", lantern, CityMeshAssets.Cylinder, isPlaza ? plazaBulbMat : warmBulbMat, new Vector3(0f, 3.62f, 0f), new Vector3(0.36f, 0.26f, 0.36f), castShadows: false);
                CityMeshAssets.CreateMeshPart("CageRoof", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 3.92f, 0f), new Vector3(0.54f, 0.08f, 0.54f));
                CityMeshAssets.CreateMeshPart("CageFinial", lantern, CityMeshAssets.Sphere, ironMat, new Vector3(0f, 4.08f, 0f), new Vector3(0.14f, 0.20f, 0.14f));

                var lightGo = new GameObject("LampLight");
                lightGo.transform.SetParent(lantern, false);
                lightGo.transform.localPosition = new Vector3(0f, 3.55f, 0f);
                var pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = isPlaza ? new Color(0.55f, 0.86f, 1.0f) : new Color(1.0f, 0.78f, 0.42f);
                pt.intensity = isPlaza ? 7.0f : 6.0f;
                pt.range = isPlaza ? 13.0f : 10.5f;
                pt.shadows = LightShadows.None;
            // 5. Sensory noise barrier walls (closed without earmuffs, dissolve open with earmuffs)
            _noiseBarriersView.Sync(run);
        }

        private void BuildLuminousPath(CityMazeCatalog catalog)
        {
            var pathRoot = new GameObject("LuminousPath").transform;
            pathRoot.SetParent(_root, false);

            var points = catalog.GoldenPath;
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 a = new Vector3(points[i].X, 0.135f, points[i].Z);
                Vector3 b = new Vector3(points[i + 1].X, 0.135f, points[i + 1].Z);
                Vector3 delta = b - a;
                float length = delta.magnitude;
                Vector3 mid = (a + b) * 0.5f;
                Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

                Material segMat = CityMeshAssets.CreateTransparentMaterial(new Color(0.32f, 0.82f, 1.0f, 0.15f));
                _pathSegmentMaterials.Add(segMat);

                CityMeshAssets.CreateMeshPart(
                    "PathRibbon_" + i,
                    pathRoot,
                    CityMeshAssets.Cube,
                    segMat,
                    mid,
                    new Vector3(0.52f, 0.025f, length + 0.35f),
                    rot,
                    castShadows: false);
            // 5. Sensory noise barrier walls (closed without earmuffs, dissolve open with earmuffs)
            _noiseBarriersView.Sync(run);
        }

        private void BuildPlazaFireflies(CityMazeCatalog catalog)
        {
            var flyRoot = new GameObject("PlazaFireflies").transform;
            flyRoot.SetParent(_root, false);

            Material flyMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.55f, 0.90f, 1.0f, 1f),
                emission: new Color(0.38f, 0.84f, 1.0f, 1f) * 2.2f);

            for (int i = 0; i < 10; i++)
            {
                var go = CityMeshAssets.CreateMeshPart(
                    "Firefly_" + i,
                    flyRoot,
                    CityMeshAssets.Sphere,
                    flyMat,
                    new Vector3(catalog.GoalX, 1.5f, catalog.GoalZ),
                    Vector3.one * 0.14f,
                    castShadows: false);
                _plazaFireflies.Add(go.transform);
            // 5. Sensory noise barrier walls (closed without earmuffs, dissolve open with earmuffs)
            _noiseBarriersView.Sync(run);
        }
    }
}
