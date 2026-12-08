using YunaLegend.Dialogue.Core;

namespace YunaLegend.City.Core
{
    public readonly struct CityDialogueLine
    {
        public DialogueVoice Voice { get; }
        public string ChapterHeader { get; }
        public string Text { get; }

        public CityDialogueLine(DialogueVoice voice, string text, string chapterHeader = null)
        {
            Voice = voice;
            ChapterHeader = chapterHeader;
            Text = text;
        }
    }
}
