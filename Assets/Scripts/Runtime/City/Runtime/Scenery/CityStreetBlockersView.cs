using System.Collections.Generic;
using UnityEngine;
using YunaLegend.City.Core;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders diegetic nocturnal city obstacles (vintage European compact cars, rustic flower market carts,
    /// bustling 15-bone skeletal crowd clusters, and street crates) blocking passages.
    /// When Yuna wears her "Fome de ouvido", ONLY true-route obstacles smoothly slide/walk aside to clear the path!
    /// </summary>
    public sealed class CityStreetBlockersView
    {
        private sealed class CrowdMemberEntry
        {
            public Transform Root;
            public CityAdultRigHelper.AdultRigInstance Rig;
            public Vector3 ClosedLocalPos;
            public float IdleLocalYawDegrees;
            public Vector3 PrevWorldPos;
            public bool HasPrevPos;
            public float CurrentWorldYaw;
            public float YawVelocity;
            public bool HasYaw;
            public float SmoothedTurnRate;
            public float SmoothedHeadingDelta;
            public float SmoothedStride;
            public float WalkPhase;
            public float PivotWalkOffset;
        }

        private sealed class BlockerEntry
        {
            public CityStreetBlocker Spec;
            public int Index;
            public Transform Root;
            public Vector3 StagedPos;
            public Vector3 ClosedPos;
            public Vector3 OpenPos;
            public Quaternion BaseRot;
            public float DriveSign;
            public CityCarLightsView Headlights;
            public List<CrowdMemberEntry> CrowdMembers;
            public CityTheaterQueueView TheaterQueue;
        }

        private readonly List<BlockerEntry> _entries = new List<BlockerEntry>();

        public int TheaterVisitorCount { get; private set; }
        private readonly Transform _enclosureRoot;
        private readonly CityTheaterQueueView _enclosure;

        public CityStreetBlockersView(Transform parent, CityMazeCatalog catalog)
        {
            var root = new GameObject("CityStreetBlockers").transform;
            root.SetParent(parent, false);

            Material carNavyMat = CityMeshAssets.CreateLitMaterial(new Color(0.16f, 0.28f, 0.40f, 1f), smoothness: 0.55f, metallic: 0.25f);
            Texture2D woodTex = Resources.Load<Texture2D>("Picnic/tile-wood");
            Material woodMat = CityMeshAssets.CreateLitMaterial(new Color(0.66f, 0.46f, 0.28f, 1f), woodTex, smoothness: 0.22f);
            Material ironMat = CityMeshAssets.CreateLitMaterial(new Color(0.12f, 0.14f, 0.18f, 1f), smoothness: 0.60f, metallic: 0.65f);

            CityAdultRigHelper.SharedAdultRigTemplate sharedAdultTemplate = CityAdultRigHelper.PrepareSharedTemplate();
            CityTheaterQueueView.SharedQueueAssets queueAssets = null;
            bool queueAssetsAttempted = false;

            for (int i = 0; i < catalog.StreetBlockers.Count; i++)
            {
                CityStreetBlocker spec = catalog.StreetBlockers[i];
                float baseY = catalog.GetGroundElevation(spec.CenterX, spec.CenterZ);
                var bRoot = new GameObject(spec.Id).transform;
                bRoot.SetParent(root, false);
                Vector3 closedPos = new Vector3(spec.CenterX, baseY, spec.CenterZ);
                Vector3 stagedPos = spec.IsDynamic
                    ? new Vector3(spec.CenterX + spec.StagingOffsetX, baseY, spec.CenterZ + spec.StagingOffsetZ)
                    : closedPos;
                bRoot.localPosition = stagedPos;

                // Always align blocker visuals ACROSS the road (along its wider collider axis!)
                // Local X = across-the-road span (and longitudinal wheel axis for cars/carts); Local Z = thickness.
                bool spanAlongX = spec.HalfWidth >= spec.HalfDepth;
                float span = (spanAlongX ? spec.HalfWidth : spec.HalfDepth) * 2f;
                float depth = (spanAlongX ? spec.HalfDepth : spec.HalfWidth) * 2f;
                Quaternion baseRot = Quaternion.Euler(0f, spanAlongX ? 0f : 90f, 0f);
                bRoot.localRotation = baseRot;

                Vector3 arriveDelta = closedPos - stagedPos;
                Vector3 forwardAxis = baseRot * Vector3.right;
                float driveSign = arriveDelta.sqrMagnitude > 1e-4f
                    ? (Vector3.Dot(arriveDelta, forwardAxis) >= 0f ? 1f : -1f)
                    : 1f;

                CityCarLightsView headlights = null;
                List<CrowdMemberEntry> crowdMembers = null;
                CityTheaterQueueView theaterQueue = null;

                switch (spec.Kind)
                {
                    case CityBlockerKind.CrowdQueue:
                        if (!queueAssetsAttempted)
                        {
                            queueAssetsAttempted = true;
                            queueAssets = CityTheaterQueueView.PrepareSharedAssets(root, sharedAdultTemplate);
                        }
                        float queueYaw = spanAlongX ? (spec.CenterX < 0f ? 90f : -90f) : 0f;
                        theaterQueue = new CityTheaterQueueView(bRoot, spec.WaitingPeople, queueAssets, queueYaw, catalog);
                        theaterQueue.InstallCordons(bRoot, spec);
                        TheaterVisitorCount += theaterQueue.VisitorCount;
                        break;

                    case CityBlockerKind.VintageCar:
                        BuildVintageCar(bRoot, spec, carNavyMat, out headlights);
                        break;

                    case CityBlockerKind.FlowerCart:
                        BuildFlowerCart(bRoot, spec, span, woodMat);
                        break;

                    case CityBlockerKind.CrowdCluster:
                        BuildCrowdCluster(bRoot, span, sharedAdultTemplate, out crowdMembers);
                        break;

                    case CityBlockerKind.FloristStall:
                        BuildFloristStall(bRoot, spec, span, depth, woodMat, ironMat, catalog);
                        break;

                    case CityBlockerKind.StreetCrates:
                    default:
                        BuildStreetCrates(bRoot, span, depth, woodMat, ironMat);
                        break;
                }

                Vector3 openPos = spec.ClearsWithEarmuffs
                    ? new Vector3(spec.CenterX + spec.SlideOffsetX, baseY, spec.CenterZ + spec.SlideOffsetZ)
                    : closedPos;

                _entries.Add(new BlockerEntry
                {
                    Spec = spec,
                    Index = i,
                    Root = bRoot,
                    StagedPos = stagedPos,
                    ClosedPos = closedPos,
                    OpenPos = openPos,
                    BaseRot = baseRot,
                    DriveSign = driveSign,
                    Headlights = headlights,
                    CrowdMembers = crowdMembers,
                    TheaterQueue = theaterQueue
                });
            }

            if (!queueAssetsAttempted)
            {
                queueAssetsAttempted = true;
                queueAssets = CityTheaterQueueView.PrepareSharedAssets(root, sharedAdultTemplate);
            }
            _enclosureRoot = new GameObject("OrganicPlazaEnclosure").transform;
            _enclosureRoot.SetParent(root, false);
            _enclosure = new CityTheaterQueueView(_enclosureRoot, catalog.PlazaEnclosure, queueAssets, catalog);
            CityCordonView.Build(_enclosureRoot, catalog.PlazaCordons, catalog);
            TheaterVisitorCount += _enclosure.VisitorCount;
            WebQaRuntime.LogEvent("city_crowd_ready",
                $"enclosure={_enclosure.VisitorCount} queue={TheaterVisitorCount - _enclosure.VisitorCount} valid_poses={QueuePoseCount(queueAssets)} cordons={catalog.PlazaCordons.Count}");
        }

        public static int QueuePoseCount(CityTheaterQueueView.SharedQueueAssets assets)
        {
            return assets?.IdlePoses?.Length ?? 0;
        }

        public void Sync(CityRun run)
        {
            float dt = Time.deltaTime > 0f ? Mathf.Min(Time.deltaTime, 0.05f) : 0.016f;
            Sync(run, dt);
        }

        public void Sync(CityRun run, float dt)
        {
            bool enclosureActive = run.StoryStage == CityStoryStage.GoingToTheater;
            if (_enclosureRoot.gameObject.activeSelf != enclosureActive)
            {
                _enclosureRoot.gameObject.SetActive(enclosureActive);
                WebQaRuntime.LogEvent("city_crowd_visibility", $"active={enclosureActive} enclosure={_enclosure.VisitorCount}");
            }
            if (_enclosureRoot.gameObject.activeSelf)
            {
                _enclosure.Sync(0f, run.ElapsedSeconds);
            }
            if (dt <= 0f)
            {
                dt = 0.016f;
            }

            float openT = Mathf.Clamp01(run.BarrierOpenFactor);
            float smoothOpen = CityBlockerGeometry.GetSmoothOpen(openT);
            float elapsed = run.ElapsedSeconds;

            for (int i = 0; i < _entries.Count; i++)
            {
                BlockerEntry e = _entries[i];
                openT = run.GetBlockerOpenFactor(e.Index);
                smoothOpen = CityBlockerGeometry.GetSmoothOpen(openT);
                bool present = e.Spec.IsPresentInStage(run.StoryStage);
                float arrivalRaw = e.Spec.IsDynamic ? run.GetBlockerArrivalFactor(e.Index) : 1f;
                bool visible = present && (!e.Spec.IsDynamic || arrivalRaw > 0.01f);

                if (e.Root.gameObject.activeSelf != visible)
                {
                    e.Root.gameObject.SetActive(visible);
                }

                if (!visible)
                {
                    if (e.CrowdMembers != null)
                    {
                        for (int m = 0; m < e.CrowdMembers.Count; m++)
                        {
                            e.CrowdMembers[m].HasPrevPos = false;
                            e.CrowdMembers[m].HasYaw = false;
                            e.CrowdMembers[m].SmoothedStride = 0f;
                        }
                    }
                    continue;
                }

                // Cubic ease-out arrival for dynamic cars, carts & pedestrian huddles
                float inv = 1f - Mathf.Clamp01(arrivalRaw);
                float arrivalEase = 1f - inv * inv * inv;
                CityBlockerGeometry.GetClosedCenter(e.Spec, arrivalRaw, elapsed, out float closedX, out float closedZ);
                Vector3 currentClosed = new Vector3(closedX, e.ClosedPos.y, closedZ);
                bool isArriving = e.Spec.IsDynamic && arrivalRaw < 0.99f;

                if (e.TheaterQueue != null)
                {
                    e.Root.localPosition = currentClosed;
                    e.Root.localRotation = e.BaseRot;
                    e.TheaterQueue.Sync(smoothOpen, elapsed);
                    continue;
                }

                if (e.Spec.Kind == CityBlockerKind.CrowdCluster && e.CrowdMembers != null)
                {
                    SyncCrowdCluster(e, run, currentClosed, smoothOpen, elapsed, dt);
                    continue;
                }

                CityBlockerGeometry.GetSingleBodyCenter(e.Spec, arrivalRaw, openT, elapsed, out float bodyX, out float bodyZ);
                Vector3 targetPos = new Vector3(bodyX, e.ClosedPos.y, bodyZ);

                // Subtle cobblestone wheel bounce for arriving carts
                if (e.Spec.Kind == CityBlockerKind.FlowerCart && isArriving)
                {
                    targetPos.y += Mathf.Abs(Mathf.Sin(arrivalRaw * 14f)) * 0.035f;
                }

                e.Root.localPosition = targetPos;

                // Dynamic car headlights flare while driving in + directional brake-dip pitch on stop
                if (e.Spec.Kind == CityBlockerKind.VintageCar)
                {
                    if (e.Headlights != null)
                    {
                        e.Headlights.SetIntensity(isArriving
                            ? Mathf.Lerp(15.5f, 10.5f, arrivalEase)
                            : Mathf.Lerp(10.5f, 6.2f, smoothOpen));
                    }

                    if (isArriving && arrivalRaw > 0.72f)
                    {
                        float brakePhase = (arrivalRaw - 0.72f) / 0.28f;
                        float dip = Mathf.Sin(brakePhase * Mathf.PI) * 2.4f;
                        e.Root.localRotation = e.BaseRot * Quaternion.Euler(0f, 0f, -dip * e.DriveSign);
                    }
                    else
                    {
                        e.Root.localRotation = e.BaseRot;
                    }

                    // Carro em patrulha (piloto A): a frente acompanha a
                    // direção da viagem no eixo dominante da patrulha.
                    if (e.Spec.HasPatrol)
                    {
                        CityBlockerGeometry.GetPatrolOffset(e.Spec, elapsed, out float patrolNowX, out float patrolNowZ);
                        CityBlockerGeometry.GetPatrolOffset(e.Spec, elapsed + 0.15f, out float patrolNextX, out float patrolNextZ);
                        float delta = Mathf.Abs(e.Spec.PatrolAmplitudeX) >= Mathf.Abs(e.Spec.PatrolAmplitudeZ)
                            ? patrolNextX - patrolNowX
                            : patrolNextZ - patrolNowZ;
                        if (delta < -0.0001f)
                        {
                            e.Root.localRotation = e.BaseRot * Quaternion.Euler(0f, 180f, 0f);
                        }
                        else if (delta > 0.0001f)
                        {
                            e.Root.localRotation = e.BaseRot;
                        }
                    }
                }
            }
        }

        private static void SyncCrowdCluster(
            BlockerEntry e,
            CityRun run,
            Vector3 currentClosed,
            float smoothOpen,
            float elapsed,
            float dt)
        {
            e.Root.localPosition = currentClosed;
            e.Root.localRotation = e.BaseRot;

            bool canPart = e.Spec.CanOpenInStage(run.StoryStage);
            float partAmount = canPart ? smoothOpen * 1.10f : 0f;
            float baseYaw = e.BaseRot.eulerAngles.y;

            for (int idx = 0; idx < e.CrowdMembers.Count; idx++)
            {
                CrowdMemberEntry m = e.CrowdMembers[idx];
                Vector3 baseLocal = m.ClosedLocalPos;
                float side = baseLocal.x >= 0f ? 1f : -1f;

                Vector3 desiredLocal = new Vector3(baseLocal.x + side * partAmount, 0f, baseLocal.z);
                Vector3 worldNoY = e.Root.TransformPoint(desiredLocal);
                float groundY = run.Catalog.GetGroundElevation(worldNoY.x, worldNoY.z);
                Vector3 newWorldPos = new Vector3(worldNoY.x, groundY, worldNoY.z);
                m.Root.position = newWorldPos;

                float vx = 0f;
                float vz = 0f;
                float planarSpeed = 0f;
                if (!m.HasPrevPos)
                {
                    m.PrevWorldPos = newWorldPos;
                    m.HasPrevPos = true;
                }
                else
                {
                    vx = (newWorldPos.x - m.PrevWorldPos.x) / dt;
                    vz = (newWorldPos.z - m.PrevWorldPos.z) / dt;
                    planarSpeed = Mathf.Sqrt(vx * vx + vz * vz);
                    m.PrevWorldPos = newWorldPos;
                }

                float targetWorldYaw = planarSpeed > 0.18f
                    ? Mathf.Atan2(vx, vz) * Mathf.Rad2Deg
                    : baseYaw + m.IdleLocalYawDegrees;

                float turnHeadingDelta = 0f;
                if (!m.HasYaw)
                {
                    m.CurrentWorldYaw = targetWorldYaw;
                    m.YawVelocity = 0f;
                    m.HasYaw = true;
                }
                else
                {
                    float prevYaw = m.CurrentWorldYaw;
                    m.CurrentWorldYaw = Mathf.SmoothDampAngle(
                        m.CurrentWorldYaw,
                        targetWorldYaw,
                        ref m.YawVelocity,
                        0.16f,
                        420f,
                        dt);
                    float rawTurnRate = Mathf.DeltaAngle(prevYaw, m.CurrentWorldYaw) / dt;
                    m.SmoothedTurnRate = Mathf.Lerp(m.SmoothedTurnRate, rawTurnRate, Mathf.Clamp01(dt * 12f));
                    float rawDelta = Mathf.DeltaAngle(m.CurrentWorldYaw, targetWorldYaw);
                    m.SmoothedHeadingDelta = Mathf.Lerp(m.SmoothedHeadingDelta, rawDelta, Mathf.Clamp01(dt * 16f));
                    turnHeadingDelta = m.SmoothedHeadingDelta;
                }

                m.Root.rotation = Quaternion.Euler(0f, m.CurrentWorldYaw, 0f);

                float rawStride = Mathf.Clamp01(planarSpeed / 1.8f);
                if (e.Spec.HasPatrol && planarSpeed > 0.18f)
                {
                    // Patrulha (piloto A): quem está andando anda de
                    // verdade — amplitude de caminhada como a dos
                    // pedestres ambientes da fase, senão a pessoa desliza
                    // com as pernas quase paradas (feedback do Sérgio no
                    // jardim20). A cadência (WalkPhase) continua casada
                    // com a velocidade real no chão: sem pé patinando.
                    rawStride = Mathf.Max(rawStride, 0.85f);
                }

                m.SmoothedStride = Mathf.MoveTowards(
                    m.SmoothedStride,
                    rawStride,
                    dt * (rawStride > m.SmoothedStride ? 8.0f : 6.0f));

                m.WalkPhase += planarSpeed * dt * 2.5f;
                if (rawStride < 0.25f && Mathf.Abs(m.SmoothedTurnRate) > 15f)
                {
                    m.PivotWalkOffset += dt * Mathf.Abs(m.SmoothedTurnRate) * 0.045f;
                }

                float effectiveWalkCycle = m.WalkPhase + m.PivotWalkOffset;
                if (!m.Rig.NeedsPoseUpdate)
                {
                    continue;
                }

                CityYunaSkeletonPose pose = CityYunaSkeletonSolver.Evaluate(
                    effectiveWalkCycle,
                    m.SmoothedStride,
                    elapsed + e.Index * 1.13f + idx * 0.77f,
                    isOverwhelmed: false,
                    m.SmoothedTurnRate,
                    turnHeadingDelta);

                // Subtle conversational head sway when standing in the huddle
                float idleFactor = 1f - m.SmoothedStride;
                float talkHeadYaw = Mathf.Sin(elapsed * (1.8f + idx * 0.37f) + idx * 2.1f) * 9.5f * idleFactor;
                float talkHeadPitch = Mathf.Sin(elapsed * (3.1f + idx * 0.53f) + idx * 1.4f) * 4.5f * idleFactor;

                CityAdultRigHelper.ApplySkeletonPose(
                    m.Rig.Bones,
                    m.Rig.HipsBaseLocalPos,
                    pose,
                    effectiveWalkCycle,
                    m.SmoothedStride,
                    talkHeadYaw,
                    talkHeadPitch);
            }
        }

        private static void BuildVintageCar(
            Transform parent,
            CityStreetBlocker spec,
            Material bodyMat,
            out CityCarLightsView headlights)
        {
            headlights = null;
            float modelScale = CityBlockerGeometry.GetUniformModelScale(spec);
            float relativeScale = modelScale / 1.42f;

            // Preserve the original model proportions; its bumpers span the same footprint as Core.
            GameObject model = CityMeshAssets.TryInstantiatePropModel(
                "prop_vintage_car",
                parent,
                scale: modelScale,
                tint: new Color(0.90f, 0.92f, 0.98f, 1f),
                smoothness: 0.36f,
                yawOffsetDegrees: 90f);

            if (model != null)
            {
                headlights = new CityCarLightsView(parent, modelScale);
                return;
            }

            CityMeshAssets.CreateMeshPart("Chassis", parent, CityMeshAssets.Cube, bodyMat,
                new Vector3(0f, 0.56f, 0f) * relativeScale,
                new Vector3(2.65f, 0.58f, 1.35f) * relativeScale);
        }

        private static void BuildFlowerCart(
            Transform parent,
            CityStreetBlocker spec,
            float span,
            Material woodMat)
        {
            float modelScale = CityBlockerGeometry.GetUniformModelScale(spec);
            float relativeScale = modelScale / 1.56f;

            // Match the same uniform source-model scale used to derive its collision footprint.
            GameObject model = CityMeshAssets.TryInstantiatePropModel(
                "prop_flower_cart",
                parent,
                scale: modelScale,
                tint: new Color(0.92f, 0.92f, 0.98f, 1f),
                smoothness: 0.20f,
                yawOffsetDegrees: 0f);

            if (model == null)
            {
                CityMeshAssets.CreateMeshPart("CartBed", parent, CityMeshAssets.Cube, woodMat,
                    new Vector3(0f, 0.68f, 0f) * relativeScale,
                    new Vector3(2.8f, 0.44f, 1.32f) * relativeScale);
            }
        }

        private static void BuildCrowdCluster(
            Transform parent,
            float span,
            CityAdultRigHelper.SharedAdultRigTemplate sharedAdultTemplate,
            out List<CrowdMemberEntry> members)
        {
            members = new List<CrowdMemberEntry>();

            // Pack European pedestrians in a face-to-face conversational huddle across the passage
            int count = Mathf.Clamp(Mathf.RoundToInt(span / 0.86f), 3, 5);
            float halfUsable = Mathf.Max(0.45f, span * 0.5f - 0.38f);
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) : 0.5f;
                float px = Mathf.Lerp(-halfUsable, halfUsable, t);
                float pz = ((i % 2) == 0 ? 0.16f : -0.16f);
                // Face inward toward the center of the conversation circle
                float idleLocalYaw = px < -0.1f ? 85f : (px > 0.1f ? -85f : (pz >= 0f ? 180f : 0f));

                var person = new GameObject("CrowdPerson_" + i).transform;
                person.SetParent(parent, false);
                Vector3 localPos = new Vector3(px, 0f, pz);
                person.localPosition = localPos;

                CityAdultRigHelper.AdultRigInstance rig = CityAdultRigHelper.BuildAdultRig(
                    person,
                    sharedAdultTemplate,
                    rigScale: 1.08f);

                members.Add(new CrowdMemberEntry
                {
                    Root = person,
                    Rig = rig,
                    ClosedLocalPos = localPos,
                    IdleLocalYawDegrees = idleLocalYaw,
                    WalkPhase = i * 1.35f
                });
            }
        }

        private static void BuildStreetCrates(Transform parent, float span, float depth, Material woodMat, Material ironMat)
        {
            // Full street-width wooden barricade: continuous row of crates, stacked top crates, barrels, and a timber barrier beam
            int crateCount = Mathf.Clamp(Mathf.CeilToInt(span / 0.78f), 3, 64);
            float halfUsable = Mathf.Max(0.42f, span * 0.5f - 0.40f);
            float beamLen = Mathf.Max(1.6f, span - 0.12f);

            // Rustic wooden road-closed barrier beam tying the crates together across the full street width
            CityMeshAssets.CreateMeshPart(
                "BarrierBeam",
                parent,
                CityMeshAssets.Cube,
                woodMat,
                new Vector3(0f, 0.96f, 0f),
                new Vector3(beamLen, 0.14f, 0.14f));
            CityMeshAssets.CreateMeshPart(
                "BarrierPostL",
                parent,
                CityMeshAssets.Cube,
                ironMat,
                new Vector3(-halfUsable, 0.54f, 0f),
                new Vector3(0.12f, 1.08f, 0.12f));
            CityMeshAssets.CreateMeshPart(
                "BarrierPostR",
                parent,
                CityMeshAssets.Cube,
                ironMat,
                new Vector3(halfUsable, 0.54f, 0f),
                new Vector3(0.12f, 1.08f, 0.12f));

            for (int i = 0; i < crateCount; i++)
            {
                float t = crateCount > 1 ? (float)i / (crateCount - 1) : 0.5f;
                float px = Mathf.Lerp(-halfUsable, halfUsable, t);
                float pz = (i % 2 == 0) ? 0.10f : -0.10f;
                float yaw = (i % 2 == 0) ? 6f : -8f;

                if (i == 0 || i == crateCount - 1)
                {
                    // Sturdy banded wooden barrel anchoring each curb edge
                    CityMeshAssets.CreateMeshPart("Barrel_" + i, parent, CityMeshAssets.Cylinder, woodMat, new Vector3(px, 0.46f, pz), new Vector3(0.70f, 0.46f, 0.70f));
                    CityMeshAssets.CreateMeshPart("Hoop_" + i, parent, CityMeshAssets.Cylinder, ironMat, new Vector3(px, 0.46f, pz), new Vector3(0.73f, 0.08f, 0.73f));
                }
                else
                {
                    CityMeshAssets.CreateMeshPart("Crate_" + i, parent, CityMeshAssets.Cube, woodMat, new Vector3(px, 0.44f, pz), new Vector3(0.84f, 0.88f, Mathf.Min(0.84f, depth * 0.65f)), Quaternion.Euler(0f, yaw, 0f));
                    if (i % 2 == 1)
                    {
                        CityMeshAssets.CreateMeshPart("CrateTop_" + i, parent, CityMeshAssets.Cube, woodMat, new Vector3(px, 1.16f, pz * 0.5f), new Vector3(0.68f, 0.58f, 0.68f), Quaternion.Euler(0f, -yaw * 1.4f, 0f));
                    }
                }
            }
        }

        // Banca da florista (Sérgio, 2026-12-22): plataforma + estoque +
        // dossel fixos onde antes havia a barricada solta, e a vaga do
        // carrinho vizinho marcada por vigas calculadas da área varrida
        // dele (CityFloristStallLayout) — carrinho e banca nunca se
        // invadem, em nenhum estado do carrinho.
        private static void BuildFloristStall(
            Transform parent,
            CityStreetBlocker spec,
            float span,
            float depth,
            Material woodMat,
            Material ironMat,
            CityMazeCatalog catalog)
        {
            Material foliageMat = CityMeshAssets.LoadCityPbrMaterial(
                "foliage",
                new Color(0.86f, 0.92f, 0.86f, 1f),
                new Vector2(2.0f, 2.0f),
                smoothness: 0.16f,
                bumpScale: 1.35f);
            Material creamMat = CityMeshAssets.CreateLitMaterial(new Color(0.92f, 0.85f, 0.70f, 1f), smoothness: 0.35f);
            Material terraMat = CityMeshAssets.CreateLitMaterial(new Color(0.72f, 0.32f, 0.22f, 1f), smoothness: 0.35f);

            // Plataforma de madeira da banca
            CityMeshAssets.CreateMeshPart("StallDeck", parent, CityMeshAssets.Cube, woodMat,
                new Vector3(0f, 0.06f, 0f), new Vector3(span, 0.12f, depth));

            // Estoque dela: caixas empilhadas e barris na metade dos fundos
            CityMeshAssets.CreateMeshPart("StockCrateA", parent, CityMeshAssets.Cube, woodMat,
                new Vector3(-0.62f, 0.43f, -0.40f), new Vector3(0.62f, 0.62f, 0.62f));
            CityMeshAssets.CreateMeshPart("StockCrateB", parent, CityMeshAssets.Cube, woodMat,
                new Vector3(-0.62f, 0.99f, -0.40f), new Vector3(0.50f, 0.50f, 0.50f), Quaternion.Euler(0f, 12f, 0f));
            CityMeshAssets.CreateMeshPart("StockCrateC", parent, CityMeshAssets.Cube, woodMat,
                new Vector3(0.02f, 0.43f, -0.44f), new Vector3(0.62f, 0.62f, 0.62f), Quaternion.Euler(0f, -8f, 0f));
            CityMeshAssets.CreateMeshPart("StockBarrelA", parent, CityMeshAssets.Cylinder, woodMat,
                new Vector3(0.66f, 0.52f, -0.38f), new Vector3(0.58f, 0.40f, 0.58f));
            CityMeshAssets.CreateMeshPart("StockBarrelHoopA", parent, CityMeshAssets.Cylinder, ironMat,
                new Vector3(0.66f, 0.34f, -0.38f), new Vector3(0.60f, 0.05f, 0.60f));
            CityMeshAssets.CreateMeshPart("StockBarrelB", parent, CityMeshAssets.Cylinder, woodMat,
                new Vector3(0.66f, 0.52f, 0.30f), new Vector3(0.58f, 0.40f, 0.58f));
            CityMeshAssets.CreateMeshPart("StockBarrelHoopB", parent, CityMeshAssets.Cylinder, ironMat,
                new Vector3(0.66f, 0.74f, 0.30f), new Vector3(0.60f, 0.05f, 0.60f));

            // Planta sobre o estoque e arbusto em cacho no canto da plataforma
            CityMeshAssets.CreateBushCluster(parent, "StockPlant",
                new Vector3(0.02f, 0.86f, -0.44f), new Vector3(0.34f, 0.26f, 0.34f), foliageMat, 77);
            CityMeshAssets.CreateBushCluster(parent, "StallBush",
                new Vector3(-0.78f, 0.32f, 0.52f), new Vector3(0.50f, 0.40f, 0.50f), foliageMat, 78);

            // Dossel: 4 postes + ripas bicolores (o "listrado" do toldo, sem textura nova)
            float[] postX = { -0.95f, 0.95f };
            float[] postZ = { -0.72f, 0.72f };
            foreach (float px in postX)
            {
                foreach (float pz in postZ)
                {
                    CityMeshAssets.CreateMeshPart("CanopyPost", parent, CityMeshAssets.Cylinder, woodMat,
                        new Vector3(px, 1.27f, pz), new Vector3(0.07f, 1.15f, 0.07f));
                }
            }

            CityMeshAssets.CreateMeshPart("CanopyBeamF", parent, CityMeshAssets.Cube, woodMat,
                new Vector3(0f, 2.40f, 0.86f), new Vector3(span + 0.36f, 0.09f, 0.09f));
            CityMeshAssets.CreateMeshPart("CanopyBeamB", parent, CityMeshAssets.Cube, woodMat,
                new Vector3(0f, 2.40f, -0.86f), new Vector3(span + 0.36f, 0.09f, 0.09f));
            for (int i = 0; i < 6; i++)
            {
                CityMeshAssets.CreateMeshPart("CanopySlat" + i, parent, CityMeshAssets.Cube,
                    i % 2 == 0 ? creamMat : terraMat,
                    new Vector3(0f, 2.48f, -0.85f + 0.17f + i * 0.34f),
                    new Vector3(span + 0.36f, 0.05f, 0.335f));
            }

            // Vigas da vaga do carrinho (mundo -> local desta raiz, que
            // para esta banca tem yaw 0: HalfWidth > HalfDepth).
            CityStreetBlocker cart = null;
            foreach (CityStreetBlocker b in catalog.StreetBlockers)
            {
                if (b.Id == CityFloristStallLayout.BerthCartId)
                {
                    cart = b;
                    break;
                }
            }

            if (cart != null)
            {
                CityFloristStallLayout.GetBerthBeams(cart,
                    out float westX, out float eastX, out float beamZ, out float beamLen);
                float localZ = beamZ - spec.CenterZ;
                CityMeshAssets.CreateMeshPart("BerthBeamW", parent, CityMeshAssets.Cube, woodMat,
                    new Vector3(westX - spec.CenterX, 0.045f, localZ),
                    new Vector3(CityFloristStallLayout.BeamHalfWidth * 2f, 0.09f, beamLen));
                CityMeshAssets.CreateMeshPart("BerthBeamE", parent, CityMeshAssets.Cube, woodMat,
                    new Vector3(eastX - spec.CenterX, 0.045f, localZ),
                    new Vector3(CityFloristStallLayout.BeamHalfWidth * 2f, 0.09f, beamLen));
            }
        }
    }
}
