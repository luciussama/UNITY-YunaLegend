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
                case DreamWorldPhase.MudEnter:
                    return EvaluateMudEnter(mudTransition);
                case DreamWorldPhase.MudSubmerged:
                    return Reach(-0.095f, -14f, 54f, 48f, 42f, -34f, 62f, 56f, PicnicYunaExpression.Panic);
                case DreamWorldPhase.MudExit:
                    return EvaluateMudExit(mudTransition);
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

        private static PicnicYunaRigPose EvaluateCrouchedFearWalk(float vx, float clock, float alertLevel)
        {
            bool moving = Math.Abs(vx) > 5f;
            float stride = moving ? (float)Math.Sin(clock * 9.5f) : 0f;
            float bob = moving ? Math.Abs(stride) * 0.014f : (float)Math.Sin(clock * 3.8f) * 0.005f;
            float tremor = (float)Math.Sin(clock * 15f) * (0.6f + (alertLevel * 1.4f));
            PicnicYunaExpression expr = alertLevel > 0.12f ? PicnicYunaExpression.Panic : PicnicYunaExpression.Scared;

            return new PicnicYunaRigPose(
                moving ? PicnicYunaMotionKind.Run : PicnicYunaMotionKind.Idle,
                -0.072f + bob,
                -17f + (moving ? -3f : 0f) + tremor * 0.4f,
                -10f + tremor,
                -6f - stride * 4f,
                0.05f,
                6f,
                14f, 16f,
                -12f, -14f,
                36f + stride * 22f, -64f - Math.Max(0f, stride) * 14f, 18f,
                30f - stride * 22f, -58f - Math.Max(0f, -stride) * 14f, 14f,
                46f + stride * 8f, 52f,
                40f - stride * 8f, 48f,
                1f, 0.94f,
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

        private static PicnicYunaRigPose EvaluateMudExit(float t)
        {
            float clamped = DreamWorldMath.Clamp01(t);
            float armReach = DreamWorldMath.Lerp(94f, 36f, clamped);
            float elbowBend = DreamWorldMath.Lerp(32f, 54f, clamped);
            float torsoLean = DreamWorldMath.Lerp(-32f, -15f, clamped);
            float hips = DreamWorldMath.Lerp(-0.10f, -0.068f, clamped);
            return Reach(hips, torsoLean, armReach, armReach - 12f, 48f * (1f - clamped * 0.4f), -18f, elbowBend, elbowBend, PicnicYunaExpression.Strain);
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
