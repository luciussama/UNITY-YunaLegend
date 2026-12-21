using UnityEngine;
using UnityEngine.InputSystem;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Player-controlled 2D illustrated Blue Fairy (Nanda) in "A Casa de Flores".
    /// Plays the 8-frame watercolor blue flight atlas (nanda_flight_atlas.png), rotates/flips/banks
    /// expressively into all 4 flight directions, emits a luminous blue fairy-dust trail and call pulse ring,
    /// and projects a subtle blue shadow onto the conservatory floor.
    /// </summary>
    public sealed class FairyController : MonoBehaviour
    {
        private FlowerHouseSpriteLibrary _sprites;
        private Transform _visualRoot;
        private SpriteRenderer _fairyRenderer;
        private SpriteRenderer _auraRenderer;
        private SpriteRenderer _groundShadowRenderer;
        private SpriteRenderer _callPulseRenderer;
        private SpriteRenderer _conductorRingRenderer;
        private AudioSource _callAudioSource;
        private AudioClip _callChimeClip;

        // Luminous blue fairy-dust trail behind Nanda's 360-degree flight path
        private Transform[] _trailDots;
        private SpriteRenderer[] _trailRenderers;
        private Vector3[] _trailPositions;
        private float[] _trailAges;
        private int _trailCursor;
        private float _trailSpawnAccum;

        private FlowerHouseFacingDirection _facing = FlowerHouseFacingDirection.Down;
        private Vector2 _lastPos;
        private float _smoothedBank;
        private float _smoothedScale = 0.82f;

        public void Initialize(FlowerHouseSpriteLibrary sprites)
        {
            _sprites = sprites;

            var visualGo = new GameObject("Nanda2DSprite");
            visualGo.transform.SetParent(transform, false);
            visualGo.transform.localRotation = FlowerHouseSpriteLibrary.CameraTilt;
            _visualRoot = visualGo.transform;

            _fairyRenderer = visualGo.AddComponent<SpriteRenderer>();
            Sprite[] frames = _sprites.NandaFlyDownFrames;
            if (frames != null && frames.Length > 0)
            {
                _fairyRenderer.sprite = frames[0];
            }
            _visualRoot.localScale = new Vector3(0.82f, 0.82f, 1f);

            // Signature soft blue fairy aura (AGENTS.md §3 — Nanda azul)
            var auraGo = new GameObject("NandaBlueAura");
            auraGo.transform.SetParent(_visualRoot, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.04f, 0.05f);
            auraGo.transform.localScale = new Vector3(3.1f, 3.1f, 1f);
            _auraRenderer = auraGo.AddComponent<SpriteRenderer>();
            _auraRenderer.sprite = _sprites.SoftCircle;
            _auraRenderer.color = new Color(0.45f, 0.82f, 1.0f, 0.44f);

            // Ground shadow & position projection directly beneath Nanda on the floor
            var shadowGo = new GameObject("FairyGroundProjection");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            _groundShadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
            _groundShadowRenderer.sprite = _sprites.SoftCircle;
            _groundShadowRenderer.color = new Color(0.38f, 0.78f, 1.0f, 0.38f);
            _groundShadowRenderer.sortingOrder = -50;

            // Expanding luminous blue ring on Call
            var pulseGo = new GameObject("CallPulseRing");
            pulseGo.transform.SetParent(transform, false);
            pulseGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _callPulseRenderer = pulseGo.AddComponent<SpriteRenderer>();
            _callPulseRenderer.sprite = _sprites.SoftRing;
            _callPulseRenderer.color = new Color(0.50f, 0.88f, 1.0f, 0f);
            _callPulseRenderer.sortingOrder = -40;
            pulseGo.SetActive(false);

            // Anel regente (refinamento 2026-12-20): durante o relaxamento do
            // chamado no Normal, um anel pulsa ao redor da fada marcando o
            // compasso da espera; na janela do bônus rítmico ele brilha forte.
            var conductorGo = new GameObject("ConductorBeatRing");
            conductorGo.transform.SetParent(transform, false);
            conductorGo.transform.localRotation = FlowerHouseSpriteLibrary.CameraTilt;
            _conductorRingRenderer = conductorGo.AddComponent<SpriteRenderer>();
            _conductorRingRenderer.sprite = _sprites.SoftRing;
            _conductorRingRenderer.color = new Color(0.50f, 0.88f, 1.0f, 0f);
            conductorGo.SetActive(false);

            // 10-sparkle blue fairy-dust flight trail (world-space sparkles trailing opposite flight vector)
            const int trailCount = 10;
            _trailDots = new Transform[trailCount];
            _trailRenderers = new SpriteRenderer[trailCount];
            _trailPositions = new Vector3[trailCount];
            _trailAges = new float[trailCount];
            var trailRoot = new GameObject("FairyDustTrail").transform;
            trailRoot.SetParent(transform.parent, false);
            for (int i = 0; i < trailCount; i++)
            {
                var dotGo = new GameObject($"Dust_{i}");
                dotGo.transform.SetParent(trailRoot, false);
                dotGo.transform.localRotation = FlowerHouseSpriteLibrary.CameraTilt;
                var sr = dotGo.AddComponent<SpriteRenderer>();
                sr.sprite = _sprites.SparkleStar;
                sr.color = new Color(0.62f, 0.92f, 1.0f, 0f);
                _trailDots[i] = dotGo.transform;
                _trailRenderers[i] = sr;
                _trailAges[i] = 99f;
            }

            _callAudioSource = gameObject.AddComponent<AudioSource>();
            _callAudioSource.playOnAwake = false;
            _callAudioSource.spatialBlend = 0f;
            _callAudioSource.volume = 0.62f;
            _callChimeClip = BuildFairyChimeClip();
        }

        public FlowerHouseInputFrame SamplePlayerInput()
        {
            float moveX = 0f;
            float moveZ = 0f;
            float altitude = 0f;
            bool callPressed = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveX -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveX += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveZ += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveZ -= 1f;
                if (kb.eKey.isPressed) altitude += 1f;
                if (kb.qKey.isPressed) altitude -= 1f;
                if (kb.spaceKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    callPressed = true;
                }
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                {
                    moveX = stick.x;
                    moveZ = stick.y;
                }

                if (pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame)
                {
                    callPressed = true;
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                callPressed = true;
            }

            return new FlowerHouseInputFrame(moveX, moveZ, altitude, callPressed);
        }

        public void PlayCallFeedback()
        {
            if (_callAudioSource != null && _callChimeClip != null)
            {
                _callAudioSource.PlayOneShot(_callChimeClip);
            }
        }

        public void Sync(FlowerHouseSimulation sim, float dt)
        {
            float vx = dt > 0.0001f ? (sim.FairyX - _lastPos.x) / dt : 0f;
            float vz = dt > 0.0001f ? (sim.FairyZ - _lastPos.y) / dt : 0f;
            _lastPos = new Vector2(sim.FairyX, sim.FairyZ);
            float flySpeed = Mathf.Sqrt(vx * vx + vz * vz);

            float hoverBob = Mathf.Sin(sim.ElapsedSeconds * (flySpeed > 0.5f ? 7.4f : 4.4f)) * 0.14f;
            transform.position = new Vector3(sim.FairyX, sim.FairyY + hoverBob, sim.FairyZ);

            // Resolve 4-directional facing from real flight velocity and animate 4-frame wing-flap strips!
            if (flySpeed > 0.25f)
            {
                _facing = FlowerHouseYunaRigState.ResolveFacing(vx, vz, _facing);
            }

            Sprite[] frames = _facing switch
            {
                FlowerHouseFacingDirection.Up => _sprites.NandaFlyUpFrames,
                FlowerHouseFacingDirection.Right or FlowerHouseFacingDirection.Left => _sprites.NandaFlySideFrames,
                _ => _sprites.NandaFlyDownFrames
            };

            if (_fairyRenderer != null && frames != null && frames.Length > 0)
            {
                float fps = flySpeed > 0.5f ? 13.5f : 10.0f;
                int frameIndex = Mathf.FloorToInt(sim.ElapsedSeconds * fps) % frames.Length;
                _fairyRenderer.sprite = frames[frameIndex];

                // Side strip faces RIGHT by default, so flipX = true only when flying Left.
                _fairyRenderer.flipX = _facing == FlowerHouseFacingDirection.Left;

                // Camada superior (decisão de Sérgio, 2026-12-21):
                // a Nanda já ficava acima dos painéis em quase toda
                // a fase pelo offset +420, mas a fórmula por Z a
                // jogava para trás do painel do jardim ao norte de
                // Z ~71 — o piso da política fecha esse buraco.
                int fairyOrder = FlowerHouseSpriteLibrary.FairySortingOrderForZ(sim.FairyZ, layerOffset: 420);
                _fairyRenderer.sortingOrder = fairyOrder;
                if (_auraRenderer != null)
                {
                    _auraRenderer.sortingOrder = fairyOrder - 1;
                    float auraPulse = 2.5f + Mathf.Sin(sim.ElapsedSeconds * 3.6f) * 0.28f;
                    _auraRenderer.transform.localScale = new Vector3(auraPulse, auraPulse, 1f);
                }
            }

            // Expressive directional banking & subtle depth swoop scale when flying Up/Down/Left/Right
            if (_visualRoot != null)
            {
                float targetBank = Mathf.Clamp(-vx * 2.2f, -14f, 14f);
                _smoothedBank = Mathf.Lerp(_smoothedBank, targetBank, Mathf.Clamp01(dt * 10f));
                _visualRoot.localRotation = FlowerHouseSpriteLibrary.CameraTilt * Quaternion.Euler(0f, 0f, _smoothedBank);

                float targetScale = vz < -0.5f ? 0.86f : (vz > 0.5f ? 0.78f : 0.82f);
                _smoothedScale = Mathf.Lerp(_smoothedScale, targetScale, Mathf.Clamp01(dt * 8f));
                _visualRoot.localScale = new Vector3(_smoothedScale, _smoothedScale, 1f);
            }

            TickConductorRing(sim);

            // Update luminous blue fairy-dust sparkle trail behind Nanda's flight path
            TickFairyDustTrail(flySpeed, dt, sim.FairyZ);

            if (_groundShadowRenderer != null)
            {
                _groundShadowRenderer.transform.position = new Vector3(sim.FairyX, 0.03f, sim.FairyZ);
                float shadowScale = Mathf.Lerp(1.3f, 0.85f, Mathf.InverseLerp(0.8f, 2.8f, sim.FairyY));
                _groundShadowRenderer.transform.localScale = new Vector3(shadowScale, shadowScale, 1f);
            }

            if (_callPulseRenderer != null)
            {
                if (sim.CallPulseTimer > 0f)
                {
                    _callPulseRenderer.gameObject.SetActive(true);
                    float progress = 1f - (sim.CallPulseTimer / FlowerHouseSimulation.CallPulseDuration);
                    float radius = Mathf.Lerp(1.0f, sim.EffectiveCallRadius * 1.9f, progress);
                    _callPulseRenderer.transform.position = new Vector3(sim.FairyX, 0.05f, sim.FairyZ);
                    _callPulseRenderer.transform.localScale = new Vector3(radius, radius, 1f);
                    _callPulseRenderer.color = new Color(0.52f, 0.88f, 1.0f, (1f - progress) * 0.72f);
                }
                else
                {
                    _callPulseRenderer.gameObject.SetActive(false);
                }
            }
        }

        // A espera do chamado vira compasso: o anel pulsa a ~1 Hz enquanto o
        // cooldown corre (só no Normal; no Easy o relaxamento é o anti-spam
        // de 0,55 s e o anel só piscaria). Na janela do bônus rítmico
        // (CallBeatWindowActive) o anel firma e brilha — é o pulso final em
        // que chamar devolve RhythmBonusSeconds do próximo relaxamento.
        private void TickConductorRing(FlowerHouseSimulation sim)
        {
            if (_conductorRingRenderer == null)
            {
                return;
            }

            bool conducting = !sim.EasyMode && sim.CallCooldownRemaining > 0f;
            if (_conductorRingRenderer.gameObject.activeSelf != conducting)
            {
                _conductorRingRenderer.gameObject.SetActive(conducting);
            }

            if (!conducting)
            {
                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(sim.ElapsedSeconds * Mathf.PI * 2f);
            bool beatWindow = sim.CallBeatWindowActive;
            float ringScale = beatWindow ? 1.52f + pulse * 0.08f : 1.28f + pulse * 0.24f;
            _conductorRingRenderer.transform.localScale = new Vector3(ringScale, ringScale, 1f);
            _conductorRingRenderer.color = beatWindow
                ? new Color(0.78f, 0.97f, 1.0f, 0.95f)
                : new Color(0.50f, 0.88f, 1.0f, 0.32f + pulse * 0.36f);
            _conductorRingRenderer.sortingOrder =
                FlowerHouseSpriteLibrary.FairySortingOrderForZ(sim.FairyZ, layerOffset: 422);
        }

        private void TickFairyDustTrail(float flySpeed, float dt, float fairyZ)
        {
            if (_trailDots == null)
            {
                return;
            }

            _trailSpawnAccum += dt;
            float spawnInterval = flySpeed > 0.4f ? 0.055f : 0.16f;
            if (_trailSpawnAccum >= spawnInterval)
            {
                _trailSpawnAccum = 0f;
                int idx = _trailCursor % _trailDots.Length;
                _trailCursor++;
                float jx = ((idx * 37) % 10 - 5) * 0.04f;
                float jz = ((idx * 53) % 10 - 5) * 0.04f;
                _trailPositions[idx] = transform.position + new Vector3(jx, -0.15f, jz);
                _trailAges[idx] = 0f;
            }

            const float maxAge = 0.55f;
            int order = FlowerHouseSpriteLibrary.FairySortingOrderForZ(fairyZ, layerOffset: 410);
            for (int i = 0; i < _trailDots.Length; i++)
            {
                if (_trailAges[i] >= maxAge)
                {
                    _trailRenderers[i].color = new Color(0.62f, 0.92f, 1.0f, 0f);
                    continue;
                }

                _trailAges[i] += dt;
                float t = Mathf.Clamp01(_trailAges[i] / maxAge);
                _trailDots[i].position = _trailPositions[i] + new Vector3(0f, -t * 0.25f, 0f);
                float scale = Mathf.Lerp(0.28f, 0.05f, t);
                _trailDots[i].localScale = new Vector3(scale, scale, 1f);
                _trailRenderers[i].color = new Color(0.66f, 0.94f, 1.0f, (1f - t) * 0.75f);
                _trailRenderers[i].sortingOrder = order;
            }
        }

        private static AudioClip BuildFairyChimeClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.42f;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-t * 6.5f) * Mathf.Clamp01(t / 0.015f);
                    float tone1 = Mathf.Sin(2f * Mathf.PI * 880f * t);
                float tone2 = Mathf.Sin(2f * Mathf.PI * 1318.5f * t) * 0.55f;
                float tone3 = Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.25f;
                data[i] = Mathf.Clamp((tone1 + tone2 + tone3) * env * 0.48f, -0.9f, 0.9f);
            }

            var clip = AudioClip.Create("FairyCallChime", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
