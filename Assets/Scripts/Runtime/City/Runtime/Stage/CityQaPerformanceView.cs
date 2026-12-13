using System;
using System.Diagnostics;
using UnityEngine;
using YunaLegend.City.Core;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.City.Runtime
{
    /// <summary>QA-only timings around domain simulation and presentation, without changing their clocks.</summary>
    public sealed class CityQaPerformanceView
    {
        private long _start;
        private long _simulationEnd;
        private double _simulationTicks;
        private double _viewTicks;
        private int _frames;
        private int _collections = GC.CollectionCount(0);
        private float _nextReport = 10f;

        public void BeginFrame()
        {
            if (WebQaRuntime.Current.Enabled)
            {
                _start = Stopwatch.GetTimestamp();
            }
        }

        public void SimulationFinished()
        {
            if (WebQaRuntime.Current.Enabled)
            {
                _simulationEnd = Stopwatch.GetTimestamp();
            }
        }

        public void EndFrame(CityRun run)
        {
            if (!WebQaRuntime.Current.Enabled)
            {
                return;
            }

            _simulationTicks += _simulationEnd - _start;
            _viewTicks += Stopwatch.GetTimestamp() - _simulationEnd;
            _frames++;
            if (Time.realtimeSinceStartup < _nextReport)
            {
                return;
            }

            double milliseconds = 1000.0 / Stopwatch.Frequency / _frames;
            int collections = GC.CollectionCount(0);
            UnityEngine.Debug.Log(FormattableString.Invariant(
                $"[QA_EVENT] city_cpu stage={run.StoryStage} frames={_frames} simulation_ms={_simulationTicks * milliseconds:F3} views_ms={_viewTicks * milliseconds:F3} managed_bytes={GC.GetTotalMemory(false)} gc_delta={collections - _collections}"));
            _collections = collections;
            _nextReport = Time.realtimeSinceStartup + 10f;
            _simulationTicks = 0;
            _viewTicks = 0;
            _frames = 0;
        }
    }
}
