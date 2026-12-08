using System;

namespace YunaLegend.Brinquedao.Core
{
    public sealed class PlaygroundParcelPuzzle
    {
        public float X { get; private set; }
        public float Speed { get; private set; }
        public float DockTime { get; private set; }
        public bool Docked { get; private set; }
        public bool Pushing { get; private set; }

        public PlaygroundParcelPuzzle(bool docked = false)
        {
            Docked = docked;
            X = docked ? PlaygroundCreativeCatalog.ParcelDock : PlaygroundCreativeCatalog.ParcelOrigin;
        }

        public float Move(float playerX, float desiredX, float footHeight)
        {
            float before = X;
            Pushing = false;
            const float contact = PlaygroundCreativeCatalog.ParcelHalfWidth + 0.72f;
            if (footHeight < PlaygroundCreativeCatalog.ParcelHeight - 0.02f)
            {
                float delta = desiredX - playerX;
                bool right = delta > 0f && playerX <= X && desiredX >= X - contact;
                bool left = delta < 0f && playerX >= X && desiredX <= X + contact;
                if (right || left)
                {
                    if (!Docked)
                    {
                        float push = Math.Min(5f * PlaygroundRun.StepSeconds, Math.Abs(delta));
                        X = Math.Max(1308f, Math.Min(1385.5f, X + (right ? push : -push)));
                        Pushing = X != before;
                    }
                    desiredX = right ? Math.Min(desiredX, X - contact) : Math.Max(desiredX, X + contact);
                }
            }
            Speed = (X - before) / PlaygroundRun.StepSeconds;
            if (!Docked)
            {
                if (Math.Abs(X - PlaygroundCreativeCatalog.ParcelDock) <= 0.95f && Math.Abs(Speed) < 1f)
                    DockTime += PlaygroundRun.StepSeconds;
                else DockTime = 0f;
                if (DockTime >= 0.25f)
                {
                    Docked = true;
                    X = PlaygroundCreativeCatalog.ParcelDock;
                }
            }
            return desiredX;
        }

        public float SupportHeight(float x, float footY)
        {
            float top = PlaygroundEpilogue.MatHeight + PlaygroundCreativeCatalog.ParcelHeight;
            return Math.Abs(x - X) <= PlaygroundCreativeCatalog.ParcelHalfWidth + 0.55f && footY >= top - 0.16f
                ? top : PlaygroundEpilogue.MatHeight;
        }
    }
}
