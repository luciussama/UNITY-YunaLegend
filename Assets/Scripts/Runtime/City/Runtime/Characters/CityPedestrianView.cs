using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders patrolling nocturnal European adult pedestrians using the sculpted prop_pedestrian_adult 3D model,
    /// accompanied by pulsing orange-red noise ripples that soften into calm cerulean rings under "Fome de ouvido".
    /// </summary>
    public sealed class CityPedestrianView
    {
        private sealed class PedEntry
        {
            public Transform Root;
            public Transform BodyPivot;
            public Transform NoiseRing;
            public Material NoiseRingMat;
        }

        private readonly List<PedEntry> _entries = new List<PedEntry>();

        public CityPedestrianView(Transform parent, CityMazeCatalog catalog)
        {
            var root = new GameObject("CityPedestrians").transform;
            root.SetParent(parent, false);

            Material fallbackCoatMat = CityMeshAssets.CreateLitMaterial(new Color(0.11f, 0.13f, 0.20f, 1f), smoothness: 0.25f);

            for (int i = 0; i < catalog.Pedestrians.Count; i++)
            {
                CityPedestrianSpec spec = catalog.Pedestrians[i];
                var pedRoot = new GameObject(spec.Id).transform;
                pedRoot.SetParent(root, false);

                var bodyPivot = new GameObject("BodyPivot").transform;
                bodyPivot.SetParent(pedRoot, false);

                GameObject model = CityMeshAssets.TryInstantiatePropModel(
                    "prop_pedestrian_adult",
                    bodyPivot,
                    scale: 1.15f,
                    tint: new Color(0.86f, 0.88f, 0.96f, 1f),
                    smoothness: 0.20f,
                    yawOffsetDegrees: 180f);

                if (model == null)
                {
                    CityMeshAssets.CreateMeshPart("FallbackBody", bodyPivot, CityMeshAssets.Capsule, fallbackCoatMat, new Vector3(0f, 1.1f, 0f), new Vector3(0.6f, 1.1f, 0.6f));
                }

                // Ground noise ring (orange-red when loud, soft translucent blue when muffled)
                Material ringMat = CityMeshAssets.CreateTransparentMaterial(new Color(1.0f, 0.42f, 0.24f, 0.24f));
                var ring = CityMeshAssets.CreateMeshPart(
                    "NoiseRing",
                    pedRoot,
                    CityMeshAssets.Cylinder,
                    ringMat,
                    new Vector3(0f, 0.045f, 0f),
                    new Vector3(spec.NoiseRadius * 1.45f, 0.012f, spec.NoiseRadius * 1.45f),
                    castShadows: false);

                _entries.Add(new PedEntry
                {
                    Root = pedRoot,
                    BodyPivot = bodyPivot,
                    NoiseRing = ring.transform,
                    NoiseRingMat = ringMat
                });
            }
        }

        public void Sync(CityRun run)
        {
            var states = run.Pedestrians;
            for (int i = 0; i < _entries.Count && i < states.Count; i++)
            {
                PedEntry entry = _entries[i];
                CityPedestrianState state = states[i];

                float pedY = run.Catalog.GetGroundElevation(state.X, state.Z);
                entry.Root.position = new Vector3(state.X, pedY, state.Z);

                Vector3 dir = new Vector3(state.FacingX, 0f, state.FacingZ);
                if (dir.sqrMagnitude > 0.001f)
                {
                    entry.Root.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                }

                // Subtle rhythmic walking bob & side-to-side stride sway for sculpted 3D mesh
                float bob = Mathf.Abs(Mathf.Sin(state.WalkPhase)) * 0.08f;
                float sway = Mathf.Sin(state.WalkPhase) * 4.5f;
                entry.BodyPivot.localPosition = new Vector3(0f, bob, 0f);
                entry.BodyPivot.localRotation = Quaternion.Euler(0f, 0f, sway);

                float pulse = 0.90f + 0.12f * Mathf.Sin(run.ElapsedSeconds * 5.2f + i * 1.3f);
                float diam = state.NoiseRadius * 1.35f * pulse;
                entry.NoiseRing.localScale = new Vector3(diam, 0.012f, diam);

                Color ringColor = state.IsCalmed
                    ? new Color(0.36f, 0.78f, 1.0f, 0.09f)
                    : new Color(1.0f, 0.40f, 0.22f, 0.22f);
                if (entry.NoiseRingMat.HasProperty("_BaseColor")) entry.NoiseRingMat.SetColor("_BaseColor", ringColor);
                if (entry.NoiseRingMat.HasProperty("_Color")) entry.NoiseRingMat.SetColor("_Color", ringColor);
            }
        }
    }
}
