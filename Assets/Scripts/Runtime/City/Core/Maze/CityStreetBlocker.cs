using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Diegetic urban obstacle (vintage car, flower cart, bustling crowd, street crates) that physically
    /// blocks a street passage. Only blockers on the true route (ClearsWithEarmuffs == true) smoothly
    /// yield/slide aside when Yuna activates her "Fome de ouvido"; decoy paths remain blocked!
    /// </summary>
    public sealed class CityStreetBlocker
    {
        public IReadOnlyList<CityCrowdVisitorSpec> WaitingPeople { get; }
        public float QueueSplitX { get; }
        public string Id { get; }
        public CityBlockerKind Kind { get; }
        public float CenterX { get; }
        public float CenterZ { get; }
        public float HalfWidth { get; }
        public float HalfDepth { get; }
        public float YawDegrees { get; }
        public bool ClearsWithEarmuffs { get; }
        public float SlideOffsetX { get; }
        public float SlideOffsetZ { get; }
        public CityDistrict District { get; }
        public CityStoryStage? EarmuffClearStage { get; }
        public CityStoryStage? VisibleFromStage { get; }
        public CityStoryStage? VisibleUntilStage { get; }
        public bool IsDynamic { get; }
        public CityStoryStage? EarmuffClearUntilStage { get; }
        public int MinOpenProgress { get; }
        public int TriggerMinProgress { get; }
        public float StagingOffsetX { get; }
        public float StagingOffsetZ { get; }

        // Patrulha contínua (piloto A, Sérgio 2026-12-22): o corpo inteiro
        // oscila em onda triangular entre -amplitude e +amplitude em cada
        // eixo, como função pura e determinística do tempo da simulação —
        // pedestres passeando e o carro atravessando, com colisão móvel de
        // verdade. PeriodSeconds <= 0 = estático (todo o conteúdo antigo).
        public float PatrolAmplitudeX { get; }
        public float PatrolAmplitudeZ { get; }
        public float PatrolPeriodSeconds { get; }
        public float PatrolPhaseSeconds { get; }
        public bool HasPatrol => PatrolPeriodSeconds > 0f
            && (PatrolAmplitudeX != 0f || PatrolAmplitudeZ != 0f);

        public CityStreetBlocker(
            string id,
            CityBlockerKind kind,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth,
            float yawDegrees,
            bool clearsWithEarmuffs,
            float slideOffsetX,
            float slideOffsetZ,
            CityDistrict district,
            CityStoryStage? earmuffClearStage = null,
            CityStoryStage? visibleFromStage = null,
            bool isDynamic = false,
            int triggerMinProgress = 0,
            float stagingOffsetX = 0f,
            float stagingOffsetZ = 0f,
            CityStoryStage? visibleUntilStage = null,
            CityStoryStage? earmuffClearUntilStage = null,
            int minOpenProgress = 0,
            IReadOnlyList<CityCrowdVisitorSpec> waitingPeople = null, float queueSplitX = 0f,
            float patrolAmplitudeX = 0f,
            float patrolAmplitudeZ = 0f,
            float patrolPeriodSeconds = 0f,
            float patrolPhaseSeconds = 0f)
        {
            QueueSplitX = queueSplitX;
            WaitingPeople = waitingPeople ?? (kind == CityBlockerKind.CrowdQueue
                ? CityOrganicCrowdLayout.CreateQueue(2f * Math.Max(halfWidth, halfDepth),
                    2f * Math.Min(halfWidth, halfDepth), CityCrowdVariation.StableSeed(id))
                : Array.Empty<CityCrowdVisitorSpec>());
            Id = id;
            EarmuffClearUntilStage = earmuffClearUntilStage;
            MinOpenProgress = minOpenProgress;
            Kind = kind;
            CenterX = centerX;
            CenterZ = centerZ;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            YawDegrees = yawDegrees;
            ClearsWithEarmuffs = clearsWithEarmuffs;
            SlideOffsetX = slideOffsetX;
            SlideOffsetZ = slideOffsetZ;
            District = district;
            EarmuffClearStage = earmuffClearStage;
            VisibleFromStage = visibleFromStage;
            VisibleUntilStage = visibleUntilStage;
            IsDynamic = isDynamic;
            TriggerMinProgress = triggerMinProgress;
            StagingOffsetX = stagingOffsetX;
            StagingOffsetZ = stagingOffsetZ;
            PatrolAmplitudeX = patrolAmplitudeX;
            PatrolAmplitudeZ = patrolAmplitudeZ;
            PatrolPeriodSeconds = patrolPeriodSeconds;
            PatrolPhaseSeconds = patrolPhaseSeconds;
        }

        public CityStreetBlocker WithQueueStaging(IReadOnlyList<CityCrowdVisitorSpec> people, float splitX)
        {
            return new CityStreetBlocker(Id, Kind, CenterX, CenterZ, HalfWidth, HalfDepth,
                YawDegrees, ClearsWithEarmuffs, SlideOffsetX, SlideOffsetZ, District,
                EarmuffClearStage, VisibleFromStage, IsDynamic, TriggerMinProgress,
                StagingOffsetX, StagingOffsetZ, VisibleUntilStage, EarmuffClearUntilStage,
                MinOpenProgress, people, splitX,
                PatrolAmplitudeX, PatrolAmplitudeZ, PatrolPeriodSeconds, PatrolPhaseSeconds);
        }

        public bool IsPresentInStage(CityStoryStage stage)
        {
            if (VisibleFromStage.HasValue && stage < VisibleFromStage.Value)
            {
                return false;
            }

            if (VisibleUntilStage.HasValue && stage > VisibleUntilStage.Value)
            {
                return false;
            }

            return true;
        }

        public bool CanOpenInStage(CityStoryStage stage)
        {
            return ClearsWithEarmuffs
                && (!EarmuffClearStage.HasValue || EarmuffClearStage.Value == stage)
                && (!EarmuffClearUntilStage.HasValue || stage <= EarmuffClearUntilStage.Value);
        }

        public bool IsOpenFor(CityStoryStage stage, bool isEarmuffActive)
        {
            return isEarmuffActive && CanOpenInStage(stage);
        }
    }
}
