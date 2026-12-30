using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>Fifty eight-count phrases, four two-beat motifs per phrase; shared by the trio.</summary>
    public static class TheatreDancePhraseCatalog
    {
        public const int BeatsPerPhrase = 8;
        private static readonly TheatreDanceClipId[] Score = BuildScore();

        public static TheatreDanceClipId StepAt(int beat)
        {
            int index = Math.Max(0, Math.Min(399, beat)) / 2;
            return Score[index];
        }

        private static TheatreDanceClipId[] BuildScore()
        {
            var score = new TheatreDanceClipId[200];
            var random = new Random(1208);
            int previous = -1;
            var phrases = new System.Collections.Generic.HashSet<int>();
            for (int phrase = 0; phrase < 50; phrase++)
            {
                int[] steps = new int[4];
                int signature;
                do
                {
                    signature = 0;
                    for (int slot = 0; slot < 4; slot++)
                    {
                        int step;
                        do
                        {
                            step = random.Next(8);
                        }
                        while ((slot == 0 && step == previous)
                            || Array.IndexOf(steps, step, 0, slot) >= 0);
                        steps[slot] = step;
                        signature = signature * 8 + step;
                    }
                }
                while (!phrases.Add(signature));

                for (int slot = 0; slot < 4; slot++)
                {
                    score[phrase * 4 + slot] = (TheatreDanceClipId)((int)TheatreDanceClipId.HipSway + steps[slot]);
                }

                previous = steps[3];
            }

            return score;
        }
    }
}
