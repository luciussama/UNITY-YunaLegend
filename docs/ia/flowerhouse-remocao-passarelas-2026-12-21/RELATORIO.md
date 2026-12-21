# FlowerHouse — Remoção das passarelas e análise de alcançabilidade

**Decisão de Sérgio (2026-12-21 17:21 -03), vendo o vídeo do checkpoint:**
"Elimine por completo essa ponte e essa passagem para subir. Essa área vai
ser inteiramente inacessível e ela vai andar apenas pelo chão que faz o
contorno do lugar."

Execução na branch `refinamento-fase-das-flores` (ponta e5cda57), **sem
commit** — checkpoint dele. Regras canônicas atualizadas: regra 16 (novo
princípio do contorno) e regra 23 (técnica das passarelas como registro
histórico, aplicações revogadas).

## O que foi removido / revertido

1. **Passarelas verticais** (sobre a volta das hortênsias): sprites
   (`CreateWalkwaySprite` + blocos 1c do cenário), propriedade
   `WalkwaySprite` da biblioteca de sprites (o PNG permanece no projeto
   como registro histórico), tabuleiros-chão, corrimãos-obstáculo
   (`garden_walkway_rail_*`), partição do canteiro da volta
   (`garden_bed_wrap_*_outer/inner` → canteiro inteiro
   `garden_bed_wrap_w/e`, centro ±10,8/55,9, meia-extensão 1,55 × 1,4) e
   partição do bojo h5 (`garden_hedge_*_h5_outer/inner` → `garden_hedge_*_h5`
   inteiro). Regiões de não-chão da volta: 4 peças → 2 inteiras.
2. **Passarelas horizontais** (sobre os canteiros do portão): sprites
   (`CreateGateWalkwaySprite` + bloco 1d), corrimãos
   (`garden_gate_walkway_rail_*`), partição dos canteiros do portão
   (4 peças → canteiros inteiros `garden_gate_bed_w/e`, centro ±6,94,
   Z 64,095, meia-extensão 4,26 × 4,425 — geometria de antes das
   passarelas) e as constantes `GateWalkway*` do layout.
3. **Correção da junção revertida**: `FlowerHouseNavMeshBuilder.cs`
   restaurado ao estado da ponta e5cda57 e `FlowerHouseNavMeshTests.cs`
   apagado — sem passarela, a junção slot↔tabuleiro não existe mais.
4. **Selo norte integral de novo**: obstáculos e regiões do selo voltam
   a Z [65,0, 68,6] (centro ±11,8/66,8, meia-profundidade 1,8); o recuo
   temporário para 65,8 morreu com as passarelas horizontais.
5. **Rotas do piloto QA** (`FlowerHouseQaPilot` + espelho no teste
   touch): saíram todos os waypoints de tabuleiro, slot e bolso. A rota
   oeste termina no pinch (−8,85, 53,6); a rota leste desce o anel pelo
   contorno. As cláusulas de tolerância apertada dos waypoints
   eliminados saíram de `ReachedWaypoint` e do espelho touch.

## Análise de alcançabilidade (o entregável)

Método (`analisar_alcancabilidade.py`, reproduzível): máscara do mundo
reconstruída dos painéis classificados da auditoria **sem** a
sobreposição dos tabuleiros; grade de 0,05 m; caminhável = célula CHÃO
ou de **dúvida** do classificador, dentro do retângulo jogável, com o
centro fora de qualquer obstáculo do layout resultante expandido pelo
raio dela (0,36 m); flood-fill (conectividade 4) a partir da entrada
(0, 3,4). A dúvida entra por um caso só, declarado: a faixa da soleira
de madeira da emenda casa/jardim (Z 28,75–29,25) foi classificada
OBJETO com dúvida de 100% — é assoalho de madeira (a própria definição
da classe CHÃO), sob o vão central do arco, passagem desenhada no
layout e provada em runtime em todas as capturas; sem a dúvida, um
artefato de classificação selaria a casa do jardim. **Controle:** o
modelo alternativo só-layout (retângulo jogável menos obstáculos
expandidos, sem máscara) produz vereditos **idênticos** nos 20 POIs e
no portão — o resultado não depende dessa escolha.

### Resultado

- **POIs alcançáveis: 16 de 20.** Todos os 12 da casa, os 2 do terraço
  e os 2 do arco sul — todos com o centro do stand dentro do componente
  inundado (distância 0).
- **POIs inalcançáveis: 4 — o bolso norte inteiro.** Arco norte oeste
  (±2,6, 58,15): célula alcançável mais próxima a 6,78 m (oeste) e
  11,68 m (leste); bancos (±1,9, 58,2): 7,43 m (oeste) e 11,02 m
  (leste) — todos muito além dos raios de stand (0,85/1,05 m).
- **Portão de saída (0, 70): NÃO alcançável.** Não existe caminho pelo
  chão de contorno: a célula alcançável mais próxima do portão está a
  **17,17 m**. O caminho do contorno, a partir da entrada, é: casa →
  vão central do arco (0, 29,3) → terraço → vão sul (0, 45,6) → anel
  oeste até o pinch (Z 55,2 é a fronteira norte do componente
  alcançável); dali a volta inteira do canteiro fecha o corredor. A
  espinha central para na face sul da fonte (Z 45,9) e a faixa da
  espinha ao norte da fonte, o bolso e a praça do portão formam um
  componente de chão pintado **isolado** (71,64 m²), cercado por
  bacia, canteiros de lírios, bancos e canteiros do portão expandidos
  pelo raio dela.
- **Conta de conclusão: 16 alcançáveis ≥ 14 exigidas — a conta está
  satisfeita; o que falta é o caminho.** A fase, neste estado, não
  completa: é a consequência direta da decisão, registrada sem
  rebalanceamento nenhum.
- Nuance do piloto QA (medida, não é alcançabilidade): o piloto
  determinístico desperta **14**, não 16. Na perseguição aos botões
  do bolso ele sobe ao pinch (Z ≈ 54,4) e o piso de progresso (regra
  canônica 14 — ela nunca volta para trás) sobe junto, deixando para
  trás dois botões alcançáveis abaixo do piso: a samambaia da ilha
  (−7,6, 16,4) e o terraço leste (7,8, 31,9). É artefato de ordem do
  piloto: quem coleta em ordem alcança os 16 do flood-fill. Fica
  registrado para o checkpoint porque, no jogo real, a mesma
  interação (correr ao norte antes de coletar o sul) também custa
  essas flores no Normal — comportamento pré-existente da regra 14,
  não algo criado pela remoção.
- Achado lateral: o corredor do anel leste (X 5,65–11,4, Z 41,15–55,2)
  também é um componente isolado (17,56 m², sem POIs) — a geometria
  dos arcos/cluster do terraço já o isolava ao sul; a única entrada
  histórica era o slot, agora fechado pela volta inteira. Os slots
  dos bancos, ao norte da volta, idem (2,97 m² por lado).

Mapa: `mapa_alcancabilidade.png` — verde = componente alcançável pelo
contorno sobre a arte do jardim; vermelho = chão caminhável isolado;
círculos = POIs (verde alcançável, vermelho não); ✗ = portão.
Números completos: `resultado_alcancabilidade.json`.

## Testes

- Suíte do harness antes das edições (baseline): 749 testes, 748
  aprovados, 1 falha conhecida (`ConservatoryAssets`, depende de
  Resources da Unity).
- Ajustes: teste do selo volta ao corte de 65,0 (item do embarque no
  tabuleiro removido); os dois testes de tabuleiro viraram testes do
  estado novo (volta e canteiro do portão inteiros, pontos do antigo
  tabuleiro bloqueados, contagem de regiões de não-chão = 16); os
  corredores "Passarela" saíram do teste de larguras; a lista de ids
  de colisão voltou aos ids inteiros (`garden_hedge_e_h5`,
  `garden_gate_bed_w/e`); os testes de conclusão (piloto QA 30/60 Hz,
  touch e os dois de balanceamento Easy/Normal) agora travam o
  estado decidido: piloto desperta deterministicamente 14 (conta do
  portão satisfeita), botões do bolso seguem em botão, fase sem
  completar; no Easy o piloto vai direto à rota de saída e para na
  barreira do contorno (Z > 50). A varredura chão-somente
  (`DefaultLayout_FloorOnlySweep_...`) segue verde.
- Resultado da suíte pós-edições: ver o diário (entrada de conclusão
  deste trabalho) — falhas separadas entre baseline conhecida,
  expectativa antiga da sonda do harness e regressão.

## Pendente (decisão de Sérgio no checkpoint)

Nada foi rebalanceado. As opções são dele: manter a fase sem conclusão
pelo contorno (16/20), reabrir o norte por repintura da arte, uma
estrutura nova, ou mover portão/POIs. Qualquer mudança pede flood-fill
novo neste mesmo molde antes de virar código.
