using System;
using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Atualiza todos os objetos 3D gerados no Hunyuan3D em tempo real a partir da simulacao pura:
    /// hastes de grama com balanco senoidal, besouros voadores, abelhas amigas com cotonete,
    /// aranhazinhas patrulhando teias, brilho de checkpoints e paralaxe da lua cheia.
    /// </summary>
    public sealed class DreamWorldWorldPresenter : MonoBehaviour
    {
        [Serializable]
        public struct ClimberBinding
        {
            public int ClimberIndex;
            public Transform Root;
            public float BaseWorldX;
            public float BaseWorldY;
        }

        [Serializable]
        public struct BeetleBinding
        {
            public int BeetleIndex;
            public Transform Root;
        }

        [Serializable]
        public struct BeeBinding
        {
            public int BeeIndex;
            public Transform Root;
        }

        [Serializable]
        public struct SpiderBinding
        {
            public int SpiderIndex;
            public Transform Root;
        }

        [Serializable]
        public struct CheckpointGlowBinding
        {
            public int CheckpointIndex;
            public Light GlowLight;
        }

        [SerializeField] private ClimberBinding[] climbers;
        [SerializeField] private BeetleBinding[] beetles;
        [SerializeField] private BeeBinding[] bees;
        [SerializeField] private SpiderBinding[] spiders;
        [SerializeField] private CheckpointGlowBinding[] checkpointGlows;
        [SerializeField] private Transform moonParallaxRoot;
        [SerializeField] private Transform cameraTransform;

        public void Configure(
            ClimberBinding[] climberBindings,
            BeetleBinding[] beetleBindings,
            BeeBinding[] beeBindings,
            SpiderBinding[] spiderBindings,
            CheckpointGlowBinding[] glowBindings,
            Transform moonRoot,
            Transform camTransform)
        {
            climbers = climberBindings;
            beetles = beetleBindings;
            bees = beeBindings;
            spiders = spiderBindings;
            checkpointGlows = glowBindings;
            moonParallaxRoot = moonRoot;
            cameraTransform = camTransform;
        }

        public void UpdateWorld(DreamWorldSimulation sim)
        {
            if (sim == null)
            {
                return;
            }

            float t = sim.Time;
            UpdateClimbers(sim, t);
            UpdateBeetles(sim, t);
            UpdateBees(sim, t);
            UpdateSpiders(sim, t);
            UpdateCheckpoints(sim, t);
            UpdateMoonParallax();
        }

        private void UpdateClimbers(DreamWorldSimulation sim, float t)
        {
            if (climbers == null)
            {
                return;
            }

            for (int i = 0; i < climbers.Length; i++)
            {
                ClimberBinding b = climbers[i];
                if (b.Root == null || b.ClimberIndex < 0 || b.ClimberIndex >= sim.Layout.Climbers.Count)
                {
                    continue;
                }

                DreamWorldClimberSpec spec = sim.Layout.Climbers[b.ClimberIndex];
                float topOffset = spec.XAt(spec.Top, t) - spec.BaseX;
                float height = Mathf.Max(100f, spec.Bottom - spec.Top);
                float bendAngleDeg = -Mathf.Atan2(topOffset, height) * Mathf.Rad2Deg * 1.15f;
                b.Root.localRotation = Quaternion.Euler(0f, 0f, bendAngleDeg);
            }
        }

        private void UpdateBeetles(DreamWorldSimulation sim, float t)
        {
            if (beetles == null)
            {
                return;
            }

            for (int i = 0; i < beetles.Length; i++)
            {
                BeetleBinding b = beetles[i];
                if (b.Root == null || b.BeetleIndex < 0 || b.BeetleIndex >= sim.Layout.Beetles.Count)
                {
                    continue;
                }

                DreamWorldPoint pos = sim.BeetlePosition(b.BeetleIndex);
                float hover = Mathf.Sin((t * 3.8f) + (b.BeetleIndex * 1.4f)) * 0.06f;
                Vector3 world = DreamWorldCoordinates.ToWorldPoint(pos.X, pos.Y, 0f);
                b.Root.position = new Vector3(world.x, world.y - 0.38f + hover, 0f);
            }
        }

        private void UpdateBees(DreamWorldSimulation sim, float t)
        {
            if (bees == null)
            {
                return;
            }

            for (int i = 0; i < bees.Length; i++)
            {
                BeeBinding b = bees[i];
                if (b.Root == null || b.BeeIndex < 0 || b.BeeIndex >= sim.Layout.Bees.Count)
                {
                    continue;
                }

                DreamWorldBeeSpec spec = sim.Layout.Bees[b.BeeIndex];
                float beeY = spec.TopAt(t);
                Vector3 world = DreamWorldCoordinates.ToWorldPoint(spec.X, beeY, 0f);
                float buzz = Mathf.Sin((t * 14f) + b.BeeIndex) * 0.025f;
                b.Root.position = new Vector3(world.x, world.y - 0.35f + buzz, 0f);
            }
        }

        private void UpdateSpiders(DreamWorldSimulation sim, float t)
        {
            if (spiders == null)
            {
                return;
            }

            for (int i = 0; i < spiders.Length; i++)
            {
                SpiderBinding b = spiders[i];
                if (b.Root == null || b.SpiderIndex < 0 || b.SpiderIndex >= sim.Layout.Spiders.Count)
                {
                    continue;
                }

                DreamWorldSpiderSpec spider = sim.Layout.Spiders[b.SpiderIndex];
                DreamWorldClimberSpec web = sim.Layout.Climbers[spider.ClimberIndex];
                float sy = spider.YAt(t);
                float sx = web.XAt(sy, t);
                Vector3 world = DreamWorldCoordinates.ToWorldPoint(sx, sy, -0.15f);
                b.Root.position = world;
            }
        }

        private void UpdateCheckpoints(DreamWorldSimulation sim, float t)
        {
            if (checkpointGlows == null)
            {
                return;
            }

            for (int i = 0; i < checkpointGlows.Length; i++)
            {
                CheckpointGlowBinding b = checkpointGlows[i];
                if (b.GlowLight == null)
                {
                    continue;
                }

                bool active = sim.CheckpointIndex >= b.CheckpointIndex;
                float pulse = 0.5f + (0.5f * Mathf.Sin(t * 3.2f));
                b.GlowLight.intensity = active ? (2.2f + (pulse * 1.4f)) : 0.45f;
            }
        }

        private void UpdateMoonParallax()
        {
            if (moonParallaxRoot == null || cameraTransform == null)
            {
                return;
            }

            Vector3 camPos = cameraTransform.position;
            moonParallaxRoot.position = new Vector3(camPos.x * 0.96f + 6.5f, camPos.y * 0.85f + 7.2f, 36f);
        }
    }
}
