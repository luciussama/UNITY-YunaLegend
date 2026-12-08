using System;

namespace YunaLegend.Brinquedao.Core
{
    public sealed class PlaygroundWeavePuzzle
    {
        public int LastEndpoint { get; private set; } = -1;
        public int Turns { get; private set; }
        public float Unroll { get; private set; }
        public bool Open => Turns >= 4 && Unroll >= 0.999f;

        public PlaygroundWeavePuzzle(bool open = false)
        {
            Turns = open ? 4 : 0;
            Unroll = open ? 1f : 0f;
        }

        public void Tick(float x, bool onGround)
        {
            if (onGround && Turns < 4)
            {
                int endpoint = Math.Abs(x - PlaygroundCreativeCatalog.WeaveLeft) < 1f ? 0 :
                    Math.Abs(x - PlaygroundCreativeCatalog.WeaveRight) < 1f ? 1 : -1;
                if (endpoint >= 0 && endpoint != LastEndpoint)
                {
                    if (LastEndpoint >= 0) Turns++;
                    LastEndpoint = endpoint;
                }
            }
            float target = Turns / 4f;
            Unroll = Math.Min(target, Unroll + PlaygroundRun.StepSeconds / 0.75f);
        }
    }
}
