using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders diegetic nocturnal city obstacles (vintage European compact cars, rustic flower market carts,
    /// bustling crowd clusters, and street crates) blocking passages.
    /// When Yuna wears her "Fome de ouvido", ONLY true-route obstacles smoothly slide/yield aside to clear the path!
    /// </summary>
    public sealed class CityStreetBlockersView
    {
        private sealed class BlockerEntry
        {
            public CityStreetBlocker Spec;
            public Transform Root;
            public Vector3 ClosedPos;
            public Vector3 OpenPos;
        }

        private readonly List<BlockerEntry> _entries = new List<BlockerEntry>();

        public CityStreetBlockersView(Transform parent, CityMazeCatalog catalog)
        {
            var root = new GameObject("CityStreetBlockers").transform;
            root.SetParent(parent, false);

            Material carNavyMat = CityMeshAssets.CreateLitMaterial(new Color(0.16f, 0.28f, 0.40f, 1f), smoothness: 0.55f, metallic: 0.25f);
            Material carGlassMat = CityMeshAssets.CreateLitMaterial(new Color(0.32f, 0.46f, 0.58f, 1f), smoothness: 0.85f);
            Material brassMat = CityMeshAssets.CreateLitMaterial(new Color(0.76f, 0.60f, 0.30f, 1f), smoothness: 0.65f, metallic: 0.70f);
            Material headlightMat = CityMeshAssets.CreateLitMaterial(new Color(1.0f, 0.90f, 0.60f, 1f), emission: new Color(1.0f, 0.78f, 0.35f, 1f) * 2.0f);
            Material tireMat = CityMeshAssets.CreateLitMaterial(new Color(0.10f, 0.11f, 0.14f, 1f), smoothness: 0.20f);

            Texture2D woodTex = Resources.Load<Texture2D>("Picnic/tile-wood");
            Material woodMat = CityMeshAssets.CreateLitMaterial(new Color(0.66f, 0.46f, 0.28f, 1f), woodTex, smoothness: 0.22f);
            Material awningWarmMat = CityMeshAssets.CreateLitMaterial(new Color(0.76f, 0.38f, 0.26f, 1f), smoothness: 0.18f);
            Material awningCreamMat = CityMeshAssets.CreateLitMaterial(new Color(0.88f, 0.80f, 0.68f, 1f), smoothness: 0.18f);
            Material foliageMat = CityMeshAssets.LoadCityPbrMaterial("foliage", new Color(0.85f, 0.90f, 0.85f, 1f), new Vector2(1.5f, 1.5f), smoothness: 0.16f, bumpScale: 1.2f);
            Material purpleBloomMat = CityMeshAssets.CreateLitMaterial(new Color(0.66f, 0.42f, 0.92f, 1f), emission: new Color(0.16f, 0.08f, 0.26f, 1f));
            Material coatMat = CityMeshAssets.CreateLitMaterial(new Color(0.13f, 0.15f, 0.23f, 1f), smoothness: 0.22f);
            Material headMat = CityMeshAssets.CreateLitMaterial(new Color(0.24f, 0.26f, 0.34f, 1f), smoothness: 0.20f);
            Material ironMat = CityMeshAssets.CreateLitMaterial(new Color(0.12f, 0.14f, 0.18f, 1f), smoothness: 0.60f, metallic: 0.65f);

            for (int i = 0; i < catalog.StreetBlockers.Count; i++)
            {
                CityStreetBlocker spec = catalog.StreetBlockers[i];
                float baseY = catalog.GetGroundElevation(spec.CenterX, spec.CenterZ);
                var bRoot = new GameObject(spec.Id).transform;
                bRoot.SetParent(root, false);
                Vector3 closedPos = new Vector3(spec.CenterX, baseY, spec.CenterZ);
                bRoot.localPosition = closedPos;
                bRoot.localRotation = Quaternion.Euler(0f, spec.YawDegrees, 0f);

                switch (spec.Kind)
                {
                    case CityBlockerKind.VintageCar:
                        BuildVintageCar(bRoot, carNavyMat, carGlassMat, brassMat, headlightMat, tireMat, woodMat);
                        break;

                    case CityBlockerKind.FlowerCart:
                        BuildFlowerCart(bRoot, woodMat, awningWarmMat, awningCreamMat, foliageMat, purpleBloomMat, headlightMat, ironMat);
                        break;

                    case CityBlockerKind.CrowdCluster:
                        BuildCrowdCluster(bRoot, coatMat, headMat);
                        break;

                    case CityBlockerKind.StreetCrates:
                    default:
                        BuildStreetCrates(bRoot, woodMat, ironMat);
                        break;
                }

                Vector3 openPos = spec.ClearsWithEarmuffs
                    ? new Vector3(spec.CenterX + spec.SlideOffsetX, baseY, spec.CenterZ + spec.SlideOffsetZ)
                    : closedPos;

                _entries.Add(new BlockerEntry
                {
                    Spec = spec,
                    Root = bRoot,
                    ClosedPos = closedPos,
                    OpenPos = openPos
                });
            }
        }

        public void Sync(CityRun run)
        {
            float openT = Mathf.Clamp01(run.BarrierOpenFactor);
            float smooth = openT * openT * (3f - 2f * openT);

            for (int i = 0; i < _entries.Count; i++)
            {
                BlockerEntry e = _entries[i];
                if (!e.Spec.ClearsWithEarmuffs)
                {
                    continue;
                }

                e.Root.localPosition = Vector3.Lerp(e.ClosedPos, e.OpenPos, smooth);
            }
        }

        private static void BuildVintageCar(
            Transform parent,
            Material bodyMat,
            Material glassMat,
            Material brassMat,
            Material headlightMat,
            Material tireMat,
            Material woodMat)
        {
            GameObject model = CityMeshAssets.TryInstantiatePropModel(
                "prop_vintage_car",
                parent,
                scale: 1.48f,
                tint: new Color(0.90f, 0.92f, 0.98f, 1f),
                smoothness: 0.36f);

            if (model != null)
            {
                // Subtle warm headlight glow spheres in front of the vintage car
                var lightGo = new GameObject("CarHeadlightGlow");
                lightGo.transform.SetParent(parent, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.7f, 1.45f);
                var pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.84f, 0.50f);
                pt.intensity = 2.8f;
                pt.range = 4.5f;
                pt.shadows = LightShadows.None;
                return;
            }

            CityMeshAssets.CreateMeshPart("Chassis", parent, CityMeshAssets.Cube, bodyMat, new Vector3(0f, 0.56f, 0f), new Vector3(1.52f, 0.58f, 2.75f));
        }

        private static void BuildFlowerCart(
            Transform parent,
            Material woodMat,
            Material awningWarmMat,
            Material awningCreamMat,
            Material foliageMat,
            Material purpleBloomMat,
            Material lanternMat,
            Material ironMat)
        {
            GameObject model = CityMeshAssets.TryInstantiatePropModel(
                "prop_flower_cart",
                parent,
                scale: 1.32f,
                tint: new Color(0.92f, 0.92f, 0.98f, 1f),
                smoothness: 0.20f,
                yawOffsetDegrees: 90f);

            if (model != null)
            {
                var lightGo = new GameObject("CartLanternGlow");
                lightGo.transform.SetParent(parent, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.65f, 1.15f);
                var pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.78f, 0.40f);
                pt.intensity = 3.2f;
                pt.range = 5.0f;
                pt.shadows = LightShadows.None;
                return;
            }

            CityMeshAssets.CreateMeshPart("CartBed", parent, CityMeshAssets.Cube, woodMat, new Vector3(0f, 0.68f, 0f), new Vector3(1.38f, 0.44f, 2.35f));
        }

        private static void BuildCrowdCluster(Transform parent, Material coatMat, Material headMat)
        {
            float[] xs = { -1.15f, 0.0f, 1.15f };
            float[] zs = { 0.12f, -0.18f, 0.15f };
            float[] yaws = { 160f, 195f, 145f };
            for (int i = 0; i < xs.Length; i++)
            {
                var person = new GameObject("CrowdPerson_" + i).transform;
                person.SetParent(parent, false);
                person.localPosition = new Vector3(xs[i], 0f, zs[i]);
                GameObject model = CityMeshAssets.TryInstantiatePropModel(
                    "prop_pedestrian_adult",
                    person,
                    scale: 1.14f,
                    tint: new Color(0.84f, 0.86f, 0.94f, 1f),
                    smoothness: 0.20f,
                    yawOffsetDegrees: yaws[i]);

                if (model == null)
                {
                    CityMeshAssets.CreateMeshPart("Torso", person, CityMeshAssets.Cylinder, coatMat, new Vector3(0f, 1.35f, 0f), new Vector3(0.64f, 0.56f, 0.46f));
                    CityMeshAssets.CreateMeshPart("Head", person, CityMeshAssets.Sphere, headMat, new Vector3(0f, 2.12f, 0f), new Vector3(0.38f, 0.40f, 0.38f));
                }
            }
        }

        private static void BuildStreetCrates(Transform parent, Material woodMat, Material ironMat)
        {
            CityMeshAssets.CreateMeshPart("CrateA", parent, CityMeshAssets.Cube, woodMat, new Vector3(-0.52f, 0.44f, 0f), new Vector3(0.88f, 0.88f, 0.88f));
            CityMeshAssets.CreateMeshPart("CrateB", parent, CityMeshAssets.Cube, woodMat, new Vector3(0.48f, 0.44f, 0.12f), new Vector3(0.84f, 0.84f, 0.84f), Quaternion.Euler(0f, 16f, 0f));
            CityMeshAssets.CreateMeshPart("CrateTop", parent, CityMeshAssets.Cube, woodMat, new Vector3(-0.04f, 1.18f, 0.05f), new Vector3(0.74f, 0.64f, 0.74f), Quaternion.Euler(0f, -12f, 0f));
            CityMeshAssets.CreateMeshPart("Barrel", parent, CityMeshAssets.Cylinder, woodMat, new Vector3(0f, 0.48f, -0.82f), new Vector3(0.66f, 0.48f, 0.66f));
            CityMeshAssets.CreateMeshPart("Hoop", parent, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 0.48f, -0.82f), new Vector3(0.69f, 0.08f, 0.69f));
        }
    }
}
