using System;

namespace YunaLegend.Brinquedao.Core
{
    public sealed class PlaygroundCreativeProgress
    {
        public PlaygroundEchoPuzzle Echo { get; }
        public PlaygroundParcelPuzzle Parcel { get; }
        public PlaygroundWeavePuzzle Weave { get; }
        public PlaygroundFinalSprintChallenge FinalSprint { get; }
        public event Action<int> NotePlayed;

        public PlaygroundCreativeProgress(int checkpoint)
        {
            Echo = new PlaygroundEchoPuzzle(checkpoint >= 9);
            Parcel = new PlaygroundParcelPuzzle(checkpoint >= 10);
            Weave = new PlaygroundWeavePuzzle(true);
            FinalSprint = new PlaygroundFinalSprintChallenge();
            Echo.Played += note => NotePlayed?.Invoke(note);
        }

        public float Move(float previousX, float desiredX, float footHeight)
        {
            var section = PlaygroundCreativeCatalog.At(desiredX);
            if (section.Kind == PlaygroundCreativeKind.Parcel)
                desiredX = Parcel.Move(previousX, desiredX, footHeight);
            bool open = section.Kind == PlaygroundCreativeKind.Echo ? Echo.Solved :
                section.Kind == PlaygroundCreativeKind.Parcel ? footHeight >= PlaygroundCreativeCatalog.ParcelFenceHeight - 0.08f : true;
            if (!open && desiredX > previousX && previousX <= section.Gate - 0.7f)
                desiredX = Math.Min(desiredX, section.Gate - 0.8f);
            return desiredX;
        }

        public float SupportHeight(float x, float footY)
        {
            var kind = PlaygroundCreativeCatalog.At(x).Kind;
            if (kind == PlaygroundCreativeKind.Parcel) return Parcel.SupportHeight(x, footY);
            if (kind == PlaygroundCreativeKind.Weave) return FinalSprint.SupportHeight(x, footY);
            return PlaygroundEpilogue.MatHeight;
        }

        public void Tick(float x, bool grounded)
        {
            var kind = PlaygroundCreativeCatalog.At(x).Kind;
            if (kind == PlaygroundCreativeKind.Echo) Echo.Tick(x, grounded);
        }
    }
}
