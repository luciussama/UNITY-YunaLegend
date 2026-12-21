# Auditoria total da FlowerHouse — Guardrail regra 24

**Data:** 2026-12-21 · **Branch:** `refinamento-fase-das-flores` (fee5224)
· **Plano:** diário #3387 (guardrail) / #3389 (esta auditoria)
· **Escopo:** mapeamento e prova. Nenhuma colisão/layout foi alterado;
nenhum commit foi feito.

**Veredito do playtest (Sérgio, jardim7):** "ela ainda se esconde no
meio dos objetos e entra no meio das flores", com a varredura do
modelo Core verde.

**Conclusão da auditoria, em uma frase:** o veredito dele está certo
e a varredura verde não o contradiz — porque a varredura nunca olhou
para a arte nem para o runtime: ela prova caixas contra caixas. Contra
a arte real (máscara por pixel) e contra as medidas reais do sprite,
existem invasões quantificadas nos pés, no corpo e na visibilidade —
detalhadas abaixo, com as dúvidas declaradas em `duvidas.md`.

---

## 1. O que as provas atuais provam — e o que não provam

Lido do código dos testes (`FlowerHouseSimulationTests.cs`):

| Prova | O que ela realmente verifica |
|---|---|
| Varredura anti-mato | Grade de 0,5 m; "alcançável" = centro fora de todos os AABBs expandidos por 0,44 m; o ponto não pode cair no AABB de vegetação **encolhido de 0,5 m** — ou seja, ela *assume* que a folhagem pintada é exatamente "AABB − 0,5 m". Nenhum pixel da arte é lido. |
| Varredura chão-somente | Mesma grade/mesmo modelo; o ponto não pode cair nas 16 `NonFloorRegions` — caixas medidas à mão e codificadas no layout. Também caixa contra caixa. |
| Testes de stand | O disco do stand não intersecta AABBs expandidos pelo raio sólido. Caixa contra caixa, de novo. |
| Piloto QA (Core) | Completa a fase na simulação pura com o mesmo modelo de AABBs e push-out — não usa NavMesh, não usa sprite, não usa sorting. |

Nenhuma dessas provas modela: (a) um único pixel da arte; (b) o bake
do NavMesh (voxel, erosão); (c) o `NavMeshAgent` e os
`SamplePosition` do runtime; (d) o tamanho desenhado do sprite da
Yuna; (e) a ordem de desenho (sorting) dela contra os painéis;
(f) fuga, sidestep e a coreografia de saída, que seguem caminhos de
código diferentes do follow comum.

## 2. Entregável 1 — A máscara 100% da arte

**Artefatos:** `mask_casa_classes.png/.npy`,
`mask_jardim_classes.png/.npy` (resolução nativa),
`mask_mundo_classes.png/.npy` (arte efetiva combinada, grade de
0,05 m), `mask_*_duvidas.png/.npy`, `legenda_classes.json`,
`classificar_paineis.py` (método executável), `duvidas_regioes.json`,
`stats_classificacao.json`.

**Painéis:** casa 2732×4096 px (31,2 × 42,4 m; **escala não uniforme**:
87,6 px/m em X, 96,6 px/m em Z — o sprite é esticado ~10% na
vertical); jardim 1296×1952 px (31,2 × 47,0 m; 41,5 px/m). O jardim
(sortingOrder −199) cobre a casa (−200) em Z 28–39,4: a arte efetiva
nessa faixa é a do jardim (dúvida D9).

**Método** (determinístico, sem ML; detalhes no cabeçalho do script):
regras HSV por pixel → água restrita à bacia da fonte → rede de chão
por componentes conexos semeados em 17 pontos de chão conhecidos
(stands/caminhos medidos) com ponte de 0,09 m sobre juntas →
vegetação = folhagem + florações + solo do canteiro → objeto =
restante no jogável → fundo = fora do retângulo jogável + faixa do
backdrop. Juntas finas (< 0,05 m, ≥ 75% cercadas de chão) são
absorvidas como textura do piso. Duas correções de calibração foram
necessárias e estão documentadas no script: (i) a pedra do jardim é
dourada (matiz 42–60) e a primeira calibração lia o **caminho do
portão e os stands dos bancos como OBJETO**; (ii) aglomerados de
hortênsia azul fora da bacia eram lidos como ÁGUA (19,5 m²).

**Classes no mundo combinado** (grade 0,05 m, retângulo inteiro dos
painéis): CHÃO 485.481 células, VEGETAÇÃO 129.073, OBJETO 66.490,
ÁGUA 5.056, FUNDO 287.340.

**Mapa de dúvidas:** candidatos contestados (duas regras no mesmo
pixel), banda de ±0,15 m de toda fronteira CHÃO×não-CHÃO, componentes
de "chão" sem semente, solo sem folhagem, zonas manuais (slots, borda
do backdrop, anel da bacia). Total: casa 4.688.413 px, jardim
1.120.657 px; dentro do jogável, 285 + 122 componentes ≥ 0,05 m²
(`duvidas_regioes.json`). As dúvidas de decisão estão em
`duvidas.md` (D1–D11).

**Limites honestos do método:** pintura em aquarela não tem fronteira
de pixel exata — a banda de ±0,15 m é a incerteza real da leitura. A
separação VEGETAÇÃO×OBJETO em sombra é fraca (folhagem escura lê como
objeto); a fronteira que sustenta o guardrail é CHÃO×não-CHÃO. Madeira
de móvel e assoalho são indistinguíveis por pixel (D3).

## 3. Entregável 2 — Mapa de invasão (silhueta × colisão)

**Artefatos:** `mapa_invasao.csv` (disco máximo por obstáculo, com
posição), `mapa_invasao_silhueta.csv` (silhueta fora do AABB por
obstáculo — atribuição pelo AABB mais próximo, **limite superior**:
obstáculos colados em parede/canteiro absorvem parte da silhueta
vizinha), `invasao_global.json`, `recortes/` (arte × máscara × disco
nos pontos críticos).

**As medidas do corpo dela** (alfa das tiras, limiar 128, PPU 205,
escala visual 0,96 × 1,25 = 1,20): altura acima dos pés **2,45–2,64 m**
conforme a tira; meia-largura **0,59–0,77 m** (admire é a mais larga);
projeção da cabeça no plano do chão (billboard a 55°): **2,02–2,17 m
para o norte dos pés**. Contra isso, o modelo de colisão inteiro usa
um disco de **0,44 m** (sólido) / 0,36 m (raio base). A sombra dela
mede 1,40 × 0,88 m.

### 3.1 Pés (disco sólido de 0,44 m, modelo Core)

Grade de 0,10 m sobre os centros alcançáveis pelo modelo atual
(55.982 centros; 559,8 m²). Fração cujo disco toca não-chão pintado:

| Disco sobre não-chão | Centros | % |
|---|---|---|
| > 0 (qualquer pixel) | 47.280 | 84,5% |
| > 0,01 m² | 26.474 | 47,3% |
| > 0,03 m² | 17.037 | 30,4% |
| > 0,05 m² | 11.990 | 21,4% |
| > 0,10 m² | 7.138 | 12,8% |
| > 0,15 m² | 4.728 | 8,4% |
| > 0,30 m² | 1.232 | 2,2% |
| > 0,50 m² | 231 | 0,4% |

A faixa "> 0" inclui decoração pintada sobre a pedra (D6). As faixas
≥ 0,05 m² não são explicáveis por decoração: são folhagem/objeto real
além das caixas. **Disco 100% sobre não-chão (0,6025 m²)** acontece
nos fins norte dos slots — (±11,7; Z 66,7–68,2): ali a arte é sebe
(D1), mas o modelo deixa o centro dela ficar.

Piores aproximações por obstáculo (disco máximo na posição legal mais
próxima, `mapa_invasao.csv`): backdrop do portão **0,603** em
(±11,7; 68,16); pilastra oeste **0,455** em (−11,56; 13,66); sebe
`garden_hedge_w_h1` **0,410** em (−7,46; 41,26); bojo da vela oeste
**0,405** em (−1,46; 61,11); arcos da fonte `s2` **0,398–0,400**;
franjas do vão sul **0,385–0,393**; ilha central **0,243** (a base de
madeira dela, D3); canteiros do portão **0,205–0,265**.

### 3.2 Corpo (projeção do sprite)

Retângulo do corpo X ±0,70 m, Z [0, +2,06 m] a partir dos pés, sobre
os mesmos centros: > 0 em 91,6%; > 0,25 m² em 26,6%; **> 0,5 m² em
16,1%**; > 1,0 m² em 6,1%; > 2,0 m² em 0,6%. Máximo 2,87 m² (o
retângulo inteiro) nos fins dos slots. Quanto disso é "dentro do
objeto" vs "na frente dele" é a decisão D7 — a auditoria quantifica,
não decide.

### 3.3 Stands de admirar (os 20 POIs)

Quadrado do stand (limite superior do disco) sobre não-chão /
corpo-admire na pior direção (retângulo ±0,77 × 2,17 m):

| Stand | □ stand s/ não-chão (m²) | Corpo admire (m²) |
|---|---|---|
| poi_garden_arc_north_w | **0,560** | 1,273 |
| poi_garden_arc_south_w | **0,495** | **1,960** |
| poi_garden_bench_w | **0,470** | 0,885 |
| poi_garden_arc_south_e | 0,368 | 1,155 |
| poi_garden_bench_e | 0,240 | 0,803 |
| poi_exit_shelf_e | 0,208 | 0,913 |
| poi_island_rare_south | 0,205 | 0,123 |
| poi_island_lily_e | 0,190 | 0,163 |
| poi_garden_arc_north_e | 0,150 | 0,698 |
| poi_entry_lavender_w | 0,128 | 0,138 |
| poi_entry_marigold_e | 0,118 | 0,075 |
| poi_exit_shelf_w | 0,105 | 1,203 |
| demais (8) | ≤ 0,078 | ≤ 0,638 |

Ou seja: mesmo **parada admirando**, nos stands do arco sul/norte e
dos bancos o corpo dela cobre 0,8–2,0 m² de flor/objeto pintado — é a
forma mensurável do "ela entra no meio das flores" parado.

### 3.4 Rota do piloto QA

Dos 32 pontos literais em `FlowerHouseQaPilot.cs`, **9 caem em
não-chão pintado**: bocas das passarelas (±10.8, 52.7) sobre mancha de
grama na borda do caminho (recorte `chk_boca_passarela_w.png`);
pontos dos slots (±11.6, 58.8) sobre pixels lidos como
vegetação/solo; (±11.8, 68.0) em sebe; (±11.8, 71.6/71.2) e
(−6.5, 71.6) no fundo ilustrado; (0, 16.7) é o centro da ilha
(referência do POI, não stand). A rota que "prova" a fase cruza
não-chão em pelo menos 8 pontos de navegação.

### 3.5 Silhuetas além das caixas (limite superior)

Transbordos por lado em `mapa_invasao_silhueta.csv`. Casos isolados e
confiáveis: ilha central — silhueta 2,04 m² fora do AABB, com
transbordo sul de **1,15 m** (a base de madeira, D3); canteiros do
portão — transbordo E/O de **1,16 m** (lóbulos do canteiro em direção
aos slots); muros do jardim — 0,88–0,98 m (base do muro + canteiro da
base). Para obstáculos colados uns nos outros, o número é limite
superior (absorve silhueta vizinha) e deve ser lido junto dos
recortes, não isolado.

## 4. Entregável 3 — Reconciliação runtime × modelo

Cada item é uma **hipótese verificável** com a evidência de código —
não uma certeza. A prova de cada uma está no plano da seção 5.

**H1 — Ela some atrás do painel no jardim norte (sorting).**
`SortingOrderForZ(z) = round((42 − z) × 20) + offset`. A Yuna usa
offset +10: a ordem dela cruza a do painel do jardim (−199) em
**Z = 52,45**, a das passarelas (−198) em Z = 52,40 e a da casa
(−200) em Z = 52,50. Se a ordem decide sozinha, ao norte de ~52,4 o
**corpo** dela desenha atrás dos painéis planos — enquanto a sombra
(−70 fixo) e a fada (offset +410/+420, sempre acima) continuam
visíveis. Evidências a favor: nos frames do portão da captura refN
(gate-2350/2420/2480, Z ≈ 70, ordem ≈ −550) só há sombra e fada, sem
corpo; a foto do playtest jardim7 (bancos, 9/20) mostra a fada e não
mostra a Yuna. Evidência inconclusiva: frame-2000 da refN a mostra
visível a oeste da fonte (Z ≈ 50–53, colado no cruzamento — sem log
de posição por frame não dá para fixar o Z). **É a hipótese nº 1 a
verificar** — ela sozinha explicaria "se esconde" mesmo com os pés
no chão. A mesma família: as sombras-cartoon dos obstáculos (−120)
também passam por cima do corpo dela ao norte de Z ≈ 50,5.

**H2 — Obstáculos mais finos que o voxel somem do bake.**
O bake usa voxel de 0,12 m; os corrimãos das passarelas têm 0,10 m de
largura e as peças `garden_hedge_*_h5_*` têm 0,20 m. O steering (que
vem da malha) pode rotear o centro dela através de corrimão/sebe
fina; o push-out do Core (exato, sobre AABBs) corrige a posição
depois — o efeito visível seria ela "esfregar" no corrimão e nas
pontas de sebe. Verificar: despejar a triangulação da malha assada
sobre os corrimãos, ou captura focada na travessia.

**H3 — Três raios diferentes governam o mesmo corpo.**
Core: raio 0,36 (movimento puro) e sólido 0,44 (push-out); bake:
erosão 0,36; `NavMeshAgent.radius = 0,48` (steering). Com
`updatePosition = false` o agente não a move, mas os cantos do
caminho e o grampo `SamplePosition(nextPos, 1,2 m)` operam com a
malha de 0,36: o grampo pode puxar a posição até 1,2 m lateralmente
até o ponto de malha mais próximo (inclusive através do canto de um
canteiro fino) antes do push-out — saltos laterais curtos perto de
obstáculos finos. O `girl_trace` já registra `res` × `smp`: a
verificação é medir |smp − res| nas capturas.

**H4 — Alvo dentro de AABB: no Easy não há projeção.**
A fada voa sobre tudo que não é `BlocksFairyFlight` — inclusive
canteiros e bancos — e o alvo de follow é a posição dela. No Normal,
`GirlProgressGuard.ResolveTarget` projeta o alvo para fora dos
AABBs expandidos; no **Easy a imposição é desligada**
(`enforceProgressFloor = !EasyMode && !IsFleeing`) e não há projeção:
ela encosta no AABB via NavMesh/push-out e o corpo (2,06 m de
projeção) cobre o objeto. O admire também para onde o follow a deixa
dentro do disco do stand — a posição exata é dependente do caminho,
não o centro do stand (a auditoria de stands mede o disco inteiro
como possibilidade).

**H5 — Fuga: sem guarda, com overshoot.**
Na fuga o alvo é o stand do POI de destino, a guarda de progresso é
desligada e a velocidade é ×1,6 com suavização (lerp dt×7,5): o
overshoot contra faces de AABB é plausível; a ejeção do push-out
segue lateral→norte→nunca-sul e pode ejetar o **corpo** visualmente
para dentro do objeto vizinho mesmo com o centro legal.

**H6 — Sidestep não é pré-checado.**
O destravamento aplica uma direção por 0,45 s em velocidade cheia
(~0,9–1,4 m) sem checar o trajeto contra AABBs/máscara — só o
push-out final age. No slot (1,62 m livres pós-erosão) um sidestep
lateral cruza o slot inteiro e a joga contra o corrimão/sebe opostos.

**H7 — A coreografia de saída ignora colisão e soma três efeitos.**
`StepExitWalk` interpola a posição em linha reta até (0, 73,5) sem
NavMesh nem push-out, com fade projetado (alpha → 0 nos últimos 45%
do trajeto). Somam-se: o fade, a H1 (ordem ≈ −550 no portão, atrás
de tudo) e a ilustração do portão. O "desaparecimento" que o Sérgio
relatou em 2026-12-21 é sobredeterminado — os três efeitos precisam
ser separados na captura de prova antes de qualquer correção.

**H8 — Sombras falsas dos AABBs desenham sobre o chão (e sobre ela).**
Cada AABB ganha uma sombra-cartoon de 2,04×/2,02× o seu tamanho,
deslocada (+0,22, −0,28), a −120 (D11). Ao norte de Z ≈ 50,5 ela
também desenha sobre o corpo da Yuna (ver H1).

**H9 — A faixa Z 28–28,5 tem colisão da casa sobre arte do jardim.**
`back_bench_*` (medidos no painel da casa) avançam até Z 28,5, mas a
arte visível a partir de Z 28 é o painel do jardim (D9). A colisão
na emenda segue a medição do painel que o jogador não vê.

**H10 — O NavMesh não é o modelo da varredura.**
A varredura usa AABBs expandidos analiticamente; o runtime usa malha
assada com voxel 0,12 e erosão 0,36, `SamplePosition` com raios de
1,0/1,2 m e steering do agente. Mesmo que os AABBs fossem perfeitos,
a malha é uma aproximação rasterizada deles — cantos e tiras finas
(slots, pinch, canal da passarela de 0,75 m) são onde as duas
representações mais divergem. Nenhum teste atual compara a malha
assada com os AABBs.

## 5. Entregável 4 — Plano de prova no runtime (desenhado; execução pendente do Mac)

**Objetivo:** provar frame a frame, no runtime real, o que a seção 3
mede no modelo — e decidir H1–H10.

**Instrumentação (atrás da flag QA, sem tocar gameplay):**
1. Estender o `girl_trace` existente (hoje 1×/s) para um registrador
   por frame: `[QA_EVENT] girl_frame` com índice do frame, `GirlX/Z`
   (F3), estado, `sortingOrder` calculado dela, posição/ortho da
   câmera. O log já existe em `GirlAIController.TickQaGirlTrace` —
   é o mesmo ponto de emissão, com período 0 e campos a mais.
2. Captura de frames sincronizada pelo mesmo índice (a ferramenta
   `FlowerHouseInsectVideoCaptureTests` já salva frames a 20 fps;
   basta gravar o índice no nome/log).

**Checador offline (Python, sobre `mask_mundo_classes.npy`):** para
cada frame registrado:
- classe sob os pés = CHÃO (ou tabuleiro);
- área do disco 0,44 sobre VEGETAÇÃO/ÁGUA/FUNDO/OBJETO (reportar por
  classe; critério proposto: zero acima de 0,005 m² para
  VEGETAÇÃO/ÁGUA — a tolerância final é a decisão D6);
- retângulo do corpo × não-chão, por classe e por obstáculo mais
  próximo (relatório para a decisão D7);
- ordem dela × ordens dos painéis naquele Z (decide H1 frame a
  frame);
- |smp − res| do trace (decide H3).

**Cobertura exigida:** piloto QA completo no Normal e no Easy;
caminhada de perímetro encostando em cada face de obstáculo nas
posições de `mapa_invasao.csv`; admire nos 20 stands; fuga nos POIs
com insetos; travessia das duas passarelas; sequência de saída
inteira (decide H7).

**O que NÃO dá para provar com o ferramental atual (declarado):**
prova em espaço de tela (o sprite dela composto sobre a pintura,
pixel a pixel) exigiria uma segunda renderização sem ela ou um
passe customizado — não existe hoje. As capturas antigas (refM/refN)
não têm log de posição por frame (o trace é de outra execução, a
1×/s): **não dá para provar retroativamente** onde ela estava em
cada frame salvo. A execução deste plano requer o Unity do Mac
(PlayMode/captura) — **pendente**, não afirmado como feito.

## 6. O que não foi possível mapear com certeza

1. **Fronteiras exatas da pintura** (±0,15 m em qualquer borda) —
   banda de dúvida declarada nos mapas, não resolvida.
2. **Madeira de móvel × assoalho** por pixel (D3) — exigiria
   segmentação por região desenhada à mão.
3. **Os slots dos bancos** (D1): a leitura por pixel e a medição das
   rodadas anteriores divergem; a arte em sombra não fecha a questão.
4. **Se H1 (sorting) realmente a esconde ao norte de Z 52,45** — a
   aritmética diz que sim, duas evidências apontam que sim, uma é
   inconclusiva; só a captura do plano da seção 5 decide.
5. **A malha assada real** (H2/H10): sem rodar o Unity não há como
   despejar a triangulação; o bake é determinístico a partir dos
   AABBs, mas a rasterização em voxel 0,12 não foi inspecionada.
6. **A separação VEGETAÇÃO×OBJETO em áreas de sombra** (folhagem
   escura lê como objeto): os totais por classe têm esse viés; a
   união não-chão, que é o que o guardrail cobra, não é afetada.

---

*Artefatos nesta pasta: `RELATORIO.md` (este), `duvidas.md`,
`legenda_classes.json`, `classificar_paineis.py`,
`analisar_invasao.py`, `mask_casa_classes.*`, `mask_jardim_classes.*`,
`mask_mundo_classes.*`, `mask_casa_duvidas.*`, `mask_jardim_duvidas.*`,
`mapa_invasao.csv`, `mapa_invasao_silhueta.csv`, `invasao_global.json`,
`duvidas_regioes.json`, `stats_classificacao.json`, `recortes/`.*
*Nenhum arquivo de gameplay, colisão ou layout foi alterado nesta
auditoria; nenhum commit foi feito.*
