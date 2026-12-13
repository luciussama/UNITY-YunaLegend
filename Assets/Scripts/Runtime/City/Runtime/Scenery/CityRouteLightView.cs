using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>Accents one existing street lantern, with no route ribbon or new scene props.</summary>
    public sealed class CityRouteLightView
    {
        private sealed class Lantern
        {
            public Light Light;
            public Material Glass;
            public float BaseIntensity;
            public Color BaseColor;
            public Color BaseEmission;
            public float LastAccent;
        }

        private readonly List<Lantern> _lanterns = new List<Lantern>();
        private float _strength;

        public int ActiveLanternIndex { get; private set; } = -1;

        public void Register(Light light, Renderer glass)
        {
            Material material = glass.material;
            _lanterns.Add(new Lantern
            {
                Light = light,
                Glass = material,
                BaseIntensity = light.intensity,
                BaseColor = light.color,
                BaseEmission = material.GetColor("_EmissionColor")
            });
        }

        public void Sync(CityRun run, float dt, float viewportAspect)
        {
            int requested = -1;
            if (run.Phase == CityPhase.Exploring
                && CityRouteLightPolicy.IsPilotPassage(run.NextBarrierId, run.StoryStage))
            {
                requested = CityRouteLightPolicy.FindLantern(run.Catalog,
                    run.GuidanceWaypointIndex, run.PlayerX, run.PlayerZ, viewportAspect);
            }

            if (requested != ActiveLanternIndex)
            {
                _strength = Mathf.MoveTowards(_strength, 0f, dt * 4f);
                if (_strength <= 0f)
                {
                    ActiveLanternIndex = requested;
                }
            }
            else
            {
                _strength = Mathf.MoveTowards(_strength, requested >= 0 ? 1f : 0f, dt * 2f);
            }

            for (int i = 0; i < _lanterns.Count; i++)
            {
                Lantern lamp = _lanterns[i];
                float accent = i == ActiveLanternIndex ? _strength : 0f;
                if (accent == lamp.LastAccent)
                {
                    continue;
                }

                lamp.LastAccent = accent;
                lamp.Light.intensity = lamp.BaseIntensity * (1f + 0.45f * accent);
                lamp.Light.color = Color.Lerp(lamp.BaseColor, new Color(1f, 0.86f, 0.59f), accent);
                lamp.Glass.SetColor("_EmissionColor", Color.Lerp(lamp.BaseEmission,
                    new Color(1f, 0.84f, 0.50f) * 3.1f, accent));
            }
        }
    }
}
