using System;
using YunaLegend.Shared.Core;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Opt-in deterministic QA Auto-Play pilot for "A Casa de Flores".
    /// Rodada A do refinamento: no Normal a saída exige flores
    /// despertadas (2/3 do total), então o piloto trabalha em duas fases:
    /// (1) coleta — conduz a Yuna às flores ainda em botão acima do piso
    /// de progresso (mesma preferência lateral dela: menor |ΔZ|, depois
    /// distância), deixando-a admirar e pular entre elas até despertar o
    /// mínimo; (2) saída — rota pelo corredor leste ao redor da ilha
    /// central, pela porta antiga e pelo jardim (contornando a fonte
    /// pelo leste) até o portão de treliça. Chamados só com acerto
    /// garantido e cooldown zerado; como o piloto chama no tick em que o
    /// relaxamento expira, ele acerta a janela do bônus rítmico (7,5 s)
    /// naturalmente. No Easy o portão não exige flores e vale só a fase
    /// de saída.
    /// </summary>
    public sealed class FlowerHouseQaPilot : IStageQaPilot<FlowerHouseSimulation, FlowerHouseInputFrame>
    {

        // Limite anti-mato (2026-12-20): a franja entre fonte e
        // canteiros fechou e todo AABB de vegetação ganhou margem;
        // a única travessia norte-sul do jardim é o anel de pedra ao
        // redor dos canteiros (segmentos escalonados, com pinch em
        // Z 53–55 onde a sebe boja) + os slots ao lado dos bancos do
        // mirante. Selo norte (2026-12-21, decisão de Sérgio): o fim
        // norte dos slots é sebe sem caminho e está selado
        // (garden_slot_seal_north_w/e) — a rota NÃO sobe mais ao
        // fundo ilustrado da treliça. O elo do bolso é a passarela
        // horizontal (aprovada por ele em 2026-12-21 16:14, regra
        // 23): do slot ela embarca no tabuleiro (eixo Z 64,6,
        // medido na máscara), cruza o canteiro do portão SOBRE a
        // estrutura entre os corrimãos e desembarca na praça da
        // espinha central, de onde alcança o bolso e o portão. O
        // selo recuou para a borda norte do tabuleiro (65,8): ao
        // norte da passarela, sebe segue inalcançável. Os POIs do
        // jardim ficam na espinha central de pedra (vão sul, pedra
        // ao norte da bacia e vão central), então a coleta usa a
        // mesma rota para alcançar o bolso norte da fonte.
        private static readonly (float X, float Z)[] GuideRoute =
        {
            ( 0.0f,  5.8f),
            (-6.6f, 11.2f),
            (-7.8f, 16.5f),
            (-2.2f, 21.6f),
            ( 0.0f, 25.0f),
            ( 0.0f, 31.0f),
            ( 0.0f, 38.0f),
            // 45.6 (não 43.3): a Yuna para 0,85 m antes da fada, e
            // a rota do anel só ativa acima de Z 42.6; de quebra o
            // piso de progresso sobe para 43.4+ e os pulos laterais
            // deixam de puxá-la de volta às flores do vão sul.
            ( 0.0f, 45.6f)
        };

        // Rota do anel oeste: vão sul → slot do lóbulo → pinch →
        // slot do banco → passarela horizontal (eixo Z 64,6) →
        // praça da espinha → bolso. Waypoints de pinch/slot e o
        // embarque no tabuleiro exigem tolerância apertada (ver
        // RouteGoal); os demais avançam por proximidade.
        private static readonly (float X, float Z)[] WestRingRoute =
        {
            // Entrada do anel: primeiro o vão sul norte (0, 45.3)
            // eleva o piso de progresso acima das flores do vão
            // (43,2), para os pulos laterais não a puxarem de volta;
            // depois o contorno pelo sul do segmento s1 (o canal
            // entre canteiro e sebe/lóbulo abre em X -7,3 a partir
            // de Z 42; mirar direto em (-7.3, 45.2) prenderia a
            // Yuna na face leste do s1).
            ( 0.0f, 45.6f),
            (-4.5f, 41.8f),
            (-7.3f, 42.0f),
            (-7.3f, 45.2f),
            (-8.2f, 46.2f),
            (-10.6f, 50.0f),
            // Norte do canal antes do pinch: a diagonal direta
            // prenderia a Yuna na face sul do s4.
            (-10.6f, 52.2f),
            (-8.85f, 53.6f),
            // Passarela oeste (2026-12-21): do pinch ela volta à
            // boca sul do tabuleiro (-10.8, 52.7) e cruza a volta
            // do canteiro SOBRE a passarela, pelo canal entre os
            // corrimãos. No trecho do arco s7 (Z 55.2–58.0) a
            // folhagem avança sobre a faixa leste do tabuleiro e o
            // canal livre aperta para o lado oeste: o waypoint do
            // meio do tabuleiro é (-11.2, 55.9), encostado no
            // corrimão oeste — nunca sobre o canteiro. A saída
            // norte funila entre o corrimão, o canto do banco e o
            // arco s8 até o slot (-11.6, 58.8).
            (-10.8f, 52.7f),
            (-11.2f, 55.9f),
            (-11.6f, 58.8f),
            (-11.8f, 60.0f),
            // Passarela horizontal oeste (2026-12-21 16:14): do
            // slot ela embarca no tabuleiro pelo ponto de embarque
            // medido (-11.75, 64.6) — centro do canal ao norte dos
            // bancos (entre a face expandida do muro, -11.86, e a
            // do canteiro, -11.64) sobre o eixo do tabuleiro —,
            // cruza o canteiro do portão sobre a estrutura, entre
            // os corrimãos (waypoints soltos no meio do tabuleiro:
            // quem a mantém no canal são os corrimãos-obstáculo),
            // desembarca na praça da espinha (-2.2, 64.6) e desce
            // ao bolso (0, 64.0). Os waypoints antigos do slot ao
            // norte do corte e sobre o backdrop saíram da rota no
            // selo (2026-12-21) e NÃO voltam: ao norte do
            // tabuleiro a sebe segue selada.
            (-11.75f, 64.6f),
            ( -8.0f, 64.6f),
            ( -4.6f, 64.6f),
            ( -2.2f, 64.6f),
            (  0.0f, 64.0f)
        };

        // Rota do slot leste (ela já está no anel leste): sobe o
        // anel até o pinch, cruza a volta do canteiro pela
        // passarela vertical leste (mesma geometria espelhada da
        // oeste), sobe pelo slot do banco até o embarque da
        // passarela horizontal leste (11.75, 64.6), cruza o
        // canteiro do portão sobre o tabuleiro e desembarca na
        // praça da espinha até o bolso — sem nunca mirar a zona
        // selada ao norte do tabuleiro nem o backdrop (os antigos
        // (11.8, 68.0) e (11.8, 71.2) saíram da rota no selo de
        // 2026-12-21 e não voltam).
        private static readonly (float X, float Z)[] EastSlotRoute =
        {
            ( 8.85f, 53.6f),
            (10.8f, 52.7f),
            (11.2f, 55.9f),
            (11.6f, 58.8f),
            (11.8f, 60.0f),
            (11.75f, 64.6f),
            ( 8.0f, 64.6f),
            ( 4.6f, 64.6f),
            ( 2.2f, 64.6f),
            ( 0.0f, 64.0f)
        };

        // Ilha central octogonal: centro (0, 16.7), meia-largura 5.67,
        // meia-profundidade 3.82. Cruzar de lado na faixa da ilha exige
        // contorno pelo sul (Z 11.2), que não eleva o piso de progresso.
        private const float IslandCenterZ = 16.7f;
        private const float IslandHalfWidth = 5.67f;
        private const float SouthCorridorZ = 11.2f;
        private const float CorridorX = 7.8f;

        // Zonas do jardim (limite anti-mato): sul da fonte (vão sul e
        // terraço), anéis laterais e bolso norte da fonte (pedra
        // entre bacia, bancos e canteiros do portão, alcançado pelo
        // vão central a partir do norte).
        private const float FountainCenterZ = 50.6f;

        // Arco de transição casa/jardim (2026-12-20): os postes do
        // pórtico em (±1,75, 29.3), expandidos pelo raio sólido,
        // ocupam X ±[0.89, 2.61] na faixa Z 28.4–30.2 e cortam as
        // diagonais prateleiras↔terraço da coleta — sem waypoint a
        // Yuna empurra o canto do poste e o alvo alterna de lado
        // até o foco expirar. A travessia da emenda é sempre pelo
        // vão central, como a GuideRoute já faz na saída.
        private const float ArchBandSouthZ = 28.4f;
        private const float ArchBandNorthZ = 30.2f;
        private const float GardenBandMinZ = 42.6f;
        private const float PocketMinZ = 54.7f;
        private const float NorthGateZ = 68.9f;

        private int _waypointIndex;
        private float _lastGirlX;
        private float _lastGirlZ;
        private float _stuckTimer;
        private float _followStuckTimer;
        private bool _detourViaSouth;
        private bool _gardenRouteActive;
        private int _gardenRouteIndex;
        private bool _gardenRouteEast;
        private bool _gardenRouteReverse;

        public void Reset()
        {
            _waypointIndex = 0;
            _lastGirlX = 0f;
            _lastGirlZ = 0f;
            _stuckTimer = 0f;
            _followStuckTimer = 0f;
            _detourViaSouth = false;
            _gardenRouteActive = false;
            _gardenRouteIndex = 0;
            _gardenRouteEast = false;
            _gardenRouteReverse = false;
        }

        public FlowerHouseInputFrame Decide(FlowerHouseSimulation run, float dt)
        {
            if (run == null || run.IsComplete)
            {
                return default;
            }

            TrackStuck(run, dt);

            bool gathering = run.AwakenedFlowerCount < run.RequiredAwakenedForExit;
            float goalX;
            float goalZ;
            if (gathering)
            {
                (goalX, goalZ) = GatherGoal(run);
            }
            else
            {
                _detourViaSouth = false;
                (goalX, goalZ) = ExitGoal(run);
            }

            // Direção do caminho a partir da Yuna até o objetivo atual.
            float tx = goalX - run.GirlX;
            float tz = goalZ - run.GirlZ;
            float tLen = (float)Math.Sqrt(tx * tx + tz * tz);
            float dirX = tLen > 0.001f ? tx / tLen : 0f;
            float dirZ = tLen > 0.001f ? tz / tLen : 1f;

            // Coleira mais longa seguindo (4,2): a fada lidera mais à
            // frente e a Yuna não perde o ciclo de foco perseguindo
            // uma fada ainda a caminho do ponto desejado (entrada do
            // canal do anel, limite anti-mato). Com a rota do jardim
            // ativa e a Yuna distraída, a fada espera já a caminho
            // do objetivo (coleira 5,5, dentro do raio de chamado):
            // no instante do chamado ela já está além do canto do
            // s1 e a janela de foco rende o trajeto inteiro.
            float leashRaw = run.GirlState == GirlHerdingState.FollowingFairy ? 4.2f
                : _gardenRouteActive ? 5.5f : 2.6f;
            // Com a rota ativa a coleira não é cortada pela distância
            // ao waypoint: a fada passa do waypoint e a Yuna a segue
            // além dele (senão ela para 0,85 m antes da fada, que
            // parou no waypoint, e o canto do s1 vira deadlock).
            float leash = _gardenRouteActive ? leashRaw : Math.Min(leashRaw, tLen);
            float desiredX = run.GirlX + dirX * leash;
            float desiredZ = run.GirlZ + dirZ * leash;

            // Passo lateral anti-canto: seguindo a fada mas sem sair do
            // lugar (face de móvel bem à frente, fada alinhada ao norte
            // ou ao sul dela), a fada voa para o lado do objetivo e um
            // pouco adiante, puxando a Yuna para fora da face; sem isso
            // o componente lateral é quase zero e ela fica empurrando
            // a face até o foco expirar.
            if (run.GirlState == GirlHerdingState.FollowingFairy && run.GirlSpeed < 0.25f && tLen > 1.5f)
            {
                _followStuckTimer += dt;
            }
            else
            {
                _followStuckTimer = 0f;
            }

            if (_followStuckTimer > 0.4f)
            {
                float side = Math.Abs(tx) > 0.3f ? Math.Sign(tx) : (run.GirlX >= 0f ? 1f : -1f);
                desiredX = run.GirlX + side * 3.2f;
                desiredZ = run.GirlZ + Math.Sign(tz) * 1.2f;
            }

            float dx = desiredX - run.FairyX;
            float dz = desiredZ - run.FairyZ;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            float moveX = len > 0.22f ? dx / len : 0f;
            float moveZ = len > 0.22f ? dz / len : 0f;

            // Chama só com acerto garantido (dentro do raio com margem) e
            // cooldown zerado: quando a Yuna está distraída ou quando o
            // foco está a ponto de expirar (renovação no último instante
            // maximiza a distância por ciclo de relaxamento). Não chama
            // enquanto ela admira uma flor ainda em botão: o despertar
            // acontece no início da admiração, mas esperar o estágio
            // subir evita desperdiçar o ciclo se ela acabou de chegar.
            bool admiringUnawakened = run.IsAdmiringFlower
                && run.ActivePoiIndex >= 0
                && run.GetFlowerBloomStage(run.ActivePoiIndex) == 0;
            bool needsCall = !admiringUnawakened
                && (run.GirlState == GirlHerdingState.Distracted
                    || run.FocusRemaining < 0.35f)
                && run.DistanceBetweenFairyAndGirl() <= run.EffectiveCallRadius * 0.85f
                && run.CallCooldownRemaining <= 0f;

            return new FlowerHouseInputFrame(moveX, moveZ, altitudeInput: 0f, callPressed: needsCall);
        }

        // Objetivo da fase de coleta: a flor em botão acima do piso que a
        // própria Yuna preferiria (menor |ΔZ|, depois distância), com
        // preferência por flores do mesmo lado da ilha ou centrais. Se a
        // flor-alvo está do outro lado da ilha, contorna pelo sul.
        private (float X, float Z) GatherGoal(FlowerHouseSimulation run)
        {
            int poiIndex = SelectGatherTarget(run);
            if (poiIndex < 0)
            {
                // Nenhuma flor em botão acima do piso (o piso relaxa no
                // Core quando não há alternativa): segue para a saída e
                // deixa os pulos dela resolverem o restante.
                return ExitGoal(run);
            }

            FlowerPoiSpec poi = run.Layout.FlowerPois[poiIndex];

            // Travessia do arco: com a rota do jardim inativa e a
            // emenda entre a Yuna e a flor-alvo, guia pelo vão
            // central do pórtico — (0, 31) rumo ao norte (o mesmo
            // ponto da GuideRoute) ou (0, 27.4) rumo ao sul — até
            // ela sair da faixa dos postes; daí o alvo volta a ser
            // a flor (e a rota do jardim, se for o caso).
            if (!_gardenRouteActive && NeedsArchCrossing(run, poi))
            {
                return run.GirlZ < ArchBandNorthZ ? (0f, 31.0f) : (0f, 27.4f);
            }

            if (NeedsIslandDetour(run, poi))
            {
                _detourViaSouth = true;
            }

            if (NeedsGardenRoute(run, poi) && !_gardenRouteActive)
            {
                StartGardenRoute(run, poi.Z < PocketMinZ);
            }

            if (_gardenRouteActive)
            {
                if (!NeedsGardenRoute(run, poi))
                {
                    _gardenRouteActive = false;
                }
                else
                {
                    return GardenRouteGoal(run);
                }
            }

            return (poi.X, poi.Z);
        }

        // Ativa a rota do jardim escolhendo a lista pela zona da
        // Yuna e o índice inicial pelo waypoint à frente dela (ela
        // pode já estar no meio do anel).
        private void StartGardenRoute(FlowerHouseSimulation run, bool reverse)
        {
            _gardenRouteActive = true;
            _gardenRouteEast = run.GirlX > 8f;
            _gardenRouteReverse = reverse;
            var route = _gardenRouteEast ? EastSlotRoute : WestRingRoute;
            _gardenRouteIndex = 0;
            if (!reverse && (run.GirlZ >= 46.2f || run.GirlX < -6f))
            {
                // Já dentro do anel/canal: entra pelo waypoint à
                // frente (a partir do índice 2 no canal oeste, para
                // não voltar ao vão sul). Na zona de entrada
                // (Z < 46.2, fora do canal) começa do índice 0 para
                // contornar o s1 pelo sul.
                int startAt = !_gardenRouteEast && run.GirlX < -6f ? 2 : 0;
                for (int i = startAt; i < route.Length; i++)
                {
                    if (route[i].Z >= run.GirlZ - 1f)
                    {
                        _gardenRouteIndex = i;
                        break;
                    }

                    _gardenRouteIndex = route.Length - 1;
                }
            }
        }

        // Rota do jardim em waypoints (limite anti-mato): segue a
        // lista da zona atual (anel oeste, slot leste ou o reverso
        // bolso→sul) até o último waypoint; daí o objetivo volta a
        // ser a flor/saída. Waypoints de pinch e slot (índices
        // marcados) só avançam com a Yuna a <= 1,1 m, para ela entrar
        // alinhada nos vãos estreitos; os demais usam 2,4 m.
        private (float X, float Z) GardenRouteGoal(FlowerHouseSimulation run)
        {
            var route = _gardenRouteEast ? EastSlotRoute : WestRingRoute;
            if (_gardenRouteReverse)
            {
                int revIndex = route.Length - 1 - _gardenRouteIndex;
                if (revIndex < 0)
                {
                    _gardenRouteActive = false;
                    return (run.GirlX, run.GirlZ);
                }

                var revWp = route[revIndex];
                if (ReachedWaypoint(run, revWp, revIndex))
                {
                    _gardenRouteIndex++;
                    revIndex--;
                    if (revIndex < 0)
                    {
                        _gardenRouteActive = false;
                        return (0f, 43.3f);
                    }

                    revWp = route[revIndex];
                }

                return revWp;
            }

            if (_gardenRouteIndex >= route.Length)
            {
                _gardenRouteActive = false;
                return (run.GirlX, run.GirlZ);
            }

            // Regressão do vão central: com o objetivo já no bolso
            // (0, 64), se a Yuna está ao norte dos postes mas fora
            // do vão entre eles, volta ao waypoint norte para
            // alinhar a descida pelo vão.
            if (!_gardenRouteEast && _gardenRouteIndex == route.Length - 1
                && run.GirlZ > 68.9f && Math.Abs(run.GirlX) > 2f)
            {
                _gardenRouteIndex--;
            }

            // (Os dois atalhos da antiga travessia do backdrop —
            // o salto "já ao norte dos postes" e o alvo
            // intermediário (-6.5, 71.6) sobre a faixa ilustrada —
            // foram removidos em 2026-12-21 com o selo norte:
            // nenhum alvo pode projetar para dentro da zona
            // selada nem do backdrop.)

            // Regressão do bolso: se um pulo lateral devolveu a Yuna
            // ao bolso entre fonte e s1/s2 (faces leste dos
            // segmentos), volta ao waypoint de escape pelo sul
            // (-4.5, 41.8) — mirar no canal dali desliza devagar
            // demais pela face e o foco expira antes do canto.
            if (!_gardenRouteEast && _gardenRouteIndex > 1
                && run.GirlX > -4.6f && run.GirlZ > 42.4f && run.GirlZ < 47f)
            {
                _gardenRouteIndex = 1;
            }

            var wp = route[_gardenRouteIndex];
            if (ReachedWaypoint(run, wp, _gardenRouteIndex))
            {
                _gardenRouteIndex++;
                if (_gardenRouteIndex >= route.Length)
                {
                    _gardenRouteActive = false;
                    return (run.GirlX, run.GirlZ);
                }

                wp = route[_gardenRouteIndex];
            }

            return wp;
        }

        private static bool ReachedWaypoint(FlowerHouseSimulation run, (float X, float Z) wp, int index)
        {
            float dx = wp.X - run.GirlX;
            float dz = wp.Z - run.GirlZ;
            float distSq = dx * dx + dz * dz;
            // Pinch do anel (Z 53–55), slots dos bancos e o vão sul
            // norte (0, 45.6 — eleva o piso de progresso): tolerância
            // apertada para alinhar a entrada nos vãos estreitos.
            // (O antigo waypoint do slot norte (-11.8, 71.6), que
            // ficava solto sobre o backdrop, saiu da rota com o
            // selo de 2026-12-21.)
            bool tight = (Math.Abs(wp.X) > 11f && wp.Z < 71f)
                || Math.Abs(Math.Abs(wp.X) - 8.85f) < 0.01f
                || Math.Abs(Math.Abs(wp.X) - 10.6f) < 0.01f
                // Boca sul das passarelas (±10.8, 52.7): apertado
                // para ela alinhar no eixo do tabuleiro antes de
                // entrar no canal entre corrimãos.
                || Math.Abs(Math.Abs(wp.X) - 10.8f) < 0.01f
                || (Math.Abs(wp.X) < 0.01f && wp.Z > 71f)
                || (Math.Abs(wp.X) < 0.01f && wp.Z > 45f && wp.Z < 46f);
            // Escape do bolso (-4.5, 41.8): só avança depois de
            // contornar o canto SE do s1, senão a rota mira no
            // canal com a Yuna ainda presa na face leste.
            bool escape = Math.Abs(wp.X + 4.5f) < 0.01f && Math.Abs(wp.Z - 41.8f) < 0.01f;
            // Waypoints do pinch: tolerância 0,5 para a Yuna estar
            // dentro do vão (e ao norte da sebe) antes de avançar.
            bool pinch = Math.Abs(Math.Abs(wp.X) - 8.85f) < 0.01f;
            float tol = escape || pinch ? 0.5f : tight ? 1.1f : 2.4f;
            return distSq <= tol * tol;
        }

        private static int SelectGatherTarget(FlowerHouseSimulation run)
        {
            int bestIndex = FindGatherTarget(run, sameSideOnly: true);
            if (bestIndex < 0)
            {
                bestIndex = FindGatherTarget(run, sameSideOnly: false);
            }

            return bestIndex;
        }

        private static int FindGatherTarget(FlowerHouseSimulation run, bool sameSideOnly)
        {
            int bestIndex = -1;
            float bestAbsDz = float.MaxValue;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < run.Layout.FlowerPois.Count; i++)
            {
                if (run.GetFlowerBloomStage(i) > 0)
                {
                    continue;
                }

                FlowerPoiSpec poi = run.Layout.FlowerPois[i];
                if (poi.Z < run.ProgressFloorZ)
                {
                    continue;
                }

                bool centerPoi = Math.Abs(poi.X) <= IslandHalfWidth + 0.6f;
                bool sameSide = centerPoi || (run.GirlX < 0f) == (poi.X < 0f);
                if (sameSideOnly && !sameSide)
                {
                    continue;
                }

                float dx = poi.X - run.GirlX;
                float dz = poi.Z - run.GirlZ;
                float absDz = Math.Abs(dz);
                float distSq = dx * dx + dz * dz;
                bool better = absDz < bestAbsDz - 1e-4f
                    || (Math.Abs(absDz - bestAbsDz) <= 1e-4f && distSq < bestDistSq - 1e-4f);
                if (better)
                {
                    bestAbsDz = absDz;
                    bestDistSq = distSq;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        // A emenda do arco separa a Yuna da flor quando um está ao
        // sul da faixa dos postes e o outro ao norte. Rumo ao sul a
        // guarda só vale até a boca do jardim (Z < 44): mais ao
        // norte, quem traz a Yuna de volta é a rota do jardim.
        private static bool NeedsArchCrossing(FlowerHouseSimulation run, FlowerPoiSpec poi)
        {
            if (poi.Z > ArchBandNorthZ && run.GirlZ < ArchBandNorthZ)
            {
                return true;
            }

            return poi.Z < ArchBandSouthZ
                && run.GirlZ > ArchBandSouthZ
                && run.GirlZ < GardenBandMinZ + 1.4f;
        }

        private static bool NeedsIslandDetour(FlowerHouseSimulation run, FlowerPoiSpec poi)
        {
            bool oppositeSides = (run.GirlX < 0f) != (poi.X < 0f) && Math.Abs(poi.X) > IslandHalfWidth;
            bool girlInIslandBand = run.GirlZ > IslandCenterZ - 5.5f && run.GirlZ < IslandCenterZ + 5.5f;
            bool poiInIslandBand = poi.Z > IslandCenterZ - 5.5f && poi.Z < IslandCenterZ + 5.5f;
            return oppositeSides && girlInIslandBand && poiInIslandBand;
        }

        // A rota do jardim é necessária quando a flor-alvo e a Yuna
        // estão em zonas separadas pela barreira fonte+canteiros:
        // bolso norte (Z >= 54.7) de um lado, sul/anel do outro; ou
        // anel leste isolado (só sai pelo slot leste, até o corte).
        private static bool NeedsGardenRoute(FlowerHouseSimulation run, FlowerPoiSpec poi)
        {
            bool poiInPocket = poi.Z >= PocketMinZ;
            bool girlInPocket = run.GirlZ >= PocketMinZ && Math.Abs(run.GirlX) < 4.5f;
            bool girlNorth = run.GirlZ >= NorthGateZ;
            bool girlEastRing = run.GirlX > 8f && run.GirlZ > GardenBandMinZ && run.GirlZ < NorthGateZ;
            if (poiInPocket && !girlInPocket && !girlNorth)
            {
                return true;
            }

            if (!poiInPocket && poi.Z > GardenBandMinZ && (girlInPocket || girlNorth))
            {
                return true;
            }

            return girlEastRing && !poiInPocket;
        }

        // Objetivo da fase de saída: rota fixa pela casa (GuideRoute)
        // e, no jardim, a rota do anel oeste até o portão. Dentro do
        // bolso norte ou ao norte dos postes, a saída é direta pelo
        // vão central. No anel leste, sobe pelo slot leste.
        private (float X, float Z) ExitGoal(FlowerHouseSimulation run)
        {
            // Bolso de verdade: ao sul dos postes (Z < 68.14) ou já
            // no vão entre eles (|X| < 1.79); encostada na face
            // oeste do poste ela ainda precisa da rota. Norte: só
            // acima dos postes (Z > 70.86).
            bool inPocket = run.GirlZ >= PocketMinZ && Math.Abs(run.GirlX) < 4.5f
                && (run.GirlZ < 68.14f || Math.Abs(run.GirlX) < 1.79f);
            // Margem acima da face norte dos postes (70.86): no
            // plano exato da face o Z oscila e o objetivo flipava
            // entre rota e saída direta.
            bool north = run.GirlZ > 71.2f;
            if (inPocket || north)
            {
                _gardenRouteActive = false;
                return (0f, 70.0f);
            }

            // Rota ativa persiste mesmo se a Yuna desce abaixo da
            // faixa do jardim contornando o canto do s1 (Z 41,8):
            // abandonar a rota ali a mandaria de volta ao vão sul.
            if (run.GirlZ > GardenBandMinZ || _gardenRouteActive)
            {
                if (!_gardenRouteActive)
                {
                    StartGardenRoute(run, false);
                }

                var goal = GardenRouteGoal(run);
                if (!_gardenRouteActive)
                {
                    return (0f, 70.0f);
                }

                return goal;
            }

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

            return GuideRoute[_waypointIndex];
        }

        // Se a Yuna fica sem se deslocar distraída (ex.: empurrando a face
        // da ilha ou da fonte a caminho de uma flor do outro lado), força
        // o contorno da zona onde ela está na próxima decisão de coleta.
        private void TrackStuck(FlowerHouseSimulation run, float dt)
        {
            float dx = run.GirlX - _lastGirlX;
            float dz = run.GirlZ - _lastGirlZ;
            float movedSq = dx * dx + dz * dz;
            _lastGirlX = run.GirlX;
            _lastGirlZ = run.GirlZ;

            bool tryingToMove = run.GirlState == GirlHerdingState.Distracted && !run.IsAdmiringFlower;
            if (tryingToMove && movedSq < 0.0025f)
            {
                _stuckTimer += dt;
                if (_stuckTimer >= 1.2f)
                {
                    if (run.GirlZ > GardenBandMinZ)
                    {
                        // Com a rota já ativa, não reinicia: a Yuna
                        // pode estar só encostada num canto esperando
                        // o chamado; reiniciar voltaria ao vão sul.
                        if (!_gardenRouteActive)
                        {
                            StartGardenRoute(run, run.GirlZ >= PocketMinZ && Math.Abs(run.GirlX) < 4.5f);
                        }
                    }
                    else
                    {
                        _detourViaSouth = true;
                    }

                    _stuckTimer = 0f;
                }
            }
            else
            {
                _stuckTimer = 0f;
            }
        }
    }
}
