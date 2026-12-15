using System;

namespace YunaLegend.Picnic.Core
{
    /// <summary>
    /// Opt-in deterministic QA pilot in pure Core (per AGENTS.md §9).
    /// Only invoked when WebQaRuntime.Current.AutoPlay is enabled via ?qa=1&qa_autoplay=1.
    /// </summary>
    public static class PicnicQaPilot
    {
        public static void Advance(PicnicSimulation sim, float elapsed, ref float accumulatedTime,
            Func<PicnicSimulation, PicnicInput, PicnicInput> inputFilter = null)
        {
            accumulatedTime += elapsed;
            while (accumulatedTime >= PicnicLevelData.FixedStep)
            {
                PicnicInput input = Read(sim);
                sim.Step(PicnicLevelData.FixedStep, inputFilter != null ? inputFilter(sim, input) : input);
                accumulatedTime -= PicnicLevelData.FixedStep;
            }
        }

        public static PicnicInput Read(PicnicSimulation sim)
        {
            if (sim == null) return default;
            if (sim.IsReadingStory)
            {
                // Keep every card on screen long enough for rendered QA evidence.
                return new PicnicInput(0f, false, advance: sim.CardAge >= 1.5f, skip: false);
            }
            if (sim.Stage != PicnicStage.Running)
            {
                return default;
            }

            var platforms = sim.Level.QueryPlatforms(sim.Time, sim.Clouds, sim.Difficulty, sim.PlayerX, 600f);
            PicnicPlatformSpec current = null;
            for (int i = 0; i < platforms.Count; i++)
            {
                if (platforms[i].Id == sim.SupportId) { current = platforms[i]; break; }
            }

            bool jump = false;
            if (sim.OnGround && current != null)
            {
                if (current.Rotating && TryReadWheelExit(sim, current, out var exitInput))
                {
                    return exitInput;
                }

                float distToEdge = (current.X + current.Width) - sim.PlayerX;
                if (distToEdge < 55f)
                {
                    // Check if next ground seamlessly continues at same or lower Y
                    bool seamless = false;
                    for (int i = 0; i < platforms.Count; i++)
                    {
                        var p = platforms[i];
                        if (p.Id != current.Id && p.Ground && Math.Abs(p.X - (current.X + current.Width)) < 4f && p.Y >= current.Y - 10f)
                        {
                            seamless = true;
                            break;
                        }
                    }
                    if (!seamless)
                    {
                        if (current.Id == PicnicLevelData.FinalRiverFirstStoneId && !CanCrossFinalRiver(sim))
                        {
                            return default;
                        }
                        jump = true;
                    }
                }

                // Jump over nearby enemies or emerging worms ahead
                if (!jump)
                {
                    foreach (var e in sim.Enemies)
                    {
                        if (e.Alive && e.X > sim.PlayerX && e.X - sim.PlayerX < 130f && Math.Abs(e.Y - sim.PlayerY) < 90f)
                        {
                            jump = true;
                            break;
                        }
                    }
                }
                if (!jump)
                {
                    foreach (var w in sim.Encounters.Worms)
                    {
                        if (w.Exposure > 0.1f && w.X > sim.PlayerX && w.X - sim.PlayerX < 120f)
                        {
                            jump = true;
                            break;
                        }
                    }
                }
            }
            else if (!sim.OnGround && sim.PlayerVy < 0f)
            {
                // Hold jump during ascent
                jump = true;
            }

            return new PicnicInput(1f, jump);
        }

        private static bool TryReadWheelExit(PicnicSimulation sim, PicnicPlatformSpec wheel, out PicnicInput input)
        {
            string cloudId;
            switch (wheel.WheelId)
            {
                case "roda": cloudId = "nuvem-inicial-0"; break;
                case "aerea-3": cloudId = "aereo-nuvem-0"; break;
                default: input = default; return false;
            }

            var cloud = sim.Level.PlatformById[cloudId];
            const float approach = 18f;
            if (sim.PlayerX < wheel.X + wheel.Width - approach)
            {
                input = new PicnicInput(1f, false);
                return true;
            }

            float rise = wheel.Y - cloud.Y;
            float gravity = PicnicLevelData.Gravity;
            float launchSpeed = PicnicLevelData.JumpSpeed;
            float discriminant = launchSpeed * launchSpeed - 2f * gravity * rise;
            // Take off only when the descending arc reaches the cloud with room to spare.
            float speed = PicnicLevelData.TerrainSpeed(wheel.Terrain);
            bool reachable = discriminant > 0f &&
                sim.PlayerX + speed * (launchSpeed + (float)Math.Sqrt(discriminant)) / gravity >= cloud.X + 18f;
            bool solid = PicnicLevelData.GetCloudStatus(cloud.Id, sim.Clouds, sim.Difficulty, sim.Time).Solid;
            input = reachable && solid && rise < 115f ? new PicnicInput(1f, true) : default;
            return true;
        }

        private static bool CanCrossFinalRiver(PicnicSimulation sim)
        {
            foreach (var enemy in sim.Enemies)
            {
                if (enemy.Spec.Id == PicnicLevelData.FinalRiverAntId && enemy.Alive)
                {
                    float cycle = 2f * enemy.RouteLegDuration(sim.Difficulty);
                    float progress = ((enemy.HopAge + enemy.Spec.Phase) % cycle) / cycle;
                    // Leave during the outward hop so the ant clears the landing and next takeoff.
                    return progress >= 0.25f && progress <= 0.32f;
                }
            }

            return true;
        }
    }
}
