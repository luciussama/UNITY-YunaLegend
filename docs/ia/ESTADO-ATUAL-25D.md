# Estado Atual do Projeto — Yuna Legend (2,5D Ilustrado)

> **Cold Start Rápido:** rode `python tools/cold_start.py` (prioridade ao diário + jobs abertos + resumo do plano em 1 chamada).
> Histórico detalhado das microentregas concluídas (T00–T17 / nov-2026): [HISTORICO-25D-CONCLUIDO.md](HISTORICO-25D-CONCLUIDO.md).

## Fases Jogáveis Ativas (6 Fases + Menu)

| # | Fase | Cena Unity | Core / Piloto QA | Status |
|---|---|---|---|---|
| 0 | Menu Principal | `Assets/Scenes/TitleScreen.unity` | `TitleScreenController` / `TitlePhaseSelector` | Ativo (WebGL força Fase 1; Editor pré-seleciona fase mais recente) |
| 1 | O Quarto Escuro | `Assets/Art/Illustrated25D/Environment/Stage2Runtime/Fase-Jogavel-Completa.unity` | `YunaLegend.Illustrated25D.Core` / `DarkRoomQaPilot` | Jogável + PlayMode pulo verificado |
| 2 | Quarto dos Brinquedos | `Assets/Scenes/ToyRoom_Gameplay.unity` | `YunaLegend.ToyRoom.Core` / `ToyRoomQaPilot` | Jogável + PlayMode 3/3 |
| 3 | Arena Imaginária | `Assets/Scenes/Arena_Gameplay.unity` | `YunaLegend.Arena.Core` / `ArenaQaPilot` | Jogável 3D (sprites 2D legados removidos) |
| 4 | Perseguição ao Urso | `Assets/Scenes/BearChase_Gameplay.unity` | `YunaLegend.BearChase.Core` / `BearChaseQaPilot` | Jogável + Rig 2D entrada foot-lock |
| 5 | Um Dia no Jardim | `Assets/Scenes/Picnic_Gameplay.unity` | `YunaLegend.Picnic.Core` / `PicnicQaPilot` | Jogável + cantos arredondados + Rig 2D |
| 6 | Jardim dos Sonhos | `Assets/Scenes/DreamForest_Gameplay.unity` | `YunaLegend.DreamForest.Core` / `DreamForestQaPilot` | Jogável (Abertura Codex + Ato 1/Planador/Pesadelo/Despertar P1–P8) |

## Padrões Vigentes
- **Arquitetura:** SRP por domínio + Core C# puro (`noEngineReferences: true`) + 1 tipo/enum por arquivo (`Enums/`).
- **UI/UX:** balões de diálogo sem texto de clique/toque para avançar — apenas ícone discreto no canto inferior direito (`HudTheme.EnsureCornerTapCue`); no desktop, balões na faixa superior fora da arte.
- **WebGL (`WebGL/`):** build via `YunaLegend.EditorScripts.WebCiBuild.Build`; em WebGL, **Novo jogo** inicia obrigatoriamente em `Fase-Jogavel-Completa`.
- **Qualidade:** suíte `EditMode` (`260/260`), `PlayMode` (`StageLoadSmokePlayModeTests` 7/7 cenas + `Stage1PlayableJumpRegressionTests` + `ToyRoomPlayModeTests`) e testes Python (`python -m unittest discover -s tests`).
