using UnityEngine;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Abelhinha cômica da Rodada B (refinamento 2026-12-20): visual 100%
    /// procedural, sem arte nova — corpo elipsoide amarelo com faixas
    /// desenhado por código, asas translúcidas batendo a ~18 Hz, ondulação
    /// visual leve sobre a posição lógica do Core e sombra suave no chão.
    /// A posição lógica é sempre a da simulação (InsectX/InsectZ); a
    /// ondulação perpendicular (0,12 m) é só leitura visual de voo errático.
    /// Inclui o zumbido procedural em loop durante a perseguição.
    /// </summary>
    public sealed class InsectPresenter : MonoBehaviour
    {
        // Altura de voo da abelhinha (na altura dos ombros da Yuna, para a
        // perseguição ler como "atrás dela", não como inseto no chão).
        private const float HoverHeight = 1.05f;
        private const float WobbleAmplitudeMeters = 0.12f;
        private const float WingFlapHz = 18f;
        private const float ReleasePopSeconds = 0.28f;

        private Transform _visualRoot;
        private SpriteRenderer _bodyRenderer;
        private SpriteRenderer _wingLeftRenderer;
        private SpriteRenderer _wingRightRenderer;
        private SpriteRenderer _shadowRenderer;
        private AudioSource _buzzSource;
        private AudioClip _buzzClip;

        private bool _visible;
        private float _popTimer;
        private Vector2 _lastLogicalPos;
        private bool _hasLastLogicalPos;
        private Vector2 _smoothedDirection = new Vector2(1f, 0f);
        private float _buzzGain;

        public void Initialize(FlowerHouseSpriteLibrary sprites)
        {
            // Sombra suave no chão, sob a abelhinha (padrão das sombras da fase).
            var shadowGo = new GameObject("InsectGroundShadow");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(0.52f, 0.34f, 1f);
            _shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
            _shadowRenderer.sprite = sprites.CartoonShadow;
            _shadowRenderer.color = new Color(0.14f, 0.08f, 0.12f, 0.34f);
            _shadowRenderer.sortingOrder = -60;
            shadowGo.SetActive(false);

            // Corpo em billboard no padrão da fase (CameraTilt), como a fada.
            var visualGo = new GameObject("BeeVisual");
            visualGo.transform.SetParent(transform, false);
            visualGo.transform.localRotation = FlowerHouseSpriteLibrary.CameraTilt;
            _visualRoot = visualGo.transform;

            // Asas atrás do corpo (ordem menor), translúcidas.
            _wingLeftRenderer = BuildWing("BeeWingLeft", sprites, new Vector3(-0.10f, 0.16f, 0.02f));
            _wingRightRenderer = BuildWing("BeeWingRight", sprites, new Vector3(0.10f, 0.16f, 0.02f));

            _bodyRenderer = visualGo.AddComponent<SpriteRenderer>();
            _bodyRenderer.sprite = BuildBeeBodySprite();
            visualGo.SetActive(false);

            // Zumbido procedural em loop (mesma infraestrutura de clips por
            // código do chime de admiração e dos passos): 180 Hz com vibrato
            // e tremolo, ciclos inteiros em 1 s para o loop ser perfeito.
            _buzzSource = gameObject.AddComponent<AudioSource>();
            _buzzSource.playOnAwake = false;
            _buzzSource.loop = true;
            _buzzSource.spatialBlend = 0f;
            _buzzSource.volume = 0f;
            _buzzClip = BuildBuzzClip();
            _buzzSource.clip = _buzzClip;
        }

        // Chamado pelo manager no evento InsectsReleased: a abelhinha surge
        // da flor com um pop de escala (0 -> 1,15 -> 1).
        public void PlayReleasePop()
        {
            _popTimer = ReleasePopSeconds;
            _hasLastLogicalPos = false;
        }

        public void Sync(FlowerHouseSimulation sim, float dt)
        {
            bool shouldShow = sim.InsectActive && sim.InsectState != InsectState.Idle;
            if (shouldShow && !_visible)
            {
                // Segurança: se o evento de saída não tiver sido ouvido (ex.:
                // presenter criado depois), o surgimento ainda ganha o pop.
                PlayReleasePop();
            }

            _visible = shouldShow;
            if (_visualRoot != null && _visualRoot.gameObject.activeSelf != shouldShow)
            {
                _visualRoot.gameObject.SetActive(shouldShow);
            }

            if (_shadowRenderer != null && _shadowRenderer.gameObject.activeSelf != shouldShow)
            {
                _shadowRenderer.gameObject.SetActive(shouldShow);
            }

            TickBuzz(sim, dt, shouldShow);
            if (!shouldShow)
            {
                _hasLastLogicalPos = false;
                return;
            }

            float elapsed = sim.ElapsedSeconds;
            Vector2 logical = new Vector2(sim.InsectX, sim.InsectZ);
            if (_hasLastLogicalPos && dt > 0.0001f)
            {
                Vector2 velocity = (logical - _lastLogicalPos) / dt;
                if (velocity.sqrMagnitude > 0.04f)
                {
                    _smoothedDirection = Vector2.Lerp(_smoothedDirection, velocity.normalized, Mathf.Clamp01(dt * 8f)).normalized;
                }
            }

            _lastLogicalPos = logical;
            _hasLastLogicalPos = true;

            // Ondulação visual perpendicular à direção de voo (só visual).
            Vector2 perpendicular = new Vector2(-_smoothedDirection.y, _smoothedDirection.x);
            float wobble = Mathf.Sin(elapsed * 9.0f) * WobbleAmplitudeMeters;
            float visualX = logical.x + perpendicular.x * wobble;
            float visualZ = logical.y + perpendicular.y * wobble;
            float bob = Mathf.Sin(elapsed * 13.0f) * 0.06f;
            float visualY = HoverHeight + bob;

            _visualRoot.position = new Vector3(visualX, visualY, visualZ);

            // Pop de surgimento + batimento de asas a ~18 Hz.
            float popScale = 1f;
            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - dt);
                float popT = 1f - (_popTimer / ReleasePopSeconds);
                // Sobe com overshoot leve (~1,08 no meio) e assenta em 1,0.
                popScale = Mathf.Sin(popT * Mathf.PI * 0.5f) + Mathf.Sin(popT * Mathf.PI) * 0.15f;
                popScale = Mathf.Max(0.01f, popScale);
            }

            float flap = Mathf.Sin(elapsed * WingFlapHz * Mathf.PI * 2f);
            float bank = Mathf.Clamp(-_smoothedDirection.x * 10f, -16f, 16f);
            _visualRoot.localRotation = FlowerHouseSpriteLibrary.CameraTilt * Quaternion.Euler(0f, 0f, bank);
            _visualRoot.localScale = new Vector3(popScale, popScale, 1f);
            _bodyRenderer.flipX = _smoothedDirection.x < -0.15f;

            int order = FlowerHouseSpriteLibrary.SortingOrderForZ(visualZ, layerOffset: 320);
            _bodyRenderer.sortingOrder = order;
            TickWing(_wingLeftRenderer, -1f, flap, order - 1);
            TickWing(_wingRightRenderer, 1f, flap, order - 1);

            if (_shadowRenderer != null)
            {
                _shadowRenderer.transform.position = new Vector3(visualX, 0.028f, visualZ);
                float shadowScale = Mathf.Lerp(0.62f, 0.46f, Mathf.InverseLerp(0.7f, 1.5f, visualY));
                _shadowRenderer.transform.localScale = new Vector3(shadowScale, shadowScale * 0.65f, 1f);
            }
        }

        private SpriteRenderer BuildWing(string name, FlowerHouseSpriteLibrary sprites, Vector3 localOffset)
        {
            var wingGo = new GameObject(name);
            wingGo.transform.SetParent(_visualRoot, false);
            wingGo.transform.localPosition = localOffset;
            var sr = wingGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprites.SoftCircle;
            sr.color = new Color(0.85f, 0.95f, 1.0f, 0.55f);
            return sr;
        }

        private static void TickWing(SpriteRenderer wing, float side, float flap, int sortingOrder)
        {
            if (wing == null)
            {
                return;
            }

            // Asa bate girando ao redor da base e achatando no ciclo: lê como
            // borrão de asa de abelha sem precisar de quadros desenhados.
            float squash = 0.55f + Mathf.Abs(flap) * 0.45f;
            wing.transform.localScale = new Vector3(0.30f, 0.20f * squash, 1f);
            wing.transform.localRotation = Quaternion.Euler(0f, 0f, side * (18f + flap * 26f));
            Color c = wing.color;
            c.a = 0.42f + Mathf.Abs(flap) * 0.22f;
            wing.color = c;
            wing.sortingOrder = sortingOrder;
        }

        private void TickBuzz(FlowerHouseSimulation sim, float dt, bool shouldShow)
        {
            if (_buzzSource == null)
            {
                return;
            }

            float targetGain = 0f;
            if (shouldShow)
            {
                // Mais perto da Yuna, mais presente; longe, vira fundo suave.
                float dx = sim.InsectX - sim.GirlX;
                float dz = sim.InsectZ - sim.GirlZ;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                targetGain = Mathf.Lerp(0.16f, 0.05f, Mathf.Clamp01(dist / 7f));
                _buzzSource.pitch = sim.InsectState == InsectState.Chasing ? 1.12f : 0.94f;
            }

            _buzzGain = Mathf.MoveTowards(_buzzGain, targetGain, dt * 0.9f);
            _buzzSource.volume = _buzzGain;
            if (_buzzGain > 0.005f && !_buzzSource.isPlaying)
            {
                _buzzSource.Play();
            }
            else if (_buzzGain <= 0.005f && _buzzSource.isPlaying)
            {
                _buzzSource.Stop();
            }
        }

        // Corpo da abelhinha desenhado por código: elipsoide amarelo com duas
        // faixas escuras, cabecinha marrom com olhinho e ferrãozinho cômico.
        // Mesmo padrão dos sprites procedurais da FlowerHouseSpriteLibrary.
        private static Sprite BuildBeeBodySprite()
        {
            const int width = 96;
            const int height = 72;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var yellow = new Color(1.0f, 0.80f, 0.22f, 1f);
            var yellowLight = new Color(1.0f, 0.90f, 0.45f, 1f);
            var stripe = new Color(0.24f, 0.16f, 0.10f, 1f);
            var headColor = new Color(0.30f, 0.20f, 0.12f, 1f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - width * 0.5f) / (width * 0.5f);
                    float ny = (y - height * 0.5f) / (height * 0.5f);

                    // Corpo elipsoide (centro levemente à esquerda; a cabeça
                    // ocupa a direita, para o flipX marcar a direção do voo).
                    float bodyD = ((nx + 0.08f) * (nx + 0.08f)) / (0.78f * 0.78f) + (ny * ny) / (0.62f * 0.62f);
                    float headD = ((nx - 0.62f) * (nx - 0.62f)) / (0.34f * 0.34f) + ((ny - 0.05f) * (ny - 0.05f)) / (0.40f * 0.40f);

                    Color color = new Color(0f, 0f, 0f, 0f);
                    if (bodyD <= 1f)
                    {
                        // Duas faixas escuras verticais + luz suave no topo.
                        bool inStripe = (nx > -0.42f && nx < -0.20f) || (nx > 0.02f && nx < 0.22f);
                        color = inStripe ? stripe : Color.Lerp(yellow, yellowLight, Mathf.Clamp01(ny * 0.5f + 0.5f));
                        float edge = Mathf.Clamp01((1f - bodyD) / 0.08f);
                        color.a = Mathf.Min(1f, edge);
                    }

                    if (headD <= 1f)
                    {
                        color = headColor;
                        float edge = Mathf.Clamp01((1f - headD) / 0.08f);
                        color.a = Mathf.Max(color.a, Mathf.Min(1f, edge));
                        // Olhinho brilhante.
                        float eyeD = ((nx - 0.70f) * (nx - 0.70f)) / (0.07f * 0.07f) + ((ny - 0.16f) * (ny - 0.16f)) / (0.09f * 0.09f);
                        if (eyeD <= 1f)
                        {
                            color = new Color(1f, 1f, 1f, 1f);
                        }
                    }

                    // Ferrãozinho cômico à esquerda.
                    if (nx < -0.78f && nx > -0.97f && Mathf.Abs(ny) < (nx + 0.97f) * 0.55f)
                    {
                        color = stripe;
                    }

                    tex.SetPixel(x, y, color);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 160f);
        }

        private static AudioClip BuildBuzzClip()
        {
            const int sampleRate = 22050;
            const int samples = sampleRate; // 1 s: ciclos inteiros = loop perfeito
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                // Vibrato de 25 Hz sobre a fundamental de 180 Hz + harmônicos
                // ímpares (timbre de zumbido) + tremolo de asa a 28 Hz.
                float vibrato = Mathf.Sin(2f * Mathf.PI * 25f * t) * 6f;
                float phase = 2f * Mathf.PI * (180f * t + vibrato * t * 0.04f);
                float tone = Mathf.Sin(phase) * 0.62f
                           + Mathf.Sin(phase * 2f) * 0.20f
                           + Mathf.Sin(phase * 3f) * 0.12f;
                float tremolo = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 28f * t);
                data[i] = Mathf.Clamp(tone * tremolo * 0.42f, -0.85f, 0.85f);
            }

            var clip = AudioClip.Create("BeeBuzzLoop", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
