# Teatro, Parte 2 — refino da dança (30/12/2026)

Entrega na branch `feat/teatro-danca-refino`, base `c1f4e002`. Implementação nativa Unity 6000.3.28f1/C#, preservando os modelos Humanoid aprovados, a música existente, o chart, as janelas de julgamento, a pista visual e a reverência. Não houve alteração de `TheatreDanceRun`, cenas, TitleScreen ou cadastro do atalho.

## Coreografia e clips

Biblioteca ampliada de 7 para **24 clips Humanoid**. Os 17 novos FBXs foram keyframados originalmente no Blender `bpy 4.3.0`, a 60 FPS, seguindo `ASSETS-3D.md`. Linguagem corporal de dança pop; nenhuma coreografia ou música externa foi copiada.

| Clip | Movimento | Duração nominal a 120 BPM |
|---|---|---|
| `hip-sway` | Balanço lateral de quadril com contrapeso do tronco | 2 tempos |
| `hip-roll` | Giro de quadril com mudança de inclinação | 2 tempos |
| `beat-jump` | Preparação, salto, amortecimento e novo salto | 2 tempos |
| `finger-snap` | Gesto de estalo alternando mãos/pulsos | 2 tempos |
| `clap` | Abertura dos braços e encontro das mãos à frente | 2 tempos |
| `side-turn` | Virada lateral e retorno | 2 tempos |
| `back-turn` | Virada de costas e retorno à frente | 2 tempos |
| `floor-touch` | Descida, mãos no chão e subida | 2 tempos |

`TheatreDancePhraseCatalog` compõe **50 frases distintas de oito tempos**, cada uma com quatro motivos de dois tempos. Não repete motivos consecutivos, inclusive na fronteira entre frases; os quatro motivos de cada frase são diferentes. A sequência é determinística, com seed 1208, e cobre os 400 tempos anteriores à reverência. Um motivo dura dois tempos: não são duas repetições de um passo de um tempo.

As três dançarinas compartilham a mesma partitura. O relógio de áudio e a tabela medida de batidas determinam início, duração e fase normalizada de cada clip; os FBXs de 1 segundo são ajustados à duração real de cada par de batidas. O Animator compartilhado possui os parâmetros `Step`/`Reacting`, estados e transições; o adaptador usa crossfade e corrige desvios de fase. O GUID do controller e os Avatars foram preservados. Os improvisos roteirizados já existentes e a reverência permanecem.

No passo de chão, IK de autoria foi usado para mãos e pés e gravado no FBX, sem componentes IK no runtime. Verificação central do clip-fonte: tornozelos Z=0,0884/0,0891 m; pontas dos pés Z=0,0013/0,0042 m; mãos Z=0,025 m. Corrige o afundamento dos pés encontrado na primeira inspeção.

## WASD, toque e HUD

`TheatreDanceController.ReadKeyboard` lê bordas `wasPressedThisFrame`: **A→Left, D→Right, W→Up, S→Down**. `ProcessKeyboard` aplica a entrada ao mesmo `TheatreDanceRun.Press`, sem alterar chart, pontuação ou julgamento. Teclas simultâneas formam acordes. A janela desktop permanece ±120 ms e a touch ±200 ms.

**As notas que descem são sempre setas, com as mesmas cores nos dois dispositivos.** No alvo fixo do teclado, a seta permanece e a letra aparece abaixo (`←` sobre `A`, por exemplo). No touch, o alvo mostra apenas a seta. A apresentação acompanha o último dispositivo usado; o estado inicial reutiliza `TouchControlVisibility.HasTouch`.

Cada comando acende imediatamente o alvo por **200 ms**, com brilho e contorno, mesmo fora da janela de acerto. As duas pistas dos acordes acendem juntas. O flash usa tempo de UI sem escala e é independente do julgamento. `TheatreDanceInputFeedback` contém a política pura; o HUD reutiliza `HudTheme`. Os graphics de seta declaram `CanvasRenderer` explicitamente. Toque mantém ponteiros independentes; clique de mouse no alvo também confirma a entrada.

O piloto QA agora passa pelos mesmos adaptadores: enfileira eventos `KeyboardState` WASD, consumidos no `Update` normal, ou envia eventos de ponteiro aos alvos UI. **Não chama o julgamento diretamente.** A telemetria opt-in confirma também o estado e o clip reais do Animator, além do estado solicitado pelo domínio. Nada disso ativa sem QA opt-in.

## Nove reações — cobertura e limites reais

Pool aleatório sem repetição consecutiva. Cada erro inicia uma reação e a encerra na próxima batida medida. Ao retornar, Yuna retoma a fase corrente do motivo das amigas, em vez de reiniciar o clip. O input e o julgamento continuam ativos durante toda a reação.

O modelo aprovado possui **22 ossos**, sem dedos individuais, rig facial, sapato separado ou controle independente da saia. **As nove reações entram como poses corporais; nenhuma reproduz integralmente todos os detalhes da ilustração.**

| # | Clip e pose implementada | Parte ausente da referência |
|---|---|---|
| 1 | `error-spin`: giro desequilibrado, braços abertos e perna elevada | Boca de surpresa |
| 2 | `error-sit`: descida sentada, inclinação tonta e pernas levantadas | Olhos em espiral, riso e estrelinhas |
| 3 | `error-back`: costas, perna levantada e braço aberto | Saia cobrindo a cabeça; exige controle separado do tecido |
| 4 | `error-march`: braços em T, joelho alto e cabeça determinada | Expressão facial brava |
| 5 | `error-idea`: gesto de ideia com mão elevada, braço aberto e quadril | Dedo individual apontado e língua; mão/pulso são a aproximação disponível |
| 6 | `error-dive`: inclinação à frente, braços adiantados e perna atrás | Sorrisão facial |
| 7 | `error-shoe`: chute, pé elevado e cabeça olhando a perna | Sapato voando e pé descalço; sapato pertence à malha atual |
| 8 | `error-confused`: mão na cabeça, inclinação confusa e braço aberto | Beiço e ponto de interrogação |
| 9 | `error-cat`: mãos junto à cabeça e chute lateral | Língua e desenho fino dos dedos nas orelhinhas |

Caminho para completar: autoria de blendshapes/rig facial (olhos, boca e língua), articulações/pesos dos dedos, saia com malha/controle próprio, sapato destacável com pé modelado e props/VFX aprovados para estrelas/interrogação. Essas alterações exigem trabalho de personagem/arte; não foram simuladas deformando a malha existente. Nenhuma textura nova foi criada. Referência: grade 3×3 fornecida pelo usuário nesta conversa.

## Reprodução dos assets

```sh
/Users/sergio/rig-mac/venv/bin/python tools/build_theatre_dance_clips.py \
  --rig /Users/sergio/danca-3d/inputs/yuna-rigada.glb
```

O gerador usa somente o rig aprovado como entrada e escreve os 17 FBXs de animação e previews em `Evidence/teatro-danca-refino/blender/`; não reconstrói modelos/texturas. `--clip floor-touch` permite regenerar apenas esse clip. SHA256 do GLB-fonte: `4122d3e2f537617d53b9ce81b8b60425bd1293a8284e37a73aa8dde21c71dfcf`.

Importação: `YunaLegend.EditorScripts.TheatreDance3DImporter.ImportAll`. O importador preserva o GUID do Animator, remove estados/transições anteriores e importa todos os clips como Humanoid. Os três Avatars continuam válidos com 22 ossos mapeados.

## Validação antes dos pacotes finais — Regra 39

- **EditMode completo:** 1.305/1.305, zero falhas e zero ignorados, **97,510 s**. XML: `Evidence/teatro-danca-refino/editmode-426.xml`.
- **PlayMode Mono isolado no Editor:** 2/2, **5,280 s**. O `MonoBehaviour.Update` real consumiu A+D e S+W, acertou ambos e acendeu o HUD. Os três Animators executaram os oito motivos e o quadril realmente desceu no passo de chão. XML: `mono-426.xml`.
- **Delta final solicitado pelo usuário:** 13/13 testes dirigidos do HUD e 1/1 repetição do caso Mono de entrada, com setas sempre visíveis e tecla apenas no alvo fixo. XMLs: `hud-arrows-426.xml` e `mono-input-hud-final.xml`. Esses casos já pertencem às contagens anteriores; não são somados novamente.
- **Empacotamento Android:** duas fixtures verificaram o redirecionamento do cache nativo, tanto para callback na raiz Gradle quanto em `unityLibrary`, antes de gerar os executáveis.
- **WebGL localhost:** teclado completou a música até a reverência, com **277 entradas, 265 acertos e 30 erros intencionais**. Os dois acordes foram reconhecidos. Foram confirmados **19 estados/clips reais**: oito motivos, nove reações, improviso roteirizado e reverência. **Zero erros de console e zero divergências de Animator**.
- **Touch WebGL:** retrato 390×844 e paisagem 844×390 até a batida66; 53 eventos em cada orientação. Os quatro acordes nas batidas25/33/57/65 foram julgados como acerto, cobrindo esquerda+direita e baixo+cima. Zero erros de console/divergências.

A suíte completa foi executada uma vez para a candidata426. Repetições foram dirigidas: ajuste de HUD solicitado pelo usuário; correções de configuração, espera temporal e viewport do banco de prova; verificação de acordes touch por julgamentos, pois os ponteiros emitem eventos independentes. Não houve repetição da partida completa após o ajuste visual final. A prova final desse ajuste foi feita no Editor/Mono, preservando a prova WebGL de input/Animator.

Capturas atuais do HUD: `Evidence/teatro-danca-refino/hud-delta/`. Provas Mono: `mono-426/`. Logs/resultados QA: `qa-426/`. As capturas WebGL anteriores ao último ajuste de letras/setas servem apenas para input e animação, não para aprovar o HUD final.

## Pacotes finais 426

O pacote425 foi **reprovado pelo usuário e descartado como entrega**. O código/arquivos estavam incluídos, mas faltava uma prova adequada do caminho de teclado e do funcionamento Mono; não se atribuiu o problema ao usuário abrir outro aplicativo. Para426, as validações acima precederam os executáveis. Após a build, somente verificações baratas de integridade, versão, arquitetura e abertura.

| Destino | Arquivo local | Versão | Tamanho |
|---|---|---|---|
| macOS ARM64 | `Build/TeatroDancaRefino426/Mac/YunaLegend-danca-426.app` | **CFBundleVersion426**, versão0.1.0 | Build summary:1.233.397.473 bytes |
| macOS ZIP | `Build/TeatroDancaRefino426/Mac/YunaLegend-danca-426-macOS-arm64.zip` | Mesmo aplicativo | **547.961.315 bytes** |
| Android ARM64 | `Build/TeatroDancaRefino426/Android/YunaLegend-danca-426.apk` | **versionCode426**, versão0.1.0, minSdk25/target36 | **557.222.255 bytes** |

SHA256 APK Android: `7fadf87ea8b7a452b836851be1e31d2f5d1d083c5d4bec80cf359c9867f9a393`.

SHA256 ZIP macOS: `5a695dfd3923b1446c659bbcccab91d8212e4fd9f5677737d9500b80dc10f9bd`.

O macOS foi identificado como Mach-O ARM64, bundle426, com12 cenas incluindo `TheatreDance_Gameplay`; o ZIP passou na integridade. Abertura limitada ao início do player foi conferida sem exceções fatais. Isso não representa uma nova partida de validação depois da build.

Os builds usam `MacCiBuild.Build` e `AndroidCiBuild.Build`, sem regenerar cenas. Os binários são artefatos locais ignorados pelo Git; o push contém fontes, assets e diário. Não houve instalação ou ensaio em aparelho Android físico.

## Preservação e limites

`.vscode/settings.json` permaneceu byte a byte igual ao início. O Gradle da rodada425 alterou indiretamente `.utmp/`; o incidente foi registrado no diário. Dois itens foram recuperados por hashes exatos, mas três arquivos antigos continuam diferentes do manifesto inicial: `.ninja_log`, `configure_fingerprint.bin` e `UnitySwappyWrapper.cpp.o`. Não se declara recuperação completa. O426 usa cache nativo isolado em `Build/TeatroDancaRefino426/AndroidNativeCache` e a comparação com o snapshot anterior à build confirmou **zero novas alterações** nesse diretório na rodada426. Os três resíduos anteriores permanecem explicitamente pendentes.

As nove reações são adaptações corporais, com os limites de rig/rosto/props descritos na tabela. A aprovação técnica de execução não substitui a avaliação estética humana da coreografia.

O servidor temporário de QA localhost8348 foi encerrado após a coleta. A build WebGL usada para validar input/Animator antecede o último delta visual do HUD e não é a entrega final; os executáveis426 contêm esse delta, aprovado no Editor/Mono antes do empacotamento.
