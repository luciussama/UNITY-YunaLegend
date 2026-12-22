# 02 — Por onde começar

## Pré-requisitos

- **Unity Hub + Unity 6000.3.28f1** (a versão exata está em
  `ProjectSettings/ProjectVersion.txt`; outra versão pode reimportar o
  projeto inteiro e gerar diffs falsos).
- **Python 3** (as ferramentas do projeto são scripts Python sem
  dependências externas).
- Git e acesso ao repositório `luciussama/UNITY-YunaLegend`.
- Para builds Android: módulo Android do Unity (SDK/NDK/OpenJDK do Hub).

## Os primeiros 30 minutos

```bash
git clone https://github.com/luciussama/UNITY-YunaLegend.git
cd UNITY-YunaLegend

# 1. Leia o protocolo e o contexto atual (obrigatório antes de editar)
cat AGENTS.md
python tools/cold_start.py            # imprime o contexto de retomada
python tools/ai_diary.py list --limit 50
python tools/agent_registry.py status

# 2. Abra no Unity Hub apontando para a raiz do clone e espere a
#    importação inicial terminar (é longa na primeira vez).

# 3. Rode a suíte EditMode (menu Test Runner ou batchmode, ver 06)
#    e confirme o verde antes de tocar em qualquer coisa.
```

## Mapa do repositório

```text
Assets/
  Scenes/                  # Uma cena *_Gameplay por fase + TitleScreen
  Scripts/
    Runtime/<Fase>/        # Core/ (C# puro) + Runtime/ (adaptadores) + Editor/
    Runtime/Shared/        # Núcleo compartilhado (diálogo, progresso, QA…)
    Tests/EditMode/<Fase>/ # Testes unitários do Core da fase
    Tests/PlayMode/        # Testes de cena/rota (uso pontual)
  Art/<Fase>/              # Assets POR FASE (regra 1) — nunca compartilhar
  Settings/                # Pipelines URP por fase (ex.: CityPipeline.asset)
docs/
  manual/                  # Este manual
  ia/                      # Regras canônicas, diário (diario.sqlite3), planos
  roteiro-unity/           # Roteiro narrativo
tools/                     # ai_diary.py, agent_registry.py, cold_start.py…
roles/  skills/            # Catálogos de papéis e procedimentos
```

## Regras de sobrevivência (antes do primeiro commit)

1. **Nunca trabalhe direto na `main`** — branch própria sempre (regra 8).
2. **Nenhuma alteração de código sem alinhamento prévio com Sérgio**
   (preparar, ler e verificar pode; alterar, só alinhado).
3. **Toda execução vai ao diário** em par planejado/concluído (regra 6) e
   **toda regra nova é gravada nos documentos** no mesmo trabalho
   (regra 7).
4. **Assets são por fase** — não reaproveite asset/pipeline de outra fase
   (regra 1) e **não crie textura nova por iniciativa própria** (regra
   §13 do `AGENTS.md`; fluxo no guia `07`).
5. **Mova `.cs` sempre junto do `.cs.meta`** — o GUID é a identidade do
   arquivo para cenas e prefabs.
6. **A validação oficial roda no Mac do dono** (regra 10) — ver `06`.

## Onde perguntar / onde registrar

- Dúvida de regra → `docs/ia/REGRAS-CANONICAS.md`; não achou → pergunte
  ao Sérgio (a regra 26: *"não sei" declarado vence chute executado*).
- Progresso e decisões → diário (`tools/ai_diary.py`).
- Conflito de trabalho paralelo → registro de agentes
  (`tools/agent_registry.py`, ver `08`).
