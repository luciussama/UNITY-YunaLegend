using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders cerulean-blue fairy Nanda guiding Yuna along the luminous path
    /// and welcoming her serenely in the lantern-lit PREFEITURA square.
    /// </summary>
    public sealed class CityNandaView
    {
        private readonly Transform _root;
        private readonly Transform _wingLeft;
        private readonly Transform _wingRight;
        private readonly Light _auraLight;

        public CityNandaView(Transform parent, CityMazeCatalog catalog)
        {
            _root = new GameObject("Nanda_BlueFairy").transform;
            _root.SetParent(parent, false);
            _root.position = new Vector3(catalog.NandaPlazaX, 2.0f, catalog.NandaPlazaZ);

            // Mandatory cerulean-blue Nanda appearance & emanated light (AGENTS.md §3)
            Material coreMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.60f, 0.92f, 1.0f, 1f),
                smoothness: 0.6f,
                emission: new Color(0.32f, 0.80f, 1.0f, 1f) * 2.2f);
            Material wingMat = CityMeshAssets.CreateTransparentMaterial(new Color(0.55f, 0.90f, 1.0f, 0.65f));

            CityMeshAssets.CreateMeshPart("Core", _root, CityMeshAssets.Sphere, coreMat, Vector3.zero, Vector3.one * 0.34f, castShadows: false);

            _wingLeft = CityMeshAssets.CreateMeshPart(
                "WingL",
                _root,
                CityMeshAssets.Sphere,
                wingMat,
                new Vector3(-0.22f, 0.08f, -0.06f),
                new Vector3(0.32f, 0.16f, 0.05f),
                castShadows: false).transform;

            _wingRight = CityMeshAssets.CreateMeshPart(
                "WingR",
                _root,
                CityMeshAssets.Sphere,
                wingMat,
                new Vector3(0.22f, 0.08f, -0.06f),
                new Vector3(0.32f, 0.16f, 0.05f),
                castShadows: false).transform;

            var lightGo = new GameObject("NandaBlueLight");
            lightGo.transform.SetParent(_root, false);
            _auraLight = lightGo.AddComponent<Light>();
            _auraLight.type = LightType.Point;
            _auraLight.color = new Color(0.38f, 0.82f, 1.0f);
            _auraLight.intensity = 6.5f;
            _auraLight.range = 9.0f;
            _auraLight.shadows = LightShadows.None;
        }

        public void Sync(CityRun run, float dt)
        {
            Vector3 targetPos;
            if (run.Phase == CityPhase.Ending || run.Phase == CityPhase.Complete || run.CurrentDistrict == CityDistrict.TownHallPlaza)
            {
                targetPos = new Vector3(
                    run.Catalog.NandaPlazaX,
                    1.85f + Mathf.Sin(run.ElapsedSeconds * 2.4f) * 0.22f,
                    run.Catalog.NandaPlazaZ);
            }
            else if (run.IsEarmuffActive)
            {
                // Lead slightly ahead along the golden path when "Fome de ouvido" illuminates the way
                int nearest = run.Catalog.FindNearestWaypointIndex(run.PlayerX, run.PlayerZ);
                int ahead = Mathf.Min(nearest + 1, run.Catalog.GoldenPath.Count - 1);
                CityWaypoint wp = run.Catalog.GoldenPath[ahead];
                Vector3 toWp = new Vector3(wp.X - run.PlayerX, 0f, wp.Z - run.PlayerZ);
                if (toWp.magnitude > 4.2f)
                {
                    toWp = toWp.normalized * 4.2f;
                }

                targetPos = new Vector3(
                    run.PlayerX + toWp.x,
                    2.05f + Mathf.Sin(run.ElapsedSeconds * 3.1f) * 0.25f,
                    run.PlayerZ + toWp.z);
            }
            else
            {
                // Hover gently nearby watching over Yuna
                targetPos = new Vector3(
                    run.PlayerX + 1.3f,
                    2.25f + Mathf.Sin(run.ElapsedSeconds * 2.5f) * 0.20f,
                    run.PlayerZ + 1.1f);
            }

            _root.position = Vector3.Lerp(_root.position, targetPos, Mathf.Clamp01(dt * 3.5f));

            float flap = Mathf.Sin(run.ElapsedSeconds * 16f) * 28f;
            _wingLeft.localRotation = Quaternion.Euler(0f, flap, 15f);
            _wingRight.localRotation = Quaternion.Euler(0f, -flap, -15f);
            _auraLight.intensity = run.IsEarmuffActive ? 8.0f : 5.2f;
        }
    }
}
