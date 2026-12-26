# Passarelas horizontais do portão — FlowerHouse (2026-12-21)

## Origem

Aprovação de Sérgio em 2026-12-21 16:14 -03 do par de passarelas
horizontais desenhado no mock das 14:42 (pontes de madeira atrás dos
bancos, cruzando os canteiros do portão até a espinha central de
pedra). É o elo que faltava ao bolso norte desde a revisão
chão-somente: com os dois trechos naturais selados (a volta das
hortênsias ganhou o par vertical; o fundo dos slots é sebe
inalcançável por decisão dele), a fase parava em 14/20.

## Geometria medida (máscara da auditoria, grade 0,05 m)

| Item | Oeste | Leste |
|---|---|---|
| Eixo Z do tabuleiro | 64,6 | 64,6 |
| Faixa Z do tabuleiro | [63,4, 65,8] | idem |
| Extensão X | [−12,3, −2,5] (9,8 m, centro −7,4) | [2,5, 12,3] (centro 7,4) |
| Vão sobre o canteiro | 8,52 m (obstáculo X ±[2,68, 11,20]); 8,43 m de folhagem pintada (±[3,03, 11,46]) | idem |
| Apoio no slot | faixa de pedra Z 64,25–64,75 atravessando o canal: CHÃO 86,2% na caixa | CHÃO 99,6% |
| Apoio na espinha | caixa X [−3,35, −2,5] × faixa: CHÃO 86,2%, OBJ 10,6%, VEG 3,1% | CHÃO 78,3%, OBJ 11,8%, VEG 9,8% |

- **Eixo 64,6 — desvio declarado (regra 26):** o relatório do selo
  recomendava o eixo em ≈64,0–64,5, dentro da faixa de aterrissagem
  [63,5, 65,0]. A face norte **pintada** dos bancos termina em
  Z 63,4 (borda do obstáculo `garden_bench_*`, sem margem); com a
  meia-profundidade do tabuleiro (1,2), o menor eixo cuja borda sul
  encosta nos bancos sem sobrepor a pintura é 63,4 + 1,2 = **64,6** —
  ainda dentro da faixa de aterrissagem. A faixa [63,4, 65,8] cobre
  integralmente a faixa de pedra medida do slot (64,25–64,75).
- **Apoios:** as duas extremidades de cada tabuleiro pousam sobre
  CHÃO medido. Na espinha, o restante da caixa de apoio é OBJ
  (pedras do pavimento e bases das velas), não canteiro; a leitura
  não depende da dúvida D2 (ver abaixo).
- Nenhuma extremidade ficou sem apoio medido — o trabalho não parou
  por dúvida de geometria.

## O que mudou

**`FlowerHouseLayout.cs`**
- Constantes `GateWalkwayCenterZ = 64.6`, `GateWalkwayDeckHalfDepth
  = 1.2`, `GateWalkwayDeckOuterX = 12.3`, `GateWalkwayDeckInnerX =
  2.5`, `GateWalkwayNorthEdgeZ = 65.8` (derivada).
- Canteiro do portão partido na faixa do tabuleiro:
  `garden_gate_bed_{w,e}` → `_south` (Z [59.67, 63.4]) e `_north`
  (Z [65.8, 68.52]); a união das peças = canteiro antigo menos a
  faixa. Corrimãos `garden_gate_walkway_rail_{w,e}_{south,north}`:
  0,10 m sobre as bordas longitudinais (centros a ±1,22 do eixo,
  faces internas a ±1,17 → vão de 2,34 m; 1,62 m após a erosão),
  cobrindo o vão do canteiro em X ±[2.68, 11.20].
- Selo norte dos slots recuado: obstáculos e regiões
  `garden_slot_seal_north_*` / `nonfloor_slot_north_*` agora em
  Z [65.8, 68.6] — começam na borda norte do tabuleiro. Ao norte da
  estrutura, a sebe segue selada (decisão intacta). Regiões de
  não-chão: 18 (inalterado).

**`HerdingPhaseManager.cs`** — sprites `GateWalkwayWest/East`: o
mesmo asset `flower_house_walkway.png` do par vertical, rotacionado
90° no plano (largura da textura em Z, comprimento em X), escala não
uniforme para a pegada exata (9,8 × 2,4 m), resolução cheia,
sortingOrder −198, leste espelhado pela escala do comprimento
negativa.

**`FlowerHouseQaPilot.cs`** (+ espelho em
**`FlowerHouseTouchControlsTests.cs`**) — as rotas oeste e leste
ganharam a cauda do tabuleiro: embarque medido no slot
(±11.75, 64.6 — centro do canal ao norte dos bancos, entre as faces
expandidas do muro, ∓11.86, e do canteiro, ∓11.64), travessia pelo
eixo (±8.0, 64.6) e (±4.6, 64.6), desembarque na praça
(±2.2, 64.6) e bolso (0, 64.0). Os pontos antigos sobre o backdrop
não voltaram.

**Testes** — lista de IDs de colisão atualizada (canteiro partido);
teste do selo atualizado (face sul = borda norte do tabuleiro,
varredura estendida ao fim do backdrop, item novo provando o
embarque caminhável); teste novo
`DefaultLayout_GateWalkwaysDeckStripIsFloorWithRails` fixando a
geometria do par horizontal no mesmo padrão do vertical.

## Provas

- **Suíte local (runner-branch): 749 testes, 748 verdes, 1 falha.**
  A única falha é a baseline conhecida `ConservatoryAssets_...`
  (exige Resources da Unity; falha local pré-existente, sem relação).
  A baseline anterior era 748 testes / 9 falhas: **as 8 falhas de
  conclusão fecharam** (ProbePilot ×3, QaPilot 30/60 Hz, Balance
  Easy/Normal, AnalogPad) — `QaPilot_CompletesHerdingOnNormal...`
  (com portão de saída 14/20) e `...OnEasyPreset` verdes: **a fase
  volta a completar no harness**, e a única rota ao bolso é o
  tabuleiro.
- **Flood-fill do modelo** (critério do sim: expansão 0,36, grade
  0,1 m, 8-conectividade; script `auditar_area.py`, seção E): com
  as passarelas, bolso (0, 64) e portão (0, 70) alcançáveis; com a
  faixa oeste bloqueada de volta, **selados**; com só a leste
  bloqueada, alcançáveis pela oeste — cada passarela basta, o par
  dá o caminho pelo lado em que ela estiver.

## Auditoria da área alterada (skill yuna-collision-boundary-audit)

Script: `auditar_area.py` (nesta pasta), sobre
`mask_mundo_classes.npy` da auditoria do guardrail.

- **Pés:** com o disco sólido (r 0,44) **inteiramente sobre o
  tabuleiro**, a fração sobre não-chão pintado fora da estrutura é
  **0,000 nos dois lados**. No segmento completo da travessia, a
  pior fração é 0,032 (oeste) / 0,024 (leste), e só no
  **desembarque**: o disco avança além da ponta do tabuleiro sobre
  respingos de classe OBJ da praça (pedras do pavimento), não
  vegetação.
- **Segmentos pré-existentes (inalterados por esta integração):**
  a subida do slot e a perna praça→bolso→portão mantêm o contato
  com a pintura que a auditoria global já media (pior 0,929 no slot
  oeste, em Z ≈ 63,0) — é a zona da dúvida D1 (máscara de dúvida
  1,00 nos slots), já declarada e decidida por Sérgio no selo; esta
  integração não a altera nem a amplia.
- **Corpo (métrica D7, só registro):** projetado sobre a travessia,
  o corpo cobre em média 1,55 m² (oeste) / 1,75 m² (leste) de
  pintura de canteiro — é o canteiro **sob** o tabuleiro: ela passa
  por cima, sobre a estrutura, como no par vertical. Sob os dois
  tabuleiros há 14,86 m² (oeste) e 15,67 m² (leste) de pintura
  VEG/OBJ — o vão que a estrutura vence.

## Dúvidas — estado (registradas, NÃO decididas)

- **D2 (filete de pedrinhas dos canteiros = chão?):** segue
  **aberta**. Registro desta rodada: a extremidade interna de cada
  tabuleiro pousa na praça da espinha, onde a máscara mede CHÃO
  dominante (86,2% oeste / 78,3% leste na caixa de apoio) — a
  geometria aprovada não depende da leitura do filete.
- **D7 (tolerância de cobertura do corpo):** segue **aberta**. Os
  números da travessia nova estão registrados acima para a decisão
  de Sérgio; nenhum critério foi assumido.
- G2/G3 (escopo do efeito de grama) não foram tocadas.

## Ressalva (regras 24/26)

A prova no **runtime real** (captura com as posições dela frame a
frame conferidas contra a máscara — item 4 da skill) segue pendente
da captura na Unity do Mac. O que está provado aqui é o modelo Core
(harness + flood-fill + máscara). A entrega de build desta fase
continua sob o portão da regra 24.

## Estado

Sem commit (aguardando revisão/aprovação de Sérgio). Diário: plano
#3402, info #3403 (claim esbarrou no registro obsoleto #501,
precedente #3388/#3394/#3398).
