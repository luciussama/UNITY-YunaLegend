using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders the nocturnal 3D isometric city labyrinth using the user's 10 converted .glb/.obj buildings,
    /// warm street lanterns, local route-light accents, and Diablo-style occlusion fading.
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
        private readonly CityRouteLightView _routeLightView = new CityRouteLightView();

        public int ActiveRouteLanternIndex => _routeLightView.ActiveLanternIndex;
        private readonly List<BuildingEntry> _buildings = new List<BuildingEntry>();
        private readonly List<Transform> _plazaFireflies = new List<Transform>();
        private readonly List<Light> _shadowSpots = new List<Light>();
        private readonly List<Vector3> _shadowSpotPositions = new List<Vector3>();
        private readonly HashSet<int> _activeShadowSpots = new HashSet<int>();
        private readonly HashSet<int> _shadowSelectionScratch = new HashSet<int>();
        private float _shadowBudgetTimer;
        private bool _shadowSelectionInitialized;
        private readonly Material _plazaSanctuaryMat;
        private readonly CityStreetBlockersView _streetBlockersView;
        private readonly Transform _doorBeacon;

        public CityMazeView(Transform parent, CityMazeCatalog catalog, bool includeDynamicScenery = true)
        {
            _root = new GameObject("CityMazeScenery").transform;
            _root.SetParent(parent, false);

            BuildGroundAndPlaza(catalog);
            BuildRaisedSidewalksAndCurbs(catalog);
            BuildSidewalkCreviceGrass(catalog);
            BuildBuildings(catalog);
            new CityBuildingYardsView(_root, catalog);
            BuildStreetLanterns(catalog);
            new CityStreetPropsView(_root, catalog);
            if (includeDynamicScenery)
            {
                _streetBlockersView = new CityStreetBlockersView(_root, catalog);
            }
            BuildPlazaFireflies(catalog);

            // Soft welcoming doorway halo marking the active destination house (Casa 1 -> Casa 2 -> Teatro)
            Material beaconMat = CityMeshAssets.CreateTransparentMaterial(new Color(0.45f, 0.88f, 1.0f, 0.38f));
            _doorBeacon = CityMeshAssets.CreateMeshPart(
                "ActiveDoorBeacon",
                _root,
                CityMeshAssets.Cylinder,
                beaconMat,
                new Vector3(catalog.Casa1X, 0.05f, catalog.Casa1Z),
                new Vector3(2.4f, 0.02f, 2.4f),
                castShadows: false).transform;

            float swTop = CityMazeCatalog.SidewalkElevation;

            _plazaSanctuaryMat = CityMeshAssets.CreateTransparentMaterial(new Color(0.40f, 0.84f, 1.0f, 0.18f));
            CityMeshAssets.CreateMeshPart(
                "PlazaSanctuaryGlow",
                _root,
                CityMeshAssets.Cylinder,
                _plazaSanctuaryMat,
                new Vector3(catalog.GoalX, swTop + 0.025f, catalog.GoalZ),
                new Vector3(catalog.GoalRadius * 2.15f, 0.012f, catalog.GoalRadius * 2.15f),
                castShadows: false);
        }

        public void Sync(CityRun run, CityCameraPose cameraPose, float dt, float viewportAspect = 16f / 9f)
        {
            _routeLightView.Sync(run, dt, viewportAspect);
            SyncShadowBudget(run, dt);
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
                float alpha = Mathf.MoveTowards(entry.CurrentAlpha, targetAlpha, dt * 4.5f);
                if (alpha != entry.CurrentAlpha)
                {
                    entry.CurrentAlpha = alpha;
                    CityMeshAssets.SetMaterialAlpha(entry.Material, alpha);
                }
            }

            // 2. Active destination doorway beacon (Casa 1 -> Casa 2 -> Casa 3 Teatro)
            float bx = run.StoryStage == CityStoryStage.GoingToCasa1
                ? run.Catalog.Casa1X
                : (run.StoryStage == CityStoryStage.GoingToCasa2 ? run.Catalog.Casa2X : run.Catalog.GoalX);
            float bz = run.StoryStage == CityStoryStage.GoingToCasa1
                ? run.Catalog.Casa1Z
                : (run.StoryStage == CityStoryStage.GoingToCasa2 ? run.Catalog.Casa2Z : run.Catalog.GoalZ);
            float bPulse = 1.0f + 0.14f * Mathf.Sin(run.ElapsedSeconds * 3.8f);
            _doorBeacon.position = new Vector3(bx, run.Catalog.GetGroundElevation(bx, bz) + 0.04f, bz);
            _doorBeacon.localScale = new Vector3(2.3f * bPulse, 0.02f, 2.3f * bPulse);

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
            }

            // 5. Diegetic street blockers (vintage cars, flower carts, crowds) yield only on true route when earmuffs active
            _streetBlockersView?.Sync(run, dt);
        }

        private void BuildGroundAndPlaza(CityMazeCatalog catalog)
        {
            // Trim cobblestone street bed cleanly to the outer perimeter promenade (extended +5m for expanded Grand Plaza!)
            const float width = 49.0f;
            const float depth = 68.0f;
            const float centerX = 0.0f;
            const float centerZ = 29.5f;

            // Nocturnal European cobblestone boulevards (warm-slate road_cobble PBR + Normal Map)
            Material groundMat = CityMeshAssets.LoadCityPbrMaterial(
                "road_cobble",
                new Color(0.76f, 0.70f, 0.74f, 1f),
                new Vector2(width / 3.4f, depth / 3.4f),
                smoothness: 0.36f,
                bumpScale: 1.35f);

            CityMeshAssets.CreateMeshPart(
                "CobblestoneGround",
                _root,
                CityMeshAssets.Cube,
                groundMat,
                new Vector3(centerX, -0.25f, centerZ),
                new Vector3(width, 0.5f, depth),
                castShadows: false);

            // Ornamental PREFEITURA sanctuary courtyard (approved plaza_stone PBR + carved curb ring, Z: 44.0..55.2)
            Material plazaStoneMat = CityMeshAssets.LoadCityPbrMaterial(
                "plaza_stone",
                new Color(0.92f, 0.94f, 1.0f, 1f),
                new Vector2(3.6f, 3.2f),
                smoothness: 0.34f,
                bumpScale: 1.15f);
            Material plazaCurbMat = CityMeshAssets.LoadCityPbrMaterial(
                "curb_stone",
                new Color(0.82f, 0.84f, 0.92f, 1f),
                new Vector2(8.0f, 0.4f),
                smoothness: 0.28f,
                bumpScale: 1.30f);

            float swTop = CityMazeCatalog.SidewalkElevation;
            // Raised PREFEITURA plaza + Town Hall foundation plinth (X: -6.4..6.4, Z: 49.0..60.2)
            CityMeshAssets.CreateMeshPart(
                "TownHallPlazaCurb",
                _root,
                CityMeshAssets.Cube,
                plazaCurbMat,
                new Vector3(catalog.GoalX, swTop * 0.42f, 54.6f),
                new Vector3(13.2f, swTop * 0.84f, 11.8f),
                castShadows: true);

            CityMeshAssets.CreateMeshPart(
                "TownHallPlazaStone",
                _root,
                CityMeshAssets.Cube,
                plazaStoneMat,
                new Vector3(catalog.GoalX, swTop * 0.50f, 54.6f),
                new Vector3(12.6f, swTop, 11.2f),
                castShadows: true);

            // --- EXPANDED GRAND FESTIVAL FOUNTAIN PLAZA (41.6m x 17.0m: X -20.8..+20.8, Z 32.0..49.0) ---
            Material grandPlazaMat = CityMeshAssets.LoadCityPbrMaterial(
                "plaza_stone",
                new Color(0.88f, 0.86f, 0.96f, 1f),
                new Vector2(10.4f, 4.4f),
                smoothness: 0.30f,
                bumpScale: 1.15f);
            CityMeshAssets.CreateMeshPart(
                "GrandFestivalPlazaCurb",
                _root,
                CityMeshAssets.Cube,
                plazaCurbMat,
                new Vector3(0f, swTop * 0.42f, 40.5f),
                new Vector3(42.0f, swTop * 0.84f, 17.6f),
                castShadows: true);
            CityMeshAssets.CreateMeshPart(
                "GrandFestivalPlazaStone",
                _root,
                CityMeshAssets.Cube,
                grandPlazaMat,
                new Vector3(0f, swTop * 0.50f, 40.5f),
                new Vector3(41.6f, swTop, 17.0f),
                castShadows: true);

            BuildGrandPlazaFountain(catalog, plazaCurbMat, swTop);
            BuildGrandPlazaStatues(catalog, plazaCurbMat, swTop);
            BuildGrandPlazaBanners(catalog, swTop);
            BuildDestinationCheckpointLights(catalog);
        }

        private void BuildRaisedSidewalksAndCurbs(CityMazeCatalog catalog)
        {
            var swRoot = new GameObject("RaisedSidewalks").transform;
            swRoot.SetParent(_root, false);

            float swTop = CityMazeCatalog.SidewalkElevation;
            Material gutterShadowMat = CityMeshAssets.CreateTransparentMaterial(new Color(0.02f, 0.03f, 0.07f, 0.46f));

            for (int i = 0; i < catalog.Sidewalks.Count; i++)
            {
                CitySidewalkSegment seg = catalog.Sidewalks[i];

                // Subtle dark gutter contact shadow strip right along the street edge to accentuate 3D relief
                CityMeshAssets.CreateMeshPart(
                    seg.Id + "_GutterShadow",
                    swRoot,
                    CityMeshAssets.Cube,
                    gutterShadowMat,
                    new Vector3(seg.CenterX, 0.008f, seg.CenterZ),
                    new Vector3(seg.Width + 0.88f, 0.014f, seg.Depth + 0.88f),
                    castShadows: false);

                // Pronounced carved stone curb step (casts real moonlight shadows onto the sunken cobblestone road!)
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
                    new Vector3(seg.CenterX, swTop * 0.42f, seg.CenterZ),
                    new Vector3(seg.Width + 0.56f, swTop * 0.84f, seg.Depth + 0.56f),
                    castShadows: true);

                // Raised warm brick/flagstone sidewalk (Y = 0.26m relief above the cobblestone street)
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
                    new Vector3(seg.CenterX, swTop * 0.50f, seg.CenterZ),
                    new Vector3(seg.Width, swTop, seg.Depth),
                    castShadows: true);
            }
        }

        private void BuildSidewalkCreviceGrass(CityMazeCatalog catalog)
        {
            var grassRoot = new GameObject("SidewalkCreviceGrass").transform;
            grassRoot.SetParent(_root, false);

            // Muted nocturnal olive & mossy green blades peeking subtly from sidewalk/curb crevices
            Material bladeDarkMat = CityMeshAssets.CreateLitMaterial(new Color(0.15f, 0.26f, 0.14f, 1f), smoothness: 0.12f);
            Material bladeLightMat = CityMeshAssets.CreateLitMaterial(new Color(0.21f, 0.34f, 0.17f, 1f), smoothness: 0.14f);

            var rng = new System.Random(20261208);
            float swTop = CityMazeCatalog.SidewalkElevation;

            for (int i = 0; i < catalog.Sidewalks.Count; i++)
            {
                CitySidewalkSegment seg = catalog.Sidewalks[i];
                bool alongX = seg.Width >= seg.Depth;
                float length = alongX ? seg.Width : seg.Depth;
                int tuftCount = Mathf.Clamp(Mathf.RoundToInt(length * 0.85f), 2, 10);

                for (int t = 0; t < tuftCount; t++)
                {
                    float u = (float)rng.NextDouble() - 0.5f;
                    int side = (rng.Next(2) == 0) ? -1 : 1;

                    // Tuck each tiny tuft right into the curb-to-brick seam along the edge of the sidewalk
                    float gx, gz;
                    if (alongX)
                    {
                        gx = seg.CenterX + u * (seg.Width - 0.6f);
                        gz = seg.CenterZ + side * (seg.Depth * 0.5f + 0.04f);
                    }
                    else
                    {
                        gx = seg.CenterX + side * (seg.Width * 0.5f + 0.04f);
                        gz = seg.CenterZ + u * (seg.Depth - 0.6f);
                    }

                    // 3 delicate thin angled blades per crevice sprig (0.09m - 0.17m tall)
                    for (int b = 0; b < 3; b++)
                    {
                        float bh = 0.09f + (float)rng.NextDouble() * 0.08f;
                        float yaw = (float)rng.NextDouble() * 360f;
                        float tilt = 12f + (float)rng.NextDouble() * 20f;
                        float ox = ((float)rng.NextDouble() - 0.5f) * 0.10f;
                        float oz = ((float)rng.NextDouble() - 0.5f) * 0.10f;

                        CityMeshAssets.CreateMeshPart(
                            "CreviceBlade",
                            grassRoot,
                            CityMeshAssets.Cube,
                            (b == 1) ? bladeLightMat : bladeDarkMat,
                            new Vector3(gx + ox, swTop + bh * 0.42f, gz + oz),
                            new Vector3(0.022f, bh, 0.055f),
                            Quaternion.Euler(tilt, yaw, 0f),
                            castShadows: false);
                    }
                }
            }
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
                float buildingBaseY = CityMazeCatalog.SidewalkElevation;
                if (modelPrefab != null)
                {
                    instance = Object.Instantiate(modelPrefab, buildingsRoot);
                    instance.name = spec.Id;
                    instance.transform.localPosition = new Vector3(spec.CenterX, buildingBaseY, spec.CenterZ);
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
                    instance = CityMeshAssets.CreateMeshPart(
                        spec.Id,
                        buildingsRoot,
                        CityMeshAssets.Cube,
                        buildingMat,
                        new Vector3(spec.CenterX, buildingBaseY + spec.Height * 0.5f, spec.CenterZ),
                        new Vector3(spec.HalfWidth * 2f, spec.Height, spec.HalfDepth * 2f),
                        Quaternion.Euler(0f, spec.YawDegrees, 0f));
                }

                _buildings.Add(new BuildingEntry
                {
                    Spec = spec,
                    Material = buildingMat,
                    CurrentAlpha = 1f
                });
            }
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
                // Only the 4 lanterns on the PREFEITURA square itself glow serene cerulean-white; boulevard & rim lanterns glow warm amber-gold!
                bool isPlaza = wp.District == CityDistrict.TownHallPlaza && Mathf.Abs(wp.X) <= 6.2f && wp.Z >= 44.0f && wp.Z <= 54.0f;

                var lantern = new GameObject("Lantern_" + i).transform;
                lantern.SetParent(lanternsRoot, false);
                float baseY = catalog.GetGroundElevation(wp.X, wp.Z);
                lantern.localPosition = new Vector3(wp.X, baseY, wp.Z);

                // Carved stone base plinth
                CityMeshAssets.CreateMeshPart("StonePlinth", lantern, CityMeshAssets.Cube, plinthMat, new Vector3(0f, 0.20f, 0f), new Vector3(0.56f, 0.40f, 0.56f));
                CityMeshAssets.CreateMeshPart("PlinthCap", lantern, CityMeshAssets.Cube, plinthMat, new Vector3(0f, 0.44f, 0f), new Vector3(0.44f, 0.12f, 0.44f));

                // Tapered dark wrought-iron lamp post + decorative collar
                CityMeshAssets.CreateMeshPart("PoleLower", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 1.25f, 0f), new Vector3(0.14f, 0.78f, 0.14f));
                CityMeshAssets.CreateMeshPart("PoleCollar", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 2.02f, 0f), new Vector3(0.22f, 0.07f, 0.22f));
                CityMeshAssets.CreateMeshPart("PoleUpper", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 2.68f, 0f), new Vector3(0.095f, 0.65f, 0.095f));

                // All street lanterns glow warm amber-gold (blue destination light replaced by prop_checkpoint_light!)
                CityMeshAssets.CreateMeshPart("CageBase", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 3.30f, 0f), new Vector3(0.46f, 0.06f, 0.46f), castShadows: false);
                Renderer glass = CityMeshAssets.CreateMeshPart("LampGlass", lantern, CityMeshAssets.Cylinder, warmBulbMat, new Vector3(0f, 3.62f, 0f), new Vector3(0.36f, 0.26f, 0.36f), castShadows: false).GetComponent<Renderer>();
                CityMeshAssets.CreateMeshPart("CageRoof", lantern, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 3.92f, 0f), new Vector3(0.54f, 0.08f, 0.54f), castShadows: false);
                CityMeshAssets.CreateMeshPart("CageFinial", lantern, CityMeshAssets.Sphere, ironMat, new Vector3(0f, 4.08f, 0f), new Vector3(0.14f, 0.20f, 0.14f), castShadows: false);

                var lightGo = new GameObject("LampLight");
                lightGo.transform.SetParent(lantern, false);
                lightGo.transform.localPosition = new Vector3(0f, 3.55f, 0f);
                var pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.74f, 0.38f);
                pt.intensity = 9.0f;
                // WebGL perf: shadowed point lights cost 6 cube-face passes each; only the moon casts shadows.
                pt.range = 8.0f;
                pt.shadows = LightShadows.None;
                _routeLightView.Register(pt, glass);

                // Piloto estético (Sérgio, 2026-12-22): as lâmpadas ganham
                // um SPOT para baixo COM sombra — 1 passe por luz, em vez
                // dos 6 do Point. É o que faltava para a luz recortar poça
                // e sombra de pessoas/postes no chão ("as luzes não estão
                // refletindo sombra"). O piloto cobria só o miolo da praça
                // (8 postes); na expansão do mesmo dia o spot vai para
                // todos os postes fora da orla externa (17 de 32) — a orla
                // (|X|>=16, Z<=-2 ou Z>=56) é cenário distante e fica só
                // com o Point, para o custo seguir contido.
                bool shadowSpot = !(Mathf.Abs(wp.X) >= 16f || wp.Z <= -2f || wp.Z >= 56f);
                if (shadowSpot)
                {
                    var spotGo = new GameObject("LanternShadowSpot");
                    spotGo.transform.SetParent(lantern, false);
                    spotGo.transform.localPosition = new Vector3(0f, 3.55f, 0f);
                    spotGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Light spot = spotGo.AddComponent<Light>();
                    spot.type = LightType.Spot;
                    spot.color = pt.color;
                    spot.intensity = 30f;
                    spot.range = 11f;
                    spot.spotAngle = 58f;
                    spot.innerSpotAngle = 34f;
                    spot.shadows = LightShadows.Soft;
                    spot.shadowNearPlane = 0.4f;
                    spot.shadowBias = 0.04f;
                    spot.shadowNormalBias = 0.25f;
                    _shadowSpots.Add(spot);
                    _shadowSpotPositions.Add(new Vector3(wp.X, 0f, wp.Z));
                }
            }
        }

        // Orçamento de sombras (desempenho — playtest do jardim17, Sérgio,
        // 2026-12-22): projetar sombra é o custo caro de uma luz adicional
        // (o mapa é re-renderizado por frame). No máximo ShadowSpotBudget
        // spots projetam sombra por vez — os mais próximos da Yuna. A LUZ
        // (a poça no chão) de todos os spots fica acesa o tempo todo; só a
        // projeção de sombra migra para onde a jogadora está, onde o olho
        // percebe. Longe, a ausência da sombra do poste é invisível.
        public const int ShadowSpotBudget = 6;
        private const float ShadowBudgetReevaluationSeconds = 0.25f;

        public static void SelectShadowSpotIndices(
            IReadOnlyList<Vector3> positions, Vector3 target, int budget, HashSet<int> selected)
        {
            selected.Clear();
            if (positions == null || budget <= 0)
            {
                return;
            }

            if (positions.Count <= budget)
            {
                for (int i = 0; i < positions.Count; i++)
                {
                    selected.Add(i);
                }

                return;
            }

            var order = new List<int>(positions.Count);
            for (int i = 0; i < positions.Count; i++)
            {
                order.Add(i);
            }

            order.Sort((a, b) =>
            {
                float da = (positions[a] - target).sqrMagnitude;
                float db = (positions[b] - target).sqrMagnitude;
                int cmp = da.CompareTo(db);
                return cmp != 0 ? cmp : a.CompareTo(b);
            });
            for (int i = 0; i < budget; i++)
            {
                selected.Add(order[i]);
            }
        }

        private void SyncShadowBudget(CityRun run, float dt)
        {
            if (_shadowSpots.Count == 0)
            {
                return;
            }

            _shadowBudgetTimer += dt;
            if (_shadowSelectionInitialized && _shadowBudgetTimer < ShadowBudgetReevaluationSeconds)
            {
                return;
            }

            _shadowBudgetTimer = 0f;
            _shadowSelectionInitialized = true;

            var target = new Vector3(run.PlayerX, 0f, run.PlayerZ);
            SelectShadowSpotIndices(_shadowSpotPositions, target, ShadowSpotBudget, _shadowSelectionScratch);
            if (_shadowSelectionScratch.SetEquals(_activeShadowSpots))
            {
                return;
            }

            _activeShadowSpots.Clear();
            _activeShadowSpots.UnionWith(_shadowSelectionScratch);
            for (int i = 0; i < _shadowSpots.Count; i++)
            {
                LightShadows desired = _activeShadowSpots.Contains(i)
                    ? LightShadows.Soft
                    : LightShadows.None;
                if (_shadowSpots[i].shadows != desired)
                {
                    _shadowSpots[i].shadows = desired;
                }
            }
        }

        private void BuildPlazaFireflies(CityMazeCatalog catalog)
        {
            // Blue floating plaza fireflies removed per user art direction (replaced by bright golden prop_checkpoint_light!)
        }

        private void BuildDestinationCheckpointLights(CityMazeCatalog catalog)
        {
            // Sculpted prop_checkpointLight.glb placed right beside the destination doors (Casa 1, Casa 2, Teatro)
            // emitting a much stronger warm golden beacon light as the unmistakable visual arrival cue!
            var root = new GameObject("DestinationCheckpointLights").transform;
            root.SetParent(_root, false);

            var doorSpots = catalog.CheckpointLamps;

            for (int i = 0; i < doorSpots.Count; i++)
            {
                float bx = doorSpots[i].X;
                float bz = doorSpots[i].Z;
                float by = catalog.GetGroundElevation(bx, bz);

                var lampRoot = new GameObject("CheckpointLamp_" + i).transform;
                lampRoot.SetParent(root, false);
                lampRoot.localPosition = new Vector3(bx, by, bz);

                CityMeshAssets.TryInstantiatePropModel(
                    "prop_checkpoint_light",
                    lampRoot,
                    scale: 1.85f,
                    tint: new Color(1.0f, 0.96f, 0.86f, 1f),
                    smoothness: 0.35f);

                // Much stronger warm golden beacon light so every destination door stands out unmistakably!
                var lightGo = new GameObject("CheckpointBeaconLight");
                lightGo.transform.SetParent(lampRoot, false);
                lightGo.transform.localPosition = new Vector3(0f, 3.35f, 0f);
                var pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.86f, 0.48f);
                pt.intensity = 20.0f;
                pt.range = 11.0f;
                pt.shadows = LightShadows.None;
            }
        }

        private void BuildGrandPlazaFountain(CityMazeCatalog catalog, Material stoneMat, float baseY)
        {
            var fRoot = new GameObject("GrandPlazaFountain").transform;
            fRoot.SetParent(_root, false);
            fRoot.localPosition = new Vector3(catalog.FountainX, baseY, catalog.FountainZ);

            // Sculpted 3D European stone fountain (.glb -> .obj + 1024x1024 albedo, scale 1.75 => diameter ~5.48m matching FountainRadius=2.75)
            GameObject model = CityMeshAssets.TryInstantiatePropModel(
                "prop_plaza_fountain",
                fRoot,
                scale: 1.75f,
                tint: new Color(0.95f, 0.97f, 1.0f, 1f),
                smoothness: 0.34f);

            if (model == null)
            {
                CityMeshAssets.CreateMeshPart("FallbackBasin", fRoot, CityMeshAssets.Cylinder, stoneMat, new Vector3(0f, 0.36f, 0f), new Vector3(4.50f, 0.36f, 4.50f));
            }

            // Soft cerulean water glow illuminating the cascading fountain at night
            var lightGo = new GameObject("FountainWaterLight");
            lightGo.transform.SetParent(fRoot, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(0.45f, 0.88f, 1.0f);
            pt.intensity = 3.6f;
            pt.range = 8.5f;
            pt.shadows = LightShadows.None;
        }

        private void BuildGrandPlazaStatues(CityMazeCatalog catalog, Material stoneMat, float baseY)
        {
            float[] xs = { catalog.WestStatueX, catalog.EastStatueX };
            float[] yaws = { 135f, -135f }; // Gently angled inward toward the central fountain & camera
            for (int i = 0; i < xs.Length; i++)
            {
                var sRoot = new GameObject("PlazaStatue_" + (i == 0 ? "West" : "East")).transform;
                sRoot.SetParent(_root, false);
                sRoot.localPosition = new Vector3(xs[i], baseY, catalog.StatueZ);

                GameObject model = CityMeshAssets.TryInstantiatePropModel(
                    "prop_plaza_statue",
                    sRoot,
                    scale: 2.15f,
                    tint: new Color(0.94f, 0.94f, 0.98f, 1f),
                    smoothness: 0.24f,
                    yawOffsetDegrees: yaws[i]);

                if (model == null)
                {
                    CityMeshAssets.CreateMeshPart("FallbackPlinth", sRoot, CityMeshAssets.Cube, stoneMat, new Vector3(0f, 0.75f, 0f), new Vector3(1.5f, 1.5f, 1.5f));
                }
            }
        }

        private void BuildGrandPlazaBanners(CityMazeCatalog catalog, float baseY)
        {
            Material bannerFallbackMat = CityMeshAssets.CreateLitMaterial(new Color(0.42f, 0.20f, 0.68f, 1f), smoothness: 0.20f);

            var spots = catalog.PlazaBanners;
            float[] yaws = { 180f, 180f, 180f, 180f, 90f, -90f };

            for (int i = 0; i < spots.Count; i++)
            {
                var bRoot = new GameObject("PlazaBanner_" + i).transform;
                bRoot.SetParent(_root, false);
                bRoot.localPosition = new Vector3(spots[i].X, baseY, spots[i].Z);

                float yaw = i < yaws.Length ? yaws[i] : 180f;
                GameObject model = CityMeshAssets.TryInstantiatePropModel(
                    "prop_plaza_banner",
                    bRoot,
                    scale: 1.75f,
                    tint: new Color(0.96f, 0.94f, 1.0f, 1f),
                    smoothness: 0.22f,
                    yawOffsetDegrees: yaw);

                if (model == null)
                {
                    CityMeshAssets.CreateMeshPart("FallbackCloth", bRoot, CityMeshAssets.Cube, bannerFallbackMat, new Vector3(0f, 2.0f, 0f), new Vector3(0.7f, 1.4f, 0.08f));
                }
            }
        }
    }
}
