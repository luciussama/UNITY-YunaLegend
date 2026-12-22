# 04 — Arquitetura

A referência normativa é
[`docs/ia/PADRAO-ARQUITETURA-E-PASTAS.md`](../ia/PADRAO-ARQUITETURA-E-PASTAS.md);
este capítulo resume o modelo mental e mostra como ele aparece nas fases
atuais (FlowerHouse e Cidade Noturna).

## O princípio central: Core puro × Runtime adaptador (regra 2)

Cada fase é um módulo com dois assemblies:

```text
Assets/Scripts/Runtime/<Fase>/
  Core/      → YunaLegend.<Fase>.Core.asmdef    (noEngineReferences: true)
  Runtime/   → YunaLegend.<Fase>.Runtime.asmdef (referencia o Core + URP)
  Editor/    → utilitários permanentes de Editor
Assets/Scripts/Tests/EditMode/<Fase>/ → YunaLegend.<Fase>.Tests.asmdef
```

- **Core** é C# puro, sem `UnityEngine`: regras, simulação, geometria,
  catálogos, máquinas de estado, políticas de câmera e pilotos de QA.
  É onde a verdade do jogo mora — e onde os testes unitários miram.
- **Runtime** é o padrão **Humble Object**: `MonoBehaviour`s finos que
  leem entrada, chamam o Core e aplicam o resultado em transforms,
  renderers e áudio. O `*StageBootstrap` de cada cena é o
  **Composition Root**: monta catálogo, simulação, views e HUD — sem
  lógica de domínio própria.
- Módulos transversais seguem o mesmo molde: `Shared`, `Dialogue`,
  `Progress`, `QA`, `Presentation`, `Cinematics`.

### Subdomínios do Core (por fase, conforme o padrão)

`Enums/` (1 enum por arquivo, nunca dentro de classe) · `Course/` ou
`Maze/` (catálogos, especificações, geometria do mapa) · `Simulation/`
(estado da run, física pura, progressão) · `Locomotion/` ·
`Creative/`/`Mechanics/` · `Cinematics/` · `Camera/` · `Scenery/`
(formas e layouts puros) · `Qa/` (pilotos determinísticos opt-in).

### Subdomínios do Runtime

`Stage/` (bootstrap) · `Scenery/` (construtores visuais e helpers de
malha/material) · `Characters/` (views de personagens) · `Cinematics/` ·
`Hud/` · `Audio/`.

## Catálogos como dados

O mundo é descrito por **catálogos imutáveis do Core**
(ex.: `CityMazeCatalog.CreateDefault()`, catálogos de filas do teatro):
posições, dimensões, tipos e parâmetros de cada elemento, com **IDs
estáveis** (`blk_route_04_south_flank`, `prop_…`). Views e simulação leem
o mesmo catálogo — visual e colisão nunca divergem porque nascem da
mesma fonte. Transformações de catálogo (ex.: a conversão de bloqueadores
da praça em filas, `ReplacePlazaBarriers`) acontecem na construção do
catálogo, antes de qualquer view existir.

## Simulação determinística — nada de RNG

A simulação roda em **ticks de tempo fixo** a partir de estado puro
(ex.: `FlowerHouseSimulation.Step`, `CityRun`). **Não há gerador
aleatório no gameplay**: a variedade vem de funções determinísticas
documentadas — hash LCG estável entre plataformas, variação por razão
áurea sobre contadores (regra 36), ondas triangulares puras para
patrulhas. Consequência prática: qualquer comportamento é reproduzível
em teste com os mesmos inputs, e teste é a forma de provar regressão.

## Geometria e colisão como serviços puros

Distâncias, AABBs, footprints de modelos e índices espaciais vivem em
serviços do Core (ex.: `CityBlockerGeometry`): dado um `spec` e os
parâmetros de estado (chegada, abertura, tempo), eles devolvem os corpos
de colisão. A view usa **as mesmas funções** para posicionar os modelos
— é assim que "o que você vê é o que colide" se mantém verdade mesmo
para obstáculos que se movem (patrulhas com colisão móvel, pilotos de
2026-12-22).

## Views construtoras

Quase nada da Cidade é prefab/cena editada à mão: a cena
`City_Gameplay.unity` tem **0 luzes** — tudo é construído em runtime por
views (`CityMazeView`, `CityStreetBlockersView`, `CitySkyView`…) a partir
do catálogo, usando malhas builtin cacheadas (`CityMeshAssets`) e
materiais PBR carregados de `Assets/Art/City/Resources/`. O mesmo padrão
vale para a FlowerHouse. Benefícios: diff revisável em código, testes de
layout possíveis e nenhum `.unity` gigante para conflitar.

## Renderização: pipeline por fase (regra 1)

Cada fase tem seu asset de pipeline URP (ex.: `CityPipeline.asset`) e seu
renderer; um `PhasePipelineSwitcher` troca o pipeline ativo por fase.
**Nunca** ajuste um pipeline compartilhado para resolver uma fase — foi
assim que uma otimização da City quebrou a iluminação da ToyRoom
(origem da regra 1). Pós-processamento, céu e iluminação de uma fase são
sistemas daquela fase.

## HUD e contratos transversais

- HUD mobile com ordem de prioridade absoluta definida no padrão
  unificado de fases (`docs/ia/PADRAO-UNIFICADO-FASES-25D.md`).
- Diálogos: contratos em `docs/ia/CONTRATO-COMANDOS-DIALOGOS-CINEMATICAS.md`
  e `CONTRATO-LEGENDAS-CENTRALIZADAS.md` — vozes só pelo enum
  compartilhado `DialogueVoice`; rótulo "Narrador" nunca exibido; sem
  texto de instrução de avanço; fonte lógica ≥ 14px.
- Dificuldade global Normal/Easy lida por todas as fases (regra 11).

## QA e testes

- **EditMode (unitário):** toda regra do Core tem teste em
  `Assets/Scripts/Tests/EditMode/<Fase>/`. Suíte oficial roda no Mac em
  batchmode (ver `06`); estado atual: **1008/1008**.
- **Pilotos QA opt-in:** pilotos puros em `Core/Qa/`, ativados só por
  `?qa=1&qa_autoplay=1` (WebGL) ou menu de Editor — nunca alteram o jogo
  normal.
- **PlayMode:** usado pontualmente para provas de cena real (sondas
  temporárias são apagadas após o uso; testes permanentes de rota ficam
  em `Assets/Scripts/Tests/PlayMode/`).
- **Build WebGL** sempre começa na primeira fase
  (`Fase-Jogavel-Completa`); verificação de gameplay via QA autoplay em
  localhost.
