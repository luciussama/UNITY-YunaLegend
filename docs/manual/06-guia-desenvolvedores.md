# 06 — Guia para desenvolvedores

## Ambiente oficial

- **Máquina de build/teste:** o MacBook Air do Sérgio (clone em
  `~/repos/UNITY-YunaLegend`), porque a licença Unity Personal é dele e
  builds/testes oficiais rodam lá (regra 10). Acesso remoto via SSH
  (Tailscale) para batchmode e via sessão gráfica para o que exige o
  chaveiro/GUI.
- **Nunca prometa prazo de build a partir de outra máquina** — builds 3D
  frias dependem do Mac.

## Rodar os testes

```bash
# EditMode completo (batchmode, no Mac ou em máquina com licença válida)
/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath /caminho/UNITY-YunaLegend \
  -runTests -testPlatform EditMode \
  -testResults /tmp/edit.xml -logFile /tmp/edit.log
# O XML de resultados vai para /tmp — nunca para a raiz do repo.
# Filtro por fixture: -testFilter YunaLegend.City.Tests.CityBushShapeTests
```

- Antes/depois de qualquer merge: suíte completa verde (hoje 1008/1008).
- Falhas "conhecidas de harness" só existem em harnesses locais
  alternativos — na suíte oficial do Mac, **zero falhas é o esperado**;
  trate qualquer falha como sua até provar o contrário.

## Build Android (APK de playtest)

- Entry point: `Assets/Editor/AndroidBuildRunner.cs` → método
  `BuildApk()` (ajuste `locationPathName` para `/tmp/jardim<N>.apk`).
- Sucesso = linha `Build Finished, Result: Success` no log.
- Entrega: arquivo único, link testado (HTTP 200 + `Content-Length`
  exato) — nunca partes para montar no celular.

## Build WebGL

- Sempre começa na **primeira fase** (`Fase-Jogavel-Completa`).
- Verificação de gameplay: QA autoplay em localhost
  (`?qa=1&qa_autoplay=1&qa_scene=...`). Ver também
  `docs/ia/WEB-DEPLOY.md` e `docs/ia/WEB-PREVIEW.md`.

## Receitas rápidas

### Adicionar um bloqueador/obstáculo (Cidade)

1. Novo `CityStreetBlocker` no catálogo (`CityMazeCatalog`) com ID
   estável, tipo (`CityBlockerKind`), centro, meias-extensões e flags.
2. Se o tipo é novo: caso no `switch` de `CityStreetBlockersView` com o
   construtor visual; a colisão genérica (AABB) sai de
   `CityBlockerGeometry` — tipos especiais (carro, carrinho, filas)
   têm footprint derivado do modelo em `NormalizeModelFootprints`.
3. Atenção à **conversão da praça**: `ReplacePlazaBarriers` transforma
   bloqueadores com `CenterZ ≥ 32` ou distrito `TownHallPlaza` em filas
   de pessoas (exceção: `blk_plaza_01_cart`).
4. Testes: footprint/estados em `CityBlockerGeometry`, presença e tipo
   no catálogo, e suíte completa.

### Adicionar um prop de rua/jardim

1. `CityStreetPropPlacement` no catálogo + caso no `switch` de
   `CityStreetPropsView` (ou builder novo), sempre via `CityMeshAssets`
   (nada de `CreatePrimitive`).
2. Formas orgânicas novas: matemática pura no Core primeiro
   (ex.: `CityBushShape`, `CityFloristStallLayout`), view fina depois,
   teste do Core antes da captura de julgamento.

### Trocar uma textura

1. Respeite o fluxo §13 (guia `07`): superfície, aparência e canais
   aprovados antes.
2. Substitua o arquivo em `Assets/Art/<Fase>/Resources/...` **mantendo
   nome e `.meta`**; confira os overrides de plataforma (Android/WebGL)
   no `.meta` — o fallback default pode ser menor que o tamanho real.
3. Capture antes/depois na cena real e rode a suíte (há testes que leem
   os assets do disco).

### Escrever um teste que prenda uma decisão

- Teste de Core nomeado pelo comportamento
  (`ExitRun_FairyAtGate_..._ExitsInsteadOfTurningBack`), com comentário
  citando a regra/decisão de origem.
- Teste bom aqui **falha quando alguém desfaz a decisão** — inclusive
  quando a premissa muda por decisão nova do dono: atualize o teste
  citando a decisão (precedente: teste do piloto A atualizado quando a
  barricada virou a banca da florista).

## Armadilhas conhecidas (todas já custaram tempo real)

| Armadilha | Sintoma | Saída |
| --- | --- | --- |
| **Unity zumbi** | Build/teste seguinte aborta em silêncio | O batchmode nem sempre sai ao terminar e segura `Temp/UnityLockfile`; mate o PID após conferir o artefato |
| **PlayMode via SSH puro trava** | Unity a 99% de CPU, sem sair | Testes PlayMode com cena/rig rodam via script `.command` aberto na **sessão gráfica** do Mac |
| **Mac dormindo** | SSH cai ("proxy closed") no meio da frente | `pmset` dorme em 1 min ocioso e derruba a rede; segure com `caffeinate -i` durante a frente e pare ao fechar. Bateria: 25% = baixo consumo, 10% = parar e desligar |
| **Push sem sessão gráfica** | `Permission denied (publickey)` / chaveiro recusa (`-25308`) | A rota que funciona: `git bundle` → Mac → script `.command` com `open` (sessão gráfica tem o token HTTPS no chaveiro). Alternativa autorizada: painel Git do Antigravity IDE |
| **Captura "meleca" pós-build** | Primeira sessão PlayMode após build/import de shader mostra artefato dourado | É transitório do editor (variantes de shader compilando); refaça a captura antes de diagnosticar o código |
| **XML de teste na raiz do repo** | Diff sujo no git | `-testResults` sempre em `/tmp` |
| **Buscar `.ulf`/licença pela VM** | Licença Personal não ativa sem o Hub | Licenciamento é passo do dono no Hub do Mac; CI fica bloqueado até lá |

## Antes de dizer "pronto"

- [ ] Suíte oficial verde no Mac (número conferido no XML)
- [ ] Diário com par planned/completed e verificação registrada
- [ ] Captura de julgamento mostrada (se visual)
- [ ] APK com link testado (se entrega de playtest)
- [ ] Nada de arquivo temporário/sonda dentro do repo
