using System;
using YunaLegend.Picnic.Core;

namespace YunaLegend.DreamWorld.Core
{
    public readonly struct DreamWorldClimbContactTargets
    {
        public readonly float FrontHandHeight;
        public readonly float BackHandHeight;
        public readonly bool FrontHandPlanted;
        public readonly bool BackHandPlanted;

        public DreamWorldClimbContactTargets(
            float frontHandHeight,
            float backHandHeight,
            bool frontHandPlanted,
            bool backHandPlanted)
        {
            FrontHandHeight = frontHandHeight;
            BackHandHeight = backHandHeight;
            FrontHandPlanted = frontHandPlanted;
            BackHandPlanted = backHandPlanted;
        }
    }

    public static class DreamWorldYunaMotion
    {
        public const float ClimbCycleStride = 56f;

        /// <summary>
        /// Avalia os alvos de contato (altura relativa a bacia em metros) para a mao proxima (baixa)
        /// e a mao distante (alta) sincronizados com o deslocamento real de escalada:
        /// enquanto uma mao permanece fixa no mesmo ponto da planta puxando o corpo, a outra
        /// busca o proximo apoio somente apos dupla sustentacao.
        /// </summary>
        public static DreamWorldClimbContactTargets EvaluateClimbContacts(float climbDistance, float vy, float clock)
        {
            if (Math.Abs(vy) < 0.01f)
            {
                float breath = (float)Math.Sin(clock * 2.4f) * 0.008f;
                return new DreamWorldClimbContactTargets(
                    frontHandHeight: 0.78f + breath,
                    backHandHeight: 1.12f + breath,
                    frontHandPlanted: true,
                    backHandPlanted: true);
            }

            float rawPhase = (climbDistance / ClimbCycleStride) % 1f;
            if (rawPhase < 0f)
            {
                rawPhase += 1f;
            }

            // Na descida (vy > 0 em Y-down), percorre a fase em sentido inverso buscando apoios abaixo.
            float phase = vy > 0f ? 1f - rawPhase : rawPhase;

            const float lowMin = 0.72f;
            const float lowMax = 0.92f;
            const float highMin = 0.88f;
            const float highMax = 1.12f;

            if (phase < 0.35f)
            {
                // Mao distante plantada sustenta o corpo enquanto a bacia sobe (altura relativa cai);
                // mao proxima solta e alcanca o apoio seguinte.
                float t = phase / 0.35f;
                float s = t * t * (3f - 2f * t);
                return new DreamWorldClimbContactTargets(
                    frontHandHeight: lowMin + (lowMax - lowMin) * s,
                    backHandHeight: highMax - (highMax - highMin) * t,
                    frontHandPlanted: false,
                    backHandPlanted: true);
            }

            if (phase < 0.50f)
            {
                // Dupla sustentacao antes da troca de mao.
                return new DreamWorldClimbContactTargets(
                    frontHandHeight: lowMax,
                    backHandHeight: highMin,
                    frontHandPlanted: true,
                    backHandPlanted: true);
            }

            if (phase < 0.85f)
            {
                // Mao proxima plantada sustenta o corpo enquanto a bacia sobe;
                // mao distante solta e busca um ponto mais alto acompanhando a haste.
                float t = (phase - 0.50f) / 0.35f;
                float s = t * t * (3f - 2f * t);
                return new DreamWorldClimbContactTargets(
                    frontHandHeight: lowMax - (lowMax - lowMin) * t,
                    backHandHeight: highMin + (highMax - highMin) * s,
                    frontHandPlanted: true,
                    backHandPlanted: false);
            }

            // Dupla sustentacao no topo do ciclo.
            return new DreamWorldClimbContactTargets(
                frontHandHeight: lowMin,
                backHandHeight: highMax,
                frontHandPlanted: true,
                backHandPlanted: true);
        }

        public static PicnicYunaRigPose Evaluate(
            DreamWorldPhase phase,
            float vx,
            float vy,
            float clock,
            float climbDistance,
            bool inCockroachZone = false,
            bool hidingBehindRock = false,
            float mudTransition = 0f,
            float alertLevel = 0f)
        {
            switch (phase)
            {
                case DreamWorldPhase.Climbing:
                    return EvaluateClimb(climbDistance, vy, clock);
                case DreamWorldPhase.GlideGust:
                case DreamWorldPhase.Gliding:
                    return Reach(-0.035f, 3f, 169f, 164f, 14f, -13f, 13f, 8f);
                case DreamWorldPhase.GlideLanding:
                    return Reach(-0.045f, -12f, 142f, 128f, 32f, -24f, 38f, 32f, PicnicYunaExpression.Scared);
                case DreamWorldPhase.NightmareIntro:
                    return EvaluateNightmareIntroPose(clock);
                case DreamWorldPhase.NightmareReveal:
                    return EvaluateNightmareShiverPose(clock);
                case DreamWorldPhase.MudEnter:
                    return EvaluateMudEnter(mudTransition);
                case DreamWorldPhase.MudSubmerged:
                    return EvaluateMudSwim(vx, clock);
                case DreamWorldPhase.MudExit:
                    return EvaluateMudExit(mudTransition);
                case DreamWorldPhase.CockroachAttack:
                    return EvaluateHidingBehindRock(clock, 1f);
            }

            if (inCockroachZone && phase == DreamWorldPhase.Grounded)
            {
                if (hidingBehindRock)
                {
                    return EvaluateHidingBehindRock(clock, alertLevel);
                }

                return EvaluateCrouchedFearWalk(vx, clock, alertLevel);
            }

            bool grounded = phase == DreamWorldPhase.Grounded || phase == DreamWorldPhase.GlideApproach
                || phase == DreamWorldPhase.Opening || phase == DreamWorldPhase.Finished;
            bool falling = phase == DreamWorldPhase.GlideFalling || phase == DreamWorldPhase.GameOver;
            return PicnicYunaRigState.Evaluate(grounded, vx, falling ? Math.Max(125f, vy) : vy,
                PicnicTerrain.Soil, 0f, clock, false, falling, 0f);
        }

        private static PicnicYunaRigPose EvaluateNightmareIntroPose(float clock)
        {
            float look = (float)Math.Sin(clock * 1.4f);
            float breath = (float)Math.Sin(clock * 3.0f) * 0.005f;
            return new PicnicYunaRigPose(
                PicnicYunaMotionKind.Idle,
                -0.028f + breath,
                -6f + look * 3f,
                look * 9f,
                -3f,
                0.04f,
                3f,
                8f, 10f,
                -6f, -8f,
                14f, -22f, 8f,
                10f, -18f, 6f,
                34f, 44f,
                28f, 40f,
                1f, 0.98f,
                PicnicYunaExpression.Scared);
        }

        private static PicnicYunaRigPose EvaluateNightmareShiverPose(float clock)
        {
            // Arrepio: corpo encolhido tremendo com maos próximas ao peito olhando a barata emergir.
            float shiver = (float)Math.Sin(clock * 24f) * 1.6f;
            return new PicnicYunaRigPose(
                PicnicYunaMotionKind.Idle,
                -0.068f,
                -14f + shiver * 0.45f,
                8f + shiver,
                -8f,
                0.03f,
                2f,
                14f, 14f,
                -14f, -14f,
                32f, -54f, 14f,
                28f, -48f, 12f,
                68f + shiver, 86f,
                62f - shiver, 82f,
                1f, 0.93f,
                PicnicYunaExpression.Panic);
        }

        private static PicnicYunaRigPose EvaluateCrouchedFearWalk(float vx, float clock, float alertLevel)
        {
            bool moving = Math.Abs(vx) > 5f;
            float cycle = clock * 7.8f;
            float stride = moving ? (float)Math.Sin(cycle) : 0f;
            float liftWave = moving ? (float)Math.Cos(cycle) : 0f;
            float frontLift = moving ? Math.Max(0f, liftWave) : 0f;
            float backLift = moving ? Math.Max(0f, -liftWave) : 0f;
            float breath = (float)Math.Sin(clock * 3.6f) * 0.004f;
            float stepBob = moving ? Math.Abs(stride) * 0.012f : breath;
            float tremor = (float)Math.Sin(clock * 15f) * (0.45f + (alertLevel * 1.1f));
            PicnicYunaExpression expr = alertLevel > 0.12f ? PicnicYunaExpression.Panic : PicnicYunaExpression.Scared;

            // Real child's squat/crouch: deep hip drop with natural forward torso lean
            // and lifted head looking ahead fearfully instead of drooping like a ragdoll.
            float hipsBobY = -0.118f + stepBob;
            float torsoLeanDeg = (moving ? -21.0f : -19.5f) - Math.Abs(stride) * 1.2f + tremor * 0.35f;
            float chestBendDeg = (moving ? -7.0f : -6.0f) + tremor * 0.35f;
            float headTiltDeg = (moving ? 20.5f : 19.0f) + tremor * 0.5f;

            // 180-degree alternating flexed-knee crouch stride:
            // planted leg supports weight with flat ankle compensation -(leg + knee) so soles stay
            // flush on the floor without sinking; swinging leg flexes knee deeper to clear the ground.
            float frontLegDeg = moving ? (57f + stride * 12f) : 60f;
            float backLegDeg = moving ? (55f - stride * 12f) : 54f;

            float frontKneeDeg = moving
                ? (-101f - (62f - frontLegDeg) * 0.56f - frontLift * 13f)
                : -104f;
            float backKneeDeg = moving
                ? (-99f - (60f - backLegDeg) * 0.56f - backLift * 13f)
                : -100f;

            float frontAnkleDeg = -(frontLegDeg + frontKneeDeg) - frontLift * 8f;
            float backAnkleDeg = -(backLegDeg + backKneeDeg) - backLift * 8f;

            // Arms hang/pass naturally along the sides of the forward-leaning torso
            // with gentle counter-swing to the legs and soft natural elbow bend.
            float frontArmDeg = (moving ? 19f - stride * 11f : 18f) + tremor * 0.3f;
            float backArmDeg = (moving ? 17f + stride * 11f : 15f) - tremor * 0.3f;
            float frontElbowDeg = moving ? (21f - stride * 4f) : 20f;
            float backElbowDeg = moving ? (20f + stride * 4f) : 18f;

            return new PicnicYunaRigPose(
                moving ? PicnicYunaMotionKind.Run : PicnicYunaMotionKind.Idle,
                hipsBobY,
                torsoLeanDeg,
                chestBendDeg,
                -4f - stride * 3.5f,
                0.04f,
                headTiltDeg,
                16f + tremor * 0.3f, 22f,
                -18f - tremor * 0.3f, -24f,
                frontLegDeg, frontKneeDeg, frontAnkleDeg,
                backLegDeg, backKneeDeg, backAnkleDeg,
                frontArmDeg, frontElbowDeg,
                backArmDeg, backElbowDeg,
                1f, 0.99f,
                expr);
        }

        private static PicnicYunaRigPose EvaluateHidingBehindRock(float clock, float alertLevel)
        {
            // Encostada atras da pedra, cobrindo os ouvidos com ambas as maos e encolhida em silencio.
            float tremor = (float)Math.Sin(clock * 19f) * (0.85f + (alertLevel * 1.2f));
            float breath = (float)Math.Sin(clock * 4.5f) * 0.004f;
            return new PicnicYunaRigPose(
                PicnicYunaMotionKind.Idle,
                -0.098f + breath,
                -24f + tremor * 0.4f,
                -20f + tremor,
                -10f,
                0.03f,
                2f,
                18f, 18f,
                -18f, -18f,
                52f, -96f, 24f,
                48f, -92f, 22f,
                122f + tremor, 94f,
                126f - tremor, 90f,
                1f, 0.89f,
                PicnicYunaExpression.Panic);
        }

        private static PicnicYunaRigPose EvaluateMudEnter(float t)
        {
            float clamped = DreamWorldMath.Clamp01(t);
            if (clamped < 0.55f)
            {
                float jumpT = clamped / 0.55f;
                return Reach(-0.02f - (0.04f * jumpT), -14f, 112f, 98f, 44f, -22f, 42f, 36f, PicnicYunaExpression.Scared);
            }

            float sinkT = (clamped - 0.55f) / 0.45f;
            return Reach(-0.06f - (0.04f * sinkT), -22f, 68f, 60f, 54f, -38f, 68f, 64f, PicnicYunaExpression.Panic);
        }

        private static PicnicYunaRigPose EvaluateMudSwim(float vx, float clock)
        {
            bool swimming = Math.Abs(vx) > 4f;
            float kickCycle = clock * (swimming ? 11.5f : 4.2f);
            float armCycle = clock * (swimming ? 7.4f : 3.2f);
            float kick = (float)Math.Sin(kickCycle);
            float stroke = (float)Math.Sin(armCycle);
            float bob = (float)Math.Sin(clock * (swimming ? 6.5f : 3.0f)) * 0.012f;

            // Nado ativo na poca: tronco inclinado a frente, cabeca erguida acima da superficie,
            // batida alternada rapida de pernas atras e bracadas alternadas empurrando a lama.
            float torsoLean = swimming ? (-34f + Math.Abs(stroke) * 4f) : -16f;
            float headTilt = swimming ? 28f : 14f;

            float frontLeg = swimming ? (-26f + kick * 26f) : (26f + kick * 8f);
            float backLeg = swimming ? (-26f - kick * 26f) : (22f - kick * 8f);
            float frontKnee = swimming ? (-32f - Math.Max(0f, kick) * 28f) : -54f;
            float backKnee = swimming ? (-32f - Math.Max(0f, -kick) * 28f) : -50f;

            float frontArm = swimming ? (76f + stroke * 54f) : (52f + stroke * 14f);
            float backArm = swimming ? (76f - stroke * 54f) : (48f - stroke * 14f);
            float frontElbow = swimming ? (26f + Math.Max(0f, -stroke) * 38f) : 48f;
            float backElbow = swimming ? (26f + Math.Max(0f, stroke) * 38f) : 44f;

            return new PicnicYunaRigPose(
                swimming ? PicnicYunaMotionKind.Run : PicnicYunaMotionKind.Balance,
                -0.068f + bob,
                torsoLean,
                torsoLean * 0.25f,
                stroke * (swimming ? 6f : 2f),
                0.04f,
                headTilt,
                16f + stroke * 5f, 22f,
                -16f - stroke * 5f, -22f,
                frontLeg, frontKnee, 18f,
                backLeg, backKnee, 18f,
                frontArm, frontElbow,
                backArm, backElbow,
                1f, 0.98f,
                swimming ? PicnicYunaExpression.Strain : PicnicYunaExpression.Scared);
        }

        private static PicnicYunaRigPose EvaluateMudExit(float t)
        {
            float clamped = DreamWorldMath.Clamp01(t);
            if (clamped < 0.42f)
            {
                // Fase 1: coloca primeiro ambas as maos para fora da poca apoiadas no barranco.
                float u = clamped / 0.42f;
                float smooth = u * u * (3f - 2f * u);
                return new PicnicYunaRigPose(
                    PicnicYunaMotionKind.Balance,
                    DreamWorldMath.Lerp(-0.085f, -0.070f, smooth),
                    DreamWorldMath.Lerp(-16f, -24f, smooth),
                    -6f, 0f, 0.04f, 16f,
                    12f, 16f, -12f, -16f,
                    DreamWorldMath.Lerp(10f, 28f, smooth), DreamWorldMath.Lerp(-44f, -64f, smooth), 18f,
                    DreamWorldMath.Lerp(-12f, 18f, smooth), DreamWorldMath.Lerp(-36f, -52f, smooth), 14f,
                    DreamWorldMath.Lerp(78f, 132f, smooth), DreamWorldMath.Lerp(42f, 26f, smooth),
                    DreamWorldMath.Lerp(68f, 122f, smooth), DreamWorldMath.Lerp(38f, 22f, smooth),
                    1f, 0.98f, PicnicYunaExpression.Strain);
            }

            if (clamped < 0.80f)
            {
                // Fase 2: impulso com o proprio corpo — bracos empurram o barranco para baixo enquanto o tronco e joelhos sobem.
                float u = (clamped - 0.42f) / 0.38f;
                float smooth = u * u * (3f - 2f * u);
                return new PicnicYunaRigPose(
                    PicnicYunaMotionKind.Balance,
                    DreamWorldMath.Lerp(-0.070f, -0.095f, smooth),
                    DreamWorldMath.Lerp(-24f, -32f, smooth),
                    -8f, 0f, 0.05f, 22f,
                    16f, 20f, -16f, -20f,
                    DreamWorldMath.Lerp(28f, 68f, smooth), DreamWorldMath.Lerp(-64f, -104f, smooth), 22f,
                    DreamWorldMath.Lerp(18f, 56f, smooth), DreamWorldMath.Lerp(-52f, -94f, smooth), 18f,
                    DreamWorldMath.Lerp(132f, 24f, smooth), DreamWorldMath.Lerp(26f, 44f, smooth),
                    DreamWorldMath.Lerp(122f, 18f, smooth), DreamWorldMath.Lerp(22f, 40f, smooth),
                    1f, 0.97f, PicnicYunaExpression.Strain);
            }

            // Fase 3: pes firmes fora da poca, recuperando para a postura agachada.
            float r = (clamped - 0.80f) / 0.20f;
            float rs = r * r * (3f - 2f * r);
            return new PicnicYunaRigPose(
                PicnicYunaMotionKind.Idle,
                DreamWorldMath.Lerp(-0.095f, -0.115f, rs),
                DreamWorldMath.Lerp(-32f, -20f, rs),
                -6f, 0f, 0.04f, 19f,
                14f, 18f, -14f, -18f,
                DreamWorldMath.Lerp(68f, 58f, rs), DreamWorldMath.Lerp(-104f, -100f, rs), 20f,
                DreamWorldMath.Lerp(56f, 52f, rs), DreamWorldMath.Lerp(-94f, -96f, rs), 18f,
                DreamWorldMath.Lerp(24f, 18f, rs), DreamWorldMath.Lerp(44f, 22f, rs),
                DreamWorldMath.Lerp(18f, 15f, rs), DreamWorldMath.Lerp(40f, 20f, rs),
                1f, 0.99f, PicnicYunaExpression.Scared);
        }

        private static PicnicYunaRigPose EvaluateClimb(float climbDistance, float vy, float clock)
        {
            float cycle = climbDistance * (float)Math.PI / 28f;
            float step = vy == 0f ? 0f : (float)Math.Sin(cycle);
            float breath = vy == 0f ? (float)Math.Sin(clock * 2.4f) : 0f;

            // Pegada alta (mao distante acima da testa com dedos curvados em contato com a borda oposta da haste)
            // e pegada baixa (mao proxima na bochecha com cotovelo abaixo do punho cruzando a frente da haste).
            float backArm = Math.Min(160f, 156f - step * 18f + breath * 1.2f);
            float backElbow = Math.Min(164f - backArm, -12f + Math.Max(0f, step) * 18f);
            float frontArm = 82f + step * 26f + breath * 1.0f;
            float frontElbow = 34f - step * 20f;

            // Perna proxima cruza a face visivel da haste com canela em diagonal de volta a planta (sapato apoiado);
            // perna distante dobra atras da haste (joelho na borda oposta, canela/sapato ocluidos pela haste).
            float frontLeg = 78f - step * 14f;
            float frontKnee = -104f + step * 14f;
            float backLeg = 96f + step * 14f;
            float backKnee = -124f - step * 14f;

            return new PicnicYunaRigPose(PicnicYunaMotionKind.Balance,
                -0.055f + Math.Abs(step) * 0.015f,
                14f + step * 2.5f + breath * 0.8f,
                -4f + breath * 0.8f,
                4f - step * 3f,
                0.08f,
                14f + breath * 0.6f,
                12f + breath * 1.6f, 18f + breath * 2.0f,
                -18f - breath * 1.4f, -24f - breath * 1.8f,
                frontLeg, frontKnee, 24f,
                backLeg, backKnee, 18f,
                frontArm, frontElbow, backArm, backElbow,
                1f, 1f, PicnicYunaExpression.Happy);
        }

        private static PicnicYunaRigPose Reach(float hips, float lean, float frontArm, float backArm,
            float frontLeg, float backLeg, float frontElbow, float backElbow,
            PicnicYunaExpression expression = PicnicYunaExpression.Strain)
        {
            return new PicnicYunaRigPose(PicnicYunaMotionKind.Balance,
                hips, lean, lean * 0.28f, 0f, 0f, 3f,
                8f, 12f, -9f, -14f, frontLeg, -58f, 20f, backLeg, -48f, 16f,
                frontArm, frontElbow, backArm, backElbow, 1f, 1f, expression);
        }
    }
}
