# 01 — Visão geral e estado atual

## O jogo

**Yuna Legend** é um jogo de aventura em que **Yuna**, uma menina de 5
anos, precisa atravessar fases cheias de distrações para chegar à peça de
teatro. A fada **Nanda** a guia e a "pastoreia" — chamando, conduzindo e,
quando preciso, protegendo-a dos estímulos do caminho.

### A essência (regra 34 — não negociar)

O jogo **não** é "complete a coleção de estímulos". A essência é o
**TDAH e os impactos sensoriais**: uma menina atrasada para a peça,
distraída por beleza, cheiro e barulho. Toda mecânica é um **cabo de
guerra** entre a curiosidade da criança e a necessidade de chegar:
a IA tenta visitar o máximo de estímulos possível; a fada tenta levá-la
ao destino a todo custo. Qualquer regra de jogabilidade que atropele essa
essência está errada por definição.

### Estrutura narrativa

Roteiro completo em [`docs/roteiro-unity/`](../roteiro-unity). A campanha
avança por fases com cenas próprias (`Assets/Scenes/`):

| Cena | Fase | Natureza |
| --- | --- | --- |
| `TitleScreen` | Tela inicial | — |
| `ToyRoom_Gameplay` | Quarto de brinquedos (Brinquedão) | Linha 2.5D (ver plano 25D em `docs/ia/`) |
| `DreamWorld_Gameplay` | Mundo dos sonhos | — |
| `Picnic_Gameplay` | Piquenique | — |
| `BearChase_Gameplay` | Fuga do urso | — |
| `Arena_Gameplay` | Arena | — |
| `FlowerHouse_Gameplay` | **Casa das Flores** | 3D — jardim de estímulos, pastoreio da fada |
| `City_Gameplay` | **Cidade Noturna** | 3D isométrico — o caminho até o teatro |

## Plataformas e tecnologia

- **Unity 6000.3.28f1** (ver `ProjectSettings/ProjectVersion.txt`), C#,
  URP com **pipeline próprio por fase** (regra 1).
- **Alvos:** Android (APK de playtest é a entrega padrão) e WebGL.
- **Licença:** Unity Personal. A máquina oficial de build/teste é o
  MacBook do dono (ver `06`).
- Dificuldade global: **Normal** (moderado) e **Easy** (fácil de verdade)
  lidos por TODAS as fases pelo mesmo toggle (regra 11); assistência
  oculta após 3 falhas no mesmo trecho (regra 13).

## Estado atual (2026-12-22)

- `main` e a branch de trabalho `ajuste-cidade-noturna` sincronizadas no
  GitHub em `916537b4`.
- **FlowerHouse:** refinamento aprovado e congelado — jardim em camadas
  (chão-somente), rota norte pela "rua" diagonal, **a porta sempre sai**
  (regra 32), seguimento da fada com quebras por distração (regra 36).
  Contador de flores removido do HUD (decisão do dono).
- **Cidade Noturna:** revitalização estética concluída e aprovada —
  pós-processamento (ACES + Bloom + LiftGammaGain), céu noturno pintado
  em código com ~750 estrelas, spots de sombra com orçamento dinâmico
  (6 mais próximos), texturas CC0 novas (rua/calçada/praça/folhagem),
  arbustos em cachos com ruído determinístico, obstáculos com patrulha
  (pedestres e carro com colisão móvel) e a **banca da florista** com a
  vaga do carrinho no canto sudeste da praça.
- **Suíte EditMode oficial (Mac): 1008/1008.**
- **CI:** PR #1 aberto, bloqueado por segredos de licença do Unity —
  por decisão do dono, ignorado por ora; nenhum run novo sem ele.

## Quem é quem

- **Sérgio Rodrigues** — dono do projeto, diretor criativo e aprovador
  final de tudo (arte, regras, merges).
- **Muse** — agente que coordena as frentes que o Sérgio delega:
  planeja, executa ou distribui, e verifica as entregas.
- **Outros agentes** (ex.: Gemini no Antigravity IDE) — acionados por
  frente, quando fizer sentido ou o Sérgio pedir. A antiga divisão fixa
  de papéis (regra 31) foi aposentada por ele em 2026-12-22.
- Detalhes de papéis em [`ROLES.md`](../../ROLES.md) e no guia `08`.
