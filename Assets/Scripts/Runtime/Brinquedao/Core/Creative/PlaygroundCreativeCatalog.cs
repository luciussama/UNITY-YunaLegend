namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundCreativeCatalog
    {
        public const float Start = 1131f;
        public const float ParcelStart = 1281f;
        public const float WeaveStart = 1405f;
        public const float End = 1581f;
        public const float ParcelOrigin = 1368f;
        public const float ParcelDock = 1384f;
        public const float ParcelGate = 1388.8f;
        public const float ParcelFenceHeight = 3.22f;
        public const float ParcelHalfWidth = 1.1f;
        public const float ParcelHeight = 1.6f;
        public const float WeaveLeft = 1464f;
        public const float WeaveRight = 1484f;
        public const float ClothStart = 1494f;
        public const float ClothEnd = 1534f;
        public static readonly float[] FinalStepStations = { 1414f, 1430f, 1446f };
        public static readonly float[] FinalStepHeights = { 0.85f, 1.20f, 0.90f };
        public const float FinalStepHalfWidth = 3.2f;
        public const float FinalSpringStation = 1484f;
        public const float FinalSpringHalfWidth = 3.2f;
        public const float FinalSpringVerticalSpeed = 17.5f;
        public const float FinalSpringMinSpeed = 24f;
        public const float FinalMoundCenter = 1502f;
        public const float FinalMoundHalfWidth = 5.5f;
        public const float FinalMoundHeight = 1.25f;
        public static readonly float[] FinalHurdleStations = { 1538f, 1554f, 1568f };
        public const float FinalHurdleHalfWidth = 0.75f;
        public const float FinalHurdleHeight = 0.80f;
        public const float FinalArchStation = 1576f;
        public static readonly PlaygroundCreativeSpec[] Sections =
        {
            new PlaygroundCreativeSpec(PlaygroundCreativeKind.Echo, Start, ParcelStart, 1258f),
            new PlaygroundCreativeSpec(PlaygroundCreativeKind.Parcel, ParcelStart, WeaveStart, ParcelGate),
            new PlaygroundCreativeSpec(PlaygroundCreativeKind.Weave, WeaveStart, End, FinalArchStation)
        };
        public const float EchoLaunchSpeed = 34f;
        public const float EchoLaunchVerticalSpeed = 33f;
        private static readonly int[] Phrase = { 0, 1, 2, 3 };
        public static int PhraseLength => Phrase.Length;
        public static int NoteAt(int index) => Phrase[index];
        public static float KeyStation(int key) => 1160f + key * 14f;
        public static PlaygroundCreativeSpec At(float station) => Sections[station < ParcelStart ? 0 : station < WeaveStart ? 1 : 2];
    }
}
