using System;

namespace YunaLegend.Brinquedao.Core
{
    public sealed class PlaygroundEchoPuzzle
    {
        private int activeKey = -1;
        private int activatedMask;
        public bool IsActivated(int key) => (activatedMask & (1 << key)) != 0;
        public int Prefix { get; private set; }
        public bool Solved { get; private set; }
        public int LastNote { get; private set; } = -1;
        public float NoteAge { get; private set; } = 100f;
        public event Action<int> Played;
        public float KeyOffset(int key) => 0.04f - (LastNote == key
            ? Math.Max(0f, 1f - NoteAge / 0.32f) * 0.025f : 0f);

        public float SupportHeight(float x)
        {
            for (int key = 0; key < 4; key++)
                if (Math.Abs(x - PlaygroundCreativeCatalog.KeyStation(key)) <= 1.2f)
                    return PlaygroundEpilogue.MatHeight + KeyOffset(key);
            return PlaygroundEpilogue.MatHeight;
        }

        public PlaygroundEchoPuzzle(bool solved = false)
        {
            Solved = solved;
            Prefix = solved ? PlaygroundCreativeCatalog.PhraseLength : 0;
            activatedMask = solved ? 15 : 0;
        }

        public void Tick(float x, bool onGround)
        {
            NoteAge += PlaygroundRun.StepSeconds;
            if (activeKey >= 0 && Math.Abs(x - PlaygroundCreativeCatalog.KeyStation(activeKey)) > 1.8f) activeKey = -1;
            if (!onGround || Solved) return;
            for (int key = 0; key < 4; key++)
            {
                if (key == activeKey || Math.Abs(x - PlaygroundCreativeCatalog.KeyStation(key)) > 1.2f) continue;
                activeKey = key;
                LastNote = key;
                NoteAge = 0f;
                Played?.Invoke(key);
                if (!IsActivated(key))
                {
                    activatedMask |= 1 << key;
                    Prefix++;
                }
                Solved = Prefix == PlaygroundCreativeCatalog.PhraseLength;
                return;
            }
        }
    }
}
