# Selo norte dos corredores laterais — FlowerHouse (2026-12-21)

## Origem

Decisão de Sérgio (2026-12-21 15:45 -03), vendo o quadro da captura
refO: a Yuna sobe no fim norte do corredor oeste encostada na
treliça/sebe — "não faz o menor sentido ela subir nesse lugar; esse
lugar tem que ser inacessível; se for subir, tem que ter algo coerente
que justifique (uma escada). Analise criticamente: se não se encaixa,
deixe a área inalcançável, sem movimentação artificial."

Fecha as dúvidas **D1** (auditoria do guardrail) e **G1** (efeitos de
grama), que tratavam exatamente desta zona.

## Corte medido na máscara

Fonte: `docs/ia/flowerhouse-audit-guardrail-2026-12-21/mask_mundo_classes.npy`
(grade 0,05 m; classes 1=CHÃO, 2=VEGETAÇÃO, 3=OBJETO, 4=ÁGUA,
5=FUNDO). Medição por componente, no canal livre de cada slot
(oeste X [−12.3, −11.0]; leste X [11.0, 12.3], delimitados pelas
faces dos AABBs do layout):

| Lado | Último trecho contínuo de CHÃO atravessando o canal | De Z 65,0 em diante |
|---|---|---|
| Oeste | 1,30 m em Z 64,25–64,50 (0,35 m ainda em 64,75) | maior trecho ≤ 0,20 m; fração de CHÃO na faixa 65,0–65,5 = 0,10 (respingos da borda de pedra do canteiro do portão e da base do muro); CHÃO = 0 de Z 66,5; FUNDO domina de 68,5 |
| Leste | 1,25–1,30 m atravessando o canal até Z 64,75 | maior trecho 0,30 m em Z 65,0; fração de CHÃO na faixa 65,0–65,5 = 0,19 (borda do canteiro); zero de Z 66,5 |

**Corte: Z = 65,0 nos DOIS lados** (os lados convergem; não houve
diferença que justificasse cortes distintos). Acima do corte o canal
é grama/sebe de clareira e, de Z 68,6, o fundo ilustrado da treliça
(o backdrop já selava essa faixa).

Ressalva declarada (regra 26): a máscara de dúvida do classificador é
1,00 em toda a extensão dos dois slots (zona de baixa confiança
pixel a pixel). O corte NÃO repousa na certeza por pixel: repousa na
medida estrutural (o componente conectado de CHÃO atravessando o
canal termina em 65,0) confirmada por inspeção visual da arte
(sobreposição arte×máscara: ao norte de ~65 o canal é grama/sebe,
sem caminho de pedra).

## O que mudou

**`FlowerHouseLayout.cs`**
- Constantes novas: `SlotNorthSealCutZ = 65.0`, `SlotNorthSealMaxZ = 68.6`.
- Obstáculos novos `garden_slot_seal_north_w/e`: centro (±11.8, 66.8),
  meios (0.8, 1.8) → X ±[11.0, 12.6], Z [65.0, 68.6] — do corte até
  encostar na face sul do backdrop; `isVegetation: true`, altura 0,7,
  não bloqueia o voo da fada (a sebe é baixa; o backdrop já bloqueia
  o voo em Z ≥ 68,6).
- Regiões gêmeas `nonfloor_slot_north_w/e` em `NonFloorRegions`
  (16 → 18 regiões), mesma técnica das demais (região contida em
  obstáculo, consistente entre modelo puro e NavMesh).

**`FlowerHouseQaPilot.cs`** (e o espelho em
**`FlowerHouseTouchControlsTests.cs`**)
- Saíram da rota oeste: (−11.8, 68.0) e (−11.8, 71.6).
- Saíram da rota leste: (11.8, 68.0) e (11.8, 71.2).
- Removidos os dois blocos especiais da antiga travessia do
  backdrop: o salto "já ao norte dos postes" e o alvo intermediário
  (−6.5, 71.6) — esse alvo projetava para dentro da faixa ilustrada.
- Mantidos: (0, 71.2) — vão central do portão, chão, fora da zona
  selada — e (0, 64.0) — bolso, último ponto da rota.
- Confirmado (escopo 2): os stands mais ao norte são o arco norte
  (±2.6, 58.15) e os bancos (±1.9, 58.2) — ao sul do corte e fora da
  faixa X dos corredores. Piso de progresso e válvula de liberação
  dependem só de stands de POI: nada na zona selada.

**`FlowerHouseSimulationTests.cs`**
- Contagem exata de regiões atualizada 16 → 18.
- Teste novo `DefaultLayout_SlotNorthSealed_NoWalkablePointNorthOfMeasuredCut`:
  trava a geometria do selo (face sul = corte, face norte = face sul
  do backdrop), varre grade 0,25 m nas bandas X ±[10.2, 12.6],
  Z [65.0, 69.2] com o critério da varredura de chão (obstáculo
  expandido por `GirlRadius + 0.08`) exigindo 100% bloqueado,
  confirma a passagem do slot aberta ao sul do corte (ponto da rota
  (∓11.65, 58.8) caminhável) e que nenhum stand de POI cai no selo.

**`docs/ia/REGRAS-CANONICAS.md`** — regra 16 ganhou adendo fechando
D1/G1 com a decisão e o princípio permanente: *onde a arte não
mostra caminho nem estrutura que justifique a passagem, a área é
inalcançável — nunca rota "porque a caixa deixava".*

## Provas

- Varredura chão-somente (`DefaultLayout_FloorOnlySweep_...`):
  verde com a zona selada incluída.
- Teste novo do selo: verde.
- Suíte local (runner-branch): **748 testes, 9 falhas — conjunto
  idêntico à baseline de antes da mudança** (747 testes, mesmas 9:
  ProbePilot ×3, QaPilot 30/60 Hz, Balance Easy/Normal, AnalogPad,
  ConservatoryAssets local). Zero regressões.
- Estado declarado, inalterado: a conclusão da fase segue impossível
  até o elo do bolso norte (slot → vão do portão) — os testes de
  conclusão seguem falhando pelo mesmo motivo de antes do selo.

## Aterrissagem da futura passarela horizontal (NÃO implementada)

Se Sérgio aprovar a passarela horizontal (regra 23), a aterrissagem
compatível com o corte, no lado de cada slot, é:

- **Z ∈ [63.5, 65.0], recomendado ≈ 64,0–64,5** — a última faixa de
  pedra com largura total do canal (trecho contínuo de CHÃO de
  1,25–1,30 m medido em Z 64,25–64,75 nos dois lados), imediatamente
  ao sul do corte.
- Nunca ao norte de Z 65,0: lá a arte é sebe/fundo e a zona está
  selada por decisão dele.

## Estado

Sem commit (aguardando revisão/aprovação de Sérgio, como manda a
regra da branch). Diário: plano #3397, info #3398 (claim esbarrou no
registro obsoleto #501, precedente #3388/#3394).
