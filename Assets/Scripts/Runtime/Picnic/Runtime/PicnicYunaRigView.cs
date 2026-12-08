using System;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.Picnic.Core;

namespace YunaLegend.Picnic.Runtime
{
    /// <summary>
    /// 16-joint articulated 2D skeletal puppet view for Yuna in the Garden (Picnic) stage.
    /// Combines Unity's anatomical bone hierarchy with lightweight 2D mesh deformation (LBS)
    /// for bending knees, ankles, elbows, flexible chest/skirt sway, and 2-bone S-wave pigtails.
    /// </summary>
    public sealed class PicnicYunaRigView : MonoBehaviour
    {
        private const string ResourceRoot = "Picnic/YunaRig2D/";
        private const float BaseHipsY = 0.44f;

        private Transform rigRoot;
        private Transform hipsBone;
        private Transform torsoBone;
        private Transform chestBone;
        private Transform headBone;
        private Transform pigtailBackBone;
        private Transform pigtailFarBone;
        private Transform armFrontBone;
        private Transform armBackBone;
        private Transform legFrontBone;
        private Transform legBackBone;
        private Transform skirtClimbFarBone;

        private SpriteRenderer headRenderer;
        private Material headShadowMat;
        private Mesh headShadowMesh;
        private Sprite headHappySprite;
        private Sprite headStrainSprite;
        private Sprite headScaredSprite;
        private Sprite headPanicSprite;
        private Texture2D baseTorsoTex;
        private Texture2D climbTorsoFrontTex;
        private Texture2D baseArmBackTex;
        private Texture2D climbArmBackGripTex;

        private DeformablePartMesh legFrontMesh;
        private DeformablePartMesh legBackMesh;
        private DeformablePartMesh armFrontMesh;
        private DeformablePartMesh armBackMesh;
        private DeformablePartMesh torsoMesh;
        private DeformablePartMesh skirtClimbFarMesh;
        private DeformablePartMesh pigtailBackMesh;
        private DeformablePartMesh pigtailFarMesh;
        private DeformablePartMesh[] allMeshes;

        private bool isBuilt;
        private bool hasSmoothedPose;
        private PicnicYunaRigPose smoothedPose;
        private bool wasOnGround = true;
        private float jumpAnticipationTimer;
        private float landingTimer;
        private float climbBackLimbsWorldZ;
        private float climbFrontLimbsWorldZ;
        private float climbTorsoWorldZ;
        private bool isClimbDepthSplitActive;
        private Vector3 basePigtailFarLocalPos;

        private const float JumpAnticipationDuration = 0.110f;
        private const float LandingCrouchDuration = 0.145f;
        private const float LandingRecoveryDuration = 0.125f;

        public Vector3 FrontHandPosition => armFrontBone.TransformPoint(armFrontMesh.LowerCenter);
        public Vector3 BackHandPosition => armBackBone.TransformPoint(armBackMesh.LowerCenter);

        public bool IsBuilt => isBuilt;

        // Opaque sole samples of the canonical painted leg textures, rather than transparent mesh corners.
        public Vector3 FrontFootContactPosition => legFrontBone.TransformPoint(legFrontMesh.PointAtUv(0.64041096f, 0.01869159f));
        public Vector3 BackFootContactPosition => legBackBone.TransformPoint(legBackMesh.PointAtUv(0.64436620f, 0.01577287f));

        /// <summary>
        /// Splits far-side limbs (back arm, back leg, far pigtail) and near-side limbs (front arm, front leg, torso)
        /// across world Z so an opaque 3D stalk or vine can pass physically between Yuna's arms and legs.
        /// </summary>
        public void SetClimbDepthSplit(float backLimbsWorldZOffset, float frontLimbsWorldZOffset, float torsoWorldZOffset = 0f)
        {
            climbBackLimbsWorldZ = backLimbsWorldZOffset;
            climbFrontLimbsWorldZ = frontLimbsWorldZOffset;
            climbTorsoWorldZ = torsoWorldZOffset;
            isClimbDepthSplitActive = Mathf.Abs(backLimbsWorldZOffset) > 0.0001f
                || Mathf.Abs(frontLimbsWorldZOffset) > 0.0001f
                || Mathf.Abs(torsoWorldZOffset) > 0.0001f;
            if (isBuilt)
            {
                ApplyClimbDepthSplit();
            }
        }

        public void ClearClimbDepthSplit()
        {
            SetClimbDepthSplit(0f, 0f, 0f);
        }

        /// <summary>
        /// Resolve IK local de 2 ossos (ombro -> cotovelo -> punho) para ambos os bracos durante a escalada
        /// mantendo a bacia fixa no encaixe aprovado e garantindo contato real de cada mao na haste.
        /// </summary>
        public void SolveClimbArmsLocalIk(Vector3 frontTargetWorld, Vector3 backTargetWorld, int facing)
        {
            if (!isBuilt || chestBone == null || armFrontBone == null || armBackBone == null)
            {
                return;
            }

            // Comprimentos naturais dos segmentos de yuna_arm_front/back (height=0.30, pivotY=0.84, elbowV=0.48)
            const float upperLen = 0.118f;
            const float lowerLen = 0.128f;

            SolveTwoBoneArm(armFrontBone, armFrontMesh, frontTargetWorld, upperLen, lowerLen, bendCcw: true, maxElbowDeg: 112f);
            SolveTwoBoneArm(armBackBone, armBackMesh, backTargetWorld, upperLen, lowerLen, bendCcw: true, maxElbowDeg: 95f);
        }

        private void SolveTwoBoneArm(
            Transform armBone,
            DeformablePartMesh armMesh,
            Vector3 targetWorld,
            float l1,
            float l2,
            bool bendCcw,
            float maxElbowDeg)
        {
            if (armBone == null || armMesh == null || chestBone == null)
            {
                return;
            }

            Vector3 shoulderLocal = armBone.localPosition;
            Vector3 targetLocal = chestBone.InverseTransformPoint(targetWorld);
            float dx = targetLocal.x - shoulderLocal.x;
            float dy = targetLocal.y - shoulderLocal.y;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            float minReach = Mathf.Abs(l1 - l2) + 0.015f;
            float maxReach = (l1 + l2) - 0.004f;
            float d = Mathf.Clamp(dist, minReach, maxReach);

            // Direcao de repouso do braco e (0, -1): angulo 0 aponta para baixo, +90 aponta para +X, +180 para +Y.
            float targetAngleRad = Mathf.Atan2(dx, -dy);
            float cosShoulder = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float cosElbow = Mathf.Clamp((l1 * l1 + l2 * l2 - d * d) / (2f * l1 * l2), -1f, 1f);

            float shoulderOffset = Mathf.Acos(cosShoulder);
            float elbowBend = Mathf.PI - Mathf.Acos(cosElbow);

            float shoulderRad = bendCcw ? (targetAngleRad - shoulderOffset) : (targetAngleRad + shoulderOffset);
            float elbowDeg = Mathf.Clamp((bendCcw ? elbowBend : -elbowBend) * Mathf.Rad2Deg, -maxElbowDeg, maxElbowDeg);

            armBone.localRotation = Quaternion.Euler(0f, 0f, shoulderRad * Mathf.Rad2Deg);
            armMesh.DeformTwoBoneChain(jointV: 0.48f, bendDeg: elbowDeg);
        }

        public bool TryBuild(
            int baseSortingOrder = 12,
            string resourceRoot = ResourceRoot,
            bool singlePonytail = false)
        {
            if (isBuilt)
            {
                return true;
            }

            string root = string.IsNullOrEmpty(resourceRoot) ? ResourceRoot : resourceRoot;
            headHappySprite = LoadPartSprite(root, "yuna_head_happy", new Vector2(0.50f, 0.04f));
            headStrainSprite = LoadPartSprite(root, "yuna_head_strain", new Vector2(0.50f, 0.04f));
            headScaredSprite = LoadPartSprite(root, "yuna_head_scared", new Vector2(0.50f, 0.04f));
            headPanicSprite = LoadPartSprite(root, "yuna_head_panic", new Vector2(0.50f, 0.04f));
            Texture2D pigtailBackTex = LoadPartTexture(root, "yuna_pigtail_back");
            Texture2D pigtailFarTex = singlePonytail ? null : LoadPartTexture(root, "yuna_pigtail_far");
            Texture2D torsoTex = LoadPartTexture(root, "yuna_torso_dress");
            Texture2D armFrontTex = LoadPartTexture(root, "yuna_arm_front");
            Texture2D armBackTex = LoadPartTexture(root, "yuna_arm_back");
            Texture2D legFrontTex = LoadPartTexture(root, "yuna_leg_front");
            Texture2D legBackTex = LoadPartTexture(root, "yuna_leg_back");
            baseTorsoTex = torsoTex;
            climbTorsoFrontTex = LoadPartTexture(root, "yuna_torso_dress_climb_front") ?? torsoTex;
            baseArmBackTex = armBackTex ?? armFrontTex;
            climbArmBackGripTex = LoadPartTexture(root, "yuna_arm_back_grip") ?? baseArmBackTex;
            Texture2D skirtClimbFarTex = LoadPartTexture(root, "yuna_skirt_climb_far");

            if (headHappySprite == null || torsoTex == null || legFrontTex == null || armFrontTex == null)
            {
                return false;
            }

            if (headScaredSprite == null) headScaredSprite = headHappySprite;
            if (headStrainSprite == null) headStrainSprite = headScaredSprite;
            if (headPanicSprite == null) headPanicSprite = headScaredSprite;

            var rootGo = new GameObject("YunaRig2D");
            rootGo.transform.SetParent(transform, false);
            rigRoot = rootGo.transform;

            var sortingGroup = rootGo.AddComponent<SortingGroup>();
            sortingGroup.sortingOrder = baseSortingOrder;

            // True anatomical waist/hip axis: torso waistband sits at Y = 0.42 while leg hip sockets
            // articulate INSIDE the skirt at Y = 0.365 (skirt hem at Y = 0.22 sits ~2 fingers above knee Y = 0.19,
            // and soles remain planted exactly at Y = 0.00).
            hipsBone = CreateBone("Bone_Hips", rigRoot, new Vector3(0f, BaseHipsY, 0f));

            legBackBone = CreateBone("Bone_LegBack", hipsBone, new Vector3(0.014f, -0.075f, 0f));
            legBackMesh = CreateDeformablePart("Part_LegBack", legBackBone, legBackTex ?? legFrontTex,
                new Vector2(0.45f, 0.88f), 0.415f, 1, 4, 16);

            legFrontBone = CreateBone("Bone_LegFront", hipsBone, new Vector3(-0.014f, -0.075f, 0f));
            legFrontMesh = CreateDeformablePart("Part_LegFront", legFrontBone, legFrontTex,
                new Vector2(0.45f, 0.88f), 0.415f, 2, 4, 16);

            torsoBone = CreateBone("Bone_Torso", hipsBone, new Vector3(0f, -0.17f, 0f));

            torsoMesh = CreateDeformablePart("Part_TorsoDress", torsoBone, torsoTex,
                new Vector2(0.52f, 0.14f), 0.36f, 4, 8, 12);

            if (skirtClimbFarTex != null)
            {
                // Ancora a dobra curta diretamente na coxa distante (Bone_LegBack) para acompanhar
                // todos os extremos da passada sem deslizar, deixando a ponta do joelho distante visivel.
                skirtClimbFarBone = CreateBone("Bone_SkirtClimbFar", legBackBone, new Vector3(0.028f, -0.105f, -0.006f));
                skirtClimbFarBone.localRotation = Quaternion.Euler(0f, 0f, -90f);
                skirtClimbFarMesh = CreateDeformablePart("Part_SkirtClimbFar", skirtClimbFarBone, skirtClimbFarTex,
                    new Vector2(0.45f, 0.50f), 0.115f, 2, 4, 4);
                skirtClimbFarMesh.SetVisible(false);
            }

            // Waist-level upper torso articulation (Bone_Chest at dress waistband y = 0.155 inside Bone_Torso)
            // so shoulders, arms, head and pigtails arch naturally together from the waist on jump impulse.
            chestBone = CreateBone("Bone_Chest", torsoBone, new Vector3(0f, 0.155f, 0f));

            armBackBone = CreateBone("Bone_ArmBack", chestBone, singlePonytail
                ? new Vector3(0.065f, 0.118f, 0f)
                : new Vector3(0.115f, 0.120f, 0f));
            armBackMesh = CreateDeformablePart("Part_ArmBack", armBackBone, armBackTex ?? armFrontTex,
                new Vector2(0.50f, 0.84f), 0.30f, 3, 4, 14);

            // Natural neck clearance seated cleanly on the blouse collar (0.155 + 0.149 = 0.304)
            headBone = CreateBone("Bone_Head", chestBone, new Vector3(0.012f, 0.149f, 0f));

            if (!singlePonytail)
            {
                basePigtailFarLocalPos = new Vector3(0.155f, 0.285f, 0f);
                pigtailFarBone = CreateBone("Bone_PigtailFar", headBone, basePigtailFarLocalPos);
                pigtailFarMesh = CreateDeformablePart("Part_PigtailFar", pigtailFarBone, pigtailFarTex ?? pigtailBackTex,
                    new Vector2(0.24f, 0.84f), 0.31f, 0, 4, 12);
            }

            headRenderer = AttachStaticSprite("Part_Head", headBone, headHappySprite, 0.42f, 6);

            if (singlePonytail)
            {
                // Stage 1 Yuna has a single large curly ponytail tied at the upper-back crown with a rose scrunchie.
                pigtailBackBone = CreateBone("Bone_PigtailBack", headBone, new Vector3(-0.135f, 0.305f, 0f));
                pigtailBackMesh = CreateDeformablePart("Part_PigtailBack", pigtailBackBone, pigtailBackTex,
                    new Vector2(0.82f, 0.78f), 0.39f, 5, 4, 12);
            }
            else
            {
                pigtailBackBone = CreateBone("Bone_PigtailBack", headBone, new Vector3(-0.115f, 0.285f, 0f));
                pigtailBackMesh = CreateDeformablePart("Part_PigtailBack", pigtailBackBone, pigtailBackTex,
                    new Vector2(0.76f, 0.84f), 0.36f, 7, 4, 12);
            }

            armFrontBone = CreateBone("Bone_ArmFront", chestBone, new Vector3(-0.085f, 0.120f, 0f));
            armFrontMesh = CreateDeformablePart("Part_ArmFront", armFrontBone, armFrontTex,
                new Vector2(0.50f, 0.84f), 0.30f, 8, 4, 14);

            allMeshes = new[]
            {
                pigtailFarMesh,
                legBackMesh,
                skirtClimbFarMesh,
                legFrontMesh,
                armBackMesh,
                torsoMesh,
                pigtailBackMesh,
                armFrontMesh,
            };

            isBuilt = true;
            return true;
        }

        public void ApplyPose(
            PicnicYunaRigPose targetPose,
            int facing,
            float alpha,
            float deltaTime,
            float extraTiltDeg = 0f,
            float extraBounceY = 0f,
            bool onGround = true,
            Color? lighting = null,
            bool exactPose = false)
        {
            if (!isBuilt)
            {
                return;
            }

            // Detect takeoff (ground -> rising air) for snappy zero-lag anticipation crouch,
            // and touchdown (air -> ground) for cushioned landing + smooth recovery.
            if (wasOnGround && !onGround && targetPose.Motion == PicnicYunaMotionKind.JumpRise)
            {
                jumpAnticipationTimer = JumpAnticipationDuration;
                landingTimer = 0f;
            }
            else if (!wasOnGround && onGround)
            {
                landingTimer = LandingCrouchDuration + LandingRecoveryDuration;
                jumpAnticipationTimer = 0f;
            }
            wasOnGround = onGround;

            if (jumpAnticipationTimer > 0f && deltaTime > 0f)
            {
                jumpAnticipationTimer = Mathf.Max(0f, jumpAnticipationTimer - deltaTime);
            }
            if (landingTimer > 0f && deltaTime > 0f)
            {
                landingTimer = Mathf.Max(0f, landingTimer - deltaTime);
            }

            // Override/blend targetPose with anticipation crouch or landing cushion + recovery
            PicnicYunaRigPose effectiveTarget = targetPose;
            float anticipationAnchorY = 0f;
            if (!onGround && jumpAnticipationTimer > 0f)
            {
                // Hold deep coiled crouch briefly (~45%) so the bent-knee anticipation reads clearly,
                // then snap explosively into the upward JumpRise projection.
                float ratio = jumpAnticipationTimer / JumpAnticipationDuration;
                float holdWeight = ratio >= 0.55f ? 1f : Mathf.SmoothStep(0f, 1f, ratio / 0.55f);
                var crouch = PicnicYunaRigState.EvaluateJumpAnticipation(targetPose.Expression);
                effectiveTarget = LerpPose(targetPose, crouch, holdWeight);
                anticipationAnchorY = -0.065f * holdWeight;
            }
            else if (onGround && landingTimer > 0f)
            {
                var landPose = PicnicYunaRigState.EvaluateJumpLanding(targetPose.Expression);
                if (landingTimer > LandingRecoveryDuration)
                {
                    // Full impact absorption crouch
                    effectiveTarget = landPose;
                }
                else
                {
                    // Smooth recovery rising back into Run or Idle
                    float recoverT = 1f - (landingTimer / LandingRecoveryDuration);
                    effectiveTarget = LerpPose(landPose, targetPose, Mathf.SmoothStep(0f, 1f, recoverT));
                }
            }

            PicnicYunaRigPose pose = effectiveTarget;
            if (!exactPose && hasSmoothedPose && deltaTime > 0f && deltaTime < 0.25f)
            {
                float speed = (jumpAnticipationTimer > 0f || landingTimer > LandingRecoveryDuration) ? 32f : 22f;
                float blend = 1f - Mathf.Exp(-speed * deltaTime);
                pose = LerpPose(smoothedPose, effectiveTarget, blend);
            }

            smoothedPose = pose;
            hasSmoothedPose = true;

            float dir = facing < 0 ? -1f : 1f;
            rigRoot.localScale = new Vector3(dir * pose.ScaleX, pose.ScaleY, 1f);
            rigRoot.localPosition = new Vector3(0f, extraBounceY + anticipationAnchorY, 0f);
            rigRoot.localRotation = Quaternion.Euler(0f, 0f, extraTiltDeg);

            hipsBone.localPosition = new Vector3(0f, BaseHipsY + pose.HipsBobY, 0f);
            ApplyClimbDepthSplit();
            torsoBone.localRotation = Quaternion.Euler(0f, 0f, pose.TorsoLeanDeg);
            chestBone.localRotation = Quaternion.Euler(0f, 0f, pose.ChestBendDeg * 0.72f);
            float headLiftSeat = Mathf.Clamp01((pose.HeadTiltDeg - 4f) / 18f)
                * Mathf.Clamp01((-pose.TorsoLeanDeg - 8f) / 14f);
            headBone.localPosition = new Vector3(
                0.012f + headLiftSeat * 0.008f,
                0.149f - headLiftSeat * 0.046f,
                0f);
            float headTilt = pose.HeadTiltDeg;
            if (!onGround && (targetPose.Motion == PicnicYunaMotionKind.JumpRise ||
                              targetPose.Motion == PicnicYunaMotionKind.JumpApex ||
                              targetPose.Motion == PicnicYunaMotionKind.Fall))
            {
                // Counter the rendered torso and chest angles, including anticipation and pose smoothing.
                headTilt = -pose.TorsoLeanDeg - pose.ChestBendDeg * 0.72f;
                if (extraTiltDeg != 0f)
                {
                    float parentTilt = -dir * extraTiltDeg * Mathf.Deg2Rad;
                    headTilt += Mathf.Atan2(Mathf.Sin(parentTilt) * pose.ScaleX,
                        Mathf.Cos(parentTilt) * pose.ScaleY) * Mathf.Rad2Deg;
                }
            }
            headBone.localRotation = Quaternion.Euler(0f, 0f, headTilt);
            pigtailBackBone.localRotation = Quaternion.Euler(0f, 0f, pose.BackPigtailDeg);
            if (pigtailFarBone != null)
            {
                pigtailFarBone.localRotation = Quaternion.Euler(0f, 0f, -pose.FrontPigtailDeg * 0.85f);
            }
            legFrontBone.localRotation = Quaternion.Euler(0f, 0f, pose.FrontLegDeg);
            legBackBone.localRotation = Quaternion.Euler(0f, 0f, pose.BackLegDeg);
            armFrontBone.localRotation = Quaternion.Euler(0f, 0f, pose.FrontArmDeg);
            armBackBone.localRotation = Quaternion.Euler(0f, 0f, pose.BackArmDeg);

            // Real 2D mesh skinning for secondary joints (knees, ankles, elbows, flexible torso/skirt, pigtail tips)
            legFrontMesh.DeformThreeBoneChain(kneeV: 0.46f, kneeDeg: pose.FrontKneeDeg, ankleV: 0.21f, ankleDeg: pose.FrontAnkleDeg);
            legBackMesh.DeformThreeBoneChain(kneeV: 0.46f, kneeDeg: pose.BackKneeDeg, ankleV: 0.21f, ankleDeg: pose.BackAnkleDeg);
            armFrontMesh.DeformTwoBoneChain(jointV: 0.48f, bendDeg: pose.FrontElbowDeg);
            armBackMesh.DeformTwoBoneChain(jointV: 0.48f, bendDeg: pose.BackElbowDeg);
            bool allowCrouchSkirtDrape = !isClimbDepthSplitActive
                && pose.Motion != PicnicYunaMotionKind.JumpAnticipation
                && pose.Motion != PicnicYunaMotionKind.JumpLand;
            torsoMesh.DeformTorsoAndSkirt(
                pose.ChestBendDeg,
                pose.SkirtSwayDeg,
                pose.SkirtFlare,
                pose.FrontLegDeg,
                pose.BackLegDeg,
                isClimbDepthSplitActive,
                pose.TorsoLeanDeg,
                allowCrouchSkirtDrape);
            pigtailBackMesh?.DeformTwoBoneChain(jointV: 0.46f, bendDeg: pose.BackPigtailTipDeg - pose.BackPigtailDeg);
            pigtailFarMesh?.DeformTwoBoneChain(jointV: 0.46f, bendDeg: -(pose.FrontPigtailTipDeg - pose.FrontPigtailDeg) * 0.85f);

            Color tint = lighting ?? Color.white;
            tint.a *= alpha;
            if (headRenderer != null)
            {
                Sprite nextHead = ResolveHeadSprite(pose.Expression);
                if (headRenderer.sprite != nextHead)
                {
                    headRenderer.sprite = nextHead;
                    if (nextHead != null && nextHead.bounds.size.y > 0.0001f)
                    {
                        float s = 0.42f / nextHead.bounds.size.y;
                        headRenderer.transform.localScale = new Vector3(s, s, 1f);
                    }
                }
                headRenderer.color = tint;
            }

            for (int i = 0; i < allMeshes.Length; i++)
            {
                allMeshes[i]?.SetColor(tint);
            }
        }

        private void ApplyClimbDepthSplit()
        {
            float absScaleZ = Mathf.Abs(transform.lossyScale.z);
            float invScaleZ = absScaleZ > 0.0001f ? 1f / absScaleZ : 1f;
            float backLocalZ = climbBackLimbsWorldZ * invScaleZ;
            float frontLocalZ = climbFrontLimbsWorldZ * invScaleZ;
            float torsoLocalZ = climbTorsoWorldZ * invScaleZ;

            SetLocalZ(legBackBone, backLocalZ);
            SetLocalZ(legFrontBone, frontLocalZ);
            SetLocalZ(torsoBone, torsoLocalZ);
            SetLocalZ(armBackBone, backLocalZ - torsoLocalZ);
            SetLocalZ(armFrontBone, frontLocalZ - torsoLocalZ);
            if (pigtailFarBone != null)
            {
                if (isClimbDepthSplitActive)
                {
                    // Em perfil voltado para a haste, posiciona a mecha distante atras da cabeca
                    // para evitar que o laco distante seja fatiado pela borda da haste como um ponto rosado solto.
                    pigtailFarBone.localPosition = new Vector3(-0.02f, 0.24f, backLocalZ - torsoLocalZ);
                }
                else
                {
                    pigtailFarBone.localPosition = new Vector3(basePigtailFarLocalPos.x, basePigtailFarLocalPos.y, backLocalZ - torsoLocalZ);
                }
            }

            if (torsoMesh != null)
            {
                torsoMesh.SetTexture(isClimbDepthSplitActive ? climbTorsoFrontTex : baseTorsoTex);
            }

            if (armBackMesh != null)
            {
                armBackMesh.SetTexture(isClimbDepthSplitActive ? climbArmBackGripTex : baseArmBackTex);
            }

            if (skirtClimbFarMesh != null)
            {
                skirtClimbFarMesh.SetVisible(isClimbDepthSplitActive);
            }
        }

        private static void SetLocalZ(Transform bone, float localZ)
        {
            if (bone == null)
            {
                return;
            }

            Vector3 p = bone.localPosition;
            if (Mathf.Approximately(p.z, localZ))
            {
                return;
            }

            bone.localPosition = new Vector3(p.x, p.y, localZ);
        }

        private void OnDestroy()
        {
            if (headShadowMat != null) DestroyImmediate(headShadowMat);
            if (headShadowMesh != null) DestroyImmediate(headShadowMesh);
            if (allMeshes == null) return;
            for (int i = 0; i < allMeshes.Length; i++)
            {
                allMeshes[i]?.Dispose();
            }
        }

        private static Transform CreateBone(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private SpriteRenderer AttachStaticSprite(
            string name,
            Transform bone,
            Sprite sprite,
            float targetHeightUnits,
            int sortingOrder)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(bone, false);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            if (sprite != null && sprite.bounds.size.y > 0.0001f)
            {
                float s = targetHeightUnits / sprite.bounds.size.y;
                go.transform.localScale = new Vector3(s, s, 1f);

                // Alpha-clipped URP ShadowsOnly twin so the 2D head casts a real 3D directional shadow
                headShadowMat = CreateAlphaClipShadowMaterial(sprite.texture);
                if (headShadowMat != null)
                {
                    var b = sprite.bounds;
                    headShadowMesh = new Mesh { name = name + "_ShadowMesh" };
                    headShadowMesh.vertices = new[]
                    {
                        new Vector3(b.min.x, b.min.y, 0f),
                        new Vector3(b.max.x, b.min.y, 0f),
                        new Vector3(b.min.x, b.max.y, 0f),
                        new Vector3(b.max.x, b.max.y, 0f),
                    };
                    headShadowMesh.uv = new[]
                    {
                        new Vector2(0f, 0f), new Vector2(1f, 0f),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                    };
                    headShadowMesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                    headShadowMesh.RecalculateNormals();

                    var shGo = new GameObject(name + "_ShadowCaster", typeof(MeshFilter), typeof(MeshRenderer));
                    shGo.transform.SetParent(go.transform, false);
                    shGo.GetComponent<MeshFilter>().sharedMesh = headShadowMesh;
                    var smr = shGo.GetComponent<MeshRenderer>();
                    smr.sharedMaterial = headShadowMat;
                    smr.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    smr.receiveShadows = false;
                }
            }
            return sr;
        }

        internal static Material CreateAlphaClipShadowMaterial(Texture2D tex)
        {
            // Must use URP/Lit (or Simple Lit / Standard) because URP/Unlit has NO ShadowCaster pass!
            Shader sh = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Standard");
            if (sh == null || tex == null) return null;

            var mat = new Material(sh) { mainTexture = tex };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.40f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetShaderPassEnabled("ShadowCaster", true);
            return mat;
        }

        private static DeformablePartMesh CreateDeformablePart(
            string name,
            Transform bone,
            Texture2D tex,
            Vector2 pivot,
            float targetHeightUnits,
            int sortingOrder,
            int cols,
            int rows)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(bone, false);
            return new DeformablePartMesh(go, tex, pivot, targetHeightUnits, sortingOrder, cols, rows);
        }

        private static Texture2D LoadPartTexture(string root, string partName)
        {
            Texture2D tex = Resources.Load<Texture2D>(root + partName);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
            }
            return tex;
        }

        private static Sprite LoadPartSprite(string root, string partName, Vector2 pivot)
        {
            Texture2D tex = LoadPartTexture(root, partName);
            if (tex == null)
            {
                return null;
            }
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), pivot, 100f);
        }

        private static PicnicYunaRigPose LerpPose(PicnicYunaRigPose a, PicnicYunaRigPose b, float t)
        {
            return new PicnicYunaRigPose(
                b.Motion,
                Mathf.Lerp(a.HipsBobY, b.HipsBobY, t),
                Mathf.Lerp(a.TorsoLeanDeg, b.TorsoLeanDeg, t),
                Mathf.Lerp(a.ChestBendDeg, b.ChestBendDeg, t),
                Mathf.Lerp(a.SkirtSwayDeg, b.SkirtSwayDeg, t),
                Mathf.Lerp(a.SkirtFlare, b.SkirtFlare, t),
                Mathf.Lerp(a.HeadTiltDeg, b.HeadTiltDeg, t),
                Mathf.Lerp(a.FrontPigtailDeg, b.FrontPigtailDeg, t),
                Mathf.Lerp(a.FrontPigtailTipDeg, b.FrontPigtailTipDeg, t),
                Mathf.Lerp(a.BackPigtailDeg, b.BackPigtailDeg, t),
                Mathf.Lerp(a.BackPigtailTipDeg, b.BackPigtailTipDeg, t),
                Mathf.Lerp(a.FrontLegDeg, b.FrontLegDeg, t),
                Mathf.Lerp(a.FrontKneeDeg, b.FrontKneeDeg, t),
                Mathf.Lerp(a.FrontAnkleDeg, b.FrontAnkleDeg, t),
                Mathf.Lerp(a.BackLegDeg, b.BackLegDeg, t),
                Mathf.Lerp(a.BackKneeDeg, b.BackKneeDeg, t),
                Mathf.Lerp(a.BackAnkleDeg, b.BackAnkleDeg, t),
                Mathf.Lerp(a.FrontArmDeg, b.FrontArmDeg, t),
                Mathf.Lerp(a.FrontElbowDeg, b.FrontElbowDeg, t),
                Mathf.Lerp(a.BackArmDeg, b.BackArmDeg, t),
                Mathf.Lerp(a.BackElbowDeg, b.BackElbowDeg, t),
                Mathf.Lerp(a.ScaleX, b.ScaleX, t),
                Mathf.Lerp(a.ScaleY, b.ScaleY, t),
                b.Expression);
        }

        private Sprite ResolveHeadSprite(PicnicYunaExpression expression)
        {
            switch (expression)
            {
                case PicnicYunaExpression.Strain:
                    return headStrainSprite ?? headScaredSprite ?? headHappySprite;
                case PicnicYunaExpression.Scared:
                    return headScaredSprite ?? headHappySprite;
                case PicnicYunaExpression.Panic:
                    return headPanicSprite ?? headScaredSprite ?? headHappySprite;
                case PicnicYunaExpression.Happy:
                default:
                    return headHappySprite;
            }
        }

        /// <summary>
        /// Subdivided 2D quad mesh with smooth Linear Blend Skinning (LBS) for limbs, skirt, and hair.
        /// </summary>
        private sealed class DeformablePartMesh
        {
            private readonly GameObject owner;
            private readonly Mesh mesh;
            private readonly Material material;
            private readonly Material shadowMaterial;
            private readonly Vector3[] baseVertices;
            private readonly Vector3[] workVertices;
            private readonly float[] vertexU;
            private readonly float[] vertexV;
            private readonly float width;
            private readonly float height;
            private readonly Vector2 pivot;

            private readonly int lowerCenterIndex;
            private readonly int columns;
            private readonly int rowCount;

            public Vector3 LowerCenter => workVertices[lowerCenterIndex];

            public DeformablePartMesh(
                GameObject go,
                Texture2D texture,
                Vector2 pivot,
                float targetHeight,
                int sortingOrder,
                int cols,
                int rows)
            {
                owner = go;
                columns = cols;
                rowCount = rows;
                this.pivot = pivot;
                height = targetHeight;
                width = texture != null && texture.height > 0
                    ? targetHeight * (texture.width / (float)texture.height)
                    : targetHeight;

                int vxCount = cols + 1;
                int vyCount = rows + 1;
                lowerCenterIndex = vxCount + cols / 2;
                int count = vxCount * vyCount;

                baseVertices = new Vector3[count];
                workVertices = new Vector3[count];
                vertexU = new float[count];
                vertexV = new float[count];
                var uvs = new Vector2[count];
                var tris = new int[cols * rows * 6];

                int idx = 0;
                for (int y = 0; y <= rows; y++)
                {
                    float v = y / (float)rows;
                    float py = (v - pivot.y) * height;
                    for (int x = 0; x <= cols; x++)
                    {
                        float u = x / (float)cols;
                        float px = (u - pivot.x) * width;
                        baseVertices[idx] = new Vector3(px, py, 0f);
                        workVertices[idx] = baseVertices[idx];
                        vertexU[idx] = u;
                        vertexV[idx] = v;
                        uvs[idx] = new Vector2(u, v);
                        idx++;
                    }
                }

                int ti = 0;
                for (int y = 0; y < rows; y++)
                {
                    for (int x = 0; x < cols; x++)
                    {
                        int a = y * vxCount + x;
                        int b = a + 1;
                        int c = a + vxCount;
                        int d = c + 1;
                        tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                        tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                    }
                }

                mesh = new Mesh { name = go.name + "_Mesh" };
                mesh.MarkDynamic();
                mesh.vertices = workVertices;
                mesh.uv = uvs;
                mesh.triangles = tris;
                mesh.RecalculateBounds();

                var mf = go.GetComponent<MeshFilter>();
                mf.sharedMesh = mesh;

                material = new Material(Shader.Find("Sprites/Default"))
                {
                    mainTexture = texture,
                    color = Color.white,
                };
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                mr.sortingOrder = sortingOrder;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                // Share the exact animated mesh with an alpha-clipped ShadowsOnly twin so every
                // bending limb, skirt, and pigtail casts a real-time 3D directional shadow onto the ground.
                shadowMaterial = CreateAlphaClipShadowMaterial(texture);
                if (shadowMaterial != null)
                {
                    var shGo = new GameObject(go.name + "_ShadowCaster", typeof(MeshFilter), typeof(MeshRenderer));
                    shGo.transform.SetParent(go.transform, false);
                    shGo.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var smr = shGo.GetComponent<MeshRenderer>();
                    smr.sharedMaterial = shadowMaterial;
                    smr.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    smr.receiveShadows = false;
                }
            }

            public Vector3 PointAtUv(float u, float v)
            {
                float x = Mathf.Clamp01(u) * columns;
                float y = Mathf.Clamp01(v) * rowCount;
                int column = Mathf.Min(columns - 1, Mathf.FloorToInt(x));
                int row = Mathf.Min(rowCount - 1, Mathf.FloorToInt(y));
                float tx = x - column;
                float ty = y - row;
                int a = row * (columns + 1) + column;
                Vector3 bottomLeft = workVertices[a];
                Vector3 bottomRight = workVertices[a + 1];
                Vector3 topLeft = workVertices[a + columns + 1];
                Vector3 topRight = workVertices[a + columns + 2];
                return tx + ty <= 1f
                    ? bottomLeft + (bottomRight - bottomLeft) * tx + (topLeft - bottomLeft) * ty
                    : topRight + (topLeft - topRight) * (1f - tx) + (bottomRight - topRight) * (1f - ty);
            }

            public void DeformTwoBoneChain(float jointV, float bendDeg)
            {
                float jointY = (jointV - pivot.y) * height;
                float rad = bendDeg * Mathf.Deg2Rad;
                for (int i = 0; i < baseVertices.Length; i++)
                {
                    Vector3 p = baseVertices[i];
                    float w = SmoothStep(jointV + 0.11f, jointV - 0.11f, vertexV[i]);
                    if (w > 0.0001f)
                    {
                        p = RotateAround2D(p, 0f, jointY, rad * w);
                    }
                    workVertices[i] = p;
                }
                Commit();
            }

            public void DeformThreeBoneChain(float kneeV, float kneeDeg, float ankleV, float ankleDeg)
            {
                float kneeY = (kneeV - pivot.y) * height;
                float ankleY = (ankleV - pivot.y) * height;
                float kneeRad = kneeDeg * Mathf.Deg2Rad;
                float ankleRad = ankleDeg * Mathf.Deg2Rad;

                // Transformed ankle pivot after knee rotation
                Vector3 anklePivotRot = RotateAround2D(new Vector3(0f, ankleY, 0f), 0f, kneeY, kneeRad);

                for (int i = 0; i < baseVertices.Length; i++)
                {
                    Vector3 p = baseVertices[i];
                    float wKnee = SmoothStep(kneeV + 0.075f, kneeV - 0.075f, vertexV[i]);
                    if (wKnee > 0.0001f)
                    {
                        p = RotateAround2D(p, 0f, kneeY, kneeRad * wKnee);
                    }

                    float wAnkle = SmoothStep(ankleV + 0.06f, ankleV - 0.06f, vertexV[i]);
                    if (wAnkle > 0.0001f)
                    {
                        p = RotateAround2D(p, anklePivotRot.x, anklePivotRot.y, ankleRad * wAnkle);
                    }
                    workVertices[i] = p;
                }
                Commit();
            }

            public void DeformTorsoAndSkirt(
                float chestBendDeg,
                float skirtSwayDeg,
                float skirtFlare,
                float frontLegDeg = 0f,
                float backLegDeg = 0f,
                bool isClimbing = false,
                float torsoLeanDeg = 0f,
                bool allowCrouchDrape = false)
            {
                float waistV = 0.56f;
                float waistY = (waistV - pivot.y) * height;
                float chestRad = chestBendDeg * Mathf.Deg2Rad;
                float swayRad = skirtSwayDeg * Mathf.Deg2Rad;

                // Drape the skirt fabric smoothly over raised thighs (especially during climbing/high-knee poses)
                // so the front leg never tears or pokes out through the side of the dress.
                float frontLiftDeg = Mathf.Clamp(Mathf.Max(0f, frontLegDeg), 0f, 75f);
                float backSwingDeg = Mathf.Clamp(Mathf.Min(0f, backLegDeg), -45f, 0f);
                float frontLiftNorm = frontLiftDeg / 60f;
                float frontDrapeRad = frontLiftDeg * 0.36f * Mathf.Deg2Rad;
                float backDrapeRad = backSwingDeg * 0.38f * Mathf.Deg2Rad;

                // Deep squat/crouch skirt drape (dual-leg forward flexion with forward torso lean):
                // front skirt drapes forward and down over the bent knee while back skirt hangs down
                // under gravity behind the hips/buttocks. Only active when allowCrouchDrape is true
                // so Picnic poses remain 100% untouched.
                float crouchWeight = allowCrouchDrape && !isClimbing
                    ? SmoothStep(28f, 44f, frontLegDeg)
                        * SmoothStep(24f, 40f, backLegDeg)
                        * SmoothStep(-8f, -16f, torsoLeanDeg)
                    : 0f;

                for (int i = 0; i < baseVertices.Length; i++)
                {
                    Vector3 p = baseVertices[i];
                    float u = vertexU[i];
                    float v = vertexV[i];

                    // Upper chest flexes gently above the waist
                    float wChest = SmoothStep(waistV - 0.06f, waistV + 0.18f, v);
                    if (wChest > 0.0001f)
                    {
                        p = RotateAround2D(p, 0f, waistY, chestRad * wChest);
                    }

                    // Lower skirt ruffles sway, flare, and drape organically over the thighs below the waist
                    float wSkirt = SmoothStep(waistV + 0.02f, 0.04f, v);
                    if (wSkirt > 0.0001f)
                    {
                        if (isClimbing)
                        {
                            // A arte yuna_torso_dress_climb_front ja concentra a cintura franzida e o volume no colo;
                            // aplicamos apenas um caimento sutil acompanhando a pequena troca de apoio entre as coxas.
                            float frontSupport = SmoothStep(0.45f, 0.90f, u);
                            float backFree = SmoothStep(0.55f, 0.08f, u);
                            float thighDelta = Mathf.Clamp((frontLegDeg - 78f) / 14f, -1f, 1f);

                            float climbRot = (-10f * backFree + (6f + thighDelta * 4f) * frontSupport) * Mathf.Deg2Rad;
                            p = RotateAround2D(p, 0f, waistY, climbRot * wSkirt);
                            p.y -= 0.026f * backFree * wSkirt;
                            p.y += thighDelta * 0.008f * frontSupport * wSkirt;
                        }
                        else
                        {
                            float frontSide = SmoothStep(0.32f, 0.88f, u);
                            float backSide = SmoothStep(0.68f, 0.12f, u);
                            float flare = skirtFlare + (frontLiftNorm * 0.14f * frontSide);
                            p.x *= 1f + flare * wSkirt;

                            float localRot = (swayRad * (1f - frontSide * 0.55f * Mathf.Clamp01(frontLiftNorm)))
                                + (frontDrapeRad * frontSide)
                                + (backDrapeRad * backSide);

                            if (crouchWeight > 0.001f)
                            {
                                // Smooth overlapping masks across u = 0.50 so the skirt hem forms one
                                // continuous organic drape from hanging down in back to folding over the front knee.
                                float crouchFront = SmoothStep(0.34f, 0.86f, u);
                                float crouchBack = SmoothStep(0.66f, 0.14f, u);
                                float hemWeight = SmoothStep(0.48f, 0.02f, v);

                                // Reduce stiff flare-out during deep crouch so fabric follows gravity instead of sticking out.
                                float dampedRot = (swayRad * 0.35f) + (frontDrapeRad * 0.30f * frontSide);

                                // Counter-rotate the back skirt against forward torso lean so it hangs straight DOWN
                                // behind the hips/buttocks under gravity instead of flaring backward.
                                float gravityHangRad = (-torsoLeanDeg * 1.02f) * Mathf.Deg2Rad;
                                dampedRot += gravityHangRad * crouchBack * crouchWeight;

                                p = RotateAround2D(p, 0f, waistY, dampedRot * wSkirt);

                                // Front skirt rests forward over the bent thigh and curves DOWN over the front knee.
                                float thighForward = 0.038f * crouchFront * wSkirt * crouchWeight;
                                float kneeCurveIn = -0.016f * crouchFront * hemWeight * crouchWeight;
                                float kneeDrop = 0.064f * crouchFront * hemWeight * crouchWeight;
                                p.x += thighForward + kneeCurveIn;
                                p.y -= kneeDrop;

                                // Back skirt tucks slightly inward and hangs visibly down under gravity behind the hips.
                                p.x += 0.024f * crouchBack * wSkirt * crouchWeight;
                                p.y -= 0.070f * crouchBack * wSkirt * crouchWeight;
                            }
                            else
                            {
                                p = RotateAround2D(p, 0f, waistY, localRot * wSkirt);

                                if (frontLiftNorm > 0.01f)
                                {
                                    p.x += frontLiftNorm * 0.032f * frontSide * wSkirt;
                                    p.y += frontLiftNorm * 0.010f * frontSide * wSkirt;
                                }
                            }
                        }
                    }

                    workVertices[i] = p;
                }
                Commit();
            }

            public void SetColor(Color color)
            {
                if (material != null)
                {
                    material.color = color;
                }
            }

            public void SetTexture(Texture2D tex)
            {
                if (material != null && tex != null && material.mainTexture != tex)
                {
                    material.mainTexture = tex;
                }
            }

            public void SetVisible(bool visible)
            {
                if (owner != null && owner.activeSelf != visible)
                {
                    owner.SetActive(visible);
                }
            }

            public void Dispose()
            {
                if (mesh != null) UnityEngine.Object.DestroyImmediate(mesh);
                if (material != null) UnityEngine.Object.DestroyImmediate(material);
                if (shadowMaterial != null) UnityEngine.Object.DestroyImmediate(shadowMaterial);
            }

            private void Commit()
            {
                mesh.vertices = workVertices;
                mesh.RecalculateBounds();
            }

            private static Vector3 RotateAround2D(Vector3 p, float cx, float cy, float rad)
            {
                float dx = p.x - cx;
                float dy = p.y - cy;
                float c = Mathf.Cos(rad);
                float s = Mathf.Sin(rad);
                return new Vector3(cx + dx * c - dy * s, cy + dx * s + dy * c, p.z);
            }

            private static float SmoothStep(float edge0, float edge1, float x)
            {
                float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
                return t * t * (3f - 2f * t);
            }
        }
    }
}
