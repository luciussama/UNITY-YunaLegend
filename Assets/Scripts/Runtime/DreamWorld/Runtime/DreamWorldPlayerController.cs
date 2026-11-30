using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Controlador visual da personagem 2D Yuna animada pela Unity no espaco 3D do Jardim dos Sonhos,
    /// com shader lunar (Rim Light azul-prateada), sombra de contato, poses dedicadas de escalada e voo
    /// na folha 3D Hunyuan, e Nanda 2D em tamanho humano adormecida com asas dobradas na clareira.
    /// </summary>
    public sealed class DreamWorldPlayerController : MonoBehaviour
    {
        private const float YunaTargetHeightMeters = 1.48f;
        private const float NandaSleepingWidthMeters = 1.52f;
        private const float HandDrawnFps = 12f;

        [SerializeField] private SpriteRenderer yunaRenderer;
        [SerializeField] private Transform yunaVisualPivot;
        [SerializeField] private Transform contactShadowTransform;
        [SerializeField] private Transform gliderLeafTransform;
        [SerializeField] private SpriteRenderer nandaSleepingRenderer;
        [SerializeField] private Transform nandaSleepingRoot;

        [SerializeField] private Texture2D profileTexture;
        [SerializeField] private Texture2D blinkTexture;
        [SerializeField] private Texture2D runAtlasTexture;
        [SerializeField] private Texture2D jumpAtlasTexture;
        [SerializeField] private Texture2D stumbleAtlasTexture;
        [SerializeField] private Texture2D climbPoseTexture;
        [SerializeField] private Texture2D glidePoseTexture;
        [SerializeField] private Texture2D nandaSleepingTexture;
        [SerializeField] private Texture2D nandaFallbackAtlasTexture;

        private Sprite idleSprite;
        private Sprite blinkSprite;
        private Sprite[] runFrames;
        private Sprite[] jumpFrames;
        private Sprite[] stumbleFrames;
        private Sprite climbSprite;
        private Sprite glideSprite;
        private Sprite nandaSprite;

        private bool spritesReady;
        private float animClock;
        private float blinkTimer;

        public void Configure(
            SpriteRenderer yunaSpriteRenderer,
            Transform visualPivot,
            Transform contactShadow,
            Transform gliderLeaf,
            SpriteRenderer nandaRenderer,
            Transform nandaRoot,
            Texture2D profileTex,
            Texture2D blinkTex,
            Texture2D runTex,
            Texture2D jumpTex,
            Texture2D stumbleTex,
            Texture2D climbTex,
            Texture2D glideTex,
            Texture2D nandaSleepTex,
            Texture2D nandaFallbackTex)
        {
            yunaRenderer = yunaSpriteRenderer;
            yunaVisualPivot = visualPivot;
            contactShadowTransform = contactShadow;
            gliderLeafTransform = gliderLeaf;
            nandaSleepingRenderer = nandaRenderer;
            nandaSleepingRoot = nandaRoot;
            profileTexture = profileTex;
            blinkTexture = blinkTex;
            runAtlasTexture = runTex;
            jumpAtlasTexture = jumpTex;
            stumbleAtlasTexture = stumbleTex;
            climbPoseTexture = climbTex;
            glidePoseTexture = glideTex;
            nandaSleepingTexture = nandaSleepTex;
            nandaFallbackAtlasTexture = nandaFallbackTex;
            spritesReady = false;
            EnsureSprites();
        }

        private void Awake()
        {
            EnsureSprites();
        }

        public void EnsureSprites()
        {
            if (spritesReady)
            {
                return;
            }

            if (profileTexture != null)
            {
                idleSprite = CreateFullSprite(profileTexture, YunaTargetHeightMeters, 0.04f);
            }

            if (blinkTexture != null)
            {
                blinkSprite = CreateFullSprite(blinkTexture, YunaTargetHeightMeters, 0.04f);
            }

            if (runAtlasTexture != null)
            {
                runFrames = SliceGrid(runAtlasTexture, 4, 2, YunaTargetHeightMeters);
            }

            if (jumpAtlasTexture != null)
            {
                jumpFrames = SliceGrid(jumpAtlasTexture, 4, 2, YunaTargetHeightMeters);
            }

            if (stumbleAtlasTexture != null)
            {
                stumbleFrames = SliceGrid(stumbleAtlasTexture, 4, 2, YunaTargetHeightMeters);
            }

            if (climbPoseTexture != null)
            {
                climbSprite = CreateFullSprite(climbPoseTexture, YunaTargetHeightMeters, 0.05f);
            }

            if (glidePoseTexture != null)
            {
                glideSprite = CreateFullSprite(glidePoseTexture, YunaTargetHeightMeters * 1.12f, 0.05f);
            }

            if (nandaSleepingTexture != null)
            {
                float ppu = nandaSleepingTexture.width / Mathf.Max(0.1f, NandaSleepingWidthMeters);
                nandaSprite = Sprite.Create(
                    nandaSleepingTexture,
                    new Rect(0f, 0f, nandaSleepingTexture.width, nandaSleepingTexture.height),
                    new Vector2(0.5f, 0.06f),
                    ppu,
                    0,
                    SpriteMeshType.FullRect);
            }
            else if (nandaFallbackAtlasTexture != null)
            {
                Sprite[] nandaFrames = SliceGrid(nandaFallbackAtlasTexture, 4, 2, YunaTargetHeightMeters);
                if (nandaFrames.Length > 0)
                {
                    nandaSprite = nandaFrames[0];
                }
            }

            if (yunaRenderer != null && idleSprite != null)
            {
                yunaRenderer.sprite = idleSprite;
                yunaRenderer.color = new Color(0.90f, 0.94f, 1.0f, 1f);
            }

            if (nandaSleepingRenderer != null && nandaSprite != null)
            {
                nandaSleepingRenderer.sprite = nandaSprite;
                nandaSleepingRenderer.color = new Color(0.84f, 0.91f, 1.0f, 0.98f);
            }

            spritesReady = true;
        }

        public void SetPreviewPose(DreamWorldPhase posePhase)
        {
            EnsureSprites();
            if (yunaRenderer == null || yunaVisualPivot == null)
            {
                return;
            }

            if (posePhase == DreamWorldPhase.Climbing)
            {
                Sprite s = climbSprite != null ? climbSprite : (jumpFrames != null && jumpFrames.Length > 2 ? jumpFrames[2] : idleSprite);
                if (s != null)
                {
                    yunaRenderer.sprite = s;
                }

                yunaVisualPivot.localRotation = Quaternion.Euler(0f, 0f, -10f);
            }
            else if (posePhase == DreamWorldPhase.Gliding)
            {
                Sprite s = glideSprite != null ? glideSprite : (jumpFrames != null && jumpFrames.Length > 1 ? jumpFrames[1] : idleSprite);
                if (s != null)
                {
                    yunaRenderer.sprite = s;
                }

                yunaVisualPivot.localRotation = Quaternion.Euler(0f, 0f, -8f);
            }
            else if (idleSprite != null)
            {
                yunaRenderer.sprite = idleSprite;
                yunaVisualPivot.localRotation = Quaternion.identity;
            }

            if (contactShadowTransform != null)
            {
                bool showShadow = posePhase == DreamWorldPhase.Grounded || posePhase == DreamWorldPhase.Opening;
                contactShadowTransform.gameObject.SetActive(showShadow);
            }
        }

        public void UpdatePlayer(DreamWorldSimulation sim, float dt)
        {
            if (sim == null)
            {
                return;
            }

            EnsureSprites();
            animClock += Mathf.Max(0f, dt);
            blinkTimer += Mathf.Max(0f, dt);

            // Keep Yuna slightly in front of stalks/webs during climbing to prevent Z-clipping
            float worldZ = sim.Phase == DreamWorldPhase.Climbing ? -0.45f : -0.18f;
            Vector3 worldPos = DreamWorldCoordinates.ToWorldPoint(sim.X, sim.Y, worldZ);
            transform.position = worldPos;

            UpdateYunaVisual(sim);
            UpdateContactShadow(sim);
            UpdateGliderLeaf(sim);
            UpdateSleepingNanda();
        }

        private void UpdateYunaVisual(DreamWorldSimulation sim)
        {
            if (yunaRenderer == null || yunaVisualPivot == null)
            {
                return;
            }

            yunaRenderer.flipX = sim.Facing < 0;

            float tiltZ = 0f;
            float bobY = 0f;
            Vector3 squash = Vector3.one;
            Sprite chosen = idleSprite;

            switch (sim.Phase)
            {
                case DreamWorldPhase.Opening:
                    chosen = ChooseOpeningSprite(sim, out tiltZ, out bobY);
                    break;

                case DreamWorldPhase.Grounded:
                    if (sim.IsWalking && runFrames != null && runFrames.Length > 0)
                    {
                        int frame = Mathf.FloorToInt(animClock * HandDrawnFps) % runFrames.Length;
                        chosen = runFrames[frame];
                        bobY = Mathf.Abs(Mathf.Sin(animClock * 9f)) * 0.045f;
                        tiltZ = -sim.Facing * 4.5f;
                    }
                    else
                    {
                        bool blinking = (blinkTimer % 4.2f) > 4.02f;
                        chosen = blinking && blinkSprite != null ? blinkSprite : idleSprite;
                        float breathe = Mathf.Sin(animClock * 2.1f);
                        squash = new Vector3(1f - (breathe * 0.015f), 1f + (breathe * 0.018f), 1f);
                    }
                    break;

                case DreamWorldPhase.Airborne:
                    if (jumpFrames != null && jumpFrames.Length > 0)
                    {
                        int frame = sim.VelocityY < 0f
                            ? Mathf.Min(3, Mathf.FloorToInt(animClock * 10f) % 4)
                            : 4 + (Mathf.FloorToInt(animClock * 10f) % Mathf.Max(1, jumpFrames.Length - 4));
                        chosen = jumpFrames[Mathf.Clamp(frame, 0, jumpFrames.Length - 1)];
                    }

                    tiltZ = Mathf.Clamp(-sim.VelocityX * 0.025f, -14f, 14f);
                    squash = new Vector3(0.95f, 1.06f, 1f);
                    break;

                case DreamWorldPhase.Climbing:
                    chosen = climbSprite != null
                        ? climbSprite
                        : (runFrames != null && runFrames.Length > 0 ? runFrames[Mathf.FloorToInt(animClock * 7.5f) % runFrames.Length] : idleSprite);
                    float swayTilt = Mathf.Clamp(-sim.VelocityX * 0.08f, -15f, 15f);
                    tiltZ = swayTilt + (Mathf.Sin(animClock * 5f) * 3.5f);
                    bobY = Mathf.Sin(animClock * 6.5f) * 0.035f;
                    squash = new Vector3(0.97f, 1.03f, 1f);
                    break;

                case DreamWorldPhase.GlideApproach:
                case DreamWorldPhase.GlideGust:
                    chosen = glideSprite != null ? glideSprite : (jumpFrames != null && jumpFrames.Length > 2 ? jumpFrames[2] : idleSprite);
                    tiltZ = 5f;
                    break;

                case DreamWorldPhase.Gliding:
                case DreamWorldPhase.GlideLanding:
                    chosen = glideSprite != null ? glideSprite : (jumpFrames != null && jumpFrames.Length > 1 ? jumpFrames[1] : idleSprite);
                    tiltZ = -sim.GlidePitch * Mathf.Rad2Deg * 1.4f;
                    bobY = Mathf.Sin(animClock * 4.5f) * 0.045f;
                    break;

                case DreamWorldPhase.GlideFalling:
                case DreamWorldPhase.GameOver:
                    if (stumbleFrames != null && stumbleFrames.Length > 0)
                    {
                        int frame = Mathf.FloorToInt(animClock * 10f) % stumbleFrames.Length;
                        chosen = stumbleFrames[frame];
                    }

                    tiltZ = -28f;
                    break;
            }

            if (chosen != null)
            {
                yunaRenderer.sprite = chosen;
            }

            yunaVisualPivot.localPosition = new Vector3(0f, bobY, 0f);
            yunaVisualPivot.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            yunaVisualPivot.localScale = squash;
        }

        private void UpdateContactShadow(DreamWorldSimulation sim)
        {
            if (contactShadowTransform == null)
            {
                return;
            }

            bool grounded = sim.Phase == DreamWorldPhase.Grounded
                || sim.Phase == DreamWorldPhase.Opening
                || sim.Phase == DreamWorldPhase.GlideApproach;
            contactShadowTransform.gameObject.SetActive(grounded);
        }

        private Sprite ChooseOpeningSprite(DreamWorldSimulation sim, out float tiltZ, out float bobY)
        {
            tiltZ = 0f;
            bobY = 0f;
            DreamWorldBeat beat = sim.Opening.Current;
            if (beat == null)
            {
                return idleSprite;
            }

            if (beat.Shot == "discover" || beat.Shot == "shake" || beat.Shot == "wait" || beat.Shot == "plead")
            {
                yunaRenderer.flipX = true;
            }

            if (beat.Shot == "shake" || beat.Shot == "plead")
            {
                tiltZ = 10f + (Mathf.Sin(animClock * 7f) * 3.5f);
                bobY = -0.10f;
                return stumbleFrames != null && stumbleFrames.Length > 1 ? stumbleFrames[1] : idleSprite;
            }

            if (beat.Shot == "leave" && runFrames != null && runFrames.Length > 0)
            {
                yunaRenderer.flipX = false;
                int frame = Mathf.FloorToInt(animClock * 8f) % runFrames.Length;
                return runFrames[frame];
            }

            return idleSprite;
        }

        private void UpdateGliderLeaf(DreamWorldSimulation sim)
        {
            if (gliderLeafTransform == null)
            {
                return;
            }

            bool showLeaf = sim.Phase == DreamWorldPhase.GlideGust
                || sim.Phase == DreamWorldPhase.Gliding
                || sim.Phase == DreamWorldPhase.GlideLanding;
            gliderLeafTransform.gameObject.SetActive(showLeaf);
            if (!showLeaf)
            {
                return;
            }

            float pitchDeg = -sim.GlidePitch * Mathf.Rad2Deg * 1.4f;
            float flutter = Mathf.Sin(animClock * 8f) * 2.8f;
            gliderLeafTransform.localPosition = new Vector3(0.06f, 1.48f, 0.08f);
            gliderLeafTransform.localRotation = Quaternion.Euler(14f + flutter, 90f, pitchDeg);
        }

        private void UpdateSleepingNanda()
        {
            if (nandaSleepingRoot == null)
            {
                return;
            }

            float breath = 1f + (Mathf.Sin(animClock * 1.6f) * 0.024f);
            nandaSleepingRoot.localScale = new Vector3(1f, breath, 1f);
        }

        private static Sprite CreateFullSprite(Texture2D tex, float targetHeightMeters, float pivotY)
        {
            float ppu = tex.height / Mathf.Max(0.1f, targetHeightMeters);
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, pivotY),
                ppu,
                0,
                SpriteMeshType.FullRect);
        }

        private static Sprite[] SliceGrid(Texture2D tex, int cols, int rows, float targetHeightMeters)
        {
            float cellW = tex.width / (float)cols;
            float cellH = tex.height / (float)rows;
            float ppu = cellH / Mathf.Max(0.1f, targetHeightMeters);
            var frames = new Sprite[cols * rows];
            for (int i = 0; i < frames.Length; i++)
            {
                int col = i % cols;
                int row = i / cols;
                var rect = new Rect(col * cellW, (rows - 1 - row) * cellH, cellW, cellH);
                frames[i] = Sprite.Create(tex, rect, new Vector2(0.5f, 0.04f), ppu, 0, SpriteMeshType.FullRect);
            }

            return frames;
        }
    }
}
