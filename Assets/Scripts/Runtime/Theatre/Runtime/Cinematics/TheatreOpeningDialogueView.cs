using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Dialogue.Core;
using YunaLegend.Presentation;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreOpeningDialogueView : MonoBehaviour
    {
        public const string Context = "TheatreOpening";
        private GameObject panel;
        private Text speaker;
        private Text body;

        public void Bind(Transform canvas)
        {
            panel = new GameObject("TheatreOpeningDialogue", typeof(RectTransform), typeof(Image), typeof(Button));
            panel.transform.SetParent(canvas, false);
            speaker = MakeText("Speaker", panel.transform);
            body = MakeText("Body", panel.transform);
            panel.GetComponent<Button>().onClick.AddListener(() => NarrativeCommandInput.RequestAdvance(Context));
            NarrativeCommandInput.RegisterAdvanceSurface(panel.transform);
            DialoguePanelView.Bind(panel.GetComponent<RectTransform>(), speaker, body);
            Hide();
        }

        public void Present(string text, DialogueVoice voice)
        {
            speaker.text = DialogueVoicePolicy.GetDisplayName(voice);
            speaker.gameObject.SetActive(voice != DialogueVoice.Narrator);
            body.text = text;
            panel.SetActive(true);
        }

        public void Hide()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private static Text MakeText(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = HudTheme.DefaultFont;
            text.raycastTarget = false;
            return text;
        }
    }
}
