using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Controlador visual da personagem 2D Yuna animada pela Unity no espaço 3D do Jardim dos Sonhos,
    /// utilizando os atlases ilustrados oficiais (Idle/Blink/Run/Jump/Stumble), inclinacao fisica
    /// no balanco/escalada/planeio e a folha 3D Hunyuan acima da cabeca durante o voo planado.
    /// Tambem anima Nanda 2D em tamanho humano adormecida na clareira inicial.
    /// </summary>
    public sealed class DreamWorldPlayerController : MonoBehaviour
    {
        private const float YunaTargetHeightMeters = 1.45f;
        private const float HandDrawnFps = 12f;

        [SerializeField] private SpriteRenderer yunaRenderer;
        [SerializeField] private Transform yunaVisualPivot;
        [SerializeField] private Transform gliderLeafTransform;
        [SerializeField] private SpriteRenderer nandaSleepingRenderer;
        [SerializeField] private Transform nandaSleepingRoot;

        [SerializeField] private Texture2D profileTexture;
        [SerializeField] private Texture2D blinkTexture;
        [SerializeField] private Texture2D runAtlasTexture;
        [SerializeField] private Texture2D jumpAtlasTexture;
        [SerializeField] private Texture2D stumbleAtlasTexture;
        [SerializeField] private Texture2D nandaAtlasTexture;

        private Sprite idleSprite;
        private Sprite blinkSprite;
        private Sprite[] runFrames;
        private Sprite[] jumpFrames;
        private Sprite[] stumbleFrames;
        private Sprite nandaSprite;

        private bool spritesReady;
        private float animClock;
        private float blinkTimer;

        public void Configure(
            SpriteRenderer yunaSpriteRenderer,
            Transform visualPivot,
            Transform gliderLeaf,
            SpriteRenderer nandaRenderer,
            Transform nandaRoot,
            Texture2D profileTex,
            Texture2D blinkTex,
            Texture2D runTex,
            Texture2D jumpTex,
            Texture2D stumbleTex,
            Texture2D nandaTex)
        {
            yunaRenderer = yunaSpriteRenderer;
            yunaVisualPivot = visualPivot;
            gliderLeafTransform = gliderLeaf;
            nandaSleepingRenderer = nandaRenderer;
            nandaSleepingRoot = nandaRoot;
            profileTexture = profileTex;
            blinkTexture = blinkTex;
            runAtlasTexture = runTex;
            jumpAtlasTexture = jumpTex;
            stumbleAtlasTexture = stumbleTex;
            nandaAtlasTexture = nandaTex;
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
                idleSprite = CreateFullSprite(profileTexture, YunaTargetHeightMeters);
            }

            if (blinkTexture != null)
            {
                blinkSprite = CreateFullSprite(blinkTexture, YunaTargetHeightMeters);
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

            if (nandaAtlasTexture != null)
            {
                Sprite[] nandaFrames = SliceGrid(nandaAtlasTexture, 4, 2, YunaTargetHeightMeters);
                if (nandaFrames.Length > 0)
                {
                    nandaSprite = nandaFrames[0];
                }
            }

            if (yunaRenderer != null && idleSprite != null)
            {
                yunaRenderer.sprite = idleSprite;
                // Subtle silver-blue moonlit rim tint so 2D Yuna integrates into the nocturnal 3D forest
                yunaRenderer.color = new Color(0.84f, 0.91f, 1.0f, 1f);
            }

            if (nandaSleepingRenderer != null && nandaSprite != null)
            {
                nandaSleepingRenderer.sprite = nandaSprite;
                nandaSleepingRenderer.color = new Color(0.80f, 0.88f, 1.0f, 0.96f);
            }

            spritesReady = true;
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

            Vector3 worldPos = DreamWorldCoordinates.ToWorldPoint(sim.X, sim.Y, 0f);
            transform.position = worldPos;

            UpdateYunaVisual(sim);
            UpdateGliderLeaf(sim);
            UpdateSleepingNanda(sim);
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
                    if (runFrames != null && runFrames.Length > 0)
                    {
                        int frame = Mathf.FloorToInt(animClock * 7.5f) % runFrames.Length;
                        chosen = runFrames[frame];
                    }

                    float swayTilt = Mathf.Clamp(-sim.VelocityX * 0.08f, -16f, 16f);
                    tiltZ = swayTilt + (Mathf.Sin(animClock * 5f) * 3f);
                    squash = new Vector3(0.96f, 1.03f, 1f);
                    break;

                case DreamWorldPhase.GlideApproach:
                case DreamWorldPhase.GlideGust:
                    if (jumpFrames != null && jumpFrames.Length > 0)
                    {
                        chosen = jumpFrames[2];
                    }

                    tiltZ = 6f;
                    break;

                case DreamWorldPhase.Gliding:
                case DreamWorldPhase.GlideLanding:
                    if (jumpFrames != null && jumpFrames.Length > 0)
                    {
                        int frame = 1 + (Mathf.FloorToInt(animClock * 6f) % 2);
                        chosen = jumpFrames[Mathf.Clamp(frame, 0, jumpFrames.Length - 1)];
                    }

                    tiltZ = -sim.GlidePitch * Mathf.Rad2Deg * 1.4f;
                    bobY = Mathf.Sin(animClock * 4.5f) * 0.04f;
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
                bobY = -0.14f;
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

            float pitchDeg = -sim.GlidePitch * Mathf.Rad2Deg * 1.5f;
            float flutter = Mathf.Sin(animClock * 8f) * 3.2f;
            gliderLeafTransform.localPosition = new Vector3(0.08f, 1.55f, 0f);
            gliderLeafTransform.localRotation = Quaternion.Euler(flutter, 90f, pitchDeg);
        }

        private void UpdateSleepingNanda(DreamWorldSimulation sim)
        {
            if (nandaSleepingRoot == null)
            {
                return;
            }

            // Gentle sleeping breathing motion while Nanda lies on the clearing ground at human scale
            float breath = 1f + (Mathf.Sin(animClock * 1.6f) * 0.025f);
            nandaSleepingRoot.localScale = new Vector3(1f, breath, 1f);
        }

        private static Sprite CreateFullSprite(Texture2D tex, float targetHeightMeters)
        {
            float ppu = tex.height / Mathf.Max(0.1f, targetHeightMeters);
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.04f),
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
