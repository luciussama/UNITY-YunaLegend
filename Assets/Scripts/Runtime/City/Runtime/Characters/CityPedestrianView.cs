using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders dark silhouetted nocturnal adults patrolling the streets with pulsing orange-red
    /// noise ripples that soften into calm cerulean shadows when Yuna activates "Fome de ouvido".
    /// </summary>
    public sealed class CityPedestrianView
    {
        private sealed class PedEntry
        {
            public Transform Root;
            public Transform LeftLeg;
            public Transform RightLeg;
            public Transform NoiseRing;
            public Material NoiseRingMat;
        }

        private readonly List<PedEntry> _entries = new List<PedEntry>();

        public CityPedestrianView(Transform parent, CityMazeCatalog catalog)
        {
            var root = new GameObject("CityPedestrians").transform;
            root.SetParent(parent, false);

            Material coatMat = CityMeshAssets.CreateLitMaterial(new Color(0.11f, 0.13f, 0.20f, 1f), smoothness: 0.25f);
            Material headMat = CityMeshAssets.CreateLitMaterial(new Color(0.22f, 0.24f, 0.32f, 1f), smoothness: 0.20f);

            for (int i = 0; i < catalog.Pedestrians.Count; i++)
            {
                CityPedestrianSpec spec = catalog.Pedestrians[i];
                var pedRoot = new GameObject(spec.Id).transform;
                pedRoot.SetParent(root, false);

                // Tall adult silhouette (roughly 2x height of 5-year-old Yuna for authentic scale!)
                CityMeshAssets.CreateMeshPart("CoatTorso", pedRoot, CityMeshAssets.Cylinder, coatMat, new Vector3(0f, 1.45f, 0f), new Vector3(0.62f, 0.58f, 0.44f));
                CityMeshAssets.CreateMeshPart("Head", pedRoot, CityMeshAssets.Sphere, headMat, new Vector3(0f, 2.22f, 0f), new Vector3(0.38f, 0.40f, 0.38f));

                var leftLeg = new GameObject("LeftLeg").transform;
                leftLeg.SetParent(pedRoot, false);
                leftLeg.localPosition = new Vector3(-0.15f, 0.88f, 0f);
                CityMeshAssets.CreateMeshPart("LegMesh", leftLeg, CityMeshAssets.Capsule, coatMat, new Vector3(0f, -0.44f, 0f), new Vector3(0.18f, 0.44f, 0.18f));

                var rightLeg = new GameObject("RightLeg").transform;
                rightLeg.SetParent(pedRoot, false);
                rightLeg.localPosition = new Vector3(0.15f, 0.88f, 0f);
                CityMeshAssets.CreateMeshPart("LegMesh", rightLeg, CityMeshAssets.Capsule, coatMat, new Vector3(0f, -0.44f, 0f), new Vector3(0.18f, 0.44f, 0.18f));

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
                    LeftLeg = leftLeg,
                    RightLeg = rightLeg,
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

                entry.Root.position = new Vector3(state.X, 0f, state.Z);
                Vector3 dir = new Vector3(state.FacingX, 0f, state.FacingZ);
                if (dir.sqrMagnitude > 0.001f)
                {
                    entry.Root.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                }

                float swing = Mathf.Sin(state.WalkPhase) * 24f;
                entry.LeftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
                entry.RightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);

                // Pulsing sensory noise aura
                float pulse = 0.90f + 0.12f * Mathf.Sin(run.ElapsedSeconds * 5.2f + i * 1.3f);
                float diam = state.NoiseRadius * 1.35f * pulse;
                entry.NoiseRing.localScale = new Vector3(diam, 0.012f, diam);

                Color ringColor = state.IsCalmed
                    ? new Color(0.36f, 0.78f, 1.0f, 0.09f)
                    : new Color(1.0f, 0.40f, 0.22f, 0.24f);
                if (entry.NoiseRingMat.HasProperty("_BaseColor")) entry.NoiseRingMat.SetColor("_BaseColor", ringColor);
                if (entry.NoiseRingMat.HasProperty("_Color")) entry.NoiseRingMat.SetColor("_Color", ringColor);
            }
        }
    }
}
