using System;

namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundCreativeQaPilot
    {
        public static float Steer(PlaygroundRun run)
        {
            var progress = run.Creative;
            switch (PlaygroundCreativeCatalog.At(run.X).Kind)
            {
                case PlaygroundCreativeKind.Echo:
                    if (progress.Echo.Solved) return 1f;
                    for (int key = 0; key < 4; key++)
                        if (!progress.Echo.IsActivated(key))
                            return Toward(run.X, PlaygroundCreativeCatalog.KeyStation(key));
                    return 1f;
                case PlaygroundCreativeKind.Parcel:
                    var parcel = progress.Parcel;
                    if (parcel.Docked)
                    {
                        bool onParcel = run.Grounded && run.Y >= PlaygroundEpilogue.MatHeight + PlaygroundCreativeCatalog.ParcelHeight - 0.15f;
                        bool clearingFence = !run.Grounded && run.Y >= PlaygroundEpilogue.MatHeight + PlaygroundCreativeCatalog.ParcelFenceHeight - 0.15f;
                        if (onParcel || clearingFence) return 1f;
                        if (!run.Grounded)
                        {
                            float dx = parcel.X - run.X;
                            return Math.Abs(dx) < 0.35f ? 0f : dx > 0f ? 0.28f : -0.28f;
                        }
                        if (run.X > parcel.X && run.X < PlaygroundCreativeCatalog.ParcelGate) return -1f;
                        return 1f;
                    }
                    if (Math.Abs(parcel.X - PlaygroundCreativeCatalog.ParcelDock) < 0.45f) return 0f;
                    bool pushRight = parcel.X < PlaygroundCreativeCatalog.ParcelDock;
                    if (pushRight && run.X > parcel.X || !pushRight && run.X < parcel.X)
                        return pushRight ? -1f : 1f;
                    return pushRight ? 1f : -1f;
                default:
                    return 1f;
            }
        }

        public static bool Jump(PlaygroundRun run)
        {
            if (!run.Grounded) return false;
            switch (PlaygroundCreativeCatalog.At(run.X).Kind)
            {
                case PlaygroundCreativeKind.Echo:
                    return false;
                case PlaygroundCreativeKind.Parcel:
                    float toParcel = Math.Abs(run.X - run.Creative.Parcel.X);
                    if (run.Creative.Parcel.Docked)
                    {
                        bool onParcel = run.Y >= PlaygroundEpilogue.MatHeight + PlaygroundCreativeCatalog.ParcelHeight - 0.15f;
                        if (onParcel) return true;
                        return toParcel < 4.5f;
                    }
                    bool wrongSide = run.Creative.Parcel.X < PlaygroundCreativeCatalog.ParcelDock
                        ? run.X > run.Creative.Parcel.X : run.X < run.Creative.Parcel.X;
                    return wrongSide && toParcel < 4.5f;
                default:
                    foreach (float step in PlaygroundCreativeCatalog.FinalStepStations)
                    {
                        float dist = step - run.X;
                        if (dist > 1.8f && dist < 7.5f) return true;
                    }
                    foreach (float hurdle in PlaygroundCreativeCatalog.FinalHurdleStations)
                    {
                        float dist = hurdle - run.X;
                        if (dist > 2.0f && dist < 8.0f) return true;
                    }
                    return false;
            }
        }

        private static float Toward(float from, float to) => to >= from ? 1f : -1f;
    }
}
