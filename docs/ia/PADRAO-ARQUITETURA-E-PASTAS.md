# Padrão Obrigatório de Arquitetura, Pastas e Qualidade de Código (Unity / C#)

Este documento estabelece a estrutura canônica de pastas e padrões de engenharia para **todas as fases e módulos** do projeto `UNITY-YunaLegend`. Nenhuma nova implementação ou refatoração deve fugir desta organização.

---

## 1. Estrutura Obrigatória de Pastas por Fase

É **proibido** deixar dezenas de arquivos `.cs` soltos na raiz de `Core/` ou `Runtime/`. Toda fase em `Assets/Scripts/Runtime/<Fase>/` deve separar seus arquivos por domínio coeso:

```text
Assets/Scripts/Runtime/<Fase>/
├── Core/                           # C# puro (noEngineReferences: true no .asmdef)
│   ├── Enums/                      # 1 enum por arquivo; proibido declarar enum dentro de classe
│   ├── Course/                     # Catálogos, especificações, geometria e curvas da pista/mapa
│   ├── Simulation/                 # Estado da run, física pura, colisões e regras de progressão
│   ├── Locomotion/                 # Poses do rig, passadas, efeitos gráficos guiados por distância
│   ├── Creative/ (ou Mechanics/)   # Puzzles, obstáculos e mecânicas específicas da fase
│   ├── Cinematics/                 # Máquinas de estado puras de abertura, cutscenes e encerramento
│   ├── Camera/                     # Políticas puras de enquadramento desktop/mobile
│   └── Qa/                         # Pilotos determinísticos opt-in (?qa=1&qa_autoplay=1)
├── Runtime/                        # Adaptadores MonoBehaviour finos (Humble Object)
│   ├── Stage/                      # Composition Root / Bootstrap da cena (sem lógica de domínio)
│   ├── Scenery/                    # Construtores visuais, backdrop, plataformas e utilitários de malha
│   ├── Characters/                 # Views de rig da Yuna, Nanda, inimigos e efeitos visuais do ator
│   ├── Cinematics/                 # Apresentadores visuais de abertura e cutscenes
│   ├── Hud/                        # Interface de jogo, controles touch e telas de resultado
│   └── Audio/                      # Controlador de música, crossfades e SFX físicos
└── Editor/                         # Apenas utilitários permanentes de Editor (ex.: MenuItems)
```

> **Regra de criação de pastas:** se uma fase não possuir determinado subdomínio (por exemplo, `Creative/`), omita apenas aquela subpasta — nunca jogue tipos de domínios distintos na raiz de `Core/` ou `Runtime/`.

---

## 2. Padrões Obrigatórios de Código C#

1. **Um tipo público principal por arquivo:** nome do arquivo idêntico ao tipo (`PlaygroundSection.cs`, `PlaygroundNapPhase.cs`).
2. **Enums isolados em `Core/Enums/`:** é **proibido** declarar `enum` dentro de uma classe ou no mesmo arquivo de uma classe de lógica.
3. **Vozes de diálogo canônicas:** usar exclusivamente `YunaLegend.Dialogue.Core.DialogueVoice` + `DialogueVoicePolicy.GetDisplayName(...)` (nunca criar enums locais de falante).
4. **Humble Object + `.asmdef` puro:** toda regra matemática, máquina de estados, câmera pura, pose e piloto QA deve viver em `Core/` sem referência à `UnityEngine`. `MonoBehaviour` apenas lê entrada, aplica transformações e renderiza.
5. **Zero duplicação (DRY):** utilitários reutilizáveis (como geração de texturas radiais procedurais ou carga cacheada de malhas *builtin*) devem ficar centralizados em helpers dedicados (ex.: `PlaygroundProceduralAssets`) em vez de copiados entre controllers.
6. **Segurança WebGL (Stripping):** é **proibido** usar `GameObject.CreatePrimitive(...)` em runtime para criar elementos puramente visuais — no WebGL o stripping de módulos 3D remove `CapsuleCollider` e gera centenas de erros no console. Use `new GameObject(..., typeof(MeshFilter), typeof(MeshRenderer))` com malhas *builtin* cacheadas (`Resources.GetBuiltinResource<Mesh>`).
7. **Preservação de GUIDs ao mover arquivos:** sempre mover o `.cs` junto com seu `.cs.meta` correspondente para nunca quebrar referências em cenas, prefabs ou `.asmdef`.
8. **Estilo C#:** estilo Allman (chaves em linha própria), indentação de 4 espaços, métodos curtos com *early returns* e uma instrução por linha.

---

## 3. Padrão de Testes e QA Opt-In

- **Testes `EditMode` obrigatórios:** toda regra pura em `Core/` deve ter cobertura unitária em `Assets/Scripts/Tests/EditMode/<Fase>/`.
- **Piloto QA opt-in:** toda fase deve implementar piloto puro em `Core/Qa/`, ativado apenas por `?qa=1&qa_autoplay=1` no WebGL (ou por menu explícito `#if UNITY_EDITOR`), sem alterar física ou dificuldade para o jogador normal.

---

## 4. Limpeza Obrigatória Pré-Merge na `main`

Antes de qualquer commit/merge na `main`, é obrigatório verificar:

- [ ] `Evidence/` presente no `.gitignore` e nenhuma captura/GIF temporário de validação commitado.
- [ ] Nenhum script temporário de captura/revisão (`/tmp/*.trigger`, `*ReviewCapture.cs`, `*Probe.cs`) nem documento rascunho de validação restante em `Editor/` ou `docs/ia/`.
- [ ] Nenhum diff acidental em arquivos fora do escopo da branch (ex.: cenas de outras fases ou `.vscode/settings.json`).
- [ ] Todos os enums em `Core/Enums/` e arquivos organizados por subpasta de domínio.
- [ ] Suíte `EditMode` completa rodando **100% verde (`0` falhas)** na Unity após a última alteração.
