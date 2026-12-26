# Varredura absoluta "nada de subir na parede" — FlowerHouse (2026-12-21)

## Origem

Ordem de Sérgio (2026-12-21 17:52 -03), sobre o mapa de
alcançabilidade pós-remoção das passarelas: **"Elimine completa
e absolutamente, tanto da parte verde quanto da vermelha, subir
naquela parede. Nada de subir na parede — segue o contorno do
chão."** Diário: #3417 (ordem), #3418 (plano), #3419 (claim ×
#501 obsoleto, precedente seguido). Sem commit.

## Método

O mesmo da auditoria do guardrail (regra 24) e do flood-fill da
remoção, sobre o layout RESULTANTE da remoção (85 obstáculos,
18 regiões de não-chão após os apertos; 81/16 antes):

- Máscara do mundo reconstruída dos painéis classificados
  (`mask_casa_classes.npy` / `mask_jardim_classes.npy`, jardim
  vence em Z ≥ 28) **sem** o overlay dos tabuleiros revogados;
  grade de 0,05 m. Classes: 1 CHÃO, 2 VEGETAÇÃO, 3 OBJETO,
  4 ÁGUA, 5 FUNDO.
- **Conjunto A (modelo da máscara):** centros caminháveis =
  célula CHÃO ou de DÚVIDA do classificador, dentro do retângulo
  jogável, fora de qualquer obstáculo expandido pelo raio dela
  (0,36 m) — **todos os componentes**, não só o inundado: o
  isolado de hoje pode ser conectado amanhã, e a ordem cobre
  verde e vermelho. Antes dos apertos: 239.430 centros em 5
  componentes (inundado 503,44 m²; bolso norte 71,64 m²; anel
  leste 17,56 m²; tiras dos slots 2 × 2,97 m²).
- **Conjunto B (controle, métrica C da auditoria):** modelo
  só-layout (limites encolhidos 0,79 m; obstáculos+regiões
  expandidos 0,44 m). Excedente B∖A: 422 centros, todos nas
  mesmas zonas do conjunto A (soleira do arco, arcos da fonte,
  faixa do portão) — nenhum achado de parede novo.
- Em cada centro: área (m²) do **disco dos pés** (r = 0,44 m) e
  da **projeção do corpo** (andar: X ±0,70 m, Z [0, +2,06 m];
  admirar: ±0,77/+2,17) sobre cada classe de não-chão, via
  convolução FFT (disco) e imagens integrais (corpo).
- Vereditos de parede foram confirmados por **recortes da arte**
  (`recortes/`): classe sozinha não decide — a máscara lê OBJETO
  em textura de pedra do caminho, no caminho claro da praça e na
  soleira de madeira (artefatos conhecidos, dúvidas D3/D6/D10).

## Achados de parede e apertos aplicados

### 1. Canais dos slots (zona D1) — APERTADO (selados de ponta a ponta)

As duas tiras isoladas (X ±[11,45, 11,95], Z [57,65, 64,6],
2,97 m² por lado) eram o último "verde/vermelho" sobre parede:

- **A pintura do canal é a face do muro de pedra coberta de
  trepadeira** e o encosto de madeira dos bancos — recortes
  `slot_oeste_meio.png` e `slot_leste_meio.png`: o disco dela
  fica sobre a face do muro, não sobre caminho nenhum.
- **100% das células das tiras são células de DÚVIDA** do
  classificador (a "pedra" do slot é leitura incerta: pedra em
  sombra descontínua misturada com solo e sebe — dúvida D1).
- Disco dos pés sobre não-chão: **média 0,27 m² (oeste) /
  0,19 m² (leste)** por posição; 78–79% das posições com
  > 0,05 m²; **só 7–10% das posições com o disco limpo**. Não
  existe posição na tira em que ela fique sobre chão de
  verdade: a tira (0,38–0,58 m úteis) é mais estreita que o
  disco (0,88 m) e o mosaico pintado não forma piso.

**Aperto:** selo sul dos slots — obstáculos
`garden_slot_seal_south_w/e` + regiões gêmeas
`nonfloor_slot_south_w/e` (X ±[11,0, 12,6], Z [57,3, 65,0]),
compondo com o selo norte existente um bloco único de sebe
inalcançável de **Z 57,3 (face norte da volta das hortênsias)
ao backdrop (68,6)**. Medida depois: as duas tiras somem do
modelo (componentes 5 → 3); nenhum outro componente muda.
**Impacto na alcançabilidade: nenhum** — as tiras já eram
isoladas do contorno (a volta inteira as fecha ao sul desde a
revogação) e nenhum POI, stand ou rota usa o canal (grep +
suíte). Não come chão legítimo: o que sai é célula de dúvida
sobre pintura de muro, provado por recorte.

### 2. Luminárias de parede da casa — APERTADO

Nas paredes laterais da casa, em (±11,6, 13,7), a pintura das
luminárias (vidro e suporte) avança além das pilastras (face
±12,0) até ~±11,1, sobre a borda do assoalho:

- Havia centros caminháveis **pousando na pintura da lâmpada**
  (recorte `casa_pilastra.png`: o centro do disco sobre o vidro
  da luminária oeste), com o disco cobrindo até **0,465 m²
  (oeste) / 0,360 m² (leste)** de OBJETO. Era o maior contato
  de disco com pintura vertical de toda a parte VERDE.
- Fora dessa faixa (Z 12–15, |X| > 10,8), nenhum outro ponto da
  casa tem disco sobre OBJETO > 0,10 m² junto às paredes.

**Aperto:** obstáculos `wall_lamp_w/e` (centro ±11,8, 13,7;
meia-extensão 0,95 × 0,75; face interna em ±10,85, espelhando
as pilastras: altura 3,2, bloqueiam o voo da fada). Medida
depois: centros na faixa ≥ 10,49 → o disco (0,44) alcança no
máximo ±10,93, **sem tocar a pintura** (borda ~±11,1); o
máximo de disco sobre OBJETO na casa cai de **0,465 →
0,1125 m²** (resíduo genérico de silhuetas, família D3/D7).
Área comida: 5,06 m² de faixa de dúvida junto às duas paredes
(a área inundada vai de 503,44 → 498,38 m²); o corredor da
casa segue com ~5 m livres no trecho; nenhum stand/rota ali.

## Registrado SEM aperto (com medida e motivo)

- **Fim do caminho do portão (Z > 71,65):** 594 centros além
  da borda norte do disco da saída com o disco sobre a pintura
  da treliça/fundo — até **0,29 m²** em (±1,77, 72,47); o
  recorte `portao_fim_caminho.png` mostra o disco sobre as
  ripas e rosas da treliça. **Não apertei:** é o corredor da
  saída (a cinemática de saída a conduz pelo portão, dirigida
  por tempo — `StepExitWalk`), e a sorte do portão é a decisão
  pendente de Sérgio no checkpoint (mover saída × repintar a
  espinha). Dentro da faixa de trabalho da saída (Z ≤ 71,65),
  o disco sobre FUNDO é **≤ 0,0175 m²** (derrame da borda
  orgânica da treliça, dúvida D4). Fica como o único ponto de
  pés-sobre-fundo restante, amarrado àquela decisão.
- **Cantos norte da praça do portão (±2,27, 68,12):** pés
  limpos (disco sobre FUNDO = 0); o **corpo** cobre até
  1,32 m² da pintura do fundo ao norte — recorte
  `praca_portao_canto.png`. É a cena do portão e a família da
  dúvida **D7** (corpo × objetos), que segue aberta e é dele;
  apertar por projeção de corpo comeria a praça inteira.
- **Fringe sul da casa (Z 1,22–1,57; 2.672 centros):** disco
  sobre FUNDO até 0,28 m² é artefato da definição da classe
  (fora do retângulo jogável ≡ FUNDO) na borda da entrada —
  não há parede ali (recorte `casa_borda_sul.png`), e os
  grampos reais da simulação mantêm o centro dela a ≥ 1,56 m
  (caminho puro) / 1,91 m (passo externo).
- **Contatos genéricos de silhueta (família da métrica B da
  auditoria, NÃO parede):** entroncamento do anel oeste
  (−11,42, 48,67; disco OBJETO 0,125 — o recorte
  `anel_entroncamento.png` mostra os pés sobre o caminho de
  pedra; o vermelho da máscara é textura da pedra lida como
  objeto); postes pintados da entrada do terraço (disco até
  ~0,3 m² sobre o topo dos postes, `terraco_leste.png` —
  adereços sem AABB, não parede); soleira de madeira do arco
  (disco 0,5625 sobre OBJETO em (0,03, 29,07) — o recorte
  `arco_soleira.png` mostra o disco sobre a viga de madeira,
  que É chão pela definição da classe 1); caminho claro da
  praça do portão lido como OBJETO (`praca_medallion.png` —
  pés sobre o caminho); silhuetas de móveis/ilha na casa
  (dúvidas D3/D7). Nenhum é apoio sobre parede; nenhum aperto
  nesta tarefa — apertar por esses números comeria o contorno
  legítimo (anel, soleira, praça).
- **Corpo sobre VEGETAÇÃO/OBJETO fora da faixa do portão**
  (máx. 2,67 m² no vão sul, 2,33 m² era dos slots — extinto):
  é a dúvida **D7** em aberto. Esta varredura não a decide:
  pés sobre o contorno é o critério da ordem; o corpo segue
  para a decisão dele.

## Provas

- **Varredura reexecutada pós-aperto** (`varrer_parede.py`;
  antes/depois em `resultado_parede_antes.json` /
  `resultado_parede.json`, `piores_posicoes_antes.csv` /
  `piores_posicoes.csv`): componentes 5 → 3 (tiras dos slots
  extintas); casa com disco sobre OBJETO máx. 0,1125 m²;
  disco sobre FUNDO fora da faixa do portão: só a fringe sul
  (artefato de borda) — **nenhum centro caminhável restante
  tem o disco sobre pintura de parede/sebe/fundo fora do
  corredor da saída**.
- **Flood-fill reexecutado** (`analisar_alcancabilidade_pos_
  aperto.py`, cópia do script da remoção sobre o layout novo;
  `resultado_alcancabilidade.json` desta pasta): **16 POIs
  alcançáveis (os mesmos), portão não alcançável a 17,168 m
  (idêntico)**, fronteiras norte idênticas (anel oeste 55,22;
  espinha 45,92); componentes isolados restantes: bolso
  (71,64 m²) e anel leste (17,56 m²). Mapa atualizado:
  `mapa_parede_pos_aperto.png` (hachurado = canais selados).
- **Varredura chão-somente da suíte:** verde (ver seção da
  suíte abaixo).
- **Suíte local (runner-branch):** **760 testes, 756 verdes,
  4 falhas — conjunto idêntico à baseline pós-remoção**:
  3× `PilotProbeTests.ProbePilot` (sondas do harness externo
  `~/workspace/tools/verify/`, já defasadas pela remoção —
  seguem assertando a conclusão antiga da fase) e 1×
  `ConservatoryAssets` (baseline local conhecida, Resources
  da Unity). **Zero regressões.** Os testes tocados por este
  trabalho estão verdes: selo integral dos slots (asserção da
  passagem invertida + geometria do selo sul), corredores sem
  o slot, contagem de regiões 16 → 18 e a varredura
  chão-somente. Resultado bruto:
  `~/workspace/tools/verify/runner-branch/TestResult-parede.xml`.

## Arquivos

- `varrer_parede.py` — a varredura (conjuntos A/B, disco e
  corpo por classe, agregados por componente × zona).
- `centros.py` — conferência da classe do pixel central.
- `resultado_parede{,_antes}.json`, `piores_posicoes{,_antes}.csv`.
- `analisar_alcancabilidade_pos_aperto.py` +
  `resultado_alcancabilidade.json` — flood-fill pós-aperto.
- `mapa_parede_pos_aperto.png` — mapa sobre a arte do jardim.
- `recortes/` — 12 recortes arte×máscara das posições decisivas.
- Layout: `FlowerHouseLayout.cs` (+4 obstáculos, +2 regiões).
- Testes: `FlowerHouseSimulationTests.cs` (selo integral,
  corredores sem o slot, contagem de regiões 16 → 18).
- Regras canônicas: regra 16, adendo do princípio absoluto.
