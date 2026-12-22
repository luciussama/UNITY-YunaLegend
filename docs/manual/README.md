# Manual do Projeto — UNITY-YunaLegend

Este é o **ponto de entrada** de quem chega ao projeto — desenvolvedor,
designer ou agente de IA. Daqui você alcança tudo: o que o jogo é, como
trabalhamos, como o código é organizado, como construir/testar/entregar e
como os agentes de IA são coordenados.

> **Leia nesta ordem se é sua primeira vez:** este índice → `01` → `02` →
> o guia do seu papel (`06`, `07` ou `08`). Os documentos `03`–`05` são a
> referência permanente de metodologia, arquitetura e padrões.

## Índice do manual

| Doc | Conteúdo |
| --- | --- |
| [01 — Visão geral e estado atual](01-visao-geral-e-estado.md) | O jogo, a essência, as fases, as plataformas e onde o projeto está hoje |
| [02 — Por onde começar](02-por-onde-comecar.md) | Pré-requisitos, clone, abertura no Unity, testes, builds e o mapa do repositório |
| [03 — Metodologia de trabalho](03-metodologia-de-trabalho.md) | O rito: diário, claims, branches, aprovações, microentregas e playtest como verificação |
| [04 — Arquitetura](04-arquitetura.md) | Core puro × Runtime, catálogos, simulação determinística, views, pipelines por fase, QA |
| [05 — Padrões e convenções](05-padroes-e-convencoes.md) | Código, gameplay, assets, nomenclatura, commits e registros |
| [06 — Guia para desenvolvedores](06-guia-desenvolvedores.md) | Receitas passo a passo e as armadilhas conhecidas do ambiente |
| [07 — Guia para designers](07-guia-designers.md) | Direção, essência, fluxo de arte e texturas, sistemas estéticos e como julgar |
| [08 — Guia de orquestração de agentes de IA](08-guia-orquestracao-de-agentes-ia.md) | Papéis dos agentes, registro de atuação, diário compartilhado e disciplina de handoff |

## Documentos canônicos que este manual NÃO substitui

O manual **consolida e aponta**; a lei do projeto continua nos documentos
próprios, que vencem em caso de divergência:

| Documento | O que é |
| --- | --- |
| [`AGENTS.md`](../../AGENTS.md) (raiz) | Protocolo obrigatório de qualquer agente/humano ao abrir o repositório |
| [`docs/ia/REGRAS-CANONICAS.md`](../ia/REGRAS-CANONICAS.md) | As regras numeradas do projeto — 31 vigentes (28 válidas + 3 alteradas) e 5 aposentadas na revisão de 2026-12-22; decisões do dono que não se revisitam sem ele pedir |
| [`docs/ia/PADRAO-ARQUITETURA-E-PASTAS.md`](../ia/PADRAO-ARQUITETURA-E-PASTAS.md) | O padrão obrigatório de pastas e de código por fase |
| [`docs/ia/REGISTRO-AGENTES.md`](../ia/REGISTRO-AGENTES.md) | Como funciona o registro de atuação por assunto (`agent_registry.py`) |
| [`docs/ia/README.md`](../ia/README.md) | Como funciona o diário compartilhado (`ai_diary.py`) |
| [`ROLES.md`](../../ROLES.md) e [`roles/`](../../roles) | Catálogo de papéis do estúdio (direção, arte, tecnologia, QA…) |
| [`SKILLS.md`](../../SKILLS.md) e [`skills/`](../../skills) | Catálogo de habilidades/procedimentos executáveis |
| [`docs/roteiro-unity/`](../roteiro-unity) | Roteiro narrativo do jogo |
| [`THIRD_PARTY_LICENSES.md`](../../THIRD_PARTY_LICENSES.md) | Licenças de assets de terceiros |

## As três frases que resumem o projeto

1. **A essência manda:** o jogo é sobre uma menina com TDAH atrasada para
   a peça de teatro, distraída por beleza, cheiro e barulho — regra
   superficial nenhuma atropela isso (regra 34).
2. **O diário é a memória:** toda execução é registrada em par
   planejado/concluído no diário compartilhado; conversa não é registro
   (regras 6–7).
3. **O playtest do dono é a verificação primária:** evidência rápida
   primeiro, validação pesada depois; regra aprovada por ele está
   congelada (regras 29, 30 e 35).
