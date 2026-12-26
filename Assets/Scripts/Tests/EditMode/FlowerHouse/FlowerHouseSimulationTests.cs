using System;
using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.FlowerHouse.Core;
using YunaLegend.Shared.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    [TestFixture]
    public sealed class FlowerHouseSimulationTests
    {
        [Test]
        public void DefaultLayout_ConservatoryPlusGarden_ExitAtTrellisGate()
        {
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            float width = layout.MaxX - layout.MinX;
            float depth = layout.MaxZ - layout.MinZ;

            Assert.That(width, Is.EqualTo(25.2f).Within(0.1f));
            // Rodada B: conservatório (Z 1.2–28.15) + jardim até o portão.
            Assert.That(depth, Is.EqualTo(71.3f).Within(0.1f));
            Assert.That(layout.MaxZ, Is.EqualTo(72.5f).Within(0.05f));
            Assert.That(layout.ExitZ, Is.EqualTo(70.0f).Within(0.05f));
            Assert.That(layout.FlowerPois.Count, Is.EqualTo(20));
            Assert.That(layout.Obstacles.Count, Is.GreaterThanOrEqualTo(6));
        }

        [Test]
        public void DefaultLayout_GardenHasEightNewFlowersFountainAndInsects()
        {
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            var sim = new FlowerHouseSimulation(layout);

            int gardenPois = 0;
            int gardenInsectPois = 0;
            int insectPois = 0;
            foreach (FlowerPoiSpec poi in layout.FlowerPois)
            {
                if (poi.Id.StartsWith("poi_garden_"))
                {
                    gardenPois++;
                    if (poi.HasInsects)
                    {
                        gardenInsectPois++;
                    }
                }

                if (poi.HasInsects)
                {
                    insectPois++;
                }
            }

            Assert.That(gardenPois, Is.EqualTo(8), "O jardim traz 8 flores novas (total 20).");
            Assert.That(gardenInsectPois, Is.EqualTo(4),
                "As raras do arco norte e do mirante guardam insetinhos.");
            Assert.That(insectPois, Is.EqualTo(6),
                "Insetinhos: 2 da galeria norte + 4 do jardim.");
            Assert.That(sim.TotalFlowerCount, Is.EqualTo(20));
            Assert.That(sim.RequiredAwakenedForExit, Is.EqualTo(14),
                "Portão de saída da Rodada B: 14 de 20 flores despertadas.");

            // Fonte assimétrica (correção do vão sul, 2026-12-20):
            // 3 caixas cobrindo o círculo pintado da bacia (raio
            // 4,31): caixa central com a face sul em Z 46,5 e caixas
            // laterais recuadas, liberando os cantos de pedra onde a
            // navegação runtime prendia.
            var fountainBoxes = new List<FlowerHouseObstacleSpec>();
            foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
            {
                if (obs.Id.StartsWith("garden_fountain"))
                {
                    fountainBoxes.Add(obs);
                    Assert.That(obs.BlocksFairyFlight, Is.False,
                        "A fonte é obstáculo baixo: a fada voa por cima.");
                }

                if (obs.Id == "garden_fountain")
                {
                    Assert.That(obs.HalfWidth, Is.EqualTo(2.6f).Within(0.01f),
                        "Caixa central da fonte: largura do miolo do círculo.");
                    Assert.That(obs.HalfDepth, Is.EqualTo(4.31f).Within(0.01f),
                        "Caixa central vai de borda a borda do círculo pintado (raio 4,31).");
                }
            }

            Assert.That(fountainBoxes.Count, Is.EqualTo(3),
                "A fonte do jardim tem 3 caixas de colisão (círculo aproximado).");
            for (int step = 0; step < 72; step++)
            {
                double angle = step * Math.PI / 36.0;
                float px = (float)Math.Cos(angle) * 4.31f;
                float pz = 50.6f + (float)Math.Sin(angle) * 4.31f;
                bool covered = false;
                foreach (FlowerHouseObstacleSpec box in fountainBoxes)
                {
                    if (Math.Abs(px - box.CenterX) <= box.HalfWidth + 0.01f
                        && Math.Abs(pz - box.CenterZ) <= box.HalfDepth + 0.01f)
                    {
                        covered = true;
                        break;
                    }
                }

                Assert.That(covered, Is.True,
                    $"Ponto do círculo da bacia ({px:F2}, {pz:F2}) fora das caixas da fonte.");
            }

            // Limite anti-mato (2026-12-20): canteiros em arco em
            // segmentos com borda interna ±4.35 (franja fechada),
            // sebes, canteiros do portão, terraço e postes são
            // obstáculos de vegetação; os POIs do jardim têm stands
            // na espinha central de pedra.
            string[] collisionIds =
            {
                "garden_arc_e_s1", "garden_arc_e_s5", "garden_arc_e_s9",
                "garden_arc_w_s1", "garden_arc_w_s5", "garden_arc_w_s8",
                "garden_hedge_e_h1", "garden_hedge_e_h5", "garden_hedge_w_h1",
                "garden_gate_bed_w", "garden_gate_bed_e",
                "garden_terrace_cluster_w", "garden_terrace_cluster_e",
                "garden_terrace_lobe_w", "garden_terrace_lobe_e",
                "garden_terrace_pots_w", "garden_terrace_pots_e",
                "garden_lantern_south_w", "garden_lantern_south_e",
                "garden_candle_north_w", "garden_candle_north_e",
                "garden_gate_post_w", "garden_gate_post_e"
            };
            foreach (string id in collisionIds)
            {
                bool found = false;
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    if (obs.Id == id)
                    {
                        found = true;
                        if (!id.StartsWith("garden_gate_post"))
                        {
                            Assert.That(obs.BlocksFairyFlight, Is.False,
                                $"{id} é obstáculo baixo: a fada voa por cima.");
                        }
                    }
                }

                Assert.That(found, Is.True, $"Obstáculo de colisão {id} presente no layout.");
            }

            // Franja fechada: toda borda interna de segmento de arco
            // encosta na bacia (±4.35; bacia pintada ±4.31).
            foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
            {
                if (obs.Id.StartsWith("garden_arc_"))
                {
                    float innerEdge = Math.Abs(obs.CenterX) - obs.HalfWidth;
                    Assert.That(innerEdge, Is.EqualTo(4.35f).Within(0.01f),
                        $"{obs.Id}: borda interna do arco fechada contra a bacia.");
                    Assert.That(obs.IsVegetation, Is.True, $"{obs.Id} é vegetação.");
                }
            }

            foreach (FlowerPoiSpec poi in layout.FlowerPois)
            {
                if (poi.Id == "poi_garden_arc_south_w" || poi.Id == "poi_garden_arc_south_e")
                {
                    Assert.That(Math.Abs(poi.X), Is.EqualTo(2.6f).Within(0.01f));
                    Assert.That(poi.Z, Is.EqualTo(43.2f).Within(0.01f),
                        $"{poi.Id} fica no vão sul de pedra, de frente para o arco.");
                }
                else if (poi.Id == "poi_garden_arc_north_w" || poi.Id == "poi_garden_arc_north_e")
                {
                    Assert.That(Math.Abs(poi.X), Is.EqualTo(2.6f).Within(0.01f));
                    Assert.That(poi.Z, Is.EqualTo(58.15f).Within(0.01f),
                        $"{poi.Id} fica no avental de pedra ao norte do canteiro de lírios (revisão chão-somente: o stand antigo em 55,8 caía dentro do canteiro pintado).");
                }
                else if (poi.Id == "poi_garden_bench_w" || poi.Id == "poi_garden_bench_e")
                {
                    Assert.That(Math.Abs(poi.X), Is.EqualTo(1.9f).Within(0.01f));
                    Assert.That(poi.Z, Is.EqualTo(58.2f).Within(0.01f),
                        $"{poi.Id} fica na pedra central antes do portão.");
                }
                else if (poi.Id == "poi_garden_terrace_w" || poi.Id == "poi_garden_terrace_e")
                {
                    Assert.That(Math.Abs(poi.X), Is.EqualTo(7.8f).Within(0.01f));
                    Assert.That(poi.Z, Is.EqualTo(31.9f).Within(0.01f),
                        $"{poi.Id} fica na pedra ao sul dos aglomerados do terraço.");
                }
            }
        }

        [Test]
        public void DefaultLayout_EveryPoiHasReachableStandPointOutsideObstacles()
        {
            // Limite anti-mato (2026-12-20): stands 100% sobre pedra.
            // Para cada POI: (1) centro >= 1,3 m de qualquer borda de
            // AABB de vegetação; (2) o disco de stand (centro +/-
            // standRadius) não intersecta AABB de vegetação expandido
            // pelo raio sólido (GirlRadius + 0.08, o do empurrão no
            // caminho NavMesh); (3) existe ponto de stand alcançável
            // fora de todos os AABBs expandidos.
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            float solidRadius = FlowerHouseSimulation.GirlRadius + 0.08f;

            bool InsideExpanded(float x, float z, FlowerHouseObstacleSpec obs)
            {
                return Math.Abs(x - obs.CenterX) < obs.HalfWidth + solidRadius
                    && Math.Abs(z - obs.CenterZ) < obs.HalfDepth + solidRadius;
            }

            float DistanceToAabb(float x, float z, FlowerHouseObstacleSpec obs)
            {
                float dx = Math.Max(Math.Abs(x - obs.CenterX) - obs.HalfWidth, 0f);
                float dz = Math.Max(Math.Abs(z - obs.CenterZ) - obs.HalfDepth, 0f);
                return (float)Math.Sqrt(dx * dx + dz * dz);
            }

            foreach (FlowerPoiSpec poi in layout.FlowerPois)
            {
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    Assert.That(InsideExpanded(poi.X, poi.Z, obs), Is.False,
                        $"Centro de {poi.Id} dentro do AABB expandido de {obs.Id}.");
                    if (obs.IsVegetation)
                    {
                        float dist = DistanceToAabb(poi.X, poi.Z, obs);
                        Assert.That(dist, Is.GreaterThanOrEqualTo(1.3f - 1e-4f),
                            $"Centro de {poi.Id} a {dist:F2} m da vegetação {obs.Id} (< 1,3 m).");
                        Assert.That(dist, Is.GreaterThanOrEqualTo(poi.StandRadius + solidRadius - 1e-4f),
                            $"Disco de stand de {poi.Id} intersecta {obs.Id} expandido.");
                    }
                }

                bool reachable = false;
                for (int angleStep = 0; angleStep < 64 && !reachable; angleStep++)
                {
                    double angle = angleStep * Math.PI / 32.0;
                    for (int ring = 0; ring <= 4 && !reachable; ring++)
                    {
                        float r = poi.StandRadius * ring / 4f;
                        float px = poi.X + (float)Math.Cos(angle) * r;
                        float pz = poi.Z + (float)Math.Sin(angle) * r;
                        if (px < layout.MinX + solidRadius || px > layout.MaxX - solidRadius
                            || pz < layout.MinZ + solidRadius || pz > layout.MaxZ - solidRadius)
                        {
                            continue;
                        }

                        bool blocked = false;
                        foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                        {
                            if (InsideExpanded(px, pz, obs))
                            {
                                blocked = true;
                                break;
                            }
                        }

                        reachable = !blocked;
                    }
                }

                Assert.That(reachable, Is.True,
                    $"{poi.Id} precisa de um ponto de stand alcançável fora dos obstáculos.");
            }
        }

        [Test]
        public void DefaultLayout_VegetationLimitSweep_NoWalkablePointInsidePaintedFoliage()
        {
            // Limite anti-mato (2026-12-20), varredura da grade
            // jogável (passo 0,5 m): nenhum ponto onde o centro da
            // Yuna pode estar (fora de todos os AABBs expandidos pelo
            // raio sólido e dentro dos limites) cai dentro da área de
            // vegetação pintada, aproximada pelo AABB de vegetação
            // encolhido pela margem de 0,5 m. Ou seja: margem +
            // raio garantem que o sprite nunca fica sobre folhagem.
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            float solidRadius = FlowerHouseSimulation.GirlRadius + 0.08f;
            const float vegetationMargin = 0.5f;

            bool InsideExpanded(float x, float z, FlowerHouseObstacleSpec obs, float expand)
            {
                return Math.Abs(x - obs.CenterX) < obs.HalfWidth + expand
                    && Math.Abs(z - obs.CenterZ) < obs.HalfDepth + expand;
            }

            int walkable = 0;
            for (float z = layout.MinZ + 0.25f; z <= layout.MaxZ - 0.25f; z += 0.5f)
            {
                for (float x = layout.MinX + 0.25f; x <= layout.MaxX - 0.25f; x += 0.5f)
                {
                    if (x < layout.MinX + solidRadius + 0.35f || x > layout.MaxX - solidRadius - 0.35f
                        || z < layout.MinZ + solidRadius + 0.35f || z > layout.MaxZ - solidRadius - 0.35f)
                    {
                        continue;
                    }

                    bool blocked = false;
                    foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                    {
                        if (InsideExpanded(x, z, obs, solidRadius))
                        {
                            blocked = true;
                            break;
                        }
                    }

                    if (blocked)
                    {
                        continue;
                    }

                    walkable++;
                    foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                    {
                        if (!obs.IsVegetation)
                        {
                            continue;
                        }

                        Assert.That(InsideExpanded(x, z, obs, -vegetationMargin), Is.False,
                            $"Ponto alcançável ({x:F1}, {z:F1}) dentro da folhagem pintada de {obs.Id}.");
                    }
                }
            }

            Assert.That(walkable, Is.GreaterThan(1000),
                "A varredura precisa cobrir a área jogável de verdade.");
        }

        [Test]
        public void DefaultLayout_FloorOnlySweep_NoWalkablePointInsideMeasuredNonFloor()
        {
            // Revisão chão-somente (2026-12-21, ordem de Sérgio: a
            // Yuna anda na fase inteira só onde tem chão de verdade).
            // O anti-mato anterior só provava "fora da folhagem
            // pintada"; esta varredura prova o critério novo: todo
            // ponto alcançável (grade 0,5 m, mesmo critério da
            // varredura anti-mato) está fora de TODAS as regiões de
            // não-chão medidas nas artes nesta revisão e codificadas
            // em NonFloorRegions — solo/grama de canteiro, terra,
            // bojos de plantas e o fundo ilustrado da treliça, não
            // só folhagem. As regiões antigas (canteiros, ilha,
            // bacia) já nasceram como obstáculos e seguem cobertas
            // pela varredura anti-mato e pelos testes de stands.
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            Assert.That(layout.NonFloorRegions, Is.Not.Null,
                "O layout padrão precisa declarar as regiões de não-chão medidas.");
            Assert.That(layout.NonFloorRegions.Count, Is.GreaterThanOrEqualTo(14),
                "A revisão mediu 14 regiões de não-chão (7 por lado); com a volta partida nas passarelas são 16 (8 por lado); com o selo norte dos slots (2026-12-21) são 18 (9 por lado).");
            float solidRadius = FlowerHouseSimulation.GirlRadius + 0.08f;

            bool InsideExpanded(float x, float z, FlowerHouseObstacleSpec obs, float expand)
            {
                return Math.Abs(x - obs.CenterX) < obs.HalfWidth + expand
                    && Math.Abs(z - obs.CenterZ) < obs.HalfDepth + expand;
            }

            // Cobertura: cada região está contida em algum obstáculo
            // (é o obstáculo que assa o NavMesh e empurra no modelo
            // puro — sem cobertura, a região seria só documentação).
            foreach (FlowerHouseObstacleSpec region in layout.NonFloorRegions)
            {
                bool covered = false;
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    bool containsX = Math.Abs(obs.CenterX - region.CenterX) + region.HalfWidth <= obs.HalfWidth + 1e-4f;
                    bool containsZ = Math.Abs(obs.CenterZ - region.CenterZ) + region.HalfDepth <= obs.HalfDepth + 1e-4f;
                    if (containsX && containsZ)
                    {
                        covered = true;
                        break;
                    }
                }

                Assert.That(covered, Is.True,
                    $"Região de não-chão {region.Id} sem obstáculo cobrindo-a.");
            }

            int walkable = 0;
            for (float z = layout.MinZ + 0.25f; z <= layout.MaxZ - 0.25f; z += 0.5f)
            {
                for (float x = layout.MinX + 0.25f; x <= layout.MaxX - 0.25f; x += 0.5f)
                {
                    if (x < layout.MinX + solidRadius + 0.35f || x > layout.MaxX - solidRadius - 0.35f
                        || z < layout.MinZ + solidRadius + 0.35f || z > layout.MaxZ - solidRadius - 0.35f)
                    {
                        continue;
                    }

                    bool blocked = false;
                    foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                    {
                        if (InsideExpanded(x, z, obs, solidRadius))
                        {
                            blocked = true;
                            break;
                        }
                    }

                    if (blocked)
                    {
                        continue;
                    }

                    walkable++;
                    foreach (FlowerHouseObstacleSpec region in layout.NonFloorRegions)
                    {
                        Assert.That(InsideExpanded(x, z, region, 0f), Is.False,
                            $"Ponto alcançável ({x:F1}, {z:F1}) dentro do não-chão medido {region.Id}: caminhável precisa implicar chão.");
                    }
                }
            }

            Assert.That(walkable, Is.GreaterThan(1000),
                "A varredura precisa cobrir a área jogável de verdade.");
        }

        [Test]
        public void DefaultLayout_SlotNorthSealed_NoWalkablePointNorthOfMeasuredCut()
        {
            // Selo norte dos slots (decisão de Sérgio, 2026-12-21,
            // fechando as dúvidas D1/G1 da auditoria): vendo o
            // quadro da captura refO — a Yuna no fim norte do slot
            // oeste, encostada na treliça — ele decidiu: ali não há
            // caminho nem estrutura que justifique a subida; o
            // trecho é sebe e fica INACESSÍVEL. Corte MEDIDO na
            // máscara da auditoria (mask_mundo_classes.npy, grade
            // 0,05 m), por componente, no canal livre de cada slot
            // (oeste X [-12.3, -11.0]; leste espelhado):
            //   - o último trecho contínuo de CHÃO atravessando o
            //     canal mede 1,30 m (oeste) e 1,25–1,30 m (leste)
            //     em Z 64,25–64,75;
            //   - de Z 65,0 em diante o maior trecho contínuo de
            //     chão no canal é <= 0,30 m (respingos da borda de
            //     pedra do canteiro do portão e da base do muro —
            //     menos que o diâmetro dela) e some em Z 66,5;
            //   - de Z 68,6 o canal é FUNDO (o backdrop já selava).
            // Corte: Z = 65,0 nos dois lados (SlotNorthSealCutZ do
            // layout). Este teste trava: (1) a geometria do selo —
            // região e obstáculo gêmeos, até a face sul do
            // backdrop; (2) NENHUM ponto caminhável (critério da
            // varredura de chão, grade 0,25 m) ao norte do selo
            // nas bandas dos corredores, incluindo as franjas do
            // canteiro do portão e do backdrop; (3) a passagem do
            // slot ao sul do corte segue aberta; (4) nenhum stand
            // de POI cai no selo — os mais ao norte (arco norte,
            // Z 58,15; bancos, Z 58,2) ficam ao sul do corte, logo
            // o piso de progresso e a válvula de liberação não
            // dependem de nada na zona selada.
            //
            // Revogação das passarelas (2026-12-21 17:21): com os
            // dois pares eliminados, o recuo temporário do selo
            // para a borda norte do tabuleiro (65,8) morreu junto —
            // a face sul do selo volta a ser o corte integral
            // (65,0), sem exceção por estrutura: nenhuma faixa
            // caminhável cruza o corte. (E o slot, com a volta das
            // hortênsias inteira ao sul, já nem é alcançável a
            // partir do contorno.)
            //
            // Selo INTEGRAL do canal (ordem absoluta de Sérgio,
            // 2026-12-21 17:52 — "elimine completa e absolutamente,
            // tanto da parte verde quanto da vermelha, subir
            // naquela parede; nada de subir na parede, segue o
            // contorno do chão" — e a varredura de parede do mesmo
            // dia, docs/ia/flowerhouse-parede-contorno-2026-12-21/):
            // o trecho do canal ao sul do corte (Z 57,3–65,0)
            // sobrevivia no modelo como tiras caminháveis isoladas,
            // mas a pintura do canal é a FACE DO MURO com
            // trepadeira (recortes da arte), 100% das células da
            // tira são dúvida do classificador e o disco dos pés
            // cobre em média 0,19–0,27 m² de não-chão por posição.
            // O selo desceu até a face norte da volta das
            // hortênsias: regiões/obstáculos gêmeos
            // nonfloor_slot_south_w/e + garden_slot_seal_south_w/e
            // (Z [57,3, 65,0]) compõem com o selo norte um bloco
            // único de não-chão de Z 57,3 a 68,6. A asserção (3)
            // antiga ("passagem do slot aberta ao sul do corte")
            // foi INVERTIDA por esta decisão: o ponto (∓11,65,
            // 58,8) agora é bloqueado, e a varredura (2) cobre o
            // canal inteiro, da volta ao backdrop.
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            float cut = FlowerHouseLayout.SlotNorthSealCutZ;
            float solidRadius = FlowerHouseSimulation.GirlRadius + 0.08f;

            bool InsideExpanded(float x, float z, FlowerHouseObstacleSpec obs, float expand)
            {
                return Math.Abs(x - obs.CenterX) < obs.HalfWidth + expand
                    && Math.Abs(z - obs.CenterZ) < obs.HalfDepth + expand;
            }

            bool Blocked(float x, float z)
            {
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    if (InsideExpanded(x, z, obs, solidRadius))
                    {
                        return true;
                    }
                }

                return false;
            }

            FlowerHouseObstacleSpec FindRegion(string id)
            {
                foreach (FlowerHouseObstacleSpec region in layout.NonFloorRegions)
                {
                    if (region.Id == id)
                    {
                        return region;
                    }
                }

                Assert.Fail($"Região de não-chão {id} não encontrada.");
                return default;
            }

            int checkedPoints = 0;
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "w" : "e";
                FlowerHouseObstacleSpec region = FindRegion("nonfloor_slot_north_" + s);
                Assert.That(region.CenterX, Is.EqualTo(side * 11.8f).Within(0.001f),
                    $"Selo {s} fora do canal do slot.");
                Assert.That(region.CenterZ - region.HalfDepth, Is.EqualTo(cut).Within(0.001f),
                    $"Face sul do selo {s} precisa ser o corte medido (Z 65,0).");
                Assert.That(region.CenterZ + region.HalfDepth,
                    Is.EqualTo(FlowerHouseLayout.SlotNorthSealMaxZ).Within(0.001f),
                    $"Face norte do selo {s} precisa encostar na face sul do backdrop (Z 68,6).");

                // Geometria do selo sul (2026-12-21 17:52): da
                // face norte da volta das hortênsias (Z 57,3) ao
                // corte (Z 65,0), no mesmo canal do selo norte.
                FlowerHouseObstacleSpec regionSul = FindRegion("nonfloor_slot_south_" + s);
                Assert.That(regionSul.CenterX, Is.EqualTo(side * 11.8f).Within(0.001f),
                    $"Selo sul {s} fora do canal do slot.");
                Assert.That(regionSul.CenterZ - regionSul.HalfDepth, Is.EqualTo(57.3f).Within(0.001f),
                    $"Face sul do selo sul {s} precisa encostar na volta das hortênsias (Z 57,3).");
                Assert.That(regionSul.CenterZ + regionSul.HalfDepth, Is.EqualTo(cut).Within(0.001f),
                    $"Face norte do selo sul {s} precisa encontrar o selo norte no corte (Z 65,0).");

                // (2) Nenhum ponto caminhável no canal inteiro —
                // da volta das hortênsias ao backdrop, passando
                // pelo corte: o corredor é sebe/muro, não caminho.
                for (float z = 57.3f + 0.125f; z <= 72.4f; z += 0.25f)
                {
                    for (float ax = 10.2f; ax <= 12.6f; ax += 0.25f)
                    {
                        checkedPoints++;
                        Assert.That(Blocked(side * ax, z), Is.True,
                            $"Ponto caminhável ({side * ax:F2}, {z:F2}) ao norte do corte no corredor {s}: o selo furou.");
                    }
                }

                // (3) O ponto histórico da "passagem do slot"
                // (∓11,65, 58,8) agora é BLOQUEADO: com o selo
                // integral (2026-12-21 17:52), o canal inteiro é
                // parede/sebe — não há passagem ao sul do corte
                // nem ao norte dele. (Até 2026-12-21 17:21 este
                // ponto era livre no modelo, embora já
                // inalcançável a partir do contorno; a varredura
                // de parede provou que a pintura do canal é a
                // face do muro, e a ordem absoluta de Sérgio
                // fechou o modelo também.)
                Assert.That(Blocked(side * 11.65f, 58.8f), Is.True,
                    $"Canal do slot {s} precisa estar selado de ponta a ponta (volta → backdrop).");
            }

            Assert.That(checkedPoints, Is.GreaterThan(300),
                "A varredura do selo precisa cobrir as duas bandas de verdade.");

            // (4) Nenhum stand de POI dentro do selo (norte ou
            // sul), em nenhum lado.
            foreach (FlowerPoiSpec poi in layout.FlowerPois)
            {
                Assert.That(InsideExpanded(poi.X, poi.Z, FindRegion("nonfloor_slot_north_w"), 0f), Is.False,
                    $"Stand {poi.Id} dentro do selo norte oeste.");
                Assert.That(InsideExpanded(poi.X, poi.Z, FindRegion("nonfloor_slot_north_e"), 0f), Is.False,
                    $"Stand {poi.Id} dentro do selo norte leste.");
                Assert.That(InsideExpanded(poi.X, poi.Z, FindRegion("nonfloor_slot_south_w"), 0f), Is.False,
                    $"Stand {poi.Id} dentro do selo sul oeste.");
                Assert.That(InsideExpanded(poi.X, poi.Z, FindRegion("nonfloor_slot_south_e"), 0f), Is.False,
                    $"Stand {poi.Id} dentro do selo sul leste.");
            }
        }

        [Test]
        public void DefaultLayout_TraversalCorridors_KeepMinimumFreeWidthAfterNavMeshErosion()
        {
            // Diagnóstico do travamento no vão sul (playtest
            // 2026-12-20, Yuna parada entre a bacia e os postes com
            // 12/20 flores): a boca do vão e os canais inferiores são
            // largos, mas pinch (Z53–55) e canais médios são tiras
            // finas — com a erosão antiga do bake (0,42) o pinch
            // tinha 0,26 m livres (~2 voxels). Este teste mede em
            // scanlines reais do layout a largura livre de cada
            // corredor de travessia, já erodida pelo raio do bake
            // (NavMeshAgentRadius), e trava os mínimos honestos de
            // cada um: vãos >= 1,6 m; anel >= 1,2 m; tiras finas
            // >= 0,35–0,55 m (>= 3 voxels). (O slot dos bancos,
            // medido aqui até 2026-12-21, deixou de ser corredor
            // na ordem absoluta das 17:52 daquele dia — canal
            // selado de ponta a ponta; ver o teste do selo.)
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            float erosion = FlowerHouseSimulation.NavMeshAgentRadius;

            float FreeWidthAt(float z, float seedX)
            {
                float lo = layout.MinX;
                float hi = layout.MaxX;
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    if (Math.Abs(z - obs.CenterZ) >= obs.HalfDepth + erosion)
                    {
                        continue;
                    }

                    float a = obs.CenterX - obs.HalfWidth - erosion;
                    float b = obs.CenterX + obs.HalfWidth + erosion;
                    if (a <= seedX && seedX <= b)
                    {
                        return 0f;
                    }

                    if (b <= seedX)
                    {
                        lo = Math.Max(lo, b);
                    }

                    if (a >= seedX)
                    {
                        hi = Math.Min(hi, a);
                    }
                }

                return hi - lo;
            }

            void CheckCorridor(string name, float z, float seedX, float minFree)
            {
                float free = FreeWidthAt(z, seedX);
                Assert.That(free, Is.GreaterThanOrEqualTo(minFree),
                    $"{name}: largura livre {free:F2} m < mínimo {minFree:F2} m (Z={z}, erosão {erosion:F2}).");
            }

            CheckCorridor("Boca do vão sul", 44.0f, 0.0f, 1.6f);
            CheckCorridor("Vão sul leste (canal inferior)", 42.0f, 6.6f, 1.6f);
            CheckCorridor("Vão sul oeste (canal inferior)", 42.0f, -6.0f, 1.6f);
            CheckCorridor("Canal médio leste", 44.4f, 7.26f, 0.55f);
            CheckCorridor("Canal médio oeste", 44.4f, -7.26f, 0.55f);
            CheckCorridor("Anel leste", 51.0f, 10.65f, 1.2f);
            CheckCorridor("Anel oeste", 51.0f, -10.65f, 1.2f);
            CheckCorridor("Pinch leste Z53-55", 54.1f, 8.85f, 0.35f);
            CheckCorridor("Pinch oeste Z53-55", 54.1f, -8.85f, 0.35f);
            // (Os corredores "Slot do banco" saíram em 2026-12-21
            // 17:52: pela ordem absoluta de Sérgio — "nada de
            // subir na parede, segue o contorno do chão" — e pela
            // varredura de parede do mesmo dia, o canal do slot é
            // a face do muro com trepadeira, não um corredor de
            // travessia: o canal inteiro foi selado da volta das
            // hortênsias ao backdrop (garden_slot_seal_south/north)
            // e não há largura livre para medir ali.)
            // (Os quatro corredores "Passarela" saíram em
            // 2026-12-21 17:21 com as estruturas eliminadas: sem
            // tabuleiro, a faixa da volta é canteiro inteiro e não
            // há corredor de travessia ali para medir.)
            CheckCorridor("Vão norte (portão)", 66.0f, 0.0f, 1.6f);
        }

        [Test]
        public void DefaultLayout_HydrangeaWrapBedIsWholeAgain_NoDeckStrip()
        {
            // Revogação das passarelas verticais (2026-12-21
            // 17:21, decisão de Sérgio no checkpoint): a volta do
            // canteiro de hortênsias volta a ser canteiro INTEIRO —
            // um obstáculo e uma região de não-chão por lado, na
            // extensão pintada (X ±[9.25, 12.35], Z [54.5, 57.3]).
            // Sem partição na faixa, sem corrimãos e sem nenhum
            // obstáculo "walkway": os pontos onde o tabuleiro
            // ficava voltam a ser canteiro bloqueado, e o corredor
            // lateral ao norte da volta fecha de novo (é o
            // flood-fill que prova o fechamento do contorno:
            // docs/ia/flowerhouse-remocao-passarelas-2026-12-21/).
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();

            FlowerHouseObstacleSpec FindObstacle(string id)
            {
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    if (obs.Id == id)
                    {
                        return obs;
                    }
                }

                Assert.Fail($"Obstáculo {id} não encontrado.");
                return default;
            }

            bool InsideExpanded(float x, float z, FlowerHouseObstacleSpec obs, float expand)
            {
                return Math.Abs(x - obs.CenterX) < obs.HalfWidth + expand
                    && Math.Abs(z - obs.CenterZ) < obs.HalfDepth + expand;
            }

            bool BlockedForGirl(float x, float z)
            {
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    if (InsideExpanded(x, z, obs, FlowerHouseSimulation.GirlRadius))
                    {
                        return true;
                    }
                }

                return false;
            }

            foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
            {
                Assert.That(obs.Id.Contains("walkway"), Is.False,
                    $"Obstáculo de passarela sobreviveu à remoção: {obs.Id}.");
            }

            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "w" : "e";

                FlowerHouseObstacleSpec bed = FindObstacle($"garden_bed_wrap_{s}");
                Assert.That(bed.CenterX, Is.EqualTo(side * 10.8f).Within(0.001f));
                Assert.That(bed.CenterZ, Is.EqualTo(55.9f).Within(0.001f));
                Assert.That(bed.HalfWidth, Is.EqualTo(1.55f).Within(0.001f));
                Assert.That(bed.HalfDepth, Is.EqualTo(1.4f).Within(0.001f));
                Assert.That(bed.IsVegetation, Is.True,
                    "A volta voltou a ser canteiro (vegetação), não estrutura.");

                // Os pontos do antigo tabuleiro voltam a ser
                // canteiro bloqueado para o centro dela:
                Assert.That(BlockedForGirl(side * 10.8f, 54.9f), Is.True,
                    "Centro sul da antiga faixa do tabuleiro precisa ser canteiro bloqueado.");
                Assert.That(BlockedForGirl(side * 11.2f, 55.9f), Is.True,
                    "Antigo canal do tabuleiro no trecho do arco precisa ser canteiro bloqueado.");

                // E a faixa inteira é região de não-chão de novo:
                FlowerHouseObstacleSpec region = default;
                bool found = false;
                foreach (FlowerHouseObstacleSpec r in layout.NonFloorRegions)
                {
                    if (r.Id == $"nonfloor_bed_wrap_{s}")
                    {
                        region = r;
                        found = true;
                    }
                }

                Assert.That(found, Is.True, $"Região nonfloor_bed_wrap_{s} não encontrada.");
                Assert.That(InsideExpanded(side * 10.8f, 54.9f, region, 0f), Is.True,
                    "A antiga faixa do tabuleiro precisa estar dentro da região de não-chão da volta.");
                Assert.That(InsideExpanded(side * 11.2f, 55.9f, region, 0f), Is.True,
                    "A antiga faixa do tabuleiro precisa estar dentro da região de não-chão da volta.");
            }

            Assert.That(layout.NonFloorRegions.Count, Is.EqualTo(18),
                "14 regiões da revisão chão-somente (volta inteira), selo norte dos slots (1 por lado, 2026-12-21) e selo sul dos slots (1 por lado, ordem absoluta de 2026-12-21 17:52) = 18.");
        }

        [Test]
        public void DefaultLayout_GateBedIsWholeAgain_NoDeckStrip()
        {
            // Revogação das passarelas horizontais (2026-12-21
            // 17:21, decisão de Sérgio no checkpoint): o canteiro
            // do portão volta a ser INTEIRO — um obstáculo por
            // lado na geometria de antes das passarelas (centro
            // ±6,94, Z 64,095; meia-extensão 4,26 × 4,425) —, sem
            // partição na faixa do tabuleiro, sem corrimãos e sem
            // nenhum obstáculo "gate_walkway". O ponto central do
            // antigo tabuleiro, sobre o vão do canteiro, volta a
            // ser canteiro bloqueado; a praça da espinha ao sul do
            // canteiro segue chão livre (o bolso é isolado pelo
            // conjunto, não por este ponto — ver o flood-fill em
            // docs/ia/flowerhouse-remocao-passarelas-2026-12-21/).
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();

            FlowerHouseObstacleSpec FindObstacle(string id)
            {
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    if (obs.Id == id)
                    {
                        return obs;
                    }
                }

                Assert.Fail($"Obstáculo {id} não encontrado.");
                return default;
            }

            bool InsideExpanded(float x, float z, FlowerHouseObstacleSpec obs, float expand)
            {
                return Math.Abs(x - obs.CenterX) < obs.HalfWidth + expand
                    && Math.Abs(z - obs.CenterZ) < obs.HalfDepth + expand;
            }

            bool BlockedForGirl(float x, float z)
            {
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    if (InsideExpanded(x, z, obs, FlowerHouseSimulation.GirlRadius))
                    {
                        return true;
                    }
                }

                return false;
            }

            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "w" : "e";

                FlowerHouseObstacleSpec bed = FindObstacle($"garden_gate_bed_{s}");
                Assert.That(bed.CenterX, Is.EqualTo(side * 6.94f).Within(0.001f));
                Assert.That(bed.CenterZ, Is.EqualTo(64.095f).Within(0.001f));
                Assert.That(bed.HalfWidth, Is.EqualTo(4.26f).Within(0.001f));
                Assert.That(bed.HalfDepth, Is.EqualTo(4.425f).Within(0.001f));

                // Meio do antigo tabuleiro, sobre o vão do
                // canteiro: bloqueado de novo.
                Assert.That(BlockedForGirl(side * 7.0f, 64.6f), Is.True,
                    "Meio do antigo tabuleiro do portão precisa ser canteiro bloqueado.");

                // A praça da espinha (desembarque histórico) segue
                // chão livre de obstáculo — o isolamento do bolso
                // vem do anel de obstáculos ao redor, não dela.
                Assert.That(BlockedForGirl(side * 2.2f, 64.6f), Is.False,
                    "A praça da espinha segue chão livre no modelo.");
            }
        }

        [Test]
        public void DefaultLayout_ArchPostsFrameDoorwayPassage()
        {
            // Arco de transição casa/jardim (2026-12-20): só os
            // postes pintados do pórtico colidem; a passagem central
            // da porta antiga (rota (0,31), stands das prateleiras)
            // segue livre, inclusive após a erosão do bake.
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            FlowerHouseObstacleSpec? postW = null;
            FlowerHouseObstacleSpec? postE = null;
            foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
            {
                if (obs.Id == "arch_post_w")
                {
                    postW = obs;
                }

                if (obs.Id == "arch_post_e")
                {
                    postE = obs;
                }
            }

            Assert.That(postW.HasValue, Is.True, "Poste oeste do arco existe.");
            Assert.That(postE.HasValue, Is.True, "Poste leste do arco existe.");
            Assert.That(postW.Value.CenterX, Is.EqualTo(-1.75f).Within(0.01f));
            Assert.That(postE.Value.CenterX, Is.EqualTo(1.75f).Within(0.01f));
            Assert.That(postW.Value.CenterZ, Is.EqualTo(29.3f).Within(0.01f));
            Assert.That(postE.Value.CenterZ, Is.EqualTo(29.3f).Within(0.01f));
            Assert.That(postW.Value.HalfWidth, Is.EqualTo(0.42f).Within(0.01f));
            Assert.That(postW.Value.HalfDepth, Is.EqualTo(0.45f).Within(0.01f));
            Assert.That(postW.Value.Height, Is.EqualTo(2.6f).Within(0.01f));
            Assert.That(postW.Value.BlocksFairyFlight, Is.False,
                "A fada passa por cima/entre as vigas do arco.");
            Assert.That(postW.Value.IsVegetation, Is.False,
                "Poste de madeira: fora do limite anti-mato.");

            // Passagem central: faces internas a ±1,33; com a erosão
            // do bake sobram ~1,94 m livres para o centro da Yuna.
            float erosion = FlowerHouseSimulation.NavMeshAgentRadius;
            float freeWidth = (postE.Value.CenterX - postE.Value.HalfWidth - erosion)
                - (postW.Value.CenterX + postW.Value.HalfWidth + erosion);
            Assert.That(freeWidth, Is.GreaterThanOrEqualTo(1.6f),
                $"Passagem do arco com {freeWidth:F2} m livres após erosão (< 1,6 m).");

            // O eixo da porta e a rota de saída não tocam nenhum
            // obstáculo expandido pelo raio sólido.
            float solidRadius = FlowerHouseSimulation.GirlRadius + 0.08f;
            foreach ((float px, float pz) in new[] { (0.0f, 29.3f), (0.0f, 31.0f) })
            {
                foreach (FlowerHouseObstacleSpec obs in layout.Obstacles)
                {
                    bool inside = Math.Abs(px - obs.CenterX) < obs.HalfWidth + solidRadius
                        && Math.Abs(pz - obs.CenterZ) < obs.HalfDepth + solidRadius;
                    Assert.That(inside, Is.False,
                        $"Ponto da rota ({px:F1}, {pz:F1}) dentro de {obs.Id} expandido.");
                }
            }
        }

        [Test]
        public void StuckRecovery_StationaryGirlEscalatesRepathThenAlternatingSidesteps()
        {
            var recovery = new GirlStuckRecovery();
            const float dt = 0.1f;

            Assert.That(recovery.Tick(true, 5f, 0f, 45f, dt, out _),
                Is.EqualTo(GirlStuckAction.None), "Primeiro tick só ancora a posição.");

            GirlStuckAction action = GirlStuckAction.None;
            for (int i = 0; i < 8; i++)
            {
                action = recovery.Tick(true, 5f, 0f, 45f, dt, out _);
            }

            Assert.That(action, Is.EqualTo(GirlStuckAction.Repath),
                "0,8 s sem deslocamento com alvo longe pede repath.");

            float firstSign = 0f;
            for (int i = 0; i < 8; i++)
            {
                action = recovery.Tick(true, 5f, 0f, 45f, dt, out float sign);
                if (action == GirlStuckAction.Sidestep)
                {
                    firstSign = sign;
                }
            }

            Assert.That(action, Is.EqualTo(GirlStuckAction.Sidestep),
                "Persistindo o travamento, entra o passo lateral.");
            Assert.That(Math.Abs(firstSign), Is.EqualTo(1f));

            float secondSign = 0f;
            for (int i = 0; i < 8; i++)
            {
                action = recovery.Tick(true, 5f, 0f, 45f, dt, out float sign);
                if (action == GirlStuckAction.Sidestep)
                {
                    secondSign = sign;
                }
            }

            Assert.That(action, Is.EqualTo(GirlStuckAction.Sidestep));
            Assert.That(secondSign, Is.EqualTo(-firstSign),
                "O passo lateral alterna de lado a cada escalada.");
        }

        [Test]
        public void StuckRecovery_ProgressOrArrivalNeverEscalates()
        {
            var recovery = new GirlStuckRecovery();
            const float dt = 0.1f;

            float x = 0f;
            for (int i = 0; i < 40; i++)
            {
                x += 0.03f;
                Assert.That(recovery.Tick(true, 5f, x, 45f, dt, out _),
                    Is.EqualTo(GirlStuckAction.None),
                    "Andando de verdade (0,3 m/s), nunca escala.");
            }

            for (int i = 0; i < 30; i++)
            {
                Assert.That(recovery.Tick(true, 0.3f, x, 45f, dt, out _),
                    Is.EqualTo(GirlStuckAction.None),
                    "Perto do alvo é chegada, não travamento.");
            }

            for (int i = 0; i < 30; i++)
            {
                Assert.That(recovery.Tick(false, 5f, x, 45f, dt, out _),
                    Is.EqualTo(GirlStuckAction.None),
                    "Sem destino de movimento, nunca escala.");
            }

            Assert.That(recovery.EscalationLevel, Is.EqualTo(0));
        }

        private static FlowerHouseLayout CreateIslandGuardTestLayout()
        {
            // Ilha central com as medidas reais do layout padrão
            // (0, 16,7, half 5,67 x 3,82): face norte em Z = 20,52.
            return new FlowerHouseLayout(
                -12f, 12f, 0f, 30f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 4f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 29f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec> { new FlowerPoiSpec("p1", 0f, 22.5f, FlowerRarity.Rare) },
                obstacles: new List<FlowerHouseObstacleSpec>
                {
                    new FlowerHouseObstacleSpec("central_octagonal_island", 0f, 16.7f, 5.67f, 3.82f, 1.10f, blocksFairyFlight: false, isVegetation: true),
                });
        }

        [Test]
        public void ProgressGuard_TargetAcrossIsland_RoutesViaLateralWaypoint()
        {
            var guard = new GirlProgressGuard(CreateIslandGuardTestLayout(), startZ: 10f);
            guard.Observe(12.4f);

            // Ela ao sul da ilha (encostada na face sul expandida), alvo
            // ao norte: o destino efetivo é o canto leste do waypoint
            // (X dela = centro -> lado leste determinístico), nunca o
            // ponto amostrado através da ilha.
            guard.ResolveTarget(0f, 12.4f, 0f, 22.5f, out float rx, out float rz);
            Assert.That(rx, Is.EqualTo(5.67f + GirlProgressGuard.WaypointSideClearanceMeters).Within(1e-4f));
            Assert.That(rz, Is.EqualTo(20.52f + GirlProgressGuard.WaypointNorthClearanceMeters).Within(1e-4f));
            Assert.That(guard.HasLatchedWaypoint, Is.True);
        }

        [Test]
        public void ProgressGuard_WaypointSidePersistsUntilNorthFaceCrossed()
        {
            var guard = new GirlProgressGuard(CreateIslandGuardTestLayout(), startZ: 10f);
            guard.Observe(12.4f);

            // Começa pelo oeste: waypoint no canto oeste.
            guard.ResolveTarget(-3f, 12.4f, 0f, 22.5f, out float rx, out float rz);
            Assert.That(rx, Is.EqualTo(-(5.67f + GirlProgressGuard.WaypointSideClearanceMeters)).Within(1e-4f));

            // Ela cruza para o lado leste ainda ao sul da ilha: o lado
            // travado NÃO oscila — continua pelo oeste.
            guard.Observe(14f);
            guard.ResolveTarget(2f, 14f, 0f, 22.5f, out rx, out rz);
            Assert.That(rx, Is.EqualTo(-(5.67f + GirlProgressGuard.WaypointSideClearanceMeters)).Within(1e-4f),
                "Lado do waypoint persiste até cruzar a face norte.");
            Assert.That(guard.HasLatchedWaypoint, Is.True);

            // Cruzou a face norte (+ folga): trava solta e o destino
            // volta a ser o alvo real.
            guard.Observe(21.5f);
            guard.ResolveTarget(-6.67f, 21.5f, 0f, 22.5f, out rx, out rz);
            Assert.That(guard.HasLatchedWaypoint, Is.False);
            Assert.That(rx, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(rz, Is.EqualTo(22.5f).Within(1e-4f));
        }

        [Test]
        public void ProgressGuard_SouthernTarget_ClampsDestinationAndStepToFloor()
        {
            var guard = new GirlProgressGuard(CreateIslandGuardTestLayout(), startZ: 10f);
            guard.ObserveAwakenedAnchor(22.5f);
            float floor = 22.5f - FlowerHouseSimulation.ProgressFloorToleranceMeters;

            // Chamado/follow para uma flor ao sul já despertada: o
            // destino efetivo é o ponto no piso (mesmo X, Z = piso) —
            // ela não desfaz o caminho.
            guard.ResolveTarget(0f, 22.5f, -3f, 10.4f, out float rx, out float rz);
            Assert.That(rx, Is.EqualTo(-3f).Within(1e-4f));
            Assert.That(rz, Is.EqualTo(floor).Within(1e-4f));
            Assert.That(guard.HasLatchedWaypoint, Is.False);

            // Passo que cruzaria o piso resolve PRIMEIRO na horizontal
            // (ordem de Sérgio): aplica o X e mantém o Z atual, sem
            // descer um milímetro em direção ao alvo ao sul.
            float nextX = 0f;
            float nextZ = 21.2f;
            guard.ClampStep(0f, 22.5f, ref nextX, ref nextZ);
            Assert.That(nextZ, Is.EqualTo(22.5f).Within(1e-4f),
                "Resolução de travamento tenta o lateral puro antes de qualquer descida.");

            // Passo que NÃO cruza o piso passa intacto.
            nextZ = 21.8f;
            guard.ClampStep(0f, 22.5f, ref nextX, ref nextZ);
            Assert.That(nextZ, Is.EqualTo(21.8f).Within(1e-4f));
        }

        [Test]
        public void ProgressGuard_RegressionMetric_TracksMaxDrawdown()
        {
            var guard = new GirlProgressGuard(CreateIslandGuardTestLayout(), startZ: 10f);
            foreach (float z in new[] { 14f, 18f, 15.2f, 19f, 17.5f })
            {
                guard.Observe(z);
            }

            Assert.That(guard.MaxZ, Is.EqualTo(19f).Within(1e-4f));
            Assert.That(guard.MaxRegressionMeters, Is.EqualTo(2.8f).Within(1e-3f),
                "Regressão máxima = maior recuo a partir do pico (18 -> 15,2).");
            // Correção refK: posição NÃO sobe mais o piso — sem flor
            // despertada, a âncora continua no Z inicial (10) e o piso
            // em 9, por mais que ela vagueie até 19.
            Assert.That(guard.FloorZ, Is.EqualTo(10f - FlowerHouseSimulation.ProgressFloorToleranceMeters).Within(1e-4f),
                "Vagar não sobe o piso: a âncora só anda com flor despertada.");
            Assert.That(guard.MaxAnchorDrawdownMeters, Is.EqualTo(0f).Within(1e-4f),
                "Drawdown da âncora: ela nunca ficou ao sul do Z inicial nesta sequência.");
        }

        [Test]
        public void ProgressGuard_NoCrossing_ReturnsTargetUnchanged()
        {
            var guard = new GirlProgressGuard(CreateIslandGuardTestLayout(), startZ: 10f);
            guard.Observe(12f);

            // Segmento a leste da ilha, sem cruzar AABB nenhum e acima
            // do piso: destino passa intacto, sem waypoint.
            guard.ResolveTarget(8f, 12f, 9f, 18f, out float rx, out float rz);
            Assert.That(rx, Is.EqualTo(9f).Within(1e-4f));
            Assert.That(rz, Is.EqualTo(18f).Within(1e-4f));
            Assert.That(guard.HasLatchedWaypoint, Is.False);
        }

        [Test]
        public void ProgressGuard_WalkAroundIsland_NeverBreaksFloor()
        {
            FlowerHouseLayout layout = CreateIslandGuardTestLayout();
            var guard = new GirlProgressGuard(layout, startZ: 10f);
            FlowerHouseObstacleSpec island = layout.Obstacles[0];
            float expansion = GirlProgressGuard.ObstacleExpansionMeters;

            // Caminhada simulada: destino ao norte da ilha, ela ao sul.
            // Cada micro-passo mira o destino resolvido, sofre o
            // empurrão para fora do AABB expandido (como o
            // ApplyExternalGirlStep) e o grampo de piso da guarda.
            float girlX = 0f;
            float girlZ = 12.4f;
            guard.Observe(girlZ);
            const float step = 0.05f;
            bool arrived = false;
            for (int i = 0; i < 4000 && !arrived; i++)
            {
                guard.ResolveTarget(girlX, girlZ, 0f, 22.5f, out float tx, out float tz);
                float dx = tx - girlX;
                float dz = tz - girlZ;
                float dist = (float)Math.Sqrt(dx * dx + dz * dz);
                if (dist <= 0.3f && !guard.HasLatchedWaypoint)
                {
                    arrived = true;
                    break;
                }

                float move = Math.Min(step, dist);
                float nextX = girlX + dx / dist * move;
                float nextZ = girlZ + dz / dist * move;

                // Empurrão para fora do AABB expandido pela face mais
                // próxima (espelho simplificado do ResolveAabbPush).
                float localX = nextX - island.CenterX;
                float localZ = nextZ - island.CenterZ;
                float boundX = island.HalfWidth + expansion;
                float boundZ = island.HalfDepth + expansion;
                if (Math.Abs(localX) < boundX && Math.Abs(localZ) < boundZ)
                {
                    float pushX = boundX - Math.Abs(localX);
                    float pushZ = boundZ - Math.Abs(localZ);
                    if (pushX < pushZ)
                    {
                        nextX = island.CenterX + Math.Sign(localX == 0f ? 1f : localX) * boundX;
                    }
                    else
                    {
                        nextZ = island.CenterZ + Math.Sign(localZ == 0f ? 1f : localZ) * boundZ;
                    }
                }

                guard.ClampStep(girlX, girlZ, ref nextX, ref nextZ);
                girlX = nextX;
                girlZ = nextZ;
                guard.Observe(girlZ);

                Assert.That(guard.MaxZ - girlZ,
                    Is.LessThanOrEqualTo(FlowerHouseSimulation.ProgressFloorToleranceMeters + 1e-3f),
                    $"Regressão além do piso no passo {i}: girl=({girlX:F2},{girlZ:F2}) maxZ={guard.MaxZ:F2}.");
            }

            Assert.That(arrived, Is.True, "Ela contorna a ilha e chega à flor ao norte.");
            Assert.That(guard.MaxRegressionMeters,
                Is.LessThanOrEqualTo(FlowerHouseSimulation.ProgressFloorToleranceMeters + 1e-3f));
        }

        [Test]
        public void ProgressGuard_Anchor_RisesOnlyOnAwakening()
        {
            var guard = new GirlProgressGuard(CreateIslandGuardTestLayout(), startZ: 10f);
            float startFloor = 10f - FlowerHouseSimulation.ProgressFloorToleranceMeters;

            // Vagar, admirar e contornar até o norte NÃO sobem o piso.
            guard.Observe(28f);
            Assert.That(guard.AnchorZ, Is.EqualTo(10f).Within(1e-4f));
            Assert.That(guard.FloorZ, Is.EqualTo(startFloor).Within(1e-4f));

            // Despertar ao norte sobe a âncora; despertar ao sul dela
            // não a move (âncora é ratchet, não média).
            guard.ObserveAwakenedAnchor(22.5f);
            Assert.That(guard.AnchorZ, Is.EqualTo(22.5f).Within(1e-4f));
            Assert.That(guard.FloorZ, Is.EqualTo(22.5f - FlowerHouseSimulation.ProgressFloorToleranceMeters).Within(1e-4f));
            guard.ObserveAwakenedAnchor(12f);
            Assert.That(guard.AnchorZ, Is.EqualTo(22.5f).Within(1e-4f));

            // Drawdown da âncora mede o recuo desde o stand despertado,
            // separado da regressão bruta de posição.
            guard.Observe(19.7f);
            Assert.That(guard.MaxAnchorDrawdownMeters, Is.EqualTo(2.8f).Within(1e-3f));
        }

        private static int FindPoiIndex(FlowerHouseLayout layout, string id)
        {
            for (int i = 0; i < layout.FlowerPois.Count; i++)
            {
                if (layout.FlowerPois[i].Id == id)
                {
                    return i;
                }
            }

            throw new ArgumentException($"POI nao encontrado: {id}");
        }

        [Test]
        public void ProgressGuard_TwinArcSouth_SisterStaysReachableAfterWandering()
        {
            // Cenário EXATO do soft-lock da captura refK: ela desperta
            // uma flor do arco sul (stand 43,2), vaga/admira até 46,67
            // e a gêmea do mesmo arco (43,2) precisa continuar
            // alcançável — com a âncora, vagar não sobe o piso.
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            var sim = new FlowerHouseSimulation(layout);
            var guard = new GirlProgressGuard(layout, layout.GirlStartZ);
            guard.SetExitRequirement(sim.RequiredAwakenedForExit);

            int west = FindPoiIndex(layout, "poi_garden_arc_south_w");
            int east = FindPoiIndex(layout, "poi_garden_arc_south_e");
            Assert.That(layout.FlowerPois[west].Z, Is.EqualTo(43.2f).Within(1e-4f));

            guard.ObserveAwakenedPoi(west);
            guard.Observe(46.67f);

            float expectedFloor = 43.2f - FlowerHouseSimulation.ProgressFloorToleranceMeters;
            Assert.That(guard.FloorZ, Is.EqualTo(expectedFloor).Within(1e-3f),
                "O piso fica ancorado no stand despertado (43,2), não no pico de posição (46,67).");
            Assert.That(guard.IsReleaseActive, Is.False,
                "A gêmea alcançável dispensa a válvula de liberação.");

            // O destino da gêmea passa intacto pela guarda: alcançável.
            guard.ResolveTarget(0f, 46.67f, layout.FlowerPois[east].X, layout.FlowerPois[east].Z,
                out float rx, out float rz);
            Assert.That(rx, Is.EqualTo(layout.FlowerPois[east].X).Within(1e-4f));
            Assert.That(rz, Is.EqualTo(43.2f).Within(1e-4f));

            // E o passo em direção a ela não é grampeado.
            float nextX = 1.5f;
            float nextZ = 45.9f;
            guard.ClampStep(0.5f, 46.67f, ref nextX, ref nextZ);
            Assert.That(nextZ, Is.EqualTo(45.9f).Within(1e-4f));
        }

        [Test]
        public void ProgressGuard_ReleaseValve_SkipExtreme_DescendsTierByTier()
        {
            // Skip extremo: ela desperta primeiro as flores do norte
            // (bancos, 58,2). Sozinhas elas não abrem o portão (14), e
            // todas as restantes ficam ao sul do piso da âncora — a
            // válvula desce o piso degrau a degrau, sempre só até a
            // flor restante mais ao norte, até o portão ser alcançável.
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            var sim = new FlowerHouseSimulation(layout);
            var guard = new GirlProgressGuard(layout, layout.GirlStartZ);
            guard.SetExitRequirement(sim.RequiredAwakenedForExit);
            Assert.That(sim.RequiredAwakenedForExit, Is.EqualTo(14));

            // Ordem de despertar: do stand mais ao norte para o mais
            // ao sul (a viagem de retorno dirigida que a válvula deve
            // permitir, sem nunca virar movimento livre).
            var order = new List<int>();
            for (int i = 0; i < layout.FlowerPois.Count; i++)
            {
                order.Add(i);
            }

            order.Sort((a, b) => layout.FlowerPois[b].Z.CompareTo(layout.FlowerPois[a].Z));

            int awakened = 0;
            foreach (int poiIndex in order)
            {
                float standZ = layout.FlowerPois[poiIndex].Z;
                Assert.That(standZ, Is.GreaterThanOrEqualTo(guard.FloorZ - 1e-3f),
                    $"Stand {standZ:F1} inalcançável com piso {guard.FloorZ:F2} (despertadas={awakened}).");
                if (guard.IsReleaseActive)
                {
                    // Com a válvula ativa, o piso é EXATAMENTE a flor
                    // restante mais ao norte (esta, na ordem descendente)
                    // menos a tolerância — nunca um milímetro abaixo.
                    Assert.That(guard.FloorZ,
                        Is.EqualTo(standZ - FlowerHouseSimulation.ProgressFloorToleranceMeters).Within(1e-3f),
                        "A válvula nunca desce abaixo da flor restante mais ao norte menos a tolerância.");
                }

                guard.ObserveAwakenedPoi(poiIndex);
                awakened++;
                if (awakened == 2)
                {
                    // Bancos despertados (58,2): piso da âncora 57,2,
                    // alcançáveis acima dele = 2 (arco norte em 58,15,
                    // revisão chão-somente) < 12 necessárias ->
                    // válvula desce até o arco norte (58,15) - 1,0.
                    Assert.That(guard.IsReleaseActive, Is.True);
                    Assert.That(guard.FloorZ, Is.EqualTo(58.15f - FlowerHouseSimulation.ProgressFloorToleranceMeters).Within(1e-3f));
                }

                if (awakened >= sim.RequiredAwakenedForExit)
                {
                    break;
                }
            }

            Assert.That(awakened, Is.EqualTo(sim.RequiredAwakenedForExit),
                "A viagem de retorno dirigida completa as 14 flores do portão.");
        }

        [Test]
        public void ProgressGuard_ClampStep_LateralBlocked_FallsBackToFloorPoint()
        {
            // Obstáculo baixo cobrindo (nextX, Z atual) mas não
            // (nextX, piso): sem lateral puro, o passo cai no ponto do
            // piso — nunca abaixo dele.
            var layout = new FlowerHouseLayout(
                -12f, 12f, 0f, 30f,
                girlStartX: 0f, girlStartZ: 2f,
                fairyStartX: 0f, fairyStartZ: 4f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 29f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>(),
                obstacles: new List<FlowerHouseObstacleSpec>
                {
                    new FlowerHouseObstacleSpec("low_shelf", 0f, 22.3f, 1.0f, 0.3f, 0.6f, blocksFairyFlight: false, isVegetation: false),
                });
            var guard = new GirlProgressGuard(layout, startZ: 2f);
            guard.ObserveAwakenedAnchor(22.4f);
            float floor = 22.4f - FlowerHouseSimulation.ProgressFloorToleranceMeters;

            float nextX = 0f;
            float nextZ = 21.2f;
            guard.ClampStep(2.5f, 22.4f, ref nextX, ref nextZ);
            Assert.That(nextX, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(nextZ, Is.EqualTo(floor).Within(1e-4f),
                "Sem lateral livre, a resolução cai no ponto do piso (nunca abaixo).");
        }

        [Test]
        public void ProgressGuard_Escape_LateralFree_KeepsZ()
        {
            // Encostada na face sul da ilha com os dois laterais livres:
            // o escape é lateral puro no lado preferido, sem perder Z.
            var guard = new GirlProgressGuard(CreateIslandGuardTestLayout(), startZ: 10f);
            guard.ResolveEscapeDirection(0f, 12.4f, preferredSideSign: 1f, enforceFloor: true,
                out float dirX, out float dirZ);
            Assert.That(dirX, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(dirZ, Is.EqualTo(0f).Within(1e-4f));

            guard.ResolveEscapeDirection(0f, 12.4f, preferredSideSign: -1f, enforceFloor: true,
                out dirX, out dirZ);
            Assert.That(dirX, Is.EqualTo(-1f).Within(1e-4f));
            Assert.That(dirZ, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void ProgressGuard_Escape_NoLateralFree_GoesNorth()
        {
            // Beco: obstáculos colados nos dois lados sondados — o
            // escape empurra para CIMA (norte), nunca para baixo.
            var layout = new FlowerHouseLayout(
                -12f, 12f, 0f, 30f,
                girlStartX: 0f, girlStartZ: 18f,
                fairyStartX: 0f, fairyStartZ: 20f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 29f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>(),
                obstacles: new List<FlowerHouseObstacleSpec>
                {
                    new FlowerHouseObstacleSpec("pocket_w", -1.2f, 20f, 0.5f, 0.5f, 1.0f, blocksFairyFlight: false, isVegetation: false),
                    new FlowerHouseObstacleSpec("pocket_e", 1.2f, 20f, 0.5f, 0.5f, 1.0f, blocksFairyFlight: false, isVegetation: false),
                });
            var guard = new GirlProgressGuard(layout, startZ: 18f);
            guard.ResolveEscapeDirection(0f, 20f, preferredSideSign: 1f, enforceFloor: true,
                out float dirX, out float dirZ);
            Assert.That(dirX, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(dirZ, Is.EqualTo(1f).Within(1e-4f),
                "Sem lateral livre, o escape sobe — é melhor subir do que travar ou descer.");
        }

        [Test]
        public void ProgressGuard_Escape_NeverResolvesDownward()
        {
            // Varredura ao redor da ilha: em nenhuma posição/sinal a
            // direção de escape tem componente para o sul.
            FlowerHouseLayout layout = CreateIslandGuardTestLayout();
            var guard = new GirlProgressGuard(layout, startZ: 10f);
            for (float x = -8f; x <= 8f; x += 2f)
            {
                for (float z = 8f; z <= 26f; z += 2f)
                {
                    foreach (float sign in new[] { -1f, 1f })
                    {
                        foreach (bool enforce in new[] { false, true })
                        {
                            guard.ResolveEscapeDirection(x, z, sign, enforce, out float dirX, out float dirZ);
                            Assert.That(dirZ, Is.GreaterThanOrEqualTo(0f),
                                $"Escape desceu em ({x},{z}) sign={sign} enforce={enforce}.");
                            bool isLateral = Math.Abs(Math.Abs(dirX) - 1f) < 1e-4f && Math.Abs(dirZ) < 1e-4f;
                            bool isNorth = Math.Abs(dirX) < 1e-4f && Math.Abs(dirZ - 1f) < 1e-4f;
                            bool isBlockedStop = Math.Abs(dirX) < 1e-4f && Math.Abs(dirZ) < 1e-4f;
                            Assert.That(isLateral || isNorth || isBlockedStop, Is.True,
                                "Escape só resolve lateral puro, norte livre ou parada segura (0,0) quando cercada.");
                        }
                    }
                }
            }
        }

        [Test]
        public void GirlAabbEjection_InsideIsland_NeverEjectsSouth()
        {
            // Ponto projetado para DENTRO da ilha, encostado na face
            // sul: a ejeção do ApplyExternalGirlStep sai pela lateral
            // mais próxima (ordem de Sérgio), mantendo o Z — a ejeção
            // antiga pela face mais próxima a devolveria para o sul.
            FlowerHouseLayout layout = CreateIslandGuardTestLayout();
            var sim = new FlowerHouseSimulation(layout);
            float solidRadius = FlowerHouseSimulation.GirlRadius + 0.08f;

            sim.ApplyExternalGirlStep(0f, 14.0f, facingX: 0f, facingZ: 1f, speed: 0f, dt: 0.016f);
            Assert.That(sim.GirlZ, Is.EqualTo(14.0f).Within(1e-3f),
                "Ejeção lateral mantém o Z: ela não 'volta' para o sul.");
            Assert.That(sim.GirlX, Is.EqualTo(-5.67f - solidRadius).Within(1e-3f),
                "Ejeção pela lateral mais próxima (oeste, em empate determinístico).");

            // Encostada na face norte: a ejeção sobe, como manda a regra.
            var sim2 = new FlowerHouseSimulation(layout);
            sim2.ApplyExternalGirlStep(0f, 20.0f, facingX: 0f, facingZ: 1f, speed: 0f, dt: 0.016f);
            Assert.That(sim2.GirlZ, Is.EqualTo(20.52f + solidRadius).Within(1e-3f),
                "Perto da face norte, a ejeção é para o norte.");
            Assert.That(sim2.GirlX, Is.EqualTo(0f).Within(1e-3f));
        }

        // ---------------------------------------------------------------
        // Trava refL (diagnóstico #3375, correção #3376): geometria da
        // trava runtime do corredor LESTE da ilha central. Captura
        // medida: Yuna estacionada 60+ s a ~1,2 m ao sul do stand da
        // lily leste (±7,6, 16,4), fada sobre as plantas da borda
        // leste da ilha; QA: anchor=16.40, floor=15.40, maxz=15.22,
        // draw=1.18. O diagnóstico isolou os elos no puro; os testes
        // abaixo afirmam o comportamento CORRIGIDO na mesma geometria:
        // (1) destino dentro de AABB expandido é projetado para fora;
        // (2) abaixo do piso, passo que sobe sempre passa — a
        // recuperação alcança o stand; (3) o passo de escape norte do
        // destravamento não é mais anulado pelo grampo. O elo NavMesh
        // (SamplePosition/steering) é Unity e a prova dele é a captura
        // do Mac com o [QA_EVENT] girl_trace.
        // ---------------------------------------------------------------

        [Test]
        public void DiagRefL_ResolvedTarget_FairyOverIsland_ProjectsOutOfExpandedAabb()
        {
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            var guard = new GirlProgressGuard(layout, layout.GirlStartZ);
            guard.SetExitRequirement(14);
            guard.ObserveAwakenedPoi(FindPoiIndex(layout, "poi_island_fern_w"));
            Assert.That(guard.AnchorZ, Is.EqualTo(16.4f).Within(1e-4f));
            Assert.That(guard.FloorZ, Is.EqualTo(15.4f).Within(1e-4f));

            // Fada sobre as plantas da borda leste da ilha (o destino
            // bruto do follow é a posição da fada): ponto DENTRO do
            // AABB expandido da ilha, mas NÃO além da face norte
            // (20,52). Correção: o ResolveTarget projeta o destino
            // para a face de menor penetração — a leste (0,91 m) —
            // empurrado para fora por GirlRadius + 0,1.
            guard.ResolveTarget(7.6f, 15.22f, 5.2f, 17.8f, out float rx, out float rz);
            Assert.That(guard.HasLatchedWaypoint, Is.False,
                "Sem waypoint: o anti-flip-flop só dispara com o destino além da face norte.");

            FlowerHouseObstacleSpec island = layout.Obstacles[FindObstacleIndex(layout, "central_octagonal_island")];
            float expansion = GirlProgressGuard.ObstacleExpansionMeters;
            float expectedX = island.CenterX + island.HalfWidth + expansion
                + FlowerHouseSimulation.GirlRadius + 0.1f;
            Assert.That(rx, Is.EqualTo(expectedX).Within(1e-4f),
                "Projeção pela face leste (menor penetração), GirlRadius + 0,1 além da face expandida.");
            Assert.That(rz, Is.EqualTo(17.8f).Within(1e-4f),
                "A projeção pela face lateral preserva o Z do destino.");

            // E o ponto resolvido está FORA do AABB EXPANDIDO da ilha
            // — a guarda não entrega mais ao NavMesh um destino
            // inalcançável por construção.
            bool insideExpanded = Math.Abs(rx - island.CenterX) < island.HalfWidth + expansion
                && Math.Abs(rz - island.CenterZ) < island.HalfDepth + expansion;
            Assert.That(insideExpanded, Is.False,
                "Destino resolvido fora do AABB expandido da ilha: alcançável.");
        }

        [Test]
        public void DiagRefL_BelowFloor_NorthwardSteps_RecoverToTheStand()
        {
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            var guard = new GirlProgressGuard(layout, layout.GirlStartZ);
            guard.ObserveAwakenedAnchor(16.4f);
            Assert.That(guard.FloorZ, Is.EqualTo(15.4f).Within(1e-4f));

            // Posição medida da trava: (7,6, 15,22) — 0,18 ABAIXO do
            // piso (a âncora subiu com a samambaia OESTE enquanto ela
            // estava no corredor leste). Alvo: o stand da lily leste,
            // 1,18 ao norte. Correção: o ClampStep só bloqueia passo
            // que DESCE abaixo do piso; cada micro-passo para o norte
            // SOBE, então passa intacto — o Z recupera, cruza o piso
            // e fecha a distância até o stand, sem nunca descer.
            float girlX = 7.6f;
            float girlZ = 15.22f;
            float previousZ = girlZ;
            bool crossedFloor = false;
            for (int i = 0; i < 400; i++)
            {
                float dx = 7.6f - girlX;
                float dz = 16.4f - girlZ;
                float len = (float)Math.Sqrt(dx * dx + dz * dz);
                if (len < 1e-4f)
                {
                    break;
                }

                float stepLen = Math.Min(0.05f, len);
                float nextX = girlX + dx / len * stepLen;
                float nextZ = girlZ + dz / len * stepLen;
                guard.ClampStep(girlX, girlZ, ref nextX, ref nextZ);
                girlX = nextX;
                girlZ = nextZ;
                Assert.That(girlZ, Is.GreaterThanOrEqualTo(previousZ - 1e-6f),
                    $"A subida de recuperação nunca desce (passo {i}).");
                previousZ = girlZ;
                if (girlZ >= guard.FloorZ)
                {
                    crossedFloor = true;
                }
            }

            Assert.That(crossedFloor, Is.True,
                "Abaixo do piso, ela sobe de volta e cruza o piso: o grampo bloqueia descida, não a recuperação.");
            float distToStand = (float)Math.Sqrt(
                (7.6f - girlX) * (7.6f - girlX) + (16.4f - girlZ) * (16.4f - girlZ));
            Assert.That(distToStand, Is.LessThan(0.1f),
                "Os passos para o norte alcançam o stand: a distância de 1,18 m da trava se fecha.");
        }

        [Test]
        public void DiagRefL_StuckRecovery_NorthEscapeStep_RecoversInsteadOfFreezing()
        {
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            var guard = new GirlProgressGuard(layout, layout.GirlStartZ);
            guard.ObserveAwakenedAnchor(16.4f);

            // Com a projeção, o destino resolvido sai do AABB
            // expandido, mas continua longe (~2,78 m — acima da
            // distância de chegada de 0,45 do destravamento). Numa
            // posição sinteticamente congelada o destravamento
            // seguiria escalando: ele não é a correção — quem
            // destrava é o PASSO andar (asserções no fim).
            guard.ResolveTarget(7.6f, 15.22f, 5.2f, 17.8f, out float rx, out float rz);
            float dx = rx - 7.6f;
            float dz = rz - 15.22f;
            float targetDistance = (float)Math.Sqrt(dx * dx + dz * dz);
            Assert.That(targetDistance, Is.GreaterThan(GirlStuckRecovery.ArriveDistanceMeters));

            var recovery = new GirlStuckRecovery();
            bool sawRepath = false;
            var sidestepSigns = new List<float>();
            for (int i = 0; i < 400; i++)
            {
                GirlStuckAction action = recovery.Tick(
                    hasMoveTarget: true,
                    targetDistance: targetDistance,
                    girlX: 7.6f,
                    girlZ: 15.22f,
                    dt: 0.05f,
                    sidestepSign: out float sign);
                if (action == GirlStuckAction.Repath)
                {
                    sawRepath = true;
                }
                else if (action == GirlStuckAction.Sidestep)
                {
                    sidestepSigns.Add(sign);
                }
            }

            Assert.That(sawRepath, Is.True);
            Assert.That(sidestepSigns.Count, Is.GreaterThanOrEqualTo(4),
                "Sem deslocamento, o destravamento pede sidesteps sem parar: ele ordena, mas quem executa é o passo.");
            for (int i = 1; i < sidestepSigns.Count; i++)
            {
                Assert.That(sidestepSigns[i], Is.EqualTo(-sidestepSigns[i - 1]),
                    "Os sinais alternam: cada sidestep desfaz o anterior no eixo lateral.");
            }

            // A direção resolvida para cada sidestep, na posição da
            // trava, continua sendo NORTE PURO nos dois sinais: os
            // pousos laterais sondados têm o Z ATUAL (15,22), que está
            // ABAIXO do piso (15,40) — com enforceFloor, pouso abaixo
            // do piso não é "livre", então a guarda cai para o norte,
            // como manda a regra de Sérgio. A diferença da correção:
            // o passo para o norte resultante NÃO morre mais no
            // ClampStep — subir é sempre permitido, e é isso que
            // quebra o congelamento medido na captura.
            foreach (float sign in new[] { -1f, 1f })
            {
                guard.ResolveEscapeDirection(7.6f, 15.22f, sign, enforceFloor: true,
                    out float dirX, out float dirZ);
                Assert.That(dirX, Is.EqualTo(0f).Within(1e-4f));
                Assert.That(dirZ, Is.EqualTo(1f).Within(1e-4f),
                    "Abaixo do piso, os laterais sondados também estão abaixo do piso: o escape resolve NORTE.");

                float nextX = 7.6f;
                float nextZ = 15.22f + 0.05f;
                guard.ClampStep(7.6f, 15.22f, ref nextX, ref nextZ);
                Assert.That(nextZ, Is.EqualTo(15.27f).Within(1e-4f),
                    "O passo de escape para o norte sobrevive ao ClampStep: a recuperação anda 0,05 em vez de congelar.");
            }
        }

        [Test]
        public void DiagRefL_Ejection_NearIslandEastEdge_LandsOutsideStandRadius()
        {
            // Elo da ejeção (ApplyExternalGirlStep, código real do
            // sim): um ponto projetado pela amostragem para dentro do
            // AABB sólido junto à borda leste é ejetado para a face
            // leste — e o ponto de pouso fica FORA do raio de stand da
            // lily leste (1,30), ou seja, mesmo encostando na ilha ela
            // não entra em foco por esse caminho.
            var sim = new FlowerHouseSimulation();
            FlowerPoiSpec lilyEast = sim.Layout.FlowerPois[FindPoiIndex(sim.Layout, "poi_island_lily_e")];
            sim.ApplyExternalGirlStep(5.9f, 17.8f, facingX: 0f, facingZ: 1f, speed: 0f, dt: 0.016f);

            float solidRadius = FlowerHouseSimulation.GirlRadius + 0.08f;
            Assert.That(sim.GirlX, Is.EqualTo(5.67f + solidRadius).Within(1e-3f),
                "Ejeção pela face leste (a mais próxima, na ordem lateral da regra).");
            float distToStand = (float)Math.Sqrt(
                (sim.GirlX - lilyEast.X) * (sim.GirlX - lilyEast.X)
                + (sim.GirlZ - lilyEast.Z) * (sim.GirlZ - lilyEast.Z));
            Assert.That(distToStand, Is.GreaterThan(lilyEast.StandRadius),
                "O pouso da ejeção fica fora do raio de stand: foco/admire não dispara por proximidade da ilha.");
        }

        private static int FindObstacleIndex(FlowerHouseLayout layout, string obstacleId)
        {
            for (int i = 0; i < layout.Obstacles.Count; i++)
            {
                if (layout.Obstacles[i].Id == obstacleId)
                {
                    return i;
                }
            }

            throw new AssertionException($"Obstaculo nao encontrado no layout padrao: {obstacleId}");
        }

        [Test]
        public void FairyFlight_FliesOverLowFurniture_ButRespectsTallWallsAndBounds()
        {
            var layout = new FlowerHouseLayout(
                -10f, 10f, 0f, 20f,
                girlStartX: 0f, girlStartZ: 1f,
                fairyStartX: 0f, fairyStartZ: 3f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 19f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec> { new FlowerPoiSpec("p1", 4f, 4f, FlowerRarity.Common) },
                obstacles: new List<FlowerHouseObstacleSpec>
                {
                    new FlowerHouseObstacleSpec("low_table", 0f, 6f, 2f, 1f, 0.9f, blocksFairyFlight: false),
                    new FlowerHouseObstacleSpec("tall_wall", 0f, 12f, 2f, 1f, 3.0f, blocksFairyFlight: true)
                });

            var sim = new FlowerHouseSimulation(layout);

            // Fly straight north over the low table (Z=6) until blocked by tall_wall (Z=11).
            for (int i = 0; i < 120; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 1f, 0f, false), 0.05f);
            }

            Assert.That(sim.FairyZ, Is.GreaterThan(7.5f), "Fairy must fly freely over low furniture.");
            Assert.That(sim.FairyZ, Is.LessThan(11.0f), "Fairy must be stopped by tall conservatory walls.");
        }

        [Test]
        public void GirlFsm_StartsDistracted_FollowsOnNearbyCall_AndDecaysFocusBackToDistracted()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.Distracted));

            // Call while Nanda is right near Yuna -> transitions to FollowingFairy.
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));
            Assert.That(sim.FocusRemaining, Is.GreaterThan(FlowerHouseSimulation.BaseFocusDuration - 0.1f));

            // Let ADHD focus timer expire naturally without re-calling -> returns to Distracted.
            for (int i = 0; i < 140; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: false), 0.05f);
            }

            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.Distracted));
        }

        [Test]
        public void GirlFsm_RareFlowerDistractsGirlDuringFollow_AndDoesNotImmediatelyRepeatLastPoi()
        {
            var pois = new List<FlowerPoiSpec>
            {
                new FlowerPoiSpec("poi_rare", 0f, 5.0f, FlowerRarity.Rare, standRadius: 0.9f, distractionRadius: 2.2f),
                new FlowerPoiSpec("poi_other", 6f, 5.0f, FlowerRarity.Common, standRadius: 0.9f)
            };
            var layout = new FlowerHouseLayout(
                -10f, 10f, 0f, 20f,
                girlStartX: 0f, girlStartZ: 2.0f,
                fairyStartX: 0f, fairyStartZ: 4.0f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 18f, exitRadius: 1.5f,
                flowerPois: pois,
                obstacles: new List<FlowerHouseObstacleSpec>());

            // Easy: a rara distrai durante o follow e, ao terminar de admirar,
            // ela vaga para outra flor sem repetir a última (no Normal ela
            // pula lateralmente para a flor vizinha — coberto em
            // FlowerHouseBalanceTests e FlowerHouseRefinementTests).
            var sim = new FlowerHouseSimulation(layout, easyMode: true);
            sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: true), 0.05f);
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.FollowingFairy));

            // Fly north past the rare flower so Yuna walks right next to it after fresh-call immunity expires.
            bool distractedByRare = false;
            for (int i = 0; i < 80; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0.35f, 0f, callPressed: false), 0.05f);
                if (sim.GirlState == GirlHerdingState.Distracted && sim.ActivePoiIndex == 0)
                {
                    distractedByRare = true;
                    break;
                }
            }

            Assert.That(distractedByRare, Is.True, "Passing close to a Rare flower should pull Yuna into Distracted.");

            // Wait until she finishes admiring poi_rare -> must pick poi_other instead of repeating poi_rare.
            for (int i = 0; i < 120; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, false), 0.05f);
                if (sim.LastVisitedPoiIndex == 0 && sim.ActivePoiIndex != 0)
                {
                    break;
                }
            }

            Assert.That(sim.LastVisitedPoiIndex, Is.EqualTo(0));
            Assert.That(sim.ActivePoiIndex, Is.EqualTo(1), "Yuna should not immediately repeat the last visited pot.");
        }

        [Test]
        public void SkipLocomotion_ProducesBuoyantHopsWhileFollowing_AndJoyfulSwayWhileAdmiring()
        {
            GirlSkipPose hopping = GirlSkipLocomotion.Evaluate(
                skipCycle: (float)(Math.PI * 0.5),
                normalizedSpeed: 1f,
                state: GirlHerdingState.FollowingFairy,
                isAdmiring: false,
                elapsedSeconds: 1.0f);

            GirlSkipPose admiring = GirlSkipLocomotion.Evaluate(
                skipCycle: 0f,
                normalizedSpeed: 0f,
                state: GirlHerdingState.Distracted,
                isAdmiring: true,
                elapsedSeconds: 0.4f);

            Assert.That(hopping.VerticalHopOffset, Is.GreaterThan(0.18f));
            Assert.That(hopping.SpeedMultiplier, Is.GreaterThan(1.05f));
            Assert.That(Math.Abs(admiring.AdmireSwayDegrees), Is.GreaterThan(5f));
        }

        [TestCase(30f)]
        [TestCase(60f)]
        public void QaPilot_HerdsToTheSealedContour_ButGateHasNoPath(float hz)
        {
            // Estado pós-revogação das passarelas (2026-12-21
            // 17:21, decisão de Sérgio no checkpoint): pelo
            // flood-fill de docs/ia/flowerhouse-remocao-
            // passarelas-2026-12-21/, 16 das 20 flores são
            // alcançáveis pelo chão de contorno (casa inteira,
            // terraço e vão sul; fora o bolso norte: arco norte e
            // bancos) e o portão (0, 70) não tem caminho — a fase
            // NÃO completa. O piloto QA, determinístico, desperta
            // 14: na perseguição aos botões do bolso ele sobe ao
            // pinch (Z ~54,4) e o piso de progresso (regra
            // canônica 14: ela nunca volta para trás) sobe junto,
            // deixando para trás dois botões alcançáveis abaixo do
            // piso (samambaia da ilha, -7,6/16,4; terraço leste,
            // 7,8/31,9) — artefato de ORDEM do piloto, não de
            // alcançabilidade: os 16 do flood-fill seguem
            // alcançáveis para quem coleta em ordem. Este teste
            // trava o estado decidido e o comportamento medido do
            // piloto; uma decisão futura dele que reabra o norte
            // deve vir com flood-fill novo e a volta da asserção
            // de conclusão.
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            IStageSimulation<FlowerHouseInputFrame> stage = sim;
            IStageQaPilot<FlowerHouseSimulation, FlowerHouseInputFrame> pilot = new FlowerHouseQaPilot();
            pilot.Reset();

            float dt = 1f / hz;
            // Orçamento da Rodada B: no Normal cada chamado que acerta
            // consome 9 s de relaxamento (7,5 s com o bônus rítmico);
            // o piloto coleta em vários ciclos, insiste nos alvos
            // do bolso até o orçamento acabar e nunca conclui.
            int maxSteps = (int)(600f * hz);
            for (int i = 0; i < maxSteps && !stage.IsComplete; i++)
            {
                FlowerHouseInputFrame input = pilot.Decide(sim, dt);
                stage.Advance(input, dt);
            }

            Assert.That(stage.IsComplete, Is.True,
                $"Com a rua diagonal curva de pedra reaberta ao sul dos bancos, a fase deve completar a {hz} Hz (despertou {sim.AwakenedFlowerCount}/20; Yuna em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, estado={sim.GirlState}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
            Assert.That(sim.AwakenedFlowerCount, Is.GreaterThanOrEqualTo(sim.RequiredAwakenedForExit),
                "A conta do portão (14) deve ser satisfeita.");
            Assert.That(sim.TotalCallsCount, Is.GreaterThan(0));

            // Ao menos uma flor do bolso norte deve despertar na subida
            // pela rua diagonal curva até o portão (0, 70).
            int pocketAwakened = 0;
            foreach (string id in new[]
            {
                "poi_garden_arc_north_w", "poi_garden_arc_north_e",
                "poi_garden_bench_w", "poi_garden_bench_e"
            })
            {
                for (int i = 0; i < sim.Layout.FlowerPois.Count; i++)
                {
                    if (sim.Layout.FlowerPois[i].Id == id && sim.GetFlowerBloomStage(i) > 0)
                    {
                        pocketAwakened++;
                    }
                }
            }

            Assert.That(pocketAwakened, Is.GreaterThanOrEqualTo(1),
                "A travessia pela rua diagonal curva deve alcançar o bolso norte.");
        }

        [Test]
        public void Yuna4DirSpriteAnimator_ResolvesAllFourDirections_AndAdvancesWalkFrames()
        {
            Assert.That(FlowerHouseYunaRigState.ResolveFacing(1f, 0.1f, FlowerHouseFacingDirection.Down),
                Is.EqualTo(FlowerHouseFacingDirection.Right));
            Assert.That(FlowerHouseYunaRigState.ResolveFacing(-1f, 0.1f, FlowerHouseFacingDirection.Down),
                Is.EqualTo(FlowerHouseFacingDirection.Left));
            Assert.That(FlowerHouseYunaRigState.ResolveFacing(0.1f, 1f, FlowerHouseFacingDirection.Right),
                Is.EqualTo(FlowerHouseFacingDirection.Up));
            Assert.That(FlowerHouseYunaRigState.ResolveFacing(0.1f, -1f, FlowerHouseFacingDirection.Right),
                Is.EqualTo(FlowerHouseFacingDirection.Down));

            FlowerHouseYunaAnimFrame right0 = FlowerHouseYunaRigState.EvaluateFrame(
                FlowerHouseFacingDirection.Right,
                skipCycle: 0.1f,
                normalizedSpeed: 1f,
                herdingState: GirlHerdingState.FollowingFairy,
                isAdmiring: false,
                elapsedSeconds: 0.5f);

            FlowerHouseYunaAnimFrame left0 = FlowerHouseYunaRigState.EvaluateFrame(
                FlowerHouseFacingDirection.Left,
                skipCycle: 1.5f,
                normalizedSpeed: 1f,
                herdingState: GirlHerdingState.FollowingFairy,
                isAdmiring: false,
                elapsedSeconds: 0.9f);

            Assert.That(right0.Clip, Is.EqualTo(FlowerHouseYunaAnimClip.Walk));
            Assert.That(right0.FlipHorizontal, Is.False);
            Assert.That(left0.FlipHorizontal, Is.True);
            Assert.That(left0.FrameIndex, Is.Not.EqualTo(right0.FrameIndex));
        }

        [Test]
        public void ExternalGirlStep_AdvancesSkipCycleAndSpeedWhenWalkingSouth()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            float initialCycle = sim.GirlSkipCycle;

            // Walking directly south (facingZ = -1) with positive speed must advance GirlSkipCycle cleanly.
            sim.ApplyExternalGirlStep(sim.GirlX, sim.GirlZ - 0.2f, facingX: 0f, facingZ: -1f, speed: 2.5f, dt: 0.1f);

            Assert.That(sim.GirlSpeed, Is.EqualTo(2.5f).Within(0.001f));
            Assert.That(sim.GirlFacingZ, Is.EqualTo(-1f).Within(0.001f));
            Assert.That(sim.GirlSkipCycle, Is.GreaterThan(initialCycle + 0.5f));
        }

        [Test]
        public void YunaAdmireClip_CyclesJoyfulFramesAndShrinksShadowOnJumpFrame()
        {
            FlowerHouseYunaAnimFrame reach = FlowerHouseYunaRigState.EvaluateFrame(
                FlowerHouseFacingDirection.Down,
                skipCycle: 0f,
                normalizedSpeed: 0f,
                herdingState: GirlHerdingState.Distracted,
                isAdmiring: true,
                elapsedSeconds: 0.05f,
                faceTargetLeftWhenAdmiring: true);

            FlowerHouseYunaAnimFrame jump = FlowerHouseYunaRigState.EvaluateFrame(
                FlowerHouseFacingDirection.Down,
                skipCycle: 0f,
                normalizedSpeed: 0f,
                herdingState: GirlHerdingState.Distracted,
                isAdmiring: true,
                elapsedSeconds: 0.56f,
                faceTargetLeftWhenAdmiring: false);

            Assert.That(reach.Clip, Is.EqualTo(FlowerHouseYunaAnimClip.Admire));
            Assert.That(reach.FlipHorizontal, Is.True);
            Assert.That(jump.Clip, Is.EqualTo(FlowerHouseYunaAnimClip.Admire));
            Assert.That(jump.FrameIndex, Is.EqualTo(5));
            Assert.That(jump.ShadowScale, Is.LessThan(0.95f));
        }

        [Test]
        public void ExternalGirlStep_PushesYunaOutsideSolidFurnitureObstacles()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());

            // Attempt to step directly into the center of the central octagonal island (0, 16.45, halfW=4.95, halfD=3.55)
            sim.ApplyExternalGirlStep(0.5f, 16.45f, 0f, 1f, 2.5f, 0.05f);

            bool insideIsland = Math.Abs(sim.GirlX) < 4.95f && Math.Abs(sim.GirlZ - 16.45f) < 3.55f;
            Assert.That(insideIsland, Is.False, $"Yuna must be pushed outside the central island, ended at ({sim.GirlX:F2}, {sim.GirlZ:F2}).");

            // Verify the walkable corridor between the octagonal island and upper-right orchid table stays wide open
            sim.ApplyExternalGirlStep(5.2f, 21.1f, -1f, 1f, 2.5f, 0.05f);
            Assert.That(sim.GirlX, Is.EqualTo(5.2f).Within(0.05f), "Corridor between island and orchid table must stay unobstructed.");
            Assert.That(sim.GirlZ, Is.EqualTo(21.1f).Within(0.05f), "Corridor between island and orchid table must stay unobstructed.");
        }

        [Test]
        public void ConservatoryAssets_MapIs4KUncompressedOnWebGL_AndStageMusicPreloadsCleanly()
        {
            var mapTex = UnityEngine.Resources.Load<UnityEngine.Texture2D>("FlowerHouse/flower_house_map_2d");
            Assert.That(mapTex, Is.Not.Null, "4K conservatory map texture must exist in Resources.");
            Assert.That(mapTex.width, Is.GreaterThanOrEqualTo(2700), "Conservatory map width must remain 4K-grade to avoid zoom pixelation.");
            Assert.That(mapTex.height, Is.GreaterThanOrEqualTo(4000), "Conservatory map height must remain 4K-grade to avoid zoom pixelation.");

            var leftDoor = UnityEngine.Resources.Load<UnityEngine.Texture2D>("FlowerHouse/door_leaf_left");
            var rightDoor = UnityEngine.Resources.Load<UnityEngine.Texture2D>("FlowerHouse/door_leaf_right");
            Assert.That(leftDoor, Is.Not.Null);
            Assert.That(rightDoor, Is.Not.Null);
            Assert.That(leftDoor.height, Is.GreaterThanOrEqualTo(540), "Sliced door leaves must match 4K map density.");
            Assert.That(rightDoor.height, Is.GreaterThanOrEqualTo(540), "Sliced door leaves must match 4K map density.");

            var mapImporter = UnityEditor.AssetImporter.GetAtPath("Assets/Art/FlowerHouse/Resources/FlowerHouse/flower_house_map_2d.png") as UnityEditor.TextureImporter;
            Assert.That(mapImporter, Is.Not.Null);
            UnityEditor.TextureImporterPlatformSettings webSettings = mapImporter.GetPlatformTextureSettings("WebGL");
            Assert.That(webSettings.overridden, Is.True, "WebGL platform settings must be overridden on conservatory map.");
            Assert.That(webSettings.maxTextureSize, Is.EqualTo(4096), "WebGL maxTextureSize must allow full 4096px map.");
            Assert.That(webSettings.textureCompression, Is.EqualTo(UnityEditor.TextureImporterCompression.Uncompressed),
                "WebGL map texture must stay uncompressed to prevent 4x4 DXT block jaggies on zoomed linework.");

            var theme = UnityEngine.Resources.Load<UnityEngine.AudioClip>("FlowerHouseAudio/flower-house-baroque");
            Assert.That(theme, Is.Not.Null, "FlowerHouse baroque theme must be loadable from Resources.");
            Assert.That(theme.preloadAudioData, Is.True, "Stage music must have preloadAudioData=true so WebGL decodes buffer before Play().");
            Assert.That(theme.length, Is.GreaterThan(60f), "Baroque theme must be a full-length loop, not a stub clip.");
        }

        [Test]
        public void ProgressGuard_ReleaseValve_NineOfTwentyAtSouthArc_NeverLocksAt4220()
        {
            // Caso exato de jardim8 (9/20 despertadas, âncora em 43,20 com
            // as duas flores do arco sul despertadas + 7 da estufa, restando
            // apenas 4 flores no bolso norte >= 42,20 quando ainda faltam 5
            // para 14/20): a válvula deve descer para o terraço (31,90 - 1,0
            // = 30,90) em vez de travar em Math.Min(42,20, 57,20).
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            var sim = new FlowerHouseSimulation(layout);
            var guard = new GirlProgressGuard(layout, layout.GirlStartZ);
            guard.SetExitRequirement(sim.RequiredAwakenedForExit);

            int conservatoryAwakened = 0;
            for (int i = 0; i < layout.FlowerPois.Count && conservatoryAwakened < 7; i++)
            {
                if (layout.FlowerPois[i].Z < 30f)
                {
                    guard.ObserveAwakenedPoi(i);
                    conservatoryAwakened++;
                }
            }

            guard.ObserveAwakenedPoi(FindPoiIndex(layout, "poi_garden_arc_south_w"));
            guard.ObserveAwakenedPoi(FindPoiIndex(layout, "poi_garden_arc_south_e"));
            Assert.That(guard.AwakenedCount, Is.EqualTo(9));

            Assert.That(guard.IsReleaseActive, Is.True,
                "Com 9/20 despertadas e só 4 flores alcançáveis acima de 42,20 (faltam 5), a válvula deve abrir.");
            Assert.That(guard.FloorZ,
                Is.EqualTo(31.90f - FlowerHouseSimulation.ProgressFloorToleranceMeters).Within(1e-3f),
                "O piso deve descer ao terraço (30,90) e nunca travar em 42,20.");
        }

        [Test]
        public void ProgressGuard_Escape_NarrowCorridorUsesShortLateral_AndNorthWallDoesNotPushBlindly()
        {
            // Corredor estreito: 0,90 m bate na parede lateral, mas 0,45 m
            // está livre; depois, num canto fechado ao norte e nas laterais,
            // ResolveEscapeDirection retorna (0,0) e GirlStuckRecovery cai
            // em Repath em vez de empurrar (0,+1) contra parede sólida.
            var narrowLayout = new FlowerHouseLayout(
                -12f, 12f, 0f, 30f,
                girlStartX: 0f, girlStartZ: 10f,
                fairyStartX: 0f, fairyStartZ: 12f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 29f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>(),
                obstacles: new List<FlowerHouseObstacleSpec>
                {
                    // Face interna oeste em -1,60 (expandida -1,16 -> X=-0,90 bate, X=-0,45 passa; X=0 livre)
                    new FlowerHouseObstacleSpec("wall_w", -2.10f, 15f, 0.50f, 4.0f, 1.0f, false, false),
                    // Face interna leste colada em +0,70 (expandida +0,26 -> +0,45 bloqueado)
                    new FlowerHouseObstacleSpec("wall_e", 1.20f, 15f, 0.50f, 4.0f, 1.0f, false, false),
                    // Parede norte bloqueando +Z em Z=15,70 (expandida 15,26 -> 15+0,45=15,45 bloqueado)
                    new FlowerHouseObstacleSpec("wall_n", 0f, 16.20f, 3.0f, 0.50f, 1.0f, false, false),
                });
            var guard = new GirlProgressGuard(narrowLayout, startZ: 10f);
            guard.ResolveEscapeDirection(0f, 15f, preferredSideSign: 1f, enforceFloor: true,
                out float shortDirX, out float shortDirZ);
            Assert.That(shortDirX, Is.EqualTo(-1f).Within(1e-4f),
                "Passo lateral curto de 0,45 m deve encontrar saída oeste quando 0,90 m bate.");
            Assert.That(shortDirZ, Is.EqualTo(0f).Within(1e-4f));

            // Agora fecha também o oeste a 0,45 m: lateral e norte bloqueados -> (0,0).
            var culDeSacLayout = new FlowerHouseLayout(
                -12f, 12f, 0f, 30f,
                girlStartX: 0f, girlStartZ: 10f,
                fairyStartX: 0f, fairyStartZ: 12f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 29f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>(),
                obstacles: new List<FlowerHouseObstacleSpec>
                {
                    new FlowerHouseObstacleSpec("wall_w", -1.20f, 15f, 0.50f, 4.0f, 1.0f, false, false),
                    new FlowerHouseObstacleSpec("wall_e", 1.20f, 15f, 0.50f, 4.0f, 1.0f, false, false),
                    new FlowerHouseObstacleSpec("wall_n", 0f, 16.20f, 3.0f, 0.50f, 1.0f, false, false),
                });
            var culDeSacGuard = new GirlProgressGuard(culDeSacLayout, startZ: 10f);
            culDeSacGuard.ResolveEscapeDirection(0f, 15f, preferredSideSign: -1f, enforceFloor: true,
                out float blockedX, out float blockedZ);
            Assert.That(blockedX, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(blockedZ, Is.EqualTo(0f).Within(1e-4f),
                "Quando lateral e norte estão bloqueados, não pode empurrar (0,+1) contra parede sólida.");

            var recovery = new GirlStuckRecovery();
            Assert.That(recovery.FallbackWhenEscapeBlocked(), Is.EqualTo(GirlStuckAction.Repath));
        }

        [Test]
        public void ProgressGuard_ResolveTarget_DiscardsBlockedLateralLatch_AndRespectsReachabilityPredicate()
        {
            // Obstáculo central cruzado pelo segmento Yuna->destino, mas com
            // paredes laterais nas posições onde WaypointFor cairia: o latch
            // lateral inválido deve ser descartado em favor do destino válido,
            // e o predicado externo de componente NavMesh também deve vetar
            // waypoints isolados.
            var layout = new FlowerHouseLayout(
                -12f, 12f, 0f, 30f,
                girlStartX: 0f, girlStartZ: 10f,
                fairyStartX: 0f, fairyStartZ: 24f, fairyStartY: 1.6f,
                exitX: 0f, exitZ: 29f, exitRadius: 1.5f,
                flowerPois: new List<FlowerPoiSpec>(),
                obstacles: new List<FlowerHouseObstacleSpec>
                {
                    new FlowerHouseObstacleSpec("center_block", 0f, 16f, 2.0f, 1.5f, 1.0f, false, false),
                    // Bloqueiam exatamente os dois cantos WaypointFor (±(2,0 + 0,44 + 1,0) = ±3,44; Z = 17,5 + 0,44 + 0,8 = 18,74)
                    new FlowerHouseObstacleSpec("wing_w", -3.5f, 18.7f, 0.8f, 0.8f, 1.0f, false, false),
                    new FlowerHouseObstacleSpec("wing_e", 3.5f, 18.7f, 0.8f, 0.8f, 1.0f, false, false),
                });
            var guard = new GirlProgressGuard(layout, startZ: 10f);
            guard.ResolveTarget(-0.4f, 12f, 0f, 22f, out float rx, out float rz);
            Assert.That(guard.HasLatchedWaypoint, Is.False,
                "Latch lateral dentro de obstáculo vizinho expandido deve ser descartado.");
            Assert.That(rx, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(rz, Is.EqualTo(22f).Within(1e-3f));

            // Agora sem asas físicas, mas com predicado NavMesh rejeitando os cantos laterais:
            var openLayout = CreateIslandGuardTestLayout();
            var navGuard = new GirlProgressGuard(openLayout, startZ: 10f);
            navGuard.ResolveTarget(
                -1f,
                12f,
                0f,
                24f,
                out float navRx,
                out float navRz,
                (px, pz) => Math.Abs(px) < 2.0f);
            Assert.That(navGuard.HasLatchedWaypoint, Is.False,
                "Waypoint lateral fora do componente alcançável do NavMesh deve ser descartado.");
            Assert.That(navRx, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(navRz, Is.EqualTo(24f).Within(1e-3f));
        }
    }
}
