using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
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
        [SerializeField] private DreamWorldCockroachEscapePresenter cockroachEscapePresenter;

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
            ParticleSystem windParticles,
            DreamWorldCockroachEscapePresenter cockroachEscape = null)
        {
            climbers = climberBindings;
            climberRoots = null;
            presentedLayout = null;
            beetles = beetleBindings;
            beetleWingsReady = false;
            bees = beeBindings;
            beeWingsReady = false;
            spiders = spiderBindings;
            checkpointGlows = glowBindings;
            skyBackdropRoot = skyRoot;
            moonParallaxRoot = moonRoot;
            cloudLayerRoot = cloudRoot;
            abyssFogRoot = fogRoot;
            cameraTransform = camTransform;
            windRibbons = windParticles;
            cockroachEscapePresenter = cockroachEscape;
        }

        public void UpdateWorld(DreamWorldSimulation sim)
        {
            if (sim == null)
            {
                return;
            }

            float t = sim.Time;
            UpdateClimbers(sim);
            UpdateBeetles(sim, t);
            UpdateBees(sim, t);
            UpdateSpiders(sim, t);
            UpdateLaunchScenery(sim);
            UpdateCheckpoints(sim, t);
            UpdateBackdropAndParallax(t);
            UpdateWindVfx(sim);
            UpdateCentipedeScenery(sim, t);
            UpdateButterflyScenery(sim);
            cockroachEscapePresenter?.UpdateEscape(sim);
        }

        private void UpdateCentipedeScenery(DreamWorldSimulation sim, float time)
        {
            if (!centipedeSceneryInitialized)
            {
                centipedeSceneryInitialized = true;
                DreamWorldPlatformSpec entrance = sim.Layout.FindCheckpoint(0);
                DreamWorldPlatformSpec exit = sim.Layout.FindCheckpoint(1);
                centipedeScenery = DreamWorldCentipedeScenery.Create(transform,
                    DreamWorldCoordinates.ToWorldX(entrance.Right),
                    DreamWorldCoordinates.ToWorldX(exit.CenterX));
            }

            centipedeScenery?.Update(time);
        }

        private void UpdateButterflyScenery(DreamWorldSimulation sim)
        {
            if (!butterflySceneryInitialized)
            {
                butterflySceneryInitialized = true;
                DreamWorldPlatformSpec entrance = sim.Layout.FindCheckpoint(2);
                DreamWorldPlatformSpec exit = sim.Layout.FindCheckpoint(3);
                float midpoint = (entrance.Right + exit.Left) * 0.5f;
                butterflyScenery = DreamWorldButterflyScenery.Create(transform, DreamWorldCoordinates.ToWorldX(midpoint));
            }

            Vector3 yunaEyeLine = DreamWorldCoordinates.ToWorldPoint(sim.X, sim.Y - DreamWorldConfig.YunaBodyHeight);
            butterflyScenery?.Update(yunaEyeLine, sim.Time);
        }

        public void SyncBackdropToCamera(float t = 0f)
        {
            UpdateBackdropAndParallax(t);
        }

        private DreamWorldCentipedeScenery centipedeScenery;
        private bool centipedeSceneryInitialized;
        private DreamWorldButterflyScenery butterflyScenery;
        private bool butterflySceneryInitialized;
        private bool beetleWingsReady;
        private bool beeWingsReady;
        private Transform[] climberRoots;
        private Transform[] silkStrands;
        private Renderer[] stalkRenderers;
        private DreamWorldLayoutSpec presentedLayout;
        private bool gustWasActive;
        private MeshCollider gripCollider;
        private int gripColliderIndex = -1;

        // Returns the real surface facing the player, at the requested world-space hand height.
        public bool TryGetClimbSurface(DreamWorldSimulation sim, float worldY, out Vector3 contact)
        {
            return TryGetClimbSurface(sim, worldY, out contact, out _);
        }

        public bool TryGetClimbSurface(DreamWorldSimulation sim, float worldY, out Vector3 contact, out float halfWidthX)
        {
            contact = default;
            halfWidthX = 0.14f;
            int index = sim.ClimberIndex;
            if (sim.Phase != DreamWorldPhase.Climbing || climberRoots == null ||
                index < 0 || index >= climberRoots.Length)
            {
                return false;
            }

            Transform root = climberRoots[index];
            var spec = sim.CurrentClimber;
            if (root == null || spec == null)
            {
                return false;
            }

            if (spec.Kind == DreamWorldClimberKind.Web &&
                (silkStrands[index] == null || !silkStrands[index].gameObject.activeSelf))
            {
                return false;
            }

            if (spec.Kind == DreamWorldClimberKind.Grass)
            {
                Transform meshTransform = root.Find(spec.Id + "_Mesh");
                if (meshTransform != null)
                {
                    // Projeta worldY diretamente sobre o eixo local Y inclinado da haste (exato mesmo com balanco)
                    // e transforma o contorno transversal 3D da malha (unityX = -objX) para coordenadas de mundo.
                    Vector3 upWorld = meshTransform.TransformVector(Vector3.up);
                    float localY = Mathf.Abs(upWorld.y) > 0.0001f
                        ? (worldY - meshTransform.position.y) / upWorld.y
                        : 0f;
                    DreamWorldStalkSlice slice = DreamWorldStalkProfile.Evaluate(localY);

                    Vector3 worldCenter = meshTransform.TransformPoint(new Vector3(slice.CenterX, localY, slice.CenterZ));
                    Vector3 axisX = meshTransform.TransformVector(new Vector3(slice.HalfWidthX, 0f, 0f));
                    Vector3 axisZ = meshTransform.TransformVector(new Vector3(0f, 0f, slice.HalfDepthZ));

                    halfWidthX = Mathf.Clamp(Mathf.Sqrt(axisX.x * axisX.x + axisZ.x * axisZ.x), 0.055f, 0.42f);
                    float halfDepthZ = Mathf.Clamp(Mathf.Sqrt(axisX.z * axisX.z + axisZ.z * axisZ.z), 0.065f, 0.45f);
                    contact = new Vector3(worldCenter.x, worldY, worldCenter.z - halfDepthZ);
                    return true;
                }
            }

            float centerX = DreamWorldCoordinates.ToWorldX(sim.ClimberXAt(index,
                DreamWorldCoordinates.GroundReferenceY - worldY / DreamWorldCoordinates.MetersPerUnit));
            halfWidthX = spec.Kind == DreamWorldClimberKind.Web ? 0.045f : 0.14f;
            float fallbackHalfDepth = spec.Kind == DreamWorldClimberKind.Web ? 0.06f : 0.18f;
            contact = new Vector3(centerX, worldY, root.position.z - fallbackHalfDepth);
            return true;
        }

        public bool TryGetClimberBounds(int index, out Bounds bounds)
        {
            Renderer stalk = stalkRenderers != null && index >= 0 && index < stalkRenderers.Length
                ? stalkRenderers[index]
                : null;
            bounds = stalk != null ? stalk.bounds : default;
            return stalk != null;
        }

        private void UpdateClimbers(DreamWorldSimulation sim)
        {
            if (climbers == null)
            {
                return;
            }

            if (climberRoots == null)
            {
                BindClimberRoots(sim);
            }

            for (int i = 0; i < climberRoots.Length; i++)
            {
                Transform root = climberRoots[i];
                if (root == null)
                {
                    continue;
                }

                bool held = sim.IsOnFallingClimber && sim.ClimberIndex == i;
                bool visible = held || sim.ClimberBreakAge(i) < 2.5f;
                if (root.gameObject.activeSelf != visible)
                {
                    root.gameObject.SetActive(visible);
                }

                if (visible)
                {
                    DreamWorldClimberSpec spec = sim.Layout.Climbers[i];
                    float anchorY = spec.Kind == DreamWorldClimberKind.Web
                        ? DreamWorldConfig.SpiderHighY
                        : spec.Bottom + sim.ClimberDrop(i);
                    root.position = new Vector3(
                        DreamWorldCoordinates.ToWorldX(spec.BaseX),
                        DreamWorldCoordinates.ToWorldY(anchorY),
                        root.position.z);
                    root.localRotation = Quaternion.Euler(0f, 0f, -sim.ClimberLean(i) * Mathf.Rad2Deg);
                }
            }
        }

        private void BindClimberRoots(DreamWorldSimulation sim)
        {
            // Resolve stable IDs so the saved scene can still supply its mesh bindings after a layout edit.
            var indices = new Dictionary<string, int>(sim.Layout.Climbers.Count);
            climberRoots = new Transform[sim.Layout.Climbers.Count];
            silkStrands = new Transform[climberRoots.Length];
            stalkRenderers = new Renderer[climberRoots.Length];
            for (int i = 0; i < climberRoots.Length; i++)
            {
                indices.Add(sim.Layout.Climbers[i].Id, i);
            }

            foreach (ClimberBinding binding in climbers)
            {
                if (binding.Root == null)
                {
                    continue;
                }

                if (indices.TryGetValue(binding.Root.name, out int index))
                {
                    climberRoots[index] = binding.Root;
                    if (sim.Layout.Climbers[index].BreaksOnGrab)
                    {
                        Transform mesh = binding.Root.Find(binding.Root.name + "_Mesh");
                        stalkRenderers[index] = mesh != null ? mesh.GetComponent<Renderer>() : null;
                    }

                    if (sim.Layout.Climbers[index].Kind == DreamWorldClimberKind.Web)
                    {
                        string silkName = binding.Root.name + "_Silk";
                        foreach (Transform child in binding.Root)
                        {
                            if (child.name == silkName)
                            {
                                silkStrands[index] = child;
                            }
                            else
                            {
                                child.gameObject.SetActive(false);
                            }
                        }
                    }
                }
                else
                {
                    binding.Root.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateBeetles(DreamWorldSimulation sim, float t)
        {
            if (beetles == null)
            {
                return;
            }

            if (!beetleWingsReady)
            {
                foreach (BeetleBinding beetle in beetles)
                {
                    if (beetle.Root == null)
                    {
                        continue;
                    }

                    // Keep the painted shell in front of both moving membranes at every angle.
                    if (!beetle.Root.TryGetComponent<SortingGroup>(out _))
                    {
                        beetle.Root.gameObject.AddComponent<SortingGroup>();
                    }
                    ConfigureBeetleWing(beetle.WingRight, farSide: true);
                    ConfigureBeetleWing(beetle.WingLeft, farSide: false);
                }

                beetleWingsReady = true;
            }

            for (int i = 0; i < beetles.Length; i++)
            {
                BeetleBinding b = beetles[i];
                if (b.Root == null || b.BeetleIndex < 0 || b.BeetleIndex >= sim.Layout.Beetles.Count)
                {
                    continue;
                }

                DreamWorldPoint pos = sim.BeetlePosition(b.BeetleIndex);
                b.Root.position = DreamWorldCoordinates.ToWorldPoint(pos.X, pos.Y + DreamWorldInsectSupport.BeetleRootOffset);

                float phase = t * 17.0f * Mathf.PI * 2f + b.BeetleIndex * 1.7f;
                ApplyBeetleWing(b.WingRight, phase - 1.15f, farSide: true);
                ApplyBeetleWing(b.WingLeft, phase, farSide: false);
            }
        }

        private static void ConfigureBeetleWing(Transform wing, bool farSide)
        {
            if (wing == null || wing.childCount == 0)
            {
                return;
            }

            // Ancora dentro da cavidade sob os elitros azul-esverdeados (Environment Artist Agent):
            // a raiz fica totalmente oculta atras da carapaca e as laminas se projetam para tras/cima
            // alem da ponta traseira do casco, fiel ao video de referencia.
            wing.localPosition = farSide
                ? new Vector3(0.08f, 1.06f, 0.28f)
                : new Vector3(-0.08f, 0.96f, 0.14f);
            Transform membrane = wing.GetChild(0);
            membrane.localScale = farSide ? new Vector3(1.42f, 1.08f, 1f) : new Vector3(1.52f, 1.16f, 1f);
            // The painted hinge is at 91% of U and 46% of V.
            membrane.localPosition = new Vector3(-0.41f * membrane.localScale.x,
                0.04f * membrane.localScale.y, 0f);
            membrane.GetComponent<Renderer>().sortingOrder = farSide ? -2 : -1;
        }

        private static void ApplyBeetleWing(Transform wing, float phase, bool farSide)
        {
            if (wing == null)
            {
                return;
            }

            float sweep = Mathf.Sin(phase);
            // Arco horizontal/diagonal para tras e levemente para cima (nunca pendendo para baixo nas patas)
            float pitch = (farSide ? -10f : 4f) + sweep * (farSide ? 14f : 16f);
            float yaw = (farSide ? 1f : -1f) * (10f + sweep * 8f);
            wing.localRotation = Quaternion.AngleAxis(pitch, Vector3.forward) *
                Quaternion.AngleAxis(yaw, Vector3.up);
        }

        private void UpdateBees(DreamWorldSimulation sim, float t)
        {
            if (bees == null)
            {
                return;
            }

            if (!beeWingsReady)
            {
                foreach (BeeBinding bee in bees)
                {
                    if (bee.Root == null)
                    {
                        continue;
                    }

                    // Keep the painted bee thorax in front of both fluttering wing membranes.
                    if (!bee.Root.TryGetComponent<SortingGroup>(out _))
                    {
                        bee.Root.gameObject.AddComponent<SortingGroup>();
                    }

                    ConfigureBeeWing(bee.WingLeft, farSide: false);
                    ConfigureBeeWing(bee.WingRight, farSide: true);
                }

                beeWingsReady = true;
            }

            for (int i = 0; i < bees.Length; i++)
            {
                BeeBinding b = bees[i];
                if (b.Root == null || b.BeeIndex < 0 || b.BeeIndex >= sim.Layout.Bees.Count)
                {
                    continue;
                }

                DreamWorldPoint pos = sim.BeePosition(b.BeeIndex);
                b.Root.position = DreamWorldCoordinates.ToWorldPoint(pos.X, pos.Y + DreamWorldInsectSupport.BeeRootOffset);

                float flap = Mathf.Sin((t * 34f) + (b.BeeIndex * 2.1f)) * 28f;
                if (b.WingLeft != null)
                {
                    b.WingLeft.localRotation = Quaternion.Euler(18f + flap, -16f, 22f);
                }

                if (b.WingRight != null)
                {
                    b.WingRight.localRotation = Quaternion.Euler(18f - flap, 16f, 10f);
                }
            }
        }

        private static void ConfigureBeeWing(Transform wing, bool farSide)
        {
            if (wing == null || wing.childCount == 0)
            {
                return;
            }

            // Anchor on the bee's upper thorax/back (never on the rear abdomen).
            wing.localPosition = farSide
                ? new Vector3(0.58f, 1.02f, 0.24f)
                : new Vector3(0.46f, 1.00f, 0.14f);
            Transform membrane = wing.GetChild(0);
            membrane.localScale = farSide ? new Vector3(0.76f, 0.70f, 1f) : new Vector3(0.84f, 0.78f, 1f);
            membrane.localPosition = new Vector3(-0.08f, membrane.localScale.y * 0.42f, 0f);
            if (membrane.TryGetComponent(out Renderer renderer))
            {
                renderer.sortingOrder = farSide ? -2 : -1;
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
                float sy = sim.SpiderYAt(spider, t);
                float sx = web.XAt(sy, t);
                Vector3 spiderPosition = DreamWorldCoordinates.ToWorldPoint(sx, sy, -0.12f);
                b.Root.position = spiderPosition;
                float warning = sim.SpiderWarningAt(spider, t);
                b.Root.localScale = new Vector3(1f - 0.12f * warning, 1f + 0.08f * warning, 1f);
                b.Root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 35f) * warning * 3f);

                Transform strand = silkStrands?[spider.ClimberIndex];
                if (strand == null)
                {
                    continue;
                }

                // Both endpoints are in the climb plane. The spider painting sits just in front.
                bool extended = sim.SpiderHasSilkAt(spider, t);
                strand.gameObject.SetActive(extended);
                if (!extended)
                {
                    continue;
                }

                Vector3 ceiling = strand.parent.position;
                Vector3 attachment = new Vector3(spiderPosition.x, spiderPosition.y, ceiling.z);
                Vector3 span = ceiling - attachment;
                strand.SetPositionAndRotation(attachment + span * 0.5f, Quaternion.FromToRotation(Vector3.up, span));
                strand.localScale = new Vector3(0.018f * (1f + warning * 0.4f), span.magnitude * 0.5f, 0.018f);
            }
        }

        private void UpdateLaunchScenery(DreamWorldSimulation sim)
        {
            if (presentedLayout == sim.Layout || climberRoots == null || climberRoots[0] == null)
            {
                return;
            }

            presentedLayout = sim.Layout;
            Transform environment = climberRoots[0].parent.parent;
            HideObsoleteScenery(environment, "Platforms_And_Clearing/rest-5");
            HideObsoleteScenery(environment, "Platforms_And_Clearing/CheckpointDew_5");
            // Clear the silhouette that crosses the launch sightline.
            HideObsoleteScenery(environment, "Background_Macro_Forest/BG_MacroGrass_284");

            Transform corridor = environment.Find("Glide_Thorn_Corridor");
            if (corridor == null)
            {
                return;
            }

            foreach (DreamWorldThornPairSpec thorn in sim.Layout.Thorns)
            {
                PlaceThorn(
                    corridor.Find(thorn.Id + "_Upper"),
                    thorn.X,
                    thorn.UpperTip,
                    thorn.UpperLength,
                    thorn.UpperHalfThickness,
                    upper: true);
                PlaceThorn(
                    corridor.Find(thorn.Id + "_Lower"),
                    thorn.X,
                    thorn.LowerTip,
                    thorn.LowerLength,
                    thorn.LowerHalfThickness,
                    upper: false);
            }
        }

        private static void HideObsoleteScenery(Transform root, string path)
        {
            Transform item = root.Find(path);
            if (item != null)
            {
                item.gameObject.SetActive(false);
            }
        }

        private static void PlaceThorn(
            Transform branch,
            float x,
            float rootY,
            float lengthUnits,
            float halfThicknessUnits,
            bool upper)
        {
            if (branch == null)
            {
                return;
            }

            const float referenceHalfThickness = 30f;
            float branchLength = DreamWorldCoordinates.ToWorldLength(lengthUnits);
            branch.position = new Vector3(DreamWorldCoordinates.ToWorldX(x),
                DreamWorldCoordinates.ToWorldY(rootY), 0f);
            branch.rotation = Quaternion.Euler(0f, 0f, upper ? 0f : 180f);
            float width = DreamWorldCoordinates.ToWorldLength(2f * halfThicknessUnits);
            float thicknessScale = halfThicknessUnits / referenceHalfThickness;
            branch.localScale = new Vector3(width / 0.282f, branchLength, 3.8f * thicknessScale);
        }

        private bool checkpointGlowsRemapped;

        // A cena salva carrega os indices de checkpoint da epoca da construcao. Se o layout
        // renumerar checkpoints (ex.: remocao do rest-3), remapeia cada glow para a plataforma
        // mais proxima pela posicao e apaga o glow de plataformas que deixaram de ser checkpoint.
        private void RemapCheckpointGlows(DreamWorldSimulation sim)
        {
            checkpointGlowsRemapped = true;
            if (checkpointGlows == null || sim.Layout == null)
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

                float lightX = b.GlowLight.transform.position.x;
                DreamWorldPlatformSpec nearest = null;
                float nearestDistance = float.MaxValue;
                for (int p = 0; p < sim.Layout.Platforms.Count; p++)
                {
                    DreamWorldPlatformSpec platform = sim.Layout.Platforms[p];
                    float platformX = platform.Kind == DreamWorldPlatformKind.MudGround
                        ? DreamWorldCoordinates.ToWorldX(platform.Left + 138f)
                        : DreamWorldCoordinates.ToWorldX(platform.CenterX);
                    float distance = Mathf.Abs(lightX - platformX);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearest = platform;
                    }
                }

                if (nearest == null || nearestDistance > 2f)
                {
                    continue;
                }

                if (nearest.CheckpointIndex < 0)
                {
                    b.GlowLight.enabled = false;
                    if (b.GlowLight.transform.parent != null)
                    {
                        b.GlowLight.transform.parent.gameObject.SetActive(false);
                    }
                }
                else
                {
                    b.CheckpointIndex = nearest.CheckpointIndex;
                    checkpointGlows[i] = b;
                }
            }
        }

        private void UpdateCheckpoints(DreamWorldSimulation sim, float t)
        {
            if (checkpointGlows == null)
            {
                return;
            }

            if (!checkpointGlowsRemapped)
            {
                RemapCheckpointGlows(sim);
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

            bool gust = sim.Phase == DreamWorldPhase.GlideGust;
            bool gliding = sim.Phase == DreamWorldPhase.Gliding;
            ParticleSystem.EmissionModule emission = windRibbons.emission;
            emission.enabled = gust || gliding;
            emission.rateOverTime = gust ? 32f : 14f;
            if (gust && !gustWasActive && Application.isPlaying)
            {
                windRibbons.Clear();
                ParticleSystem.MainModule main = windRibbons.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                windRibbons.Play();
                windRibbons.transform.localPosition = new Vector3(-7f, 0.5f, 11.5f);
                windRibbons.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                windRibbons.Emit(22);
            }
            else if (!gust && gustWasActive)
            {
                windRibbons.transform.localPosition = new Vector3(9f, 0f, 11.5f);
                windRibbons.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            }

            gustWasActive = gust;
        }
    }
}
