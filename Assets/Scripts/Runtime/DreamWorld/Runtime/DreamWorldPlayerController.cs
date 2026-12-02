using UnityEngine;
using YunaLegend.DreamWorld.Core;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.DreamWorld.Runtime
{
    public sealed class DreamWorldPlayerController : MonoBehaviour
    {
        private static readonly Vector3 GliderGrip = new Vector3(0.031f, 0.012f, 0.027f);
        private static readonly Color Moonlight = new Color(0.84f, 0.91f, 1f);
        private const float ClimbHandProbeHeight = 1.05f;
        private const float ClimbKneeProbeHeight = 0.42f;
        private const float DefaultStalkHalfDepth = 0.24f;
        private const float ClimbBodyClearance = 0.15f;
        private const float MinClimbBodyClearance = 0.14f;
        private const float MaxGripCorrection = 0.05f;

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
            float poseTilt = glideTilt;
            float? gripX = null;
            if (climbing)
            {
                poseTilt = PositionBesideClimber(sim, worldPresenter, ref position, out gripX);
            }
            else
            {
                rig?.ClearClimbDepthSplit();
            }

            transform.position = position;
            ApplyPose(sim.Phase, sim.VelocityX, climbing ? climbVelocityY : sim.VelocityY, sim.Facing, poseTilt, dt);
            if (gripX.HasValue && rig != null && rig.IsBuilt)
            {
                AlignHandsToClimber(gripX.Value, sim.Facing);
            }

            UpdateGliderLeaf(sim.Phase, glideTilt, sim.Y);

            if (nandaSleepingRoot != null)
            {
                nandaSleepingRoot.gameObject.SetActive(sim.Phase == DreamWorldPhase.Opening);
                nandaSleepingRoot.localScale = new Vector3(1f, 1f + Mathf.Sin(clock * 1.6f) * 0.024f, 1f);
            }
        }

        private float PositionBesideClimber(DreamWorldSimulation sim, DreamWorldWorldPresenter worldPresenter,
            ref Vector3 position, out float? gripX)
        {
            gripX = null;
            float halfDepth = DefaultStalkHalfDepth;
            float kneeAnchorX = position.x;

            if (worldPresenter != null)
            {
                bool hasHand = worldPresenter.TryGetClimbSurface(sim, position.y + ClimbHandProbeHeight, out Vector3 handContact);
                bool hasKnee = worldPresenter.TryGetClimbSurface(sim, position.y + ClimbKneeProbeHeight, out Vector3 kneeContact);
                if (hasKnee)
                {
                    halfDepth = Mathf.Clamp(Mathf.Abs(kneeContact.z), 0.14f, 0.50f);
                    kneeAnchorX = kneeContact.x;
                }
                else if (hasHand)
                {
                    halfDepth = Mathf.Clamp(Mathf.Abs(handContact.z), 0.14f, 0.50f);
                    kneeAnchorX = handContact.x;
                }

                if (hasHand)
                {
                    gripX = handContact.x;
                }
                else if (hasKnee)
                {
                    gripX = kneeContact.x;
                }
            }

            // Mantem cabeca, nuca, costas e a maior parte do tronco livres ao lado da haste,
            // enquanto a bacia assenta perto o bastante para as pernas e bracos abracarem a haste
            // com a faixa turquesa visivel de cima a baixo e entre os joelhos.
            position.x = kneeAnchorX - sim.Facing * (halfDepth * 0.45f + ClimbBodyClearance);
            position.z = 0f;
            rig?.SetClimbDepthSplit(
                backLimbsWorldZOffset: halfDepth + 0.16f,
                frontLimbsWorldZOffset: -(halfDepth + 0.14f),
                torsoWorldZOffset: -(halfDepth + 0.06f));

            return sim.CurrentClimber != null ? -sim.ClimberLean(sim.ClimberIndex) * Mathf.Rad2Deg : 0f;
        }

        private void AlignHandsToClimber(float gripX, int facing)
        {
            // Ajuste fino das maos sem deslocar a bacia de volta para cima da haste.
            float handsX = Mathf.Lerp(rig.FrontHandPosition.x, rig.BackHandPosition.x, 0.35f);
            float correction = Mathf.Clamp(gripX - handsX, -MaxGripCorrection, MaxGripCorrection);
            Vector3 position = transform.position;
            float correctedGap = (gripX - (position.x + correction)) * facing;
            position.x = gripX - facing * Mathf.Max(MinClimbBodyClearance + DefaultStalkHalfDepth * 0.35f, correctedGap);
            transform.position = position;
        }

        private void ApplyPose(DreamWorldPhase phase, float vx, float vy, int facing, float tilt, float dt)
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

            var pose = DreamWorldYunaMotion.Evaluate(phase, vx, vy, clock, climbDistance);
            rig.ApplyPose(pose, facing, 1f, dt, extraTiltDeg: tilt, onGround: grounded, lighting: Moonlight);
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

            bool show = phase == DreamWorldPhase.GlideGust || phase == DreamWorldPhase.Gliding
                || phase == DreamWorldPhase.GlideLanding;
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
