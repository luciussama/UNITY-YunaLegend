# Anel de canteiros −1,0 m/lado — integração (FlowerHouse, 2026-12-21)

**Decisão de Sérgio:** ideia dele às 18:05 ("diminuir a faixa de canteiro
central, deixando ela mais livre para andar na lateral"), variante
−1,0 m/lado aprovada às 18:21 sobre o mock medido, arte de produção
aprovada às 18:37 ("praticamente não deu diferença"). Mock e verificação
da candidata: `~/workspace/proactivity/canteiro-central-mock-2026-12-21/`
(diário #3421–#3425). Esta integração executa a variante sobre a árvore
pós-revogação das passarelas (commits 94d2ce7 e 38bf259 abaixo na branch).

## O que mudou

1. **Painel:** `flower_house_garden_2d.png` substituído pela arte de
   produção aprovada — mesma resolução nativa (1296×1952), `.meta`/GUID
   `face9c75b8ff470390d46a6e6c042a58` intocados. md5: original
   `14a98ed2…` → novo `5ae0ae10…` (= candidata aprovada).
2. **Geometria:** os 17 segmentos `garden_arc_w/e_s1..s9` de
   `FlowerHouseLayout.cs` recuados pelo modelo validado na máscara da
   candidata (`shrink_obstacles(1,0)`): borda interna ancorada em
   |X| = 4,35 em todos, face externa −1,0 m preservando a margem de
   +0,5 m sobre a pintura nova. Exceção medida: `garden_arc_e_s1`
   recuou 0,45 m (AABB curta, mantém 0,5 m de AABB). **Os stands não se
   mexeram** (a borda interna é a âncora). Todo o resto do layout —
   selos dos slots e das luminárias, volta, canteiros do portão — ficou
   como estava.

## Larguras livres no layout final (máscara da pintura nova + layout final)

| Seção | Antes | Depois | Meta da variante |
|---|---|---|---|
| Típica (mediana) E / W | 0,60 / 0,60 m | **1,60 / 1,60 m** | 1,60 m |
| Escalonamento (Z 48,1) E / W | 0,40 / 0,40 m | **1,40 / 1,40 m** | 1,40 m |
| Trecho típico (Z 50,5) E / W | 1,60 / 1,60 m | **2,60 / 2,60 m** | 2,60 m |
| Volta (Z 54,6) E / W | 0,25 / 0,25 m | **1,25 / 1,25 m** | 1,25 m |
| Mínima aberta E / W | 0,25 / 0,25 m | **1,25 / 1,25 m** | 1,25 m |

Único estrangulamento restante: a aproximação da volta (Z 54,17–55,22)
a 1,25 m nos dois lados — o gargalo de desenho da própria variante
aprovada. Linhas < 1 m no anel: E 54,5% → 17,6%; W 60,3% → 16,3%.

## Alcançabilidade (flood-fill, mesmo método das análises anteriores)

- **16 dos 20 POIs alcançáveis — idêntico.** Os 4 do bolso norte seguem
  inalcançáveis.
- **Portão (0, 70): inalcançável — mesmo estado.** A distância da
  célula inundada mais próxima mudou de 17,168 m para 16,683 m porque
  o componente alcançável cresceu dentro do anel alargado; **o norte
  não reabriu**: fronteiras norte por setor idênticas (anel oeste
  55,22; espinha 45,92; anel leste 33,02 — valor pré-existente do
  modelo de máscara nos dois estados). Encolher o anel, sozinho, não
  reconecta o norte (o selo está na volta e na espinha) — a decisão do
  portão/flores segue com Sérgio.
- Área inundada total: 511,23 m².

## Auditoria da área alterada (skill yuna-collision-boundary-audit)

Banda lateral do anel (Z 41,0–59,5, |X| ≥ 4,35), centros inundados na
grade de 0,05 m, disco dos pés r = 0,44 m e projeção do corpo andando
(X ±0,70 m, Z [0, +2,06 m]) sobre a pintura — **antes × depois pela
mesma métrica** (`comparar_anel.py` / `comparacao_anel.json`):

| Métrica (banda do anel) | Antes | Depois |
|---|---|---|
| Centros inundados na banda | 7.533 | 12.673 |
| Disco sobre VEGETAÇÃO — média | 0,0251 m² | **0,0199 m²** |
| Disco sobre VEGETAÇÃO — % centros > 0,05 m² | 18,68% | **14,47%** |
| Disco sobre VEGETAÇÃO — % centros > 0,15 m² | 3,53% | **3,21%** |
| Disco sobre VEGETAÇÃO — máximo | 0,3775 m² | 0,385 m² |
| Disco sobre não-chão — máximo / média | 0,535 / 0,0594 m² | 0,535 / **0,0473 m²** |
| Corpo sobre VEGETAÇÃO — máximo / média | 2,125 / 0,2791 m² | 2,235 / **0,2642 m²** |

Leitura honesta:

- **A exposição dos pés à pintura de canteiro caiu** com o alargamento
  (média −21%; fatias acima dos dois limiares menores), porque o
  corredor mais largo tem muito mais centros longe das bordas.
- **O pior ponto é o mesmo canto pré-existente** — o degrau entre os
  segmentos s2/s3 no oeste (Z ≈ 47,3): 0,3775 → 0,385 m² (+0,008 m² =
  uma célula da grade). É o efeito de canto de AABBs escalonadas sobre
  pintura orgânica, já quantificado na auditoria do guardrail; o
  alargamento não criou invasão nova — deslocou o centro mais próximo
  ~0,9 m para leste, para o mesmo canto.
- **Corpo sobre vegetação segue na família da dúvida D7** (projeção do
  billboard sobre as flores ao admirar/andar junto ao canteiro), cuja
  tolerância é decisão aberta de Sérgio — média levemente menor,
  máximo levemente maior no mesmo canto do degrau. Nada foi decidido
  em silêncio: D7 continua aberta.
- Diagnóstico bruto declarado: VEGETAÇÃO pintada fora de qualquer
  AABB, somada sobre as bandas dos segmentos, foi de 9,65 para
  12,35 m². O número inclui franjas de outras massas das bandas
  (lóbulo do terraço, sebe) e a franja macia da aquarela; cresceu
  porque a faixa entre a face antiga e a nova dos AABBs do anel
  deixou de ser coberta por eles. A consequência que governa — o
  disco dela sobre a pintura — é a métrica da tabela acima, e ela
  melhorou. (Uma primeira tentativa de medir "borda pintada por
  corrida de VEG" atravessava massas vizinhas e foi descartada; o
  roteiro `auditar_anel.py` registra a troca de método.)

## Testes

- **Suíte local (harness): 760 testes, 756 verdes, 4 falhas = baseline
  exata** (3× `PilotProbe` externas + `ConservatoryAssets`) — zero
  regressões. Os testes do repo que travam o estado decidido seguem
  verdes com a geometria nova: piloto Normal desperta
  deterministicamente 14 e a fase não completa; Easy para na barreira;
  varredura chão-somente verde.
- **Sonda externa `PilotProbe` atualizada** ao estado decidido
  (`~/workspace/tools/verify/runner-branch/PilotProbeTests.cs`, fora
  do repo): em vez de exigir a conclusão antiga, trava
  `IsComplete == False` + 14 despertadas no Normal e parada na
  barreira (Z > 50) no Easy — espelho dos testes do repo.
- **Mac (EditMode completo + captura PlayMode):** ver o adendo de
  runtime ao fim deste relatório.

## Arquivos

- `auditar_anel.py` / `resultado_anel.json` / `mapa_anel.png` —
  auditoria do estado final (máscara reclassificada do painel do
  repo, layout final).
- `comparar_anel.py` / `comparacao_anel.json` — antes × depois pela
  mesma métrica.

## Adendo — prova de runtime no Mac (2026-12-21, pós-sync)

Sync por format-patch `e5cda57..HEAD` (diário excluído na aplicação,
com `git apply --exclude`) sobre o clone do Mac; verificação pós-sync:
md5 do painel = o da candidata aprovada e geometria do anel presente
no layout.

- **EditMode completo no Mac: 977 testes, 973 verdes, 4 falhas.** As
  4 falhas são todas do `FlowerHouseNavMeshTests` — arquivo-scratch
  do Gemini que vive só no clone do Mac (fora do repo), asserindo o
  mundo revogado das passarelas (tabuleiro→praça, junções, bolso);
  ele falha exatamente porque as passarelas foram eliminadas. **A
  suíte oficial do repo está 973/973 verde no Mac** (962 da sync
  anterior + 11 testes novos da locomoção).
- **Captura PlayMode** (receita corrigida: `-batchmode` SEM
  `-nographics`; 3.569 quadros a 20 fps; trace QA de 178 s em
  `~/workspace/tools/unity-validation/results/refR/trace-anel.txt`):
  o piloto sobe o anel oeste alargado de (−5,6; 42,2) ao pinch
  (−8,3; 55,2) entre t≈96–104 s, circulando pelo corredor novo sem
  travar; a fronteira norte medida no runtime (55,16) bate com a do
  flood-fill (55,22).
- **Vídeos de checkpoint (trechos contínuos, sem cortes):**
  - `results/refR/checkpoint-anel.mp4` (11,55 s) — a subida do anel
    oeste alargado até o pinch.
  - `results/refR/checkpoint-pes-parados.mp4` (6,05 s) — ela dirige
    para cima, trava na barreira do contorno e fica ~2,5 s no mesmo
    ponto do trace (−8,29; 55,16) **com os pés quietos**: a diferença
    média entre quadros cai de ~20 (andando) para 1,4 no ponto mais
    parado (melhor janela de 2 s: 3,9; o resíduo é fada voando, água
    e o sway de idle).
  - **Declaração honesta (regra 26):** a captura não contém um
    empurrão sustentado ≥ 2 s em `FollowingFairy` puro — o ciclo do
    piloto a move antes disso; a parada filmada é na barreira, em
    ciclo de distração do piloto, logo após a aproximação dirigida
    para cima. A prova de mecanismo da correção de locomoção são os
    11 testes unitários + a obediência do sim à velocidade medida; o
    cenário dedicado de empurrão sustentado (fada segurada além de
    uma borda selada por vários segundos) fica registrado como opção
    de prova adicional, não executada nesta rodada.
- Arquivo de captura temporário removido do clone do Mac ao fim da
  captura. Bateria do Mac ao fim: 29%, sem avisos térmicos.
