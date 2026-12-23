# Theatre — "A Grande Peça" (fundação do Ato I)

Módulo da nova fase do Teatro, criado na branch `feat-teatro`. Fundação em
código: Core puro + adaptador Runtime + testes. A cena da fase é gerada
pelo `TheatreSceneBuilder` (Editor) e validada no Mac do Sérgio (import da
Unity, EditMode e playtest são lá).

## Estrutura

- `Core/` — `YunaLegend.Theatre.Core` (`noEngineReferences: true`, sem
  dependências): regras puras e testáveis.
  - `Music/BeatGrid.cs` — grade oficial medida da faixa aprovada:
    117,42 BPM nominais, período 0,5108 s, compasso 4/4 (2,0432 s),
    janelas de acerto ±200 ms (Normal) e ±300 ms (Easy). O offset/âncora é
    parâmetro (`WithAnchor`), não constante.
  - `Music/BeatClock.cs` — tempo → batida/compasso/fase, próxima batida,
    instante de batida/compasso e janela de acerto.
  - `Simulation/TheatreActOneMachine.cs` — estados do Ato I:
    `Entering → MusicStarts → Traversal → ActComplete`, com transições
    guardadas e `TryReset` para retry.
  - `Simulation/TheatreActOneCheckpoints.cs` — checkpoints como dados
    (`ato1-inicio`, `ato1-musica`, `ato1-fim`), travessia de 32 compassos.
- `Runtime/` — `YunaLegend.Theatre.Runtime`: `TheatreActOneController`,
  MonoBehaviour fino que ancora o BeatClock no `AudioSettings.dspTime` em
  que a música começa. Só fiação; regra nenhuma.
- Testes: `Assets/Scripts/Tests/EditMode/Theatre/` (NUnit, EditMode).
- Música: `Assets/Audio/Theatre/Resources/TheatreAudio/a-grande-peca-tema-loop.mp3`
  (loop de 88 compassos fechando em fronteira de compasso, 178,23 s).
  O `.meta` será gerado pela Unity no primeiro import no Mac — não criar à
  mão. O mesmo vale para os `.meta` destes scripts.

## Como ligar na cena (passo do Mac)

1. Importar o projeto e deixar a Unity gerar os `.meta` (inclusive o da
   música). Rodar os EditMode de `YunaLegend.Theatre.Tests`.
2. Criar a cena do Teatro (2D, câmera lateral) e um GameObject
   `TheatreActOne` com `AudioSource` + `TheatreActOneController` — o
   `TheatreSceneBuilder.BuildAllAndRefreshTitle` (menu
   `YunaLegend/Fase 9 - Teatro/Reconstruir Cena`) faz isso e já reconstrói
   a TitleScreen com o cadastro da seção 8.
3. No Inspector, conferir a grade (período 0,5108; 4 batidas/compasso) e o
   caminho Resources `TheatreAudio/a-grande-peca-tema-loop` (o controller
   carrega o clipe e liga o loop sozinho se o AudioSource estiver sem
   clipe).
4. Fluxo do ato: algo chama `StartMusic()` quando a maestrina levanta a
   batuta (a grade ancora nesse dspTime), `BeginTraversal()` ao fim da
   entrada e `CompleteAct()` ao fim da travessia (compasso 32 da grade).
   Consultas de ritmo: `CurrentBeat`, `CurrentBar`, `CurrentPhaseInBeat` e
   `IsWithinHitWindow(beat, difficulty)`.
5. Cadastro da cena no menu/Editor e nas Build Settings (seção 8 do
   `AGENTS.md`): `Theatre_Gameplay` é a última fase de
   `TitleScreenBuilder` (pré-selecionada no Editor; WebGL segue forçando a
   primeira fase), está nas exceções do `PlayableStageEditorStartup` e o
   `RegisterBuildScenes` a inclui nas Build Settings quando ela existe.

## Pendências conhecidas

- QA opt-in da fase (seção 9 do `AGENTS.md`): piloto puro no Core +
  integração `WebQaRuntime` entram quando a cena existir.
- HUD mobile, diálogos e controles seguem os contratos das seções
  10–17 do `AGENTS.md` quando as camadas de apresentação forem criadas.
