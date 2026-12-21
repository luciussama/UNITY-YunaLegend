# FlowerHouse — Camada superior + protótipo dos efeitos de grama

**Data:** 2026-12-21 · **Branch:** `refinamento-fase-das-flores` (sobre fee5224 + c2e9c49)
· **Planos:** diário #3392 (decisões de Sérgio) / #3393 (esta rodada)
· **Escopo:** correção de sorting (comportamento padrão, item 1 das
decisões) + protótipo atrás da flag QA dos efeitos de grama (item 2),
sem mudar mais nada do comportamento padrão. **Nenhum commit.**

**Decisões de Sérgio (2026-12-21) que esta rodada executa:**
1. Yuna e Nanda na camada superior, sempre acima dos objetos.
2. Ela pode entrar na grama **se** um efeito vender a entrada —
   avaliar (a) alfa/afundar e (b) grama se abrindo.
3. Se nenhum efeito for viável, ela nunca entra na vegetação.
4. Reduzir a grama dos caminhos é o último fallback (não usado).

---

## 1. Camada superior (item 1) — IMPLEMENTADO, é comportamento padrão

**Causa raiz confirmada por aritmética (hipótese H1 da auditoria):**
a ordem dela era `(42 − Z) × 20 + 10`; a do painel do jardim é
−199. As duas se cruzam em **Z = 52,45** — ao norte disso o corpo
desenhava atrás do painel plano, com sombra (−70) e fada visíveis.
A fada tinha o mesmo buraco mais ao norte: offset +420 a jogava
para trás do painel em **Z ≈ 71** (no vão do portão: ordem crua
−190 em Z 70, −240 em Z 75).

**Correção:** a matemática virou política pura no Core —
`FlowerHouseSortingPolicy` (`Core/Catalog/FlowerHouseSortingPolicy.cs`):

- `GirlOrderForZ(z) = max((42 − z) × 20 + 10, 300)`
- `FairyOrderForZ(z, offset) = max((42 − z) × 20 + offset, 340 + (offset − 420))`
  — corpo 420 → piso 340; anel 422 → 342; rastro 410 → 330.

O piso 300 vence a maior ordem de cenário da fase (arco = 254;
portal −197; passarelas −198; painéis −200/−199; sombras-cartoon
−120; auras −55). No sul, onde a fórmula crua já passa de 300
(Z < 27,5), **nada muda** — a profundidade relativa antiga fica
intacta onde ela já estava certa. A fada continua sempre acima da
Yuna, e as peças dela mantêm a ordem relativa entre si.

**Aplicado em:** `GirlAIController.SyncVisuals` e
`GirlAIController.StepExitWalk` (a saída pelo portão agora a mostra
cruzando **na frente** da ilustração da treliça — só o fade
projetado a some no fim, como a coreografia já previa);
`FairyController.Sync` (corpo/aura), `TickConductorRing` (anel) e
`TickFairyDustTrail` (rastro), via os adaptadores
`FlowerHouseSpriteLibrary.GirlSortingOrderForZ/FairySortingOrderForZ`.

**Sombras ficam no chão, como pedido:** sombra da Yuna segue fixa
em −70 e a projeção da fada em −50 — não entraram na política.

**Efeitos colaterais declarados:** (i) ao norte de Z ≈ 27,5 a Yuna
passa a desenhar na frente do arco de transição também ao norte
dele (antes: atrás) — é a decisão literal "sempre acima dos
objetos"; (ii) borboletas/vagalumes ambientes (offsets +360/+380
por Z) e os insetinhos (+320) não foram tocados: no extremo norte
eles podem ficar abaixo dela, coerente com a mesma decisão;
(iii) partículas de pólen (600) e pétalas da saída (650) e o HUD
de tela seguem acima dos personagens, como hoje.

**Prova (harness):** `FlowerHouseSortingPolicy` é Core puro e está
coberto por testes que varrem Z de 1,2 a 75,0 em passos de 0,1
exigindo ordem dela > 254 (maior cenário), fada > painel e > Yuna,
anel > corpo > rastro — ver seção 5.

## 2. Efeito (a) ALFA/AFUNDAR — VIÁVEL, protótipo implementado

**Veredito: viável sem ressalvas estruturais.** O sprite dela é um
`SpriteRenderer` comum com o material padrão de sprite; trocar o
material por um shader de sprite com uniforme de intensidade é o
caminho natural, e o afundamento é um deslocamento local do sprite
que o `SyncVisuals` já controla a cada frame.

**Como é dirigido (dados e constantes):**

- **Fonte de verdade:** a máscara da auditoria
  (`mask_mundo_classes.npy`, 0,05 m) reduzida para uma grade de
  **0,10 m** (maioria de bloco 2×2; desempate Chão > Vegetação >
  Objeto > Água > Fundo, para os tufos D6 não virarem vegetação na
  borda da pedra) e embutida como asset binário
  `Assets/Art/FlowerHouse/Resources/FlowerHouse/flowerhouse_ground_mask.bytes`
  (312 × 780 células, 243.360 bytes; origem X −15,6 / Z −3,0 —
  o retângulo inteiro dos painéis). Verificação de pontos na
  geração: início = Chão, centro da fonte = Água, centro da ilha =
  Vegetação, tabuleiro da passarela = Chão, portão = Chão, fundo da
  treliça = Fundo. (O centro do banco do mirante lê Chão — é a
  ambiguidade D3: madeira de móvel e assoalho têm a mesma cor; a
  máscara sozinha não localiza móvel de madeira, o AABB é quem
  manda — já era assim na auditoria.)
- **Core puro:** `FlowerHouseGroundMask` (lookup de classe +
  `VegetationFractionAround`) e `GirlGrassEffect` (alvo +
  amortecimento). O alvo **não é binário**: é a fração do disco
  sólido dela (r = 0,44 m) sobre células de Vegetação, com zona
  morta até 0,15 (tufo decorativo não dispara), rampa até saturar
  em 0,75. Entrada a 2,5/s (~0,4 s até o pleno), saída a 1,8/s.
- **Runtime (só com a flag QA ligada):** `GirlAIController` carrega
  a máscara via `Resources`, cria o material com o shader
  `YunaLegend/FlowerHouse/GirlGrassFade`
  (`Assets/Art/FlowerHouse/Shaders/FlowerHouseGirlGrassFade.shader`,
  derivado do Sprites/Default que o resto da fase usa) e a cada
  frame escreve `_GrassIntensity`. O shader multiplica o alfa por
  uma banda vertical (v = 0 nos pés → `_FeetMinAlpha` = 0,22;
  v ≥ 0,40 → alfa intacto) e escurece a banda em 15% — as pernas
  "entram" na grama sem tocar saia/tronco/rosto. O afundamento
  (`GirlGrassEffect.MaxSinkMeters` = 0,16 m) desce o sprite no
  `SyncVisuals`, somado ao pulinho normal. Log
  `[QA_EVENT] grass_fx` a 2 Hz (posição, classe sob os pés, fração,
  alvo, intensidade) para a captura conferir número com imagem.
- **Fora do QA:** o material nem é criado; zero leitura de máscara;
  o caminho do jogador é byte a byte o de antes (mais o sorting).

**Limites honestos do protótipo:** (i) em build de jogador,
`Shader.Find` pode não achar o shader por stripping — o código
degrada com aviso e sem efeito; se o efeito for aprovado, o shader
precisa entrar em Always Included Shaders ou num asset de
material; (ii) a banda de fade é fração da célula da tira (0,40),
não medida anatômica — é constante ajustável depois de ele ver;
(iii) o afundamento desce o sprite em Y local (vertical de tela),
não recorta os pés contra a pintura — quem vende a entrada é a
combinação fade + sombra que fica no chão.

## 3. Efeito (b) GRAMA SE ABRINDO — INVIÁVEL para o objetivo; spike ótico entregue para ele julgar

**Veredito: inviável como "a grama se abrindo com o peso dela".**
Razão técnica concreta: os painéis são **pintura plana** — um
`SpriteRenderer` por painel, um quad de 4 vértices, textura única.
Não existe geometria de grama para deslocar: nenhum vértice,
nenhuma lâmina, nenhuma camada de vegetação separada da pedra.
Deslocamento de vértice num quad não dobra nada; e um shader de
fragment só pode **reamostrar a mesma pintura** com UV deslocado.

**O que o spike faz** (shader
`YunaLegend/FlowerHouse/PanelGrassPart`, aplicado aos dois painéis
só no QA, dirigido pelos mesmos pés/intensidade do efeito (a),
raio 0,85 m, deslocamento máximo 0,22 m): ao redor dos pés dela, a
amostragem da textura é empurrada radialmente para fora e a região
escurece 15% — um "amassado" ótico na pintura.

**Por que não vende o efeito pedido:** o deslocamento move **toda**
a pintura dentro do raio — pedra, pétalas, sombras pintadas e a
fronteira dos canteiros se deformam junto, porque dentro do shader
não há máscara que separe grama de pedra; nas bordas de canteiro o
amassado atravessa a fronteira pintada e lê como defeito de
textura, não como vegetação cedendo. Não há caminho, sem trocar a
arte ou adicionar uma camada de vegetação separada (arte nova —
regra 5: só com aprovação dele), para lâminas se abrirem de
verdade. **Recomendação registrada: não adotar o (b); o (a) é o
efeito que cumpre o item 2 das decisões.** O spike fica no QA para
ele ver com os próprios olhos antes de descartar — se a captura
mostrar o contrário do que este relatório prevê, o veredito se
revisa com a imagem, não com a minha opinião.

## 4. Escopo da grama — a distinção NÃO é limpa nos dados (dúvida declarada)

Medido nesta rodada, cruzando a máscara com o layout atual
(script de análise sobre `mask_mundo_classes.npy` × AABBs do
`FlowerHouseLayout`):

- Vegetação total no jogável: **322,68 m²**. Desses, **279,41 m²
  (86,6%)** estão dentro de AABBs de vegetação/`NonFloorRegions`
  (os canteiros/sebes como o layout os modela).
- **43,27 m²** de Vegetação pintada estão **fora** de qualquer
  caixa de canteiro. Os maiores componentes: o **anel plantado ao
  redor da bacia da fonte** (5,31 m² a oeste, X −4,3..−0,4,
  Z 46..54,5 — é canteiro de flores da fonte, não grama rasteira);
  as **faixas dos slots dos bancos** (4,32 m² oeste / 2,98 m² leste
  ao norte de Z 64,6, mais 1,88/1,41/1,34 m² ao longo dos slots —
  é exatamente a zona da **dúvida D1**: sebe ou cobertura rasteira
  em sombra, a arte não fecha); e ~100 manchas ≤ 1,4 m² de
  **transbordo de silhueta** além das caixas e **tufos dos
  caminhos** (D6).
- Onde os pés dela podem ficar **hoje** sobre Vegetação (centro fora
  de todos os AABBs + 0,44): só **7,03 m²** em 518 microcomponentes
  — na prática as **tiras dos slots** (filetes de ~0,15 m em
  X ≈ ±11,7, Z 58–68) e tufos. É por essas tiras que a captura do
  protótipo consegue mostrar o efeito sem mudar colisão nenhuma.

**Conclusão do item 3:** a máscara tem **uma** classe Vegetação
que funde folhagem, florações e solo de canteiro (definição da
própria auditoria). Não existe, nos dados atuais, fronteira entre
"grama rasteira pisável" e "canteiro proibido" — qualquer
recorte seria invenção minha. **Dúvidas que ficam para o Sérgio**
(sem decisão, sem chute):

- **G1 (= D1, de novo):** as faixas dos slots ao norte de Z ≈ 64,6
  são grama/cobertura (pisável com efeito) ou sebe (proibida)?
  É a maior área candidata e a única por onde ela anda hoje.
- **G2:** o anel plantado da fonte conta como canteiro proibido
  (minha leitura: sim, é anel de flores) — confirma?
- **G3:** tufos pintados sobre a pedra (D6) — a zona morta de 0,15
  do driver já os ignora; basta, ou quer os tufos tratados como
  grama de verdade (aí a zona morta sai e ela "afunda" 0,1–0,3 em
  vários pontos dos caminhos)?

Enquanto G1–G3 não forem respondidas, o protótipo dispara sobre
**qualquer** célula de Vegetação da máscara (definição única e
auditável), e **nenhuma** área nova foi liberada para ela pisar:
colisão e layout não foram tocados nesta rodada.

## 5. Testes (harness local)

`FlowerHouseGrassEffectTests` (12 testes novos, todos verdes):
sorting (varredura de Z, cruzamento H1, sul intacto, fada × Yuna ×
peças), driver de grama (zona morta, rampa, saturação, taxas,
sem overshoot) e grade de solo (mapeamento, fração no disco,
validação do asset embutido, rejeição de grade inválida).

**Suíte completa: 747 testes, 738 verdes, 9 falhas — exatamente o
conjunto conhecido da baseline** (8 de conclusão da fase, que
dependem do elo slot→portão ainda não decidido, + ConservatoryAssets
local). Nenhuma regressão; +12 testes novos sobre a baseline de 735.

Os arquivos Runtime (controllers/manager) **não compilam no
harness local** (stub mínima de UnityEngine) — a compilação deles
é a do Mac, como em todas as rodadas; as edições foram revisadas
por diff. Os shaders idem: compilação só na Unity do Mac.

## 6. O que a captura do Mac deve mostrar (para ele julgar)

Pré-condição: captura QA (mesma rota das anteriores) com o piloto
QA — os eventos `[QA_EVENT] grass_fx_ready` e `grass_part_ready`
no log confirmam que os dois protótipos ligaram; `grass_fx` a 2 Hz
dá classe/intensidade para casar com cada frame.

1. **Sorting (sem QA também vale — é padrão):** ela ao norte de
   Z 52,45 (slots, bancos, portão) **visível o tempo todo**, corpo
   inteiro sobre o painel; a travessia de saída pelo portão com ela
   na frente da ilustração da treliça até o fade final; a fada no
   vão do portão (Z 70–72,5) visível, sem sumir atrás do painel.
2. **Efeito (a) — o teste decisivo:** o piloto cruza as tiras de
   vegetação dos slots (pontos de rota ±11,6–11,8, Z 58,8–68).
   Quadros pedidos: **entrando** (intensidade subindo, pernas
   começando a sumir), **parada sobre a vegetação** (intensidade 1:
   parte inferior do sprite translúcida, sprite 0,16 m mais baixo,
   sombra firme no chão — sem sensação de flutuar), **saindo**
   (intensidade descendo, sprite voltando ao normal sobre a pedra).
3. **Controle negativo:** sobre pedra/madeira (caminho central,
   tabuleiro das passarelas) a intensidade fica 0 e o sprite é o
   de sempre — nada de fade fora da vegetação.
4. **Spike (b), para ele descartar ou não com os olhos:** nos
   mesmos quadros dos slots, reparar na pintura ao redor dos pés:
   há um amassado radial sutil (0,22 m) que nasce e morre com a
   intensidade. Comparar um frame com `_PartStrength` atuando e a
   fronteira do canteiro ao lado: a deformação não respeita a
   fronteira — é o argumento visual do veredito da seção 3.

**Critério de aprovação sugerido:** se nos quadros do item 2 ela
parece *dentro* da vegetação (e não flutuando sobre ela), o efeito
(a) cumpre o item 2 das decisões e a conversa seguinte é o escopo
(G1–G3) + liberar as áreas no layout. Se não parecer, vale o
item 3 dele: ela nunca entra na vegetação, e nada desta rodada
muda a colisão — só o sorting fica.

## 7. Arquivos desta rodada

**Novos:**
- `Assets/Scripts/Runtime/FlowerHouse/Core/Catalog/FlowerHouseSortingPolicy.cs`
- `Assets/Scripts/Runtime/FlowerHouse/Core/Catalog/FlowerHouseGroundMask.cs`
- `Assets/Scripts/Runtime/FlowerHouse/Core/Simulation/GirlGrassEffect.cs`
- `Assets/Scripts/Tests/EditMode/FlowerHouse/FlowerHouseGrassEffectTests.cs`
- `Assets/Art/FlowerHouse/Shaders/FlowerHouseGirlGrassFade.shader`
- `Assets/Art/FlowerHouse/Shaders/FlowerHousePanelGrassPart.shader`
- `Assets/Art/FlowerHouse/Resources/FlowerHouse/flowerhouse_ground_mask.bytes` (+ .meta)
- `.meta` dos arquivos novos e da pasta Shaders

**Alterados:**
- `Assets/Scripts/Runtime/FlowerHouse/Runtime/Characters/GirlAIController.cs`
  (sorting ×2, protótipo de grama)
- `Assets/Scripts/Runtime/FlowerHouse/Runtime/Characters/FairyController.cs`
  (sorting ×3)
- `Assets/Scripts/Runtime/FlowerHouse/Runtime/Scenery/FlowerHouseSpriteLibrary.cs`
  (adaptadores da política)
- `Assets/Scripts/Runtime/FlowerHouse/Runtime/Stage/HerdingPhaseManager.cs`
  (spike dos painéis no QA + comentário do arco atualizado)
- `docs/ia/REGRAS-CANONICAS.md` (regra 25: camada superior +
  status do protótipo)
- Harness local `~/workspace/tools/verify/runner-branch/runner-branch.csproj`
  (fora do repo: inclui os 4 arquivos novos)

**Não tocados:** colisão, layout, POIs, NavMesh, simulação,
qualquer outra fase.
