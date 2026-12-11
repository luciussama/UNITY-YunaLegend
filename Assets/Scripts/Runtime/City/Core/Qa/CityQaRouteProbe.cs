using System;

namespace YunaLegend.City.Core
{
    /// <summary>Bounded attempts at wrong routes, using the same inputs and collisions as the player.</summary>
    public sealed class CityQaRouteProbe
    {
        private readonly (int Waypoint, CityStoryStage Stage, float X, float Z, string Blocker)[] _cases =
        {
            (2, CityStoryStage.GoingToCasa1, -6.2f, 20f, "blk_route_03_crowd"),
            (18, CityStoryStage.GoingToCasa2, -12f, 22.8f, "blk_portal_casa2_approach"),
            (29, CityStoryStage.GoingToTheater, -17.4f, 38.4f, "plaza_enclosure"),
            (35, CityStoryStage.GoingToTheater, -20f, 44f, "plaza_enclosure"),
            (39, CityStoryStage.GoingToTheater, 9.2f, 34.4f, "plaza_enclosure"),
            (49, CityStoryStage.GoingToTheater, 5.2f, 51f, "plaza_enclosure")
        };

        private int _caseIndex;
        private bool _started;
        private bool _returning;
        private bool _sawActive;
        private float _startX;
        private float _startZ;
        private float _elapsed;
        private float _blockedSeconds;

        public int VerifiedCount { get; private set; }
        public string LastVerifiedId { get; private set; } = string.Empty;
        public string Failure { get; private set; } = string.Empty;

        public void Reset()
        {
            _caseIndex = 0;
            _started = false;
            _returning = false;
            _sawActive = false;
            _elapsed = 0f;
            _blockedSeconds = 0f;
            VerifiedCount = 0;
            LastVerifiedId = string.Empty;
            Failure = string.Empty;
        }

        public bool TryDecide(CityRun run, int waypoint, float dt, out CityInputFrame input)
        {
            input = default;
            if (!string.IsNullOrEmpty(Failure))
            {
                return true;
            }

            if (_caseIndex >= _cases.Length || run.Phase != CityPhase.Exploring)
            {
                return false;
            }

            var test = _cases[_caseIndex];
            if (!_started)
            {
                if (waypoint != test.Waypoint || run.StoryStage != test.Stage)
                {
                    return false;
                }

                // Begin each attempt with a fresh full pulse; recharge is an expected wait.
                if (run.EarmuffState != CityEarmuffState.Ready)
                {
                    return true;
                }

                _startX = run.PlayerX;
                _startZ = run.PlayerZ;
                _started = true;
                _elapsed = 0f;
                _blockedSeconds = 0f;
                input = new CityInputFrame(0f, 0f, true, false);
                return true;
            }

            _elapsed += dt;
            if (_elapsed > 10f)
            {
                Failure = "Route probe timeout: " + test.Blocker;
                return true;
            }

            if (!_returning)
            {
                _sawActive |= run.IsEarmuffActive;
                if (run.IsEarmuffActive && run.LastMovementBlockerId == test.Blocker)
                {
                    _blockedSeconds += dt;
                }

                if (_blockedSeconds >= 0.20f && _sawActive)
                {
                    LastVerifiedId = test.Blocker;
                    VerifiedCount++;
                    _returning = true;
                }
            }

            float targetX = _returning ? _startX : test.X;
            float targetZ = _returning ? _startZ : test.Z;
            float dx = targetX - run.PlayerX;
            float dz = targetZ - run.PlayerZ;
            float distance = (float)Math.Sqrt(dx * dx + dz * dz);
            if (distance < 0.35f)
            {
                if (!_returning)
                {
                    Failure = "Wrong route crossed: " + test.Blocker;
                    return true;
                }

                _caseIndex++;
                _started = false;
                _returning = false;
                _sawActive = false;
                return false;
            }

            input = new CityInputFrame(dx / distance, dz / distance, false, false);
            return true;
        }
    }
}
