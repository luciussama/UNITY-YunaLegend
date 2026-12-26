using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Builds handcrafted European storybook sidewalk edge ornaments matching the 10 houses:
    /// carved stone flower planters with purple/gold blossoms, stone-and-wood benches,
    /// mossy stone bollards, low stone masonry walls, and weathered wooden crate clusters.
    /// </summary>
    public sealed class CityStreetPropsView
    {
        public CityStreetPropsView(Transform parent, CityMazeCatalog catalog)
        {
            var root = new GameObject("CityStreetProps").transform;
            root.SetParent(parent, false);

            Material stoneMat = CityMeshAssets.LoadCityPbrMaterial(
                "curb_stone",
                new Color(0.84f, 0.86f, 0.94f, 1f),
                new Vector2(1.2f, 0.8f),
                smoothness: 0.24f,
                bumpScale: 1.35f);

            Material capStoneMat = CityMeshAssets.LoadCityPbrMaterial(
                "curb_stone",
                new Color(0.92f, 0.92f, 0.96f, 1f),
                new Vector2(1.0f, 0.4f),
                smoothness: 0.28f,
                bumpScale: 1.15f);

            Texture2D woodTex = Resources.Load<Texture2D>("Picnic/tile-wood");
            Material woodMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.74f, 0.56f, 0.40f, 1f),
                woodTex,
                smoothness: 0.22f);

            Material ironMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.11f, 0.13f, 0.17f, 1f),
                smoothness: 0.58f,
                metallic: 0.65f);

            Material soilMat = CityMeshAssets.CreateLitMaterial(new Color(0.18f, 0.13f, 0.10f, 1f), smoothness: 0.10f);
            Material foliageMat = CityMeshAssets.LoadCityPbrMaterial(
                "foliage",
                new Color(0.86f, 0.92f, 0.86f, 1f),
                new Vector2(2.0f, 2.0f),
                smoothness: 0.16f,
                bumpScale: 1.35f);
            Material purpleBloomMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.62f, 0.36f, 0.88f, 1f),
                smoothness: 0.25f,
                emission: new Color(0.16f, 0.08f, 0.28f, 1f));
            Material goldBloomMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.96f, 0.78f, 0.32f, 1f),
                smoothness: 0.25f,
                emission: new Color(0.24f, 0.16f, 0.04f, 1f));

            for (int i = 0; i < catalog.StreetProps.Count; i++)
            {
                CityStreetPropPlacement prop = catalog.StreetProps[i];
                var propRoot = new GameObject(prop.Id).transform;
                propRoot.SetParent(root, false);
                propRoot.localPosition = new Vector3(
                    prop.X,
                    catalog.GetGroundElevation(prop.X, prop.Z),
                    prop.Z);
                propRoot.localRotation = Quaternion.Euler(0f, prop.YawDegrees, 0f);

                switch (prop.Kind)
                {
                    case CityStreetPropKind.FlowerPlanter:
                        BuildFlowerPlanter(propRoot, stoneMat, capStoneMat, soilMat, foliageMat, purpleBloomMat, goldBloomMat);
                        break;

                    case CityStreetPropKind.StoneBench:
                        BuildStoneBench(propRoot, stoneMat, woodMat, ironMat);
                        break;

                    case CityStreetPropKind.MossyBollard:
                        BuildMossyBollard(propRoot, stoneMat, capStoneMat, ironMat);
                        break;

                    case CityStreetPropKind.LowStoneWall:
                        BuildLowStoneWall(propRoot, stoneMat, capStoneMat, foliageMat, purpleBloomMat);
                        break;

                    case CityStreetPropKind.WoodenCrateCluster:
                        BuildWoodenCrateCluster(propRoot, woodMat, ironMat);
                        break;

                    case CityStreetPropKind.StreetTree:
                        BuildStreetTree(propRoot, stoneMat, woodMat, foliageMat);
                        break;
                }
            }
        }

        private static void BuildFlowerPlanter(
            Transform parent,
            Material stoneMat,
            Material capStoneMat,
            Material soilMat,
            Material foliageMat,
            Material purpleBloomMat,
            Material goldBloomMat)
        {
            // Carved stone trough + beveled lip
            CityMeshAssets.CreateMeshPart("PlanterBase", parent, CityMeshAssets.Cube, stoneMat, new Vector3(0f, 0.26f, 0f), new Vector3(1.38f, 0.52f, 0.68f));
            CityMeshAssets.CreateMeshPart("PlanterRim", parent, CityMeshAssets.Cube, capStoneMat, new Vector3(0f, 0.54f, 0f), new Vector3(1.48f, 0.10f, 0.78f));
            CityMeshAssets.CreateMeshPart("SoilBed", parent, CityMeshAssets.Cube, soilMat, new Vector3(0f, 0.57f, 0f), new Vector3(1.24f, 0.06f, 0.54f));

            // Lush leafy bushes (cachos ondulados, não bolas) + purple &
            // warm gold storybook flowers matching the houses
            int planterSeed = Mathf.RoundToInt(parent.position.x * 7f + parent.position.z * 13f);
            float[] xs = { -0.40f, 0.0f, 0.40f };
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i];
                CityMeshAssets.CreateBushCluster(parent, "Bush_" + i, new Vector3(x, 0.74f, (i % 2 == 0) ? 0.04f : -0.04f), new Vector3(0.46f, 0.36f, 0.42f), foliageMat, planterSeed + i * 13);
                CityMeshAssets.CreateMeshPart("BloomA_" + i, parent, CityMeshAssets.Sphere, purpleBloomMat, new Vector3(x - 0.10f, 0.88f, 0.08f), Vector3.one * 0.14f, castShadows: false);
                CityMeshAssets.CreateMeshPart("BloomB_" + i, parent, CityMeshAssets.Sphere, goldBloomMat, new Vector3(x + 0.11f, 0.85f, -0.06f), Vector3.one * 0.12f, castShadows: false);
            }
        }

        private static void BuildStoneBench(
            Transform parent,
            Material stoneMat,
            Material woodMat,
            Material ironMat)
        {
            // Carved stone legs
            CityMeshAssets.CreateMeshPart("LegL", parent, CityMeshAssets.Cube, stoneMat, new Vector3(-0.72f, 0.24f, 0f), new Vector3(0.24f, 0.48f, 0.56f));
            CityMeshAssets.CreateMeshPart("LegR", parent, CityMeshAssets.Cube, stoneMat, new Vector3(0.72f, 0.24f, 0f), new Vector3(0.24f, 0.48f, 0.56f));

            // Warm weathered wood seat planks & backrest
            CityMeshAssets.CreateMeshPart("SeatPlankA", parent, CityMeshAssets.Cube, woodMat, new Vector3(0f, 0.50f, 0.12f), new Vector3(1.86f, 0.08f, 0.24f));
            CityMeshAssets.CreateMeshPart("SeatPlankB", parent, CityMeshAssets.Cube, woodMat, new Vector3(0f, 0.50f, -0.14f), new Vector3(1.86f, 0.08f, 0.24f));
            CityMeshAssets.CreateMeshPart("BackPlank", parent, CityMeshAssets.Cube, woodMat, new Vector3(0f, 0.84f, -0.26f), new Vector3(1.82f, 0.26f, 0.08f), Quaternion.Euler(-12f, 0f, 0f));

            // Wrought-iron armrests & backrest struts
            CityMeshAssets.CreateMeshPart("ArmL", parent, CityMeshAssets.Cube, ironMat, new Vector3(-0.88f, 0.66f, -0.02f), new Vector3(0.06f, 0.26f, 0.52f));
            CityMeshAssets.CreateMeshPart("ArmR", parent, CityMeshAssets.Cube, ironMat, new Vector3(0.88f, 0.66f, -0.02f), new Vector3(0.06f, 0.26f, 0.52f));
        }

        private static void BuildMossyBollard(
            Transform parent,
            Material stoneMat,
            Material capStoneMat,
            Material ironMat)
        {
            CityMeshAssets.CreateMeshPart("Plinth", parent, CityMeshAssets.Cube, capStoneMat, new Vector3(0f, 0.10f, 0f), new Vector3(0.56f, 0.20f, 0.56f));
            CityMeshAssets.CreateMeshPart("Shaft", parent, CityMeshAssets.Cylinder, stoneMat, new Vector3(0f, 0.48f, 0f), new Vector3(0.36f, 0.34f, 0.36f));
            CityMeshAssets.CreateMeshPart("IronCollar", parent, CityMeshAssets.Cylinder, ironMat, new Vector3(0f, 0.72f, 0f), new Vector3(0.40f, 0.04f, 0.40f));
            CityMeshAssets.CreateMeshPart("DomeCap", parent, CityMeshAssets.Sphere, capStoneMat, new Vector3(0f, 0.82f, 0f), new Vector3(0.38f, 0.24f, 0.38f));
        }

        private static void BuildLowStoneWall(
            Transform parent,
            Material stoneMat,
            Material capStoneMat,
            Material foliageMat,
            Material purpleBloomMat)
        {
            // Masonry wall segment + coping cap + end pillars + trailing ivy tuft
            CityMeshAssets.CreateMeshPart("WallBody", parent, CityMeshAssets.Cube, stoneMat, new Vector3(0f, 0.34f, 0f), new Vector3(2.40f, 0.68f, 0.44f));
            CityMeshAssets.CreateMeshPart("WallCap", parent, CityMeshAssets.Cube, capStoneMat, new Vector3(0f, 0.72f, 0f), new Vector3(2.52f, 0.10f, 0.54f));
            CityMeshAssets.CreateMeshPart("PillarL", parent, CityMeshAssets.Cube, stoneMat, new Vector3(-1.26f, 0.44f, 0f), new Vector3(0.54f, 0.88f, 0.56f));
            CityMeshAssets.CreateMeshPart("PillarR", parent, CityMeshAssets.Cube, stoneMat, new Vector3(1.26f, 0.44f, 0f), new Vector3(0.54f, 0.88f, 0.56f));
            CityMeshAssets.CreateMeshPart("IvyTuft", parent, CityMeshAssets.Sphere, foliageMat, new Vector3(0.45f, 0.76f, 0.16f), new Vector3(0.42f, 0.24f, 0.34f));
            CityMeshAssets.CreateMeshPart("IvyBloom", parent, CityMeshAssets.Sphere, purpleBloomMat, new Vector3(0.52f, 0.86f, 0.20f), Vector3.one * 0.12f, castShadows: false);
        }

        private static void BuildWoodenCrateCluster(
            Transform parent,
            Material woodMat,
            Material ironMat)
        {
            // Stacked rustic crate + iron-banded wooden barrel
            CityMeshAssets.CreateMeshPart("CrateLarge", parent, CityMeshAssets.Cube, woodMat, new Vector3(-0.32f, 0.34f, 0f), new Vector3(0.68f, 0.68f, 0.68f));
            CityMeshAssets.CreateMeshPart("CrateBand", parent, CityMeshAssets.Cube, ironMat, new Vector3(-0.32f, 0.34f, 0f), new Vector3(0.71f, 0.10f, 0.71f));
            CityMeshAssets.CreateMeshPart("BarrelBody", parent, CityMeshAssets.Cylinder, woodMat, new Vector3(0.36f, 0.40f, 0.12f), new Vector3(0.54f, 0.40f, 0.54f));
            CityMeshAssets.CreateMeshPart("BarrelHoopA", parent, CityMeshAssets.Cylinder, ironMat, new Vector3(0.36f, 0.22f, 0.12f), new Vector3(0.57f, 0.04f, 0.57f));
            CityMeshAssets.CreateMeshPart("BarrelHoopB", parent, CityMeshAssets.Cylinder, ironMat, new Vector3(0.36f, 0.58f, 0.12f), new Vector3(0.57f, 0.04f, 0.57f));
        }

        private static void BuildStreetTree(
            Transform parent,
            Material stoneMat,
            Material woodMat,
            Material foliageMat)
        {
            GameObject model = CityMeshAssets.TryInstantiatePropModel(
                "prop_street_tree",
                parent,
                scale: 1.65f,
                tint: new Color(0.84f, 0.90f, 0.96f, 1f),
                smoothness: 0.16f);

            if (model != null)
            {
                return;
            }

            // Fallback if 3D prop model is missing
            CityMeshAssets.CreateMeshPart("TreeBorder", parent, CityMeshAssets.Cube, stoneMat, new Vector3(0f, 0.09f, 0f), new Vector3(1.18f, 0.18f, 1.18f));
            CityMeshAssets.CreateMeshPart("Trunk", parent, CityMeshAssets.Cylinder, woodMat, new Vector3(0f, 0.78f, 0f), new Vector3(0.28f, 0.72f, 0.28f));
            CityMeshAssets.CreateMeshPart("CanopyCore", parent, CityMeshAssets.Sphere, foliageMat, new Vector3(0f, 1.88f, 0f), new Vector3(1.55f, 1.38f, 1.55f));
        }
    }
}
