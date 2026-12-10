namespace YunaLegend.City.Core
{
    /// <summary>
    /// Diegetic urban obstacle (vintage car, flower cart, bustling crowd, street crates) that physically
    /// blocks a street passage. Only blockers on the true route (ClearsWithEarmuffs == true) smoothly
    /// yield/slide aside when Yuna activates her "Fome de ouvido"; decoy paths remain blocked!
    /// </summary>
    public sealed class CityStreetBlocker
    {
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
            int minOpenProgress = 0)
        {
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
