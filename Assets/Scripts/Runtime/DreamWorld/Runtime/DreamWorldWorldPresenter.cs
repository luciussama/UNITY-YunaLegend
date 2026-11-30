using System;
using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Atualiza todos os objetos 3D otimizados do Hunyuan3D em tempo real a partir da simulacao pura:
    /// hastes de grama com balanco senoidal, besouros voadores com asas batendo, abelhas amigas com cotonete
    /// e asas animadas, aranhazinhas com olhos brilhantes, checkpoints, paralaxe da lua/nuvens/ceu/nevoa
    /// e particulas de esporos/vento acompanhando a camera ao longo dos 400m.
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
            public Transform WingLeft;
            public Transform WingRight;
        }

        [Serializable]
        public struct BeeBinding
        {
            public int BeeIndex;
            public Transform Root;
            public Transform WingLeft;
            public Transform WingRight;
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
        [SerializeField] private Transform skyBackdropRoot;
        [SerializeField] private Transform moonParallaxRoot;
        [SerializeField] private Transform cloudLayerRoot;
        [SerializeField] private Transform abyssFogRoot;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private ParticleSystem windRibbons;

        public void Configure(
            ClimberBinding[] climberBindings,
            BeetleBinding[] beetleBindings,
            BeeBinding[] beeBindings,
            SpiderBinding[] spiderBindings,
            CheckpointGlowBinding[] glowBindings,
            Transform skyRoot,
            Transform moonRoot,
            Transform cloudRoot,
            Transform fogRoot,
            Transform camTransform,
            ParticleSystem windParticles)
        {
            climbers = climberBindings;
            beetles = beetleBindings;
            bees = beeBindings;
            spiders = spiderBindings;
            checkpointGlows = glowBindings;
            skyBackdropRoot = skyRoot;
            moonParallaxRoot = moonRoot;
            cloudLayerRoot = cloudRoot;
            abyssFogRoot = fogRoot;
            cameraTransform = camTransform;
            windRibbons = windParticles;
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
            UpdateBackdropAndParallax(t);
            UpdateWindVfx(sim);
        }

        public void SyncBackdropToCamera(float t = 0f)
        {
            UpdateBackdropAndParallax(t);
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
                float hover = Mathf.Sin((t * 3.8f) + (b.BeetleIndex * 1.4f)) * 0.05f;
                Vector3 world = DreamWorldCoordinates.ToWorldPoint(pos.X, pos.Y, 0f);
                // Align beetle dorsal shell right beneath Yuna's feet
                b.Root.position = new Vector3(world.x, world.y - 1.38f + hover, 0f);

                float flap = Mathf.Sin((t * 28f) + (b.BeetleIndex * 1.7f)) * 22f;
                if (b.WingLeft != null)
                {
                    b.WingLeft.localRotation = Quaternion.Euler(18f + flap, -22f, 18f);
                }

                if (b.WingRight != null)
                {
                    b.WingRight.localRotation = Quaternion.Euler(18f - flap, 22f, -18f);
                }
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
                // Align bee fuzzy back right beneath Yuna's feet
                b.Root.position = new Vector3(world.x, world.y - 1.24f + buzz, 0f);

                float flap = Mathf.Sin((t * 34f) + (b.BeeIndex * 2.1f)) * 28f;
                if (b.WingLeft != null)
                {
                    b.WingLeft.localRotation = Quaternion.Euler(24f + flap, -18f, 24f);
                }

                if (b.WingRight != null)
                {
                    b.WingRight.localRotation = Quaternion.Euler(24f - flap, 18f, -24f);
                }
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
                Vector3 world = DreamWorldCoordinates.ToWorldPoint(sx, sy, -0.12f);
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
                b.GlowLight.intensity = active ? (2.4f + (pulse * 1.4f)) : 0.75f;
            }
        }

        private void UpdateBackdropAndParallax(float t)
        {
            if (cameraTransform == null)
            {
                return;
            }

            Vector3 camPos = cameraTransform.position;

            if (skyBackdropRoot != null)
            {
                skyBackdropRoot.position = new Vector3(camPos.x + 2.5f, camPos.y + 1.0f, 52f);
            }

            if (moonParallaxRoot != null)
            {
                moonParallaxRoot.position = new Vector3(camPos.x + 5.8f, camPos.y + 4.8f, 40f);
            }

            if (cloudLayerRoot != null)
            {
                float drift = Mathf.Repeat(t * 0.22f, 22f) - 11f;
                cloudLayerRoot.position = new Vector3(camPos.x + drift, camPos.y + 2.8f, 34f);
            }

            if (abyssFogRoot != null)
            {
                abyssFogRoot.position = new Vector3(camPos.x + 2.0f, camPos.y - 3.2f, 7.5f);
            }
        }

        private void UpdateWindVfx(DreamWorldSimulation sim)
        {
            if (windRibbons == null)
            {
                return;
            }

            bool gliding = sim.Phase == DreamWorldPhase.Gliding || sim.Phase == DreamWorldPhase.GlideGust;
            ParticleSystem.EmissionModule emission = windRibbons.emission;
            emission.enabled = gliding;
        }
    }
}
