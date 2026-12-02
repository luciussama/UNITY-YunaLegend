using System;

namespace YunaLegend.Dialogue.Core
{
    /// <summary>
    /// Regras puras e compartilhadas de apresentacao de vozes de dialogo em todas as fases.
    /// Garante que o narrador nunca se autodeclare ("NARRADOR") e padroniza os rotulos das personagens.
    /// </summary>
    public static class DialogueVoicePolicy
    {
        private const string ForbiddenNarratorLabel = "Narrador";

        public static bool IsCharacterVoice(DialogueVoice voice)
        {
            return voice != DialogueVoice.Narrator;
        }

        public static string GetDisplayName(DialogueVoice voice, string chapterHeaderOverride = null)
        {
            switch (voice)
            {
                case DialogueVoice.Menina:
                    return "MENINA";

                case DialogueVoice.Yuna:
                    return "YUNA";

                case DialogueVoice.Nanda:
                    return "NANDA";

                case DialogueVoice.Narrator:
                default:
                    if (string.IsNullOrWhiteSpace(chapterHeaderOverride))
                    {
                        return string.Empty;
                    }

                    string trimmed = chapterHeaderOverride.Trim();
                    if (string.Equals(trimmed, ForbiddenNarratorLabel, StringComparison.OrdinalIgnoreCase))
                    {
                        return string.Empty;
                    }

                    return trimmed;
            }
        }

        public static bool HasVisibleSpeakerLabel(DialogueVoice voice, string chapterHeaderOverride = null)
        {
            return !string.IsNullOrEmpty(GetDisplayName(voice, chapterHeaderOverride));
        }

        public static string GetInitial(DialogueVoice voice)
        {
            switch (voice)
            {
                case DialogueVoice.Nanda:
                    return "N";

                case DialogueVoice.Yuna:
                    return "Y";

                case DialogueVoice.Menina:
                    return "Y";

                case DialogueVoice.Narrator:
                default:
                    return string.Empty;
            }
        }
    }
}
