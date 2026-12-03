using UnityEngine;
using YunaLegend.DreamWorld.Core;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.DreamWorld.Runtime
{
    public sealed class DreamWorldPlayerController : MonoBehaviour
    {
        private static readonly Vector3 GliderGrip = new Vector3(0.031f, 0.012f, 0.027f);
        private static readonly Color Moonlight = new Color(0.84f, 0.91f, 1f);
        private static readonly Color NightmareShadowTint = new Color(0.42f, 0.24f, 0.26f);
        private static readonly Color NightmareRedRimTint = new Color(1.0f, 0.42f, 0.36f);
        private const float ClimbKneeProbeHeight = 0.42f;
        private const float ClimbChestProbeHeight = 0.86f;
        private const float DefaultStalkHalfDepth = 0.24f;
        private const float ClimbSurfaceClearance = 0.12f;

        [SerializeField] private Transform yunaVisualPivot;
        [SerializeField] private Transform contactShadowTransform;
        [SerializeField] private Transform gliderLeafTransform;
        [SerializeField] private SpriteRenderer nandaSleepingRenderer;
        [SerializeField] private Transform nandaSleepingRoot;
        [SerializeField] private Texture2D nandaSleepingTexture;
        [SerializeField] private Texture2D nandaFallbackAtlasTexture;

        private PicnicYunaRigView rig;
        private Sprite nandaSprite;
        private float clock;
        private float climbDistance;
        private float previousY;
        private bool wasClimbing;

        public void Configure(Transform visualPivot, Transform contactShadow, Transform gliderLeaf,
            SpriteRenderer nandaRenderer, Transform nandaRoot, Texture2D nandaSleepTex, Texture2D nandaFallbackTex)
        {
            yunaVisualPivot = visualPivot;
            contactShadowTransform = contactShadow;
            gliderLeafTransform = gliderLeaf;
            nandaSleepingRenderer = nandaRenderer;
            nandaSleepingRoot = nandaRoot;
            nandaSleepingTexture = nandaSleepTex;
            nandaFallbackAtlasTexture = nandaFallbackTex;
        }

        private void Awake()
        {
            EnsureVisuals();
        }

        private void EnsureVisuals()
        {
            if (rig != null || yunaVisualPivot == null)
            {
                return;
            }

            rig = yunaVisualPivot.gameObject.AddComponent<PicnicYunaRigView>();
            if (!rig.TryBuild(baseSortingOrder: 10))
            {
                Debug.LogError("O rig da Yuna do Jardim não carregou.", this);
            }

            yunaVisualPivot.localScale = Vector3.one * 1.48f;

            if (nandaSleepingRenderer == null)
            {
                return;
            }

            if (nandaSleepingTexture != null)
            {
                nandaSprite = Sprite.Create(nandaSleepingTexture,
                    new Rect(0f, 0f, nandaSleepingTexture.width, nandaSleepingTexture.height),
                    new Vector2(0.5f, 0.06f), nandaSleepingTexture.width / 1.52f);
            }
            else if (nandaFallbackAtlasTexture != null)
            {
                float width = nandaFallbackAtlasTexture.width / 4f;
                float height = nandaFallbackAtlasTexture.height / 2f;
                nandaSprite = Sprite.Create(nandaFallbackAtlasTexture, new Rect(0f, height, width, height),
                    new Vector2(0.5f, 0.04f), height / 1.48f);
            }

            nandaSleepingRenderer.sprite = nandaSprite;
            nandaSleepingRenderer.color = Moonlight;
        }

        public void SetPreviewPose(DreamWorldPhase phase)
        {
            EnsureVisuals();
            if (phase != DreamWorldPhase.Climbing)
            {
                rig?.ClearClimbDepthSplit();
            }

            ApplyPose(phase, 0f, 0f, 1, 0f, 0f);
            UpdateGliderLeaf(phase, 0f, 0f);
        }

        public void UpdatePlayer(DreamWorldSimulation sim, float dt, DreamWorldWorldPresenter worldPresenter = null)
        {
            if (sim == null)
            {
                return;
            }

            EnsureVisuals();
            clock += Mathf.Max(0f, dt);
            bool climbing = sim.Phase == DreamWorldPhase.Climbing;
            float climbVelocityY = 0f;
            if (climbing && wasClimbing)
            {
                float climbDelta = sim.Y - previousY;
                climbDistance += Mathf.Abs(climbDelta);
                if (dt > 0f)
                {
                    climbVelocityY = climbDelta / dt;
                }
            }
            else
            {
                climbDistance = 0f;
            }

            wasClimbing = climbing;
            previousY = sim.Y;
            float glideTilt = -sim.GlidePitch * Mathf.Rad2Deg * 1.4f;
            bool onInsect = sim.SupportKind == DreamWorldSupportKind.Beetle || sim.SupportKind == DreamWorldSupportKind.Bee;
            Vector3 position = DreamWorldCoordinates.ToWorldPoint(sim.X, sim.Y, onInsect ? -0.035f : -0.18f);
            if (sim.Phase == DreamWorldPhase.MudEnter)
            {
                float t = sim.MudTransitionProgress;
                if (t < 0.55f)
                {
                    position.y += Mathf.Sin((t / 0.55f) * Mathf.PI) * 0.42f;
                }
                else
                {
                    float sink = (t - 0.55f) / 0.45f;
                    position.y -= Mathf.SmoothStep(0f, 0.72f, sink);
                }
            }
            else if (sim.IsSubmergedInMud)
            {
                position.y -= 0.72f;
            }
            else if (sim.Phase == DreamWorldPhase.MudExit)
            {
                float t = sim.MudTransitionProgress;
                position.y -= Mathf.SmoothStep(0.72f, 0f, t);
            }
            else if (sim.IsHiddenBehindRock)
            {
                position.y -= 0.10f;
            }

            float poseTilt = glideTilt;
            float climbHalfDepth = DefaultStalkHalfDepth;
            float climbHalfWidth = 0.14f;
            if (climbing)
            {
                poseTilt = PositionBesideClimber(sim, worldPresenter, ref position, out climbHalfDepth, out climbHalfWidth);
            }
            else
            {
                rig?.ClearClimbDepthSplit();
            }

            transform.position = position;
            ApplyPose(
                sim.Phase,
                sim.VelocityX,
                climbing ? climbVelocityY : sim.VelocityY,
                sim.Facing,
                poseTilt,
                dt,
                sim.IsInCockroachZone,
                sim.IsHiddenBehindRock,
                sim.MudTransitionProgress,
                sim.CockroachDetectionLevel);
            if (climbing && rig != null && rig.IsBuilt)
            {
                SolveClimbArmContacts(sim, worldPresenter, position, climbVelocityY, climbHalfWidth);
            }

            UpdateGliderLeaf(sim.Phase, glideTilt, sim.Y);

            if (nandaSleepingRoot != null)
            {
                nandaSleepingRoot.gameObject.SetActive(sim.Phase == DreamWorldPhase.Opening);
                nandaSleepingRoot.localScale = new Vector3(1f, 1f + Mathf.Sin(clock * 1.6f) * 0.024f, 1f);
            }
        }

        private float PositionBesideClimber(DreamWorldSimulation sim, DreamWorldWorldPresenter worldPresenter,
            ref Vector3 position, out float halfDepth, out float halfWidthX)
        {
            halfDepth = DefaultStalkHalfDepth;
            halfWidthX = 0.12f;
            float kneeCenterX = position.x;
            float extraLeanDeg = 0f;

            if (worldPresenter != null)
            {
                bool hasKnee = worldPresenter.TryGetClimbSurface(sim, position.y + ClimbKneeProbeHeight, out Vector3 kneeContact, out float kneeHalfW);
                bool hasChest = worldPresenter.TryGetClimbSurface(sim, position.y + ClimbChestProbeHeight, out Vector3 chestContact, out float chestHalfW);

                if (hasKnee)
                {
                    halfDepth = Mathf.Clamp(Mathf.Abs(kneeContact.z), 0.065f, 0.45f);
                    halfWidthX = kneeHalfW;
                    kneeCenterX = kneeContact.x;
                }

                if (hasChest)
                {
                    halfDepth = Mathf.Max(halfDepth, Mathf.Clamp(Mathf.Abs(chestContact.z), 0.065f, 0.45f));
                    if (!hasKnee)
                    {
                        halfWidthX = chestHalfW;
                        kneeCenterX = chestContact.x;
                    }
                    else
                    {
                        // Se a lamina superior curvar em direcao ao peito/rosto de Yuna, inclina suavemente o corpo
                        // para tras sem arrancar os joelhos da haste (evitando empalamento E evitando flutuar).
                        float kneeSurfaceX = kneeCenterX - sim.Facing * kneeHalfW;
                        float chestSurfaceX = chestContact.x - sim.Facing * chestHalfW;
                        float chestIntrusion = (kneeSurfaceX - chestSurfaceX) * sim.Facing;
                        if (chestIntrusion > 0.02f)
                        {
                            extraLeanDeg = Mathf.Clamp(chestIntrusion * 65f, 0f, 14f) * sim.Facing;
                        }
                    }
                }
            }

            // Ancora a bacia exatamente pela superficie externa real nos joelhos, mantendo a haste
            // fisicamente entre as pernas e o peito/rosto fora da superficie em qualquer altura.
            float pelvisOffset = Mathf.Clamp(halfWidthX + ClimbSurfaceClearance, 0.20f, 0.30f);
            position.x = kneeCenterX - sim.Facing * pelvisOffset;
            position.z = 0f;
            rig?.SetClimbDepthSplit(
                backLimbsWorldZOffset: halfDepth + 0.14f,
                frontLimbsWorldZOffset: -(halfDepth + 0.12f),
                torsoWorldZOffset: -(halfDepth + 0.05f));

            float stalkLean = sim.CurrentClimber != null ? -sim.ClimberLean(sim.ClimberIndex) * Mathf.Rad2Deg : 0f;
            return stalkLean + extraLeanDeg;
        }

        private void SolveClimbArmContacts(
            DreamWorldSimulation sim,
            DreamWorldWorldPresenter worldPresenter,
            Vector3 pelvisWorldPos,
            float climbVelocityY,
            float fallbackHalfWidth)
        {
            DreamWorldClimbContactTargets contacts = DreamWorldYunaMotion.EvaluateClimbContacts(climbDistance, climbVelocityY, clock);
            float frontY = pelvisWorldPos.y + contacts.FrontHandHeight;
            float backY = pelvisWorldPos.y + contacts.BackHandHeight;

            float frontCenterX = pelvisWorldPos.x + sim.Facing * (fallbackHalfWidth + ClimbSurfaceClearance);
            float backCenterX = frontCenterX;
            float frontHalfW = fallbackHalfWidth;
            float backHalfW = fallbackHalfWidth;

            if (worldPresenter != null)
            {
                if (worldPresenter.TryGetClimbSurface(sim, frontY, out Vector3 frontHit, out float fw))
                {
                    frontCenterX = frontHit.x;
                    frontHalfW = fw;
                }

                if (worldPresenter.TryGetClimbSurface(sim, backY, out Vector3 backHit, out float bw))
                {
                    backCenterX = backHit.x;
                    backHalfW = bw;
                }
            }

            // Mao proxima apoia a face da haste voltada para a camera usando a largura real na altura dela;
            // mao distante dobra ao redor da planta acompanhando a largura real na altura da pegada alta.
            float reachClearance = 0.022f;
            float frontTargetX = frontCenterX - sim.Facing * (frontHalfW * 0.30f + (contacts.FrontHandPlanted ? 0f : reachClearance));
            float backTargetX = backCenterX + sim.Facing * (backHalfW * 0.35f + (contacts.BackHandPlanted ? 0f : reachClearance));

            Vector3 frontTarget = new Vector3(frontTargetX, frontY, 0f);
            Vector3 backTarget = new Vector3(backTargetX, backY, 0f);
            rig.SolveClimbArmsLocalIk(frontTarget, backTarget, sim.Facing);
        }

        private void ApplyPose(
            DreamWorldPhase phase,
            float vx,
            float vy,
            int facing,
            float tilt,
            float dt,
            bool inCockroachZone = false,
            bool hidingBehindRock = false,
            float mudTransition = 0f,
            float alertLevel = 0f)
        {
            bool grounded = phase == DreamWorldPhase.Grounded || phase == DreamWorldPhase.GlideApproach
                || phase == DreamWorldPhase.Opening || phase == DreamWorldPhase.Finished;
            if (contactShadowTransform != null)
            {
                contactShadowTransform.gameObject.SetActive(grounded);
            }

            if (rig == null)
            {
                return;
            }

            var pose = DreamWorldYunaMotion.Evaluate(
                phase, vx, vy, clock, climbDistance,
                inCockroachZone, hidingBehindRock, mudTransition, alertLevel);
            Color lighting = Moonlight;
            if (inCockroachZone)
            {
                float exposure = hidingBehindRock || phase == DreamWorldPhase.MudSubmerged ? 0f : (0.35f + alertLevel * 0.65f);
                lighting = Color.Lerp(NightmareShadowTint, NightmareRedRimTint, exposure);
            }

            rig.ApplyPose(pose, facing, 1f, dt, extraTiltDeg: tilt, onGround: grounded, lighting: lighting);
        }

        private void UpdateGliderLeaf(DreamWorldPhase phase, float pitch, float supportY)
        {
            if (gliderLeafTransform == null)
            {
                return;
            }

            if (phase == DreamWorldPhase.GlideApproach)
            {
                gliderLeafTransform.gameObject.SetActive(true);
                gliderLeafTransform.SetPositionAndRotation(
                    DreamWorldCoordinates.ToWorldPoint(DreamWorldConfig.GlideApproachTipX, supportY - 23f, -0.30f),
                    Quaternion.Euler(12f, 90f, -12f));
                return;
            }

            bool show = phase == DreamWorldPhase.GlideGust || phase == DreamWorldPhase.Gliding;
            gliderLeafTransform.gameObject.SetActive(show);
            if (show)
            {
                gliderLeafTransform.localRotation = Quaternion.Euler(14f + Mathf.Sin(clock * 8f) * 2.8f, 90f, pitch);
                if (rig != null && rig.IsBuilt)
                {
                    Vector3 hand = transform.InverseTransformPoint(rig.FrontHandPosition);
                    Vector3 grip = gliderLeafTransform.localRotation * Vector3.Scale(GliderGrip, gliderLeafTransform.localScale);
                    gliderLeafTransform.localPosition = hand - grip;
                }
            }
        }

        private void OnDestroy()
        {
            if (nandaSprite != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(nandaSprite);
                }
                else
                {
                    DestroyImmediate(nandaSprite);
                }
            }
        }
    }
}
