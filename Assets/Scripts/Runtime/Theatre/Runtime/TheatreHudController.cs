using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Presentation;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>
    /// HUD de controles mobile do Teatro em conformidade com o §15 do AGENTS.md:
    /// D-PAD compartilhado (<see cref="MobileDirectionalPad"/>) na zona inferior
    /// esquerda (40% da largura util, escala 0.8) com regiao inteira tocavel
    /// (incluindo cantos e lateral) ativa apenas no Teatro, e botao arredondado
    /// de pulo (<see cref="MobileHoldButton"/> + <see cref="MobileControlVisuals"/>)
    /// na zona inferior direita (40%), com multitouch independente entre ponteiros.
    /// </summary>
    public sealed class TheatreHudController : MonoBehaviour
    {
        private const string ControlsContainerName = "Theatre_MobileControls";

        [SerializeField] private TheatrePlayerController player;

        private RectTransform controlsRoot;
        private MobileDirectionalPad directionalPad;
        private MobileHoldButton jumpButton;

        public MobileDirectionalPad DirectionalPad
        {
            get { return directionalPad; }
        }

        public MobileHoldButton JumpButton
        {
            get { return jumpButton; }
        }

        private void Awake()
        {
            RebuildControls();
        }

        private void Update()
        {
            // So dispara pulo pelo D-PAD se o toque for estritamente na haste superior (sem componente horizontal),
            // evitando pulo acidental ao tocar nos cantos superiores para caminhar.
            if (directionalPad != null
                && Mathf.Abs(directionalPad.Direction.x) < 0.01f
                && directionalPad.ConsumeJumpPressed()
                && player != null)
            {
                player.PressJump();
            }
        }

        public void RebuildControls()
        {
            Transform existing = transform.Find(ControlsContainerName);
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(existing.gameObject);
                }
                else
                {
                    DestroyImmediate(existing.gameObject);
                }
            }

            var rootGo = new GameObject(ControlsContainerName, typeof(RectTransform));
            rootGo.transform.SetParent(transform, false);
            controlsRoot = rootGo.GetComponent<RectTransform>();
            controlsRoot.anchorMin = Vector2.zero;
            controlsRoot.anchorMax = Vector2.one;
            controlsRoot.offsetMin = Vector2.zero;
            controlsRoot.offsetMax = Vector2.zero;

            directionalPad = MobileDirectionalPad.Create(controlsRoot, OnDirectionChanged, analog: false);
            directionalPad.SetFullRegionDominantAxis(true);
            ApplyFallbackReferencePlacement(directionalPad.GetComponent<RectTransform>(), rightSide: false);

            var jumpGo = new GameObject("Touch_Jump", typeof(RectTransform), typeof(Image), typeof(MobileHoldButton));
            jumpGo.transform.SetParent(controlsRoot, false);
            var jumpRect = jumpGo.GetComponent<RectTransform>();
            ApplyFallbackReferencePlacement(jumpRect, rightSide: true);

            var jumpImg = jumpGo.GetComponent<Image>();
            jumpButton = jumpGo.GetComponent<MobileHoldButton>();
            jumpButton.targetGraphic = jumpImg;
            HudTheme.Button(jumpButton);
            MobileControlVisuals.StyleAction(jumpImg);
            jumpButton.HeldChanged = OnJumpHeldChanged;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(jumpGo.transform, false);
            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 14f);
            labelRect.offsetMax = new Vector2(-8f, -14f);

            var label = labelGo.GetComponent<Text>();
            label.font = HudTheme.DefaultFont;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = 26;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = HudTheme.Ink;
            label.text = "PULAR";
            label.resizeTextForBestFit = false;
            label.raycastTarget = false;

            MobileControlLayout.Attach(jumpRect, rightSide: true);
        }

        private void OnDirectionChanged(Vector2 direction)
        {
            if (player != null)
            {
                player.SetMoveInput(direction.x);
            }
        }

        private void OnJumpHeldChanged(bool held)
        {
            if (held && player != null)
            {
                player.PressJump();
            }
        }

        public static void ApplyFallbackReferencePlacement(RectTransform rect, bool rightSide)
        {
            if (rect == null)
            {
                return;
            }

            const float diameter = 188f * MobileControlLayout.RelativeControlScale * 2.4f;
            const float sideMargin = 12f * MobileControlLayout.RelativeControlScale * 2.4f;
            const float bottomMargin = 16f * MobileControlLayout.RelativeControlScale * 2.4f;

            rect.anchorMin = rightSide ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            float x = rightSide ? -(sideMargin + diameter * 0.5f) : (sideMargin + diameter * 0.5f);
            float y = bottomMargin + diameter * 0.5f;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(diameter, diameter);
        }
    }
}
