using YunaLegend.Dialogue.Core;

namespace YunaLegend.Theatre.Core
{
    public static class TheatreOpeningDialogue
    {
        private static readonly string[] Lines =
        {
            "Yuna... olha lá embaixo. A cortina subiu sem você.",
            "Chegamos atrasadas, pequena. A peça já começou.",
            "A música toma o teatro inteiro — punk, punk, punk — um coração batendo alto demais para quem precisa passar sem ser ouvida.",
            "Mas escuta: ainda não é a sua cena. O seu lugar está vazio, do outro lado, te esperando.",
            "Ninguém olha para cima durante a peça. É por cima — pelas lanternas, pelos palanques — que a gente atravessa.",
            "Um pulo de cada vez. Quando o coração da música bater, você pula. Nem antes, nem depois — assim, ninguém ouve a gente cruzando o palco.",
            "E se cair... não cai, tá?"
        };

        public static int Count => Lines.Length;

        public static string Text(int index)
        {
            return Lines[index];
        }

        public static DialogueVoice Voice(int index)
        {
            return index == 2 ? DialogueVoice.Narrator : DialogueVoice.Nanda;
        }
    }
}
