using System;

namespace YunaLegend.City.Core
{
    /// <summary>Opt-in audit: deliberately use one pulse without moving, then verify the full recharge.</summary>
    public sealed class CityQaEarmuffProbe
    {
        private CityQaEarmuffProbePhase _phase;
        private float _startedAt;
        private int _passedBefore;

        public bool IsVerified => _phase == CityQaEarmuffProbePhase.Complete;
        public string Failure { get; private set; } = string.Empty;

        public void Reset()
        {
            _phase = CityQaEarmuffProbePhase.Idle;
            _startedAt = 0f;
            _passedBefore = 0;
            Failure = string.Empty;
        }

        public bool TryDecide(CityRun run, float dt, out CityInputFrame input)
        {
            input = default;
            if (IsVerified || run.Phase != CityPhase.Exploring)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(Failure))
            {
                return true;
            }

            float tolerance = dt * 2f + 0.001f;
            switch (_phase)
            {
                case CityQaEarmuffProbePhase.Idle:
                    _passedBefore = run.PassedBarrierCount;
                    _phase = CityQaEarmuffProbePhase.AwaitingActivation;
                    input = new CityInputFrame(0f, 0f, true, false);
                    break;

                case CityQaEarmuffProbePhase.AwaitingActivation:
                    if (!run.IsEarmuffActive)
                    {
                        Failure = "Timeout probe: activation was not accepted.";
                        break;
                    }

                    _startedAt = run.ElapsedSeconds;
                    _phase = CityQaEarmuffProbePhase.AwaitingExpiry;
                    break;

                case CityQaEarmuffProbePhase.AwaitingExpiry:
                    if (run.IsEarmuffActive)
                    {
                        break;
                    }

                    if (run.EarmuffState != CityEarmuffState.Recharging
                        || Math.Abs(run.ElapsedSeconds - _startedAt - run.ActiveDurationSeconds) > tolerance
                        || run.PassedBarrierCount != _passedBefore)
                    {
                        Failure = "Timeout probe: unused pulse must expire after the mode active window without passage progress.";
                        break;
                    }

                    _startedAt = run.ElapsedSeconds;
                    _phase = CityQaEarmuffProbePhase.AwaitingRecharge;
                    break;

                case CityQaEarmuffProbePhase.AwaitingRecharge:
                    if (run.EarmuffState == CityEarmuffState.Recharging)
                    {
                        break;
                    }

                    if (run.EarmuffState != CityEarmuffState.Ready
                        || Math.Abs(run.ElapsedSeconds - _startedAt - run.ExpiryRechargeSeconds) > tolerance)
                    {
                        Failure = "Timeout probe: recharge must last the mode expiry recharge duration.";
                        break;
                    }

                    _phase = CityQaEarmuffProbePhase.Complete;
                    return false;
            }

            return true;
        }
    }
}
