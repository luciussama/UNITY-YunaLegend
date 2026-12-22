# 05 — Padrões e convenções

## Código C# (do padrão obrigatório)

1. **Um tipo público principal por arquivo**, com o nome do arquivo
   idêntico ao do tipo.
2. **Enums isolados** em `Core/Enums/`, um por arquivo — proibido declarar
   enum dentro de classe ou junto de lógica.
3. **Core sem `UnityEngine`** (`noEngineReferences: true`); MonoBehaviour
   é adaptador fino (Humble Object).
4. **Nada de `GameObject.CreatePrimitive` em runtime** (stripping no
   WebGL/Android): malhas builtin via helpers cacheados
   (`Resources.GetBuiltinResource<Mesh>`), como em `CityMeshAssets`.
5. **Zero duplicação:** utilitário reutilizável vira helper dedicado,
   não cópia entre controllers.
6. **`.cs` e `.cs.meta` andam juntos** — GUID preservado em qualquer
   movimentação/renomeação.
7. **Estilo:** Allman (chaves em linha própria), indentação de 4 espaços,
   métodos curtos com *early returns*, uma instrução por linha.
8. **Vozes de diálogo:** somente `DialogueVoice` +
   `DialogueVoicePolicy.GetDisplayName(...)`; nunca enum local de
   falante.

## Gameplay e dados

- **Constantes com proveniência:** parâmetro de gameplay nasce de uma
  decisão registrada — o comentário diz a regra/decisão e a data
  (ex.: compensação de −26,6° do rosto da Yuna, medida no asset).
- **IDs estáveis e legíveis** para elementos de catálogo:
  `blk_<rota/decoy>_<nn>_<apelido>`, `prop_<nome>`, fases e distritos
  como enums. Renomear ID quebra testes e histórico — pense antes.
- **Determinismo:** nada de `Random`/`System.Random` no gameplay;
  variedade = função pura documentada (hash, razão áurea, onda
  triangular).
- **Assets por fase (regra 1):** arte, materiais, pipelines e orçamentos
  de desempenho são da fase; medir antes de otimizar, e nunca degradar
  uma fase pelo custo de outra.
- **Mobile isolado (regra 4):** mudança específica de touch não altera
  teclado/desktop — provado por teste, não presumido.
- **Dificuldade (regras 11–13):** Normal moderado, Easy fácil de verdade,
  toggle global único, checkpoints vitais com bandeira recuperam HP,
  assistência oculta após 3 falhas.

## Texturas e assets (regra §13 do AGENTS.md)

- **Antes de criar textura nova:** dizer ao Sérgio qual material/
  superfície, aparência pretendida e canais necessários. **Ele**
  pesquisa/fornece as referências (ou delega a pesquisa explicitamente,
  como nas férias de 2026-12-22 — o julgamento estético continua dele).
- Especificação que funciona no projeto: **PNG 2048×2048, tileável nas
  4 bordas (seamless), albedo sem luz/sombra assada + normal em OpenGL
  (Y+)**, licença livre registrada (as atuais são **CC0** — Poly Haven e
  Wikimedia; ver `THIRD_PARTY_LICENSES.md`).
- Troca de textura preserva `.meta`/GUID: substitui-se o arquivo, nunca
  o asset.

## Commits, branches e registros

- **Branch por trabalho**, nome kebab-case descritivo; `main` só recebe
  via merge/push aprovados pelo Sérgio.
- **Mensagem de commit:** português, imperativa e específica, citando a
  entrega (ex.: `Cidade: banca da florista com vaga do carrinho`).
  Commits de diário são separados (`Diario: …`).
- **Diário:** par `planned`/`completed` por trabalho, com `--plan-id`;
  correções são `info` citando o ID original. Nada de editar o passado.
- **Regra nova** → `docs/ia/REGRAS-CANONICAS.md` no mesmo trabalho, com
  origem (quem decidiu, quando, por quê) — o arquivo traz a origem de
  cada regra; imite o formato.

## Nomenclatura de entregas

- APK de playtest: `jardim<N>.apk` (linha FlowerHouse/Cidade).
- Capturas de julgamento: `~/workspace/yuna-city-diagnostico/` (fora do
  repo; evidências temporárias **não** são commitadas — `Evidence/` é
  gitignored).
- Sessões de trabalho (diário/registro): `<agente>-<data>-<frente>`
  (ex.: `claude-20261222-jardim23`).
