using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Level-design environmental storytelling around every house's doorway and front yard:
    /// - Ruined/humble houses (PoorHouse/PoorHouse2): overgrown grass, crooked stepping stones, scattered trash sacks, toppled barrel, broken wood slats.
    /// - Low cottages (LowHouse/LowHouse2): cozy front garden lawn, stepping-stone path to the street, flowerbeds and doorway pots.
    /// - Townhouses (House/House2/House22): neat brick doorway walkway, manicured yard strips with stone edging and twin shrubs.
    /// - Urban buildings (Building/ApartmentBuilding): stone entry landing, iron railings and symmetrical stone planters.
    /// - PREFEITURA (CityHall): ceremonial flanking stone urns with night blossoms and low stone balustrades.
    /// </summary>
    public sealed class CityBuildingYardsView
    {
        private readonly Material _brickPathMat;
        private readonly Material _curbMat;
        private readonly Material _lushGrassMat;
        private readonly Material _wildGrassMat;
        private readonly Material _dirtMat;
        private readonly Material _woodMat;
        private readonly Material _trashBagMat;
        private readonly Material _paperDebrisMat;
        private readonly Material _terracottaMat;
        private readonly Material _ironMat;
        private readonly Material _purpleBloomMat;
        private readonly Material _goldBloomMat;
        private readonly Material _blueBloomMat;

        public CityBuildingYardsView(Transform parent, CityMazeCatalog catalog)
        {
            var root = new GameObject("CityBuildingYards").transform;
            root.SetParent(parent, false);

            _brickPathMat = CityMeshAssets.LoadCityPbrMaterial(
                "sidewalk_brick",
                new Color(0.84f, 0.82f, 0.86f, 1f),
                new Vector2(1.0f, 1.2f),
                smoothness: 0.25f,
                bumpScale: 1.20f);

            _curbMat = CityMeshAssets.LoadCityPbrMaterial(
                "curb_stone",
                new Color(0.80f, 0.82f, 0.90f, 1f),
                new Vector2(1.4f, 0.6f),
                smoothness: 0.24f,
                bumpScale: 1.25f);

            _lushGrassMat = CityMeshAssets.LoadCityPbrMaterial(
                "foliage",
                new Color(0.84f, 0.90f, 0.84f, 1f),
                new Vector2(1.8f, 1.8f),
                smoothness: 0.14f,
                bumpScale: 1.25f);
            _wildGrassMat = CityMeshAssets.LoadCityPbrMaterial(
                "foliage",
                new Color(0.76f, 0.78f, 0.62f, 1f),
                new Vector2(1.6f, 1.6f),
                smoothness: 0.12f,
                bumpScale: 1.20f);
            _dirtMat = CityMeshAssets.CreateLitMaterial(new Color(0.22f, 0.18f, 0.14f, 1f), smoothness: 0.10f);

            Texture2D woodTex = Resources.Load<Texture2D>("Picnic/tile-wood");
            _woodMat = CityMeshAssets.CreateLitMaterial(new Color(0.62f, 0.46f, 0.32f, 1f), woodTex, smoothness: 0.18f);
            _trashBagMat = CityMeshAssets.CreateLitMaterial(new Color(0.14f, 0.15f, 0.19f, 1f), smoothness: 0.35f);
            _paperDebrisMat = CityMeshAssets.CreateLitMaterial(new Color(0.68f, 0.64f, 0.56f, 1f), smoothness: 0.15f);
            _terracottaMat = CityMeshAssets.CreateLitMaterial(new Color(0.68f, 0.34f, 0.22f, 1f), smoothness: 0.24f);
            _ironMat = CityMeshAssets.CreateLitMaterial(new Color(0.12f, 0.14f, 0.18f, 1f), smoothness: 0.58f, metallic: 0.65f);

            _purpleBloomMat = CityMeshAssets.CreateLitMaterial(new Color(0.62f, 0.38f, 0.90f, 1f), emission: new Color(0.15f, 0.08f, 0.25f, 1f));
            _goldBloomMat = CityMeshAssets.CreateLitMaterial(new Color(0.96f, 0.78f, 0.32f, 1f), emission: new Color(0.22f, 0.15f, 0.04f, 1f));
            _blueBloomMat = CityMeshAssets.CreateLitMaterial(new Color(0.45f, 0.86f, 1.0f, 1f), emission: new Color(0.18f, 0.46f, 0.68f, 1f));

            for (int i = 0; i < catalog.Buildings.Count; i++)
            {
                CityBuildingPlacement b = catalog.Buildings[i];
                var yardRoot = new GameObject("Yard_" + b.Id).transform;
                yardRoot.SetParent(root, false);
                yardRoot.localPosition = new Vector3(b.CenterX, CityMazeCatalog.SidewalkElevation, b.CenterZ);
                yardRoot.localRotation = Quaternion.Euler(0f, b.YawDegrees, 0f);

                switch (b.Kind)
                {
                    case CityBuildingKind.PoorHouse:
                    case CityBuildingKind.PoorHouse2:
                        BuildRuinedHouseYard(yardRoot, b, i);
                        break;

                    case CityBuildingKind.LowHouse:
                    case CityBuildingKind.LowHouse2:
                        BuildCozyCottageGarden(yardRoot, b, i);
                        break;

                    case CityBuildingKind.House:
                    case CityBuildingKind.House2:
                    case CityBuildingKind.House22:
                        BuildTownhouseCourtyard(yardRoot, b);
                        break;

                    case CityBuildingKind.Building:
                    case CityBuildingKind.ApartmentBuilding:
                        BuildUrbanEntryApron(yardRoot, b);
                        break;

                    case CityBuildingKind.CityHall:
                        BuildCityHallApproach(yardRoot, b);
                        break;
                }
            }
        }

        private void BuildRuinedHouseYard(Transform parent, CityBuildingPlacement b, int seed)
        {
            float frontZ = b.HalfDepth + 0.10f;
            float yardW = b.HalfWidth * 2.05f;
            float yardD = 1.65f;

            // Patchy overgrown dirt & wild weed yard in front of the ruined house
            CityMeshAssets.CreateMeshPart("DirtPatch", parent, CityMeshAssets.Cube, _dirtMat, new Vector3(0f, 0.02f, frontZ + yardD * 0.42f), new Vector3(yardW, 0.04f, yardD), castShadows: false);

            // Wild overgrown grass tufts sprouting unevenly around the yard
            float[] gx = { -1.45f, -0.95f, -0.55f, 0.65f, 1.15f, 1.55f };
            float[] gz = { 0.35f, 0.95f, 0.55f, 0.80f, 0.40f, 1.05f };
            for (int g = 0; g < gx.Length; g++)
            {
                float sx = 0.42f + ((seed + g) % 3) * 0.14f;
                float sy = 0.22f + ((seed + g) % 2) * 0.12f;
                CityMeshAssets.CreateMeshPart(
                    "WildGrass_" + g,
                    parent,
                    CityMeshAssets.Sphere,
                    (g % 2 == 0) ? _wildGrassMat : _lushGrassMat,
                    new Vector3(gx[g], sy * 0.45f, frontZ + gz[g]),
                    new Vector3(sx, sy, sx * 0.9f),
                    castShadows: false);
            }

            // Crooked cracked stepping stones leading from doorway to street
            for (int s = 0; s < 3; s++)
            {
                float jitterX = (s % 2 == 0 ? -0.10f : 0.12f);
                CityMeshAssets.CreateMeshPart(
                    "SteppingStone_" + s,
                    parent,
                    CityMeshAssets.Cube,
                    _curbMat,
                    new Vector3(jitterX, 0.045f, frontZ + 0.28f + s * 0.50f),
                    new Vector3(0.56f, 0.06f, 0.38f),
                    Quaternion.Euler(0f, (s - 1) * 14f, 0f),
                    castShadows: false);
            }

            // Scattered trash sacks, crumpled paper debris & toppled broken planks/barrel
            CityMeshAssets.CreateMeshPart("TrashBagA", parent, CityMeshAssets.Sphere, _trashBagMat, new Vector3(-1.15f, 0.22f, frontZ + 0.42f), new Vector3(0.46f, 0.40f, 0.42f));
            CityMeshAssets.CreateMeshPart("TrashBagB", parent, CityMeshAssets.Sphere, _trashBagMat, new Vector3(-0.82f, 0.17f, frontZ + 0.62f), new Vector3(0.36f, 0.32f, 0.34f));
            CityMeshAssets.CreateMeshPart("PaperScrapA", parent, CityMeshAssets.Cube, _paperDebrisMat, new Vector3(-0.48f, 0.05f, frontZ + 0.85f), new Vector3(0.24f, 0.02f, 0.18f), Quaternion.Euler(0f, 32f, 0f), castShadows: false);
            CityMeshAssets.CreateMeshPart("PaperScrapB", parent, CityMeshAssets.Cube, _paperDebrisMat, new Vector3(0.88f, 0.05f, frontZ + 0.92f), new Vector3(0.22f, 0.02f, 0.20f), Quaternion.Euler(0f, -24f, 0f), castShadows: false);

            // Toppled wooden barrel & loose plank on the right side
            CityMeshAssets.CreateMeshPart("ToppledBarrel", parent, CityMeshAssets.Cylinder, _woodMat, new Vector3(1.18f, 0.24f, frontZ + 0.48f), new Vector3(0.42f, 0.34f, 0.42f), Quaternion.Euler(0f, 25f, 84f));
            CityMeshAssets.CreateMeshPart("BrokenPlank", parent, CityMeshAssets.Cube, _woodMat, new Vector3(0.82f, 0.07f, frontZ + 0.56f), new Vector3(0.85f, 0.06f, 0.16f), Quaternion.Euler(4f, -38f, 6f), castShadows: false);
        }

        private void BuildCozyCottageGarden(Transform parent, CityBuildingPlacement b, int seed)
        {
            float frontZ = b.HalfDepth + 0.08f;
            float yardW = b.HalfWidth * 1.95f;
            float yardD = 1.50f;

            // Cozy green front garden lawn framed by low stone border
            CityMeshAssets.CreateMeshPart("GardenBorder", parent, CityMeshAssets.Cube, _curbMat, new Vector3(0f, 0.05f, frontZ + yardD * 0.45f), new Vector3(yardW + 0.22f, 0.10f, yardD + 0.18f), castShadows: false);
            CityMeshAssets.CreateMeshPart("GardenLawn", parent, CityMeshAssets.Cube, _lushGrassMat, new Vector3(0f, 0.065f, frontZ + yardD * 0.45f), new Vector3(yardW, 0.09f, yardD), castShadows: false);

            // Warm brick path from cottage front door straight out to the sidewalk
            CityMeshAssets.CreateMeshPart("DoorWalkway", parent, CityMeshAssets.Cube, _brickPathMat, new Vector3(0f, 0.085f, frontZ + yardD * 0.52f), new Vector3(1.05f, 0.08f, yardD + 0.45f), castShadows: false);

            // Garden shrubs + purple/gold flowers on both sides of the path + terracotta door pots
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * 1.15f;
                CityMeshAssets.CreateBushCluster(parent, "GardenShrub_" + side, new Vector3(sx, 0.28f, frontZ + 0.65f), new Vector3(0.68f, 0.42f, 0.58f), _lushGrassMat, seed * 7 + side);
                CityMeshAssets.CreateMeshPart("FlowerA_" + side, parent, CityMeshAssets.Sphere, (seed % 2 == 0) ? _purpleBloomMat : _goldBloomMat, new Vector3(sx - 0.12f, 0.46f, frontZ + 0.68f), Vector3.one * 0.14f, castShadows: false);
                CityMeshAssets.CreateMeshPart("FlowerB_" + side, parent, CityMeshAssets.Sphere, (seed % 2 == 0) ? _goldBloomMat : _purpleBloomMat, new Vector3(sx + 0.14f, 0.43f, frontZ + 0.55f), Vector3.one * 0.12f, castShadows: false);

                // Terracotta flower pot right beside the doorway
                CityMeshAssets.CreateMeshPart("DoorPot_" + side, parent, CityMeshAssets.Cylinder, _terracottaMat, new Vector3(side * 0.66f, 0.20f, frontZ + 0.22f), new Vector3(0.26f, 0.18f, 0.26f));
                CityMeshAssets.CreateBushCluster(parent, "PotPlant_" + side, new Vector3(side * 0.66f, 0.36f, frontZ + 0.22f), new Vector3(0.28f, 0.22f, 0.28f), _lushGrassMat, seed * 11 + side + 5);
            }
        }

        private void BuildTownhouseCourtyard(Transform parent, CityBuildingPlacement b)
        {
            float frontZ = b.HalfDepth + 0.08f;
            float yardW = b.HalfWidth * 1.90f;
            float yardD = 1.35f;

            // Neat stone-edged miniature courtyard + brick doorway walkway
            CityMeshAssets.CreateMeshPart("CourtCurb", parent, CityMeshAssets.Cube, _curbMat, new Vector3(0f, 0.05f, frontZ + yardD * 0.46f), new Vector3(yardW + 0.20f, 0.10f, yardD + 0.18f), castShadows: false);
            CityMeshAssets.CreateMeshPart("CourtGrass", parent, CityMeshAssets.Cube, _lushGrassMat, new Vector3(0f, 0.065f, frontZ + yardD * 0.46f), new Vector3(yardW, 0.09f, yardD), castShadows: false);
            CityMeshAssets.CreateMeshPart("DoorPath", parent, CityMeshAssets.Cube, _brickPathMat, new Vector3(0f, 0.085f, frontZ + yardD * 0.52f), new Vector3(1.18f, 0.08f, yardD + 0.48f), castShadows: false);

            // Twin carved stone entry planters + trimmed hedges flanking the door path
            for (int side = -1; side <= 1; side += 2)
            {
                float px = side * 0.92f;
                CityMeshAssets.CreateMeshPart("EntryBox_" + side, parent, CityMeshAssets.Cube, _curbMat, new Vector3(px, 0.24f, frontZ + 0.34f), new Vector3(0.46f, 0.36f, 0.46f));
                CityMeshAssets.CreateBushCluster(parent, "EntryHedge_" + side, new Vector3(px, 0.54f, frontZ + 0.34f), new Vector3(0.46f, 0.42f, 0.46f), _lushGrassMat, Mathf.RoundToInt(parent.position.x * 7f + parent.position.z * 13f) + side + 9);
                CityMeshAssets.CreateMeshPart("EntryBloom_" + side, parent, CityMeshAssets.Sphere, _purpleBloomMat, new Vector3(px, 0.72f, frontZ + 0.36f), Vector3.one * 0.13f, castShadows: false);
            }
        }

        private void BuildUrbanEntryApron(Transform parent, CityBuildingPlacement b)
        {
            float frontZ = b.HalfDepth + 0.08f;
            float apronW = b.HalfWidth * 1.80f;

            // Clean stone entry landing connecting building facade to the brick sidewalk
            CityMeshAssets.CreateMeshPart("EntryLanding", parent, CityMeshAssets.Cube, _curbMat, new Vector3(0f, 0.06f, frontZ + 0.62f), new Vector3(apronW, 0.12f, 1.35f), castShadows: false);
            CityMeshAssets.CreateMeshPart("EntryRugStone", parent, CityMeshAssets.Cube, _brickPathMat, new Vector3(0f, 0.08f, frontZ + 0.68f), new Vector3(1.45f, 0.10f, 1.48f), castShadows: false);

            // Twin wrought-iron entry rails & stone flower urns
            for (int side = -1; side <= 1; side += 2)
            {
                float rx = side * 0.94f;
                CityMeshAssets.CreateMeshPart("RailPostA_" + side, parent, CityMeshAssets.Cylinder, _ironMat, new Vector3(rx, 0.36f, frontZ + 0.22f), new Vector3(0.06f, 0.30f, 0.06f));
                CityMeshAssets.CreateMeshPart("RailPostB_" + side, parent, CityMeshAssets.Cylinder, _ironMat, new Vector3(rx, 0.36f, frontZ + 0.98f), new Vector3(0.06f, 0.30f, 0.06f));
                CityMeshAssets.CreateMeshPart("RailTop_" + side, parent, CityMeshAssets.Cube, _ironMat, new Vector3(rx, 0.64f, frontZ + 0.60f), new Vector3(0.06f, 0.05f, 0.84f));
            }
        }

        private void BuildCityHallApproach(Transform parent, CityBuildingPlacement b)
        {
            float frontZ = b.HalfDepth + 0.25f;

            // Symmetrical ceremonial stone urns with glowing blue & gold night blooms flanking PREFEITURA steps
            for (int side = -1; side <= 1; side += 2)
            {
                float ux = side * 2.55f;
                CityMeshAssets.CreateMeshPart("HallUrnBase_" + side, parent, CityMeshAssets.Cube, _curbMat, new Vector3(ux, 0.28f, frontZ + 0.40f), new Vector3(0.76f, 0.56f, 0.76f));
                CityMeshAssets.CreateMeshPart("HallUrnRim_" + side, parent, CityMeshAssets.Cube, _curbMat, new Vector3(ux, 0.60f, frontZ + 0.40f), new Vector3(0.88f, 0.12f, 0.88f));
                CityMeshAssets.CreateBushCluster(parent, "HallFoliage_" + side, new Vector3(ux, 0.82f, frontZ + 0.40f), new Vector3(0.68f, 0.46f, 0.68f), _lushGrassMat, Mathf.RoundToInt(parent.position.x * 7f + parent.position.z * 13f) + side + 21);
                CityMeshAssets.CreateMeshPart("HallBloomBlue_" + side, parent, CityMeshAssets.Sphere, _blueBloomMat, new Vector3(ux - 0.14f, 1.02f, frontZ + 0.44f), Vector3.one * 0.16f, castShadows: false);
                CityMeshAssets.CreateMeshPart("HallBloomGold_" + side, parent, CityMeshAssets.Sphere, _goldBloomMat, new Vector3(ux + 0.16f, 0.98f, frontZ + 0.34f), Vector3.one * 0.14f, castShadows: false);
            }
        }
    }
}
