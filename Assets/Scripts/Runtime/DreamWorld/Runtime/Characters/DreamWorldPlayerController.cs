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
        private const float CrouchSpriteHeightMeters = 0.92f;
        private const float CrouchSpriteRefPixels = 440f;
        private const float CrouchSpriteBottomMarginPx = 4f;
        private const float CrouchWalkCycleDistancePx = 95f;
        private const int CrouchSpriteSortingOrder = 14;

        private static readonly string[] CrouchWalkResourcePaths =
        {
            "DreamWorldYuna/Yuna_Crouch_Walk_0",
            "DreamWorldYuna/Yuna_Crouch_Walk_1",
            "DreamWorldYuna/Yuna_Crouch_Walk_2",
            "DreamWorldYuna/Yuna_Crouch_Walk_3",
            "DreamWorldYuna/Yuna_Crouch_Walk_4",
            "DreamWorldYuna/Yuna_Crouch_Walk_5",
            "DreamWorldYuna/Yuna_Crouch_Walk_6",
        };
        private const string CrouchHideResourcePath = "DreamWorldYuna/Yuna_Crouch_Hide";
        private const string CrouchPanicResourcePath = "DreamWorldYuna/Yuna_Crouch_Panic";
        private const string MudJumpInResourcePath = "DreamWorldYuna/Yuna_Mud_JumpIn";
        private static readonly string[] MudSwimResourcePaths =
        {
            "DreamWorldYuna/Yuna_Mud_Swim_0",
            "DreamWorldYuna/Yuna_Mud_Swim_1",
            "DreamWorldYuna/Yuna_Mud_Swim_2",
            "DreamWorldYuna/Yuna_Mud_Swim_3",
        };
        private static readonly string[] MudClimbOutResourcePaths =
        {
            "DreamWorldYuna/Yuna_Mud_ClimbOut_0",
            "DreamWorldYuna/Yuna_Mud_ClimbOut_1",
            "DreamWorldYuna/Yuna_Mud_ClimbOut_2",
        };
        private const float MudSwimCycleDistancePx = 76f;
        private const int PanicSweatDropletCount = 4;

        [SerializeField] private Transform yunaVisualPivot;
        [SerializeField] private Transform contactShadowTransform;
        [SerializeField] private Transform gliderLeafTransform;
        [SerializeField] private SpriteRenderer nandaSleepingRenderer;
        [SerializeField] private Transform nandaSleepingRoot;
        [SerializeField] private Texture2D nandaSleepingTexture;
        [SerializeField] private Texture2D nandaFallbackAtlasTexture;

        private PicnicYunaRigView rig;
        private SpriteRenderer crouchSpriteRenderer;
        private Sprite[] crouchWalkSprites;
        private Sprite crouchHideSprite;
        private Sprite crouchPanicSprite;
        private Sprite mudJumpInSprite;
        private Sprite[] mudSwimSprites;
        private Sprite[] mudClimbOutSprites;
        private Texture2D sweatDropletTexture;
        private Sprite sweatDropletSprite;
        private Transform panicSweatRoot;
        private SpriteRenderer[] panicSweatRenderers;
        private Sprite nandaSprite;
        private float clock;
        private float climbDistance;
        private float crouchWalkDistance;
        private float mudSwimDistance;
        private float hideRecoveryTimer;
        private bool wasHidingSprite;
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

            yunaVisualPivot.localScale = Vector3.one * DreamWorldGlideContactProfile.RigScale;
            EnsureCrouchSprites();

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

        public void SetCrouchReviewPose(
            float vx,
            float sampleClock,
            float alertLevel = 0.05f,
            Color? lightingOverride = null,
            bool hidingBehindRock = false)
        {
            EnsureVisuals();
            rig?.ClearClimbDepthSplit();
            clock = sampleClock;
            if (HasDedicatedCrouchSprites())
            {
                const float reviewCyclePeriod = (2f * Mathf.PI) / 7.8f;
                float cyclePhase = reviewCyclePeriod > 0f ? Mathf.Repeat(sampleClock / reviewCyclePeriod, 1f) : 0f;
                ApplyDedicatedCrouchSprite(
                    vx,
                    facing: 1,
                    hidingBehindRock: hidingBehindRock,
                    cyclePhase: cyclePhase,
                    lighting: lightingOverride ?? Color.white);
                return;
            }

            if (rig == null)
            {
                return;
            }

            var pose = DreamWorldYunaMotion.Evaluate(
                DreamWorldPhase.Grounded,
                vx,
                0f,
                sampleClock,
                0f,
                inCockroachZone: true,
                hidingBehindRock: hidingBehindRock,
                mudTransition: 0f,
                alertLevel: alertLevel);
            rig.ApplyPose(pose, facing: 1, alpha: 1f, deltaTime: 0f, extraTiltDeg: 0f, onGround: true, lighting: lightingOverride ?? Color.white);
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
                bool swimming = Mathf.Abs(sim.VelocityX) > 4f;
                float buoyBob = Mathf.Sin(clock * (swimming ? 7.2f : 3.4f)) * 0.038f;
                float baseDepth = sim.IsDivingUnderMud ? 0.58f : (swimming ? 0.34f : 0.40f);
                position.y -= baseDepth - buoyBob;
            }
            else if (sim.Phase == DreamWorldPhase.MudExit)
            {
                // Fase 1 (0..0.38): maos saem primeiro para o barranco mantendo corpo baixo;
                // Fase 2 (0.38..0.78): impulso vigoroso erguendo o corpo sobre a borda;
                // Fase 3 (0.78..1.0): pes firmes no solo.
                float t = sim.MudTransitionProgress;
                float depth;
                if (t < 0.38f)
                {
                    depth = Mathf.Lerp(0.42f, 0.34f, t / 0.38f);
                }
                else if (t < 0.78f)
                {
                    float climb = (t - 0.38f) / 0.40f;
                    depth = Mathf.Lerp(0.34f, 0.04f, Mathf.SmoothStep(0f, 1f, climb));
                }
                else
                {
                    depth = Mathf.Lerp(0.04f, 0f, (t - 0.78f) / 0.22f);
                }

                position.y -= depth;
            }
            else if (sim.IsHiddenBehindRock && !HasDedicatedCrouchSprites())
            {
                position.y -= 0.10f;
            }

            float poseTilt = glideTilt;
            if (sim.IsSubmergedInMud && Mathf.Abs(sim.VelocityX) > 4f)
            {
                poseTilt = -16f * sim.Facing;
            }
            else if (sim.Phase == DreamWorldPhase.MudExit)
            {
                float mt = sim.MudTransitionProgress;
                poseTilt = mt < 0.80f ? (-10f * sim.Facing * Mathf.Sin(mt * Mathf.PI)) : 0f;
            }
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
                sim.IsInCockroachZone || sim.IsInNightmareCinematic || sim.IsYunaInCockroachPanic,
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
                || phase == DreamWorldPhase.Opening || phase == DreamWorldPhase.NightmareIntro
                || phase == DreamWorldPhase.NightmareReveal || phase == DreamWorldPhase.CockroachAttack
                || phase == DreamWorldPhase.Finished;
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

            if (phase == DreamWorldPhase.CockroachAttack && HasDedicatedCrouchSprites())
            {
                Color panicTint = Color.Lerp(
                    NightmareRedRimTint,
                    new Color(1.0f, 0.56f, 0.48f, 1f),
                    0.5f + (0.5f * Mathf.Sin(clock * 14f)));
                ApplyDedicatedPanicSprite(facing, panicTint);
                UpdatePanicSweatDroplets(active: true, facing: facing);
                return;
            }

            UpdatePanicSweatDroplets(active: false, facing: facing);

            if (phase == DreamWorldPhase.MudEnter && mudJumpInSprite != null && HasDedicatedCrouchSprites())
            {
                ApplyDedicatedMudSprite(mudJumpInSprite, facing, lighting);
                UpdatePanicSweatDroplets(false, facing);
                return;
            }

            if (phase == DreamWorldPhase.MudSubmerged && mudSwimSprites != null && mudSwimSprites.Length == MudSwimResourcePaths.Length && HasDedicatedCrouchSprites())
            {
                if (Mathf.Abs(vx) > 4f)
                {
                    mudSwimDistance += Mathf.Abs(vx) * Mathf.Max(0f, dt);
                }
                else
                {
                    mudSwimDistance += 18f * Mathf.Max(0f, dt);
                }

                float swimPhase = Mathf.Repeat(mudSwimDistance / MudSwimCycleDistancePx, 1f);
                int swimIdx = Mathf.Clamp(Mathf.FloorToInt(swimPhase * mudSwimSprites.Length), 0, mudSwimSprites.Length - 1);
                ApplyDedicatedMudSprite(mudSwimSprites[swimIdx], facing, lighting);
                UpdatePanicSweatDroplets(false, facing);
                return;
            }

            if (phase == DreamWorldPhase.MudExit && mudClimbOutSprites != null && mudClimbOutSprites.Length == MudClimbOutResourcePaths.Length && HasDedicatedCrouchSprites())
            {
                int climbIdx = mudTransition < 0.38f ? 0 : (mudTransition < 0.76f ? 1 : 2);
                ApplyDedicatedMudSprite(mudClimbOutSprites[climbIdx], facing, lighting);
                UpdatePanicSweatDroplets(false, facing);
                return;
            }

            if (inCockroachZone && phase == DreamWorldPhase.Grounded && HasDedicatedCrouchSprites())
            {
                if (Mathf.Abs(vx) > 4f)
                {
                    crouchWalkDistance += Mathf.Abs(vx) * Mathf.Max(0f, dt);
                }
                else
                {
                    crouchWalkDistance = 0f;
                }

                float cyclePhase = Mathf.Repeat(crouchWalkDistance / CrouchWalkCycleDistancePx, 1f);
                ApplyDedicatedCrouchSprite(vx, facing, hidingBehindRock, cyclePhase, lighting);
                return;
            }

            SetDedicatedCrouchActive(false);
            rig.ApplyPose(pose, facing, 1f, dt, extraTiltDeg: tilt, onGround: grounded, lighting: lighting);
        }

        private void EnsureCrouchSprites()
        {
            if (crouchSpriteRenderer != null)
            {
                return;
            }

            var walkList = new Sprite[CrouchWalkResourcePaths.Length];
            bool allWalkLoaded = true;
            for (int i = 0; i < CrouchWalkResourcePaths.Length; i++)
            {
                walkList[i] = LoadDedicatedCrouchSprite(CrouchWalkResourcePaths[i]);
                if (walkList[i] == null)
                {
                    allWalkLoaded = false;
                }
            }

            crouchHideSprite = LoadDedicatedCrouchSprite(CrouchHideResourcePath);
            crouchPanicSprite = LoadDedicatedCrouchSprite(CrouchPanicResourcePath);
            mudJumpInSprite = LoadDedicatedCrouchSprite(MudJumpInResourcePath);
            mudSwimSprites = LoadDedicatedSpriteArray(MudSwimResourcePaths);
            mudClimbOutSprites = LoadDedicatedSpriteArray(MudClimbOutResourcePaths);
            if (!allWalkLoaded)
            {
                for (int i = 0; i < walkList.Length; i++)
                {
                    DestroyUnityObject(walkList[i]);
                }

                DestroyUnityObject(crouchHideSprite);
                DestroyUnityObject(crouchPanicSprite);
                crouchHideSprite = null;
                crouchPanicSprite = null;
                return;
            }

            crouchWalkSprites = walkList;
            var crouchGo = new GameObject("YunaCrouchSprite");
            crouchGo.transform.SetParent(transform, false);
            crouchGo.transform.localPosition = Vector3.zero;
            crouchGo.transform.localRotation = Quaternion.identity;
            crouchGo.transform.localScale = Vector3.one;
            crouchSpriteRenderer = crouchGo.AddComponent<SpriteRenderer>();
            crouchSpriteRenderer.sortingOrder = CrouchSpriteSortingOrder;
            crouchGo.SetActive(false);

            EnsurePanicSweatDroplets();
        }

        private static Sprite[] LoadDedicatedSpriteArray(string[] paths)
        {
            var result = new Sprite[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                result[i] = LoadDedicatedCrouchSprite(paths[i]);
                if (result[i] == null)
                {
                    for (int j = 0; j < i; j++)
                    {
                        DestroyUnityObject(result[j]);
                    }

                    return null;
                }
            }

            return result;
        }

        private void ApplyDedicatedMudSprite(Sprite sprite, int facing, Color lighting)
        {
            SetDedicatedCrouchActive(true);
            crouchSpriteRenderer.transform.localPosition = Vector3.zero;
            crouchSpriteRenderer.transform.localScale = Vector3.one;
            crouchSpriteRenderer.sprite = sprite;
            crouchSpriteRenderer.flipX = facing < 0;
            crouchSpriteRenderer.color = lighting;
        }

        private static Sprite LoadDedicatedCrouchSprite(string resourcePath)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                return null;
            }

            float ppu = CrouchSpriteRefPixels / CrouchSpriteHeightMeters;
            float pivotY = CrouchSpriteBottomMarginPx / Mathf.Max(1f, tex.height);
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, pivotY),
                ppu);
        }

        private bool HasDedicatedCrouchSprites()
        {
            return crouchSpriteRenderer != null
                && crouchWalkSprites != null
                && crouchWalkSprites.Length == CrouchWalkResourcePaths.Length;
        }

        private void SetDedicatedCrouchActive(bool active)
        {
            if (crouchSpriteRenderer != null && crouchSpriteRenderer.gameObject.activeSelf != active)
            {
                crouchSpriteRenderer.gameObject.SetActive(active);
            }

            if (yunaVisualPivot != null && yunaVisualPivot.gameObject.activeSelf == active)
            {
                yunaVisualPivot.gameObject.SetActive(!active);
            }
        }

        private void ApplyDedicatedCrouchSprite(
            float vx,
            int facing,
            bool hidingBehindRock,
            float cyclePhase,
            Color lighting)
        {
            SetDedicatedCrouchActive(true);
            bool moving = Mathf.Abs(vx) > 4f;
            // Esconde cobrindo os ouvidos apenas quando esta parada atras da pedra; ao comecar a andar,
            // sai imediatamente da pose escondida para a recuperacao + ciclo de 7 quadros (sem deslizar!).
            bool showHidePose = hidingBehindRock && !moving && crouchHideSprite != null;
            if (wasHidingSprite && moving)
            {
                hideRecoveryTimer = 0.22f;
                crouchWalkDistance = CrouchWalkCycleDistancePx * 0.16f; // Comeca ja levantando o pe dianteiro (Quadro 1)
            }

            wasHidingSprite = showHidePose;
            if (hideRecoveryTimer > 0f)
            {
                hideRecoveryTimer = Mathf.Max(0f, hideRecoveryTimer - Time.deltaTime);
            }

            Sprite selected;
            if (showHidePose)
            {
                selected = crouchHideSprite;
            }
            else if (moving)
            {
                int frameIndex = Mathf.Clamp(Mathf.FloorToInt(cyclePhase * crouchWalkSprites.Length), 0, crouchWalkSprites.Length - 1);
                selected = crouchWalkSprites[frameIndex];
            }
            else
            {
                // Frame 0 is the gathered deep-squat pose with both feet planted flat together.
                selected = crouchWalkSprites[0];
            }

            float recoveryScaleY = hideRecoveryTimer > 0f
                ? Mathf.Lerp(1.0f, 0.92f, hideRecoveryTimer / 0.22f)
                : 1.0f;
            crouchSpriteRenderer.transform.localPosition = Vector3.zero;
            crouchSpriteRenderer.transform.localScale = new Vector3(1f, recoveryScaleY, 1f);
            crouchSpriteRenderer.sprite = selected;
            crouchSpriteRenderer.flipX = facing < 0;
            crouchSpriteRenderer.color = lighting;
        }

        private void ApplyDedicatedPanicSprite(int facing, Color lighting)
        {
            SetDedicatedCrouchActive(true);
            float trembleX = Mathf.Sin(clock * 58f) * 0.015f;
            crouchSpriteRenderer.transform.localPosition = new Vector3(trembleX, 0f, 0f);
            crouchSpriteRenderer.sprite = crouchPanicSprite ?? crouchHideSprite ?? crouchWalkSprites[0];
            crouchSpriteRenderer.flipX = facing < 0;
            crouchSpriteRenderer.color = lighting;
        }

        private void EnsurePanicSweatDroplets()
        {
            if (panicSweatRoot != null)
            {
                return;
            }

            sweatDropletTexture = CreateSweatDropletTexture();
            sweatDropletSprite = Sprite.Create(
                sweatDropletTexture,
                new Rect(0f, 0f, sweatDropletTexture.width, sweatDropletTexture.height),
                new Vector2(0.5f, 0.5f),
                64f);

            var rootGo = new GameObject("YunaPanicSweatRoot");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = Vector3.zero;
            panicSweatRoot = rootGo.transform;

            panicSweatRenderers = new SpriteRenderer[PanicSweatDropletCount];
            for (int i = 0; i < PanicSweatDropletCount; i++)
            {
                var dropGo = new GameObject($"SweatDroplet_{i}");
                dropGo.transform.SetParent(panicSweatRoot, false);
                var sr = dropGo.AddComponent<SpriteRenderer>();
                sr.sprite = sweatDropletSprite;
                sr.sortingOrder = CrouchSpriteSortingOrder + 2;
                panicSweatRenderers[i] = sr;
            }

            rootGo.SetActive(false);
        }

        private void UpdatePanicSweatDroplets(bool active, int facing)
        {
            if (panicSweatRoot == null || panicSweatRenderers == null)
            {
                return;
            }

            if (panicSweatRoot.gameObject.activeSelf != active)
            {
                panicSweatRoot.gameObject.SetActive(active);
            }

            if (!active)
            {
                return;
            }

            // 4 glossy cyan-white sweat droplets arcing outward & downward from Yuna's brow in a repeating spray.
            float dir = facing < 0 ? -1f : 1f;
            Vector2[] velocities =
            {
                new Vector2(0.52f, 0.56f),
                new Vector2(0.74f, 0.34f),
                new Vector2(-0.46f, 0.52f),
                new Vector2(0.32f, 0.72f),
            };
            float[] phaseOffsets = { 0.00f, 0.27f, 0.54f, 0.79f };
            const float gravity = 1.65f;

            for (int i = 0; i < panicSweatRenderers.Length; i++)
            {
                SpriteRenderer sr = panicSweatRenderers[i];
                if (sr == null)
                {
                    continue;
                }

                float u = Mathf.Repeat((clock * 2.15f) + phaseOffsets[i], 1f);
                float vx = velocities[i].x * dir;
                float vy = velocities[i].y;
                float dx = vx * u;
                float dy = (vy * u) - (0.5f * gravity * u * u);
                float curVy = vy - (gravity * u);

                float originX = dir * 0.14f;
                float originY = 0.76f;
                sr.transform.localPosition = new Vector3(originX + dx, originY + dy, -0.06f);

                float angleDeg = (Mathf.Atan2(curVy, vx) * Mathf.Rad2Deg) + 90f;
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

                float popIn = Mathf.Clamp01(u / 0.12f);
                float fadeOut = 1f - Mathf.Clamp01((u - 0.68f) / 0.32f);
                float alpha = popIn * fadeOut;
                float scale = (0.18f + (0.06f * (i % 2))) * (0.78f + (0.30f * popIn));
                sr.transform.localScale = new Vector3(scale, scale * 1.18f, 1f);
                sr.color = new Color(0.82f, 0.97f, 1f, alpha * 0.95f);
            }
        }

        private static Texture2D CreateSweatDropletTexture()
        {
            const int w = 32;
            const int h = 48;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h; // 0 = bottom round bulb, 1 = top pointed tip
                for (int x = 0; x < w; x++)
                {
                    float nx = (((x + 0.5f) / w) * 2f) - 1f;
                    // Teardrop profile: wide round bulb near ny=0.32, tapering smoothly to a point at ny=0.92.
                    float widthAtY = ny < 0.34f
                        ? Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((0.34f - ny) / 0.30f, 2f)))
                        : Mathf.Pow(Mathf.Clamp01((0.94f - ny) / 0.60f), 0.78f);
                    float dist = widthAtY > 0.001f ? Mathf.Abs(nx) / (widthAtY * 0.84f) : 2f;
                    if (ny < 0.04f || ny > 0.94f || dist > 1.12f)
                    {
                        pixels[(y * w) + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float edgeAlpha = Mathf.Clamp01((1.12f - dist) / 0.16f);
                    bool isOutline = dist > 0.84f;
                    Color body = Color.Lerp(
                        new Color(0.42f, 0.86f, 1.0f, 1f),
                        new Color(0.94f, 0.99f, 1.0f, 1f),
                        Mathf.Clamp01(0.25f + (ny * 0.65f) - (nx * 0.25f)));

                    // Bright specular highlight near upper-left of the bulb.
                    float specDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.24f, 0.42f));
                    float spec = Mathf.Clamp01(1f - (specDist / 0.24f));
                    body = Color.Lerp(body, Color.white, spec * 0.85f);

                    Color outline = new Color(0.14f, 0.44f, 0.64f, 1f);
                    Color finalCol = isOutline ? Color.Lerp(body, outline, Mathf.Clamp01((dist - 0.84f) / 0.14f)) : body;
                    finalCol.a = edgeAlpha;
                    pixels[(y * w) + x] = finalCol;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static void DestroyUnityObject(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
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
            DestroyUnityObject(nandaSprite);
            DestroyUnityObject(crouchHideSprite);
            DestroyUnityObject(crouchPanicSprite);
            DestroyUnityObject(sweatDropletSprite);
            DestroyUnityObject(sweatDropletTexture);
            if (crouchWalkSprites != null)
            {
                for (int i = 0; i < crouchWalkSprites.Length; i++)
                {
                    DestroyUnityObject(crouchWalkSprites[i]);
                }
            }
        }
    }
}
