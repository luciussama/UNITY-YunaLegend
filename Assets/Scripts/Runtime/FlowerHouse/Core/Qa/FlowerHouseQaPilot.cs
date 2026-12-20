using System;
using YunaLegend.Shared.Core;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Opt-in deterministic QA Auto-Play pilot for "A Casa de Flores".
    /// Guides Nanda along the obstacle-free conservatory aisle around the central octagonal island
    /// to the North Exit (0, 32.8). Rodada 2: no Normal o chamado que acerta
    /// consome 20 s de cooldown e qualquer flor distrai a Yuna, então o
    /// piloto trabalha em ciclos — chama de perto (acerto garantido),
    /// conduz durante o foco, e durante o cooldown fica posicionado logo à
    /// frente da Yuna no caminho para chamar de novo assim que zerar.
    /// </summary>
    public sealed class FlowerHouseQaPilot : IStageQaPilot<FlowerHouseSimulation, FlowerHouseInputFrame>
    {
        private static readonly (float X, float Z)[] GuideRoute =
        {
            ( 0.0f,  5.8f),
            ( 6.6f, 11.2f),
            ( 7.8f, 16.5f),
            ( 2.2f, 21.6f),
            ( 0.0f, 25.0f),
            ( 0.0f, 27.9f)
        };

        private int _waypointIndex;

        public void Reset()
        {
            _waypointIndex = 0;
        }

        public FlowerHouseInputFrame Decide(FlowerHouseSimulation run, float dt)
        {
            if (run == null || run.IsComplete)
            {
                return default;
            }

            // Advance waypoint cleanly when Yuna reaches or passes it
            while (_waypointIndex < GuideRoute.Length - 1)
            {
                var wp = GuideRoute[_waypointIndex];
                float gdx = wp.X - run.GirlX;
                float gdz = wp.Z - run.GirlZ;
                float distSq = gdx * gdx + gdz * gdz;
                if (distSq <= 2.6f * 2.6f || (run.GirlZ >= wp.Z + 0.6f && Math.Abs(gdx) <= 3.6f))
                {
                    _waypointIndex++;
                }
                else
                {
                    break;
                }
            }

            var target = GuideRoute[_waypointIndex];
            float distToGirl = run.DistanceBetweenFairyAndGirl();

            // Direção do caminho a partir da Yuna até o waypoint atual.
            float tx = target.X - run.GirlX;
            float tz = target.Z - run.GirlZ;
            float tLen = (float)Math.Sqrt(tx * tx + tz * tz);
            float dirX = tLen > 0.001f ? tx / tLen : 0f;
            float dirZ = tLen > 0.001f ? tz / tLen : 1f;

            float desiredX;
            float desiredZ;

            if (run.GirlState == GirlHerdingState.FollowingFairy)
            {
                // Conduzindo: fada à frente na direção do objetivo, perto o
                // bastante para o foco decair na taxa normal (<= FarFairyDistance)
                // e longe o bastante para a Yuna avançar sem parar no raio de parada.
                float leash = Math.Min(3.2f, tLen);
                desiredX = run.GirlX + dirX * leash;
                desiredZ = run.GirlZ + dirZ * leash;
            }
            else
            {
                // Distraída (admirando ou a caminho de uma flor): a fada se
                // posiciona logo à frente da Yuna no caminho, dentro do
                // raio do chamado, pronta para chamar quando o cooldown
                // zerar — o chamado precisa acertar para não desperdiçar o ciclo.
                float leash = Math.Min(2.6f, tLen);
                desiredX = run.GirlX + dirX * leash;
                desiredZ = run.GirlZ + dirZ * leash;
            }

            float dx = desiredX - run.FairyX;
            float dz = desiredZ - run.FairyZ;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            float moveX = len > 0.22f ? dx / len : 0f;
            float moveZ = len > 0.22f ? dz / len : 0f;

            // Chama só com acerto garantido (dentro do raio com margem) e
            // cooldown zerado: quando a Yuna está distraída ou quando o
            // foco está a ponto de expirar (renovação no último instante
            // maximiza a distância por ciclo de cooldown).
            bool needsCall = (run.GirlState == GirlHerdingState.Distracted
                    || run.FocusRemaining < 0.35f)
                && distToGirl <= run.EffectiveCallRadius * 0.85f
                && run.CallCooldownRemaining <= 0f;

            return new FlowerHouseInputFrame(moveX, moveZ, altitudeInput: 0f, callPressed: needsCall);
        }
    }
}
