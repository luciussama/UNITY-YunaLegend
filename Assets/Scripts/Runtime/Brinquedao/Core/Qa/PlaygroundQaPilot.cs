using System;

namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundQaPilot
    {
        public static float Steer(PlaygroundRun run)
        {
            if (run.Lost || run.Section == PlaygroundSection.Finished) return 0f;
            if (run.Section == PlaygroundSection.Creative) return PlaygroundCreativeQaPilot.Steer(run);
            // Brake before the timed bridges instead of assuming a scripted speed reset.
            if (run.Section == PlaygroundSection.FastTube &&
                run.X >= PlaygroundCourse.BreakawayStart - 18f && run.Speed > 24f) return 0f;
            return 1f;
        }

        public static bool Jump(PlaygroundRun run)
        {
            if (!run.Grounded) return false;
            if (run.Section == PlaygroundSection.Creative) return PlaygroundCreativeQaPilot.Jump(run);
            switch (run.Section)
            {
                case PlaygroundSection.Bridges:
                    return Array.Exists(PlaygroundCourse.Cannons, x => x - run.X >= 4.6f && x - run.X <= 4.9f);
                case PlaygroundSection.Sprint:
                    return Array.Exists(PlaygroundCourse.Triangles, x => x - run.X >= 4.4f && x - run.X <= 4.8f);
                case PlaygroundSection.Breakaway:
                    for (int i = 0; i < PlaygroundCourse.BreakawayBridges.Length; i++)
                    {
                        float distance = PlaygroundCourse.BreakawayBallX(i) - run.X;
                        float lead = Math.Max(PlaygroundCourse.BreakawayJumpLead,
                            Math.Min(13f, Math.Abs(run.Speed) * 0.32f));
                        if (distance >= 4.5f && distance < lead + 0.6f) return true;
                    }
                    return false;
                default:
                    return false;
            }
        }
    }

}
