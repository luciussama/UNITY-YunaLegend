using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders the sensory noise walls that cover maze passages when Yuna is WITHOUT her "Fome de ouvido".
    /// Visually reads as a heavy nocturnal stone-and-noise wall blocking the alley, then smoothly sinks
    /// and dissolves in a serene cerulean shimmer the moment Yuna activates her earmuffs.
    /// </summary>
    public sealed class CityNoiseBarriersView
    {
        private sealed class BarrierEntry
        {
            public Transform Root;
            public Transform WallPivot;
            public Material WaveMat;
            public float BaseHeight;
            public float PhaseOffset;
        }

        private readonly List<BarrierEntry> _entries = new List<BarrierEntry>();

        public CityNoiseBarriersView(Transform parent, CityMazeCatalog catalog)
        {
            var root = new GameObject("CityNoiseBarriers").transform;
            root.SetParent(parent, false);

            Material wallStoneMat = CityMeshAssets.LoadCityPbrMaterial(
                "curb_stone",
                new Color(0.36f, 0.28f, 0.36f, 1f),
                new Vector2(2.2f, 1.4f),
                smoothness: 0.20f,
                bumpScale: 1.45f);

            Material capStoneMat = CityMeshAssets.LoadCityPbrMaterial(
                "curb_stone",
                new Color(0.46f, 0.34f, 0.40f, 1f),
                new Vector2(2.0f, 0.4f),
                smoothness: 0.25f,
                bumpScale: 1.25f);

            for (int i = 0; i < catalog.NoiseBarriers.Count; i++)
            {
                CityNoiseBarrier spec = catalog.NoiseBarriers[i];
                var bRoot = new GameObject(spec.Id).transform;
                bRoot.SetParent(root, false);
                bRoot.localPosition = new Vector3(spec.CenterX, 0.10f, spec.CenterZ);

                var pivot = new GameObject("WallPivot").transform;
                pivot.SetParent(bRoot, false);

                float w = spec.HalfWidth * 2f;
                float d = spec.HalfDepth * 2f;
                float h = spec.Height;

                // Main nocturnal masonry wall blocking the alley
                CityMeshAssets.CreateMeshPart(
                    "WallBody",
                    pivot,
                    CityMeshAssets.Cube,
                    wallStoneMat,
                    new Vector3(0f, h * 0.5f, 0f),
                    new Vector3(w, h, d));

                // Top stone coping ledge
                CityMeshAssets.CreateMeshPart(
                    "WallCoping",
                    pivot,
                    CityMeshAssets.Cube,
                    capStoneMat,
                    new Vector3(0f, h + 0.09f, 0f),
                    new Vector3(w + 0.16f, 0.18f, d + 0.16f));

                // Subtle vibrating amber-red sensory sound-wave bands across the wall face
                Material waveMat = CityMeshAssets.CreateTransparentMaterial(new Color(1.0f, 0.42f, 0.24f, 0.55f));
                for (int r = 0; r < 3; r++)
                {
                    float ry = 0.75f + r * 0.85f;
                    CityMeshAssets.CreateMeshPart(
                        "NoiseBand_" + r,
                        pivot,
                        CityMeshAssets.Cube,
                        waveMat,
                        new Vector3(0f, ry, 0f),
                        new Vector3(w + 0.08f, 0.10f, d + 0.08f),
                        castShadows: false);
                }

                _entries.Add(new BarrierEntry
                {
                    Root = bRoot,
                    WallPivot = pivot,
                    WaveMat = waveMat,
                    BaseHeight = h,
                    PhaseOffset = i * 1.15f
                });
            }
        }

        public void Sync(CityRun run)
        {
            float closed = Mathf.Clamp01(1f - run.BarrierOpenFactor);
            bool visible = closed > 0.02f;

            for (int i = 0; i < _entries.Count; i++)
            {
                BarrierEntry entry = _entries[i];
                entry.Root.gameObject.SetActive(visible);
                if (!visible)
                {
                    continue;
                }

                // Smoothly sink into the cobblestones as "Fome de ouvido" opens the passage
                float ease = closed * closed * (3f - 2f * closed);
                float tremble = run.IsEarmuffActive
                    ? 0f
                    : Mathf.Sin(run.ElapsedSeconds * 11f + entry.PhaseOffset) * 0.025f;

                entry.WallPivot.localScale = new Vector3(1f, Mathf.Max(0.02f, ease), 1f);
                entry.WallPivot.localPosition = new Vector3(tremble, 0f, 0f);

                // Sound-wave bands shift from pulsing orange-red (loud) to fading cerulean (opening)
                float pulse = 0.72f + 0.28f * Mathf.Sin(run.ElapsedSeconds * 5.8f + entry.PhaseOffset);
                Color waveColor = Color.Lerp(
                    new Color(0.36f, 0.86f, 1.0f, closed * 0.65f),
                    new Color(1.0f, 0.42f, 0.24f, 0.52f * pulse),
                    closed);
                if (entry.WaveMat.HasProperty("_BaseColor")) entry.WaveMat.SetColor("_BaseColor", waveColor);
                if (entry.WaveMat.HasProperty("_Color")) entry.WaveMat.SetColor("_Color", waveColor);
            }
        }
    }
}
