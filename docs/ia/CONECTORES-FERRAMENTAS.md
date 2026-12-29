# Conector de Ferramentas Externas

Decisão de Sérgio em **2026-12-29**: manter um cadastro oficial e comum das
ferramentas externas de geração usadas pelo projeto, preparado para receber
novas ferramentas no futuro.

## Propósito e fontes do cadastro

Todo serviço ou ferramenta externa de geração de **3D, vídeo, imagem ou áudio**
usado no projeto deve estar registrado neste documento e no
[manifesto legível por máquina](../../tools/external_tools.json) **antes do uso**.
Não se cria documento avulso por ferramenta. Os dois arquivos contêm as mesmas
entradas e os mesmos campos; cada ferramenta tem um `id` único.

O manifesto usa `versao: 1`, `data_referencia: 2026-12-29` e a lista
`ferramentas`. Os valores dos campos de cada entrada são strings UTF-8.
As duas fichas iniciais reproduzem os fatos verificados fornecidos na spec
`/Users/sergio/Documents/claude-tarefas/task-conector-ferramentas-externas.md`.
Saldo, plano, custo e situação de serviços registram a informação dessa data;
não são uma consulta em tempo real.

A obrigação de cadastro está na regra 37 de
[REGRAS-CANONICAS.md](REGRAS-CANONICAS.md). As execuções e mudanças continuam
registradas somente no diário `docs/ia/diario.sqlite3`, via CLI do projeto.

## Como adicionar uma ferramenta

1. Conferir se a ferramenta já tem entrada e escolher um `id` estável e único.
2. Preencher todos os campos abaixo, com os mesmos valores, neste documento e
   em `tools/external_tools.json`, antes do primeiro uso. `tipo` aceita
   `3d`, `video`, `imagem` ou `audio`. Quando não houver script associado,
   preencher `ferramenta_tools` com `nenhuma`.
3. Validar o JSON com `python3 -m json.tool tools/external_tools.json` e conferir
   os IDs e os campos das duas representações. Os caminhos de saída e de
   `ferramenta_tools` são relativos à raiz do projeto.
4. Lançar a inclusão no diário, seguindo claim e o par `planned`/resultado do
   projeto, com a decisão ou fonte do cadastro. O cadastro só está completo
   com a entrada nos dois arquivos e o lançamento no diário.

**Campos obrigatórios de cada entrada:** `id`, `nome`, `tipo`, `finalidade`,
`acesso`, `conta_plano`, `custo`, `entradas`, `saidas`, `ferramenta_tools`,
`licencas_observacoes`, `status`.

**Ferramenta sem entrada nos dois arquivos não se usa.** Atualizações de acesso,
plano, custo, saídas ou status devem manter as duas representações de acordo e
ser lançadas no diário.

## Direção de uso e integração

- **Muse:** escrever e dirigir os prompts, escolher o gerador por cena conforme
  cota e adequação e conferir os resultados da geração.
- **Executor (Codex/Antigravity):** integrar os resultados ao Unity pela spec
  correspondente em `/Users/sergio/Documents/claude-tarefas/`, respeitando os
  destinos registrados e as regras do projeto.

## Entradas registradas

O script `tools/dreamworld_hunyuan.py` já existe e não é alterado nesta frente.

### 1. `hunyuan3d-local`

- **id**: hunyuan3d-local
- **nome**: Hunyuan3D local (servidor Gradio)
- **tipo**: 3d
- **finalidade**: geração de mesh 3D texturizado para a DreamWorld. É o precedente que motivou o conector — hoje a "documentação" dele é só a abertura do script.
- **acesso**: servidor Hunyuan3D (Gradio) no PC do Sérgio (wingame), via Tailscale, porta 42018.
- **conta_plano**: local, sem conta.
- **custo**: zero (roda local).
- **entradas**: PNG de concept em Assets/Art/DreamWorld/Concepts/.
- **saidas**: OBJ + textura PNG em Assets/Art/DreamWorld/; GLB arquivado em Evidence/DreamWorld/HunyuanGlb/.
- **ferramenta_tools**: tools/dreamworld_hunyuan.py
- **licencas_observacoes**: geração local, sem serviço externo envolvido.
- **status**: ativo

### 2. `google-flow-veo`

- **id**: google-flow-veo
- **nome**: Google Flow (Veo 3.1)
- **tipo**: video
- **finalidade**: geração de vídeo para as cinemáticas 100% não-interativas (abertura do Quarto Escuro, quarto de brinquedos, piquenique, pesadelo, momentos roteirizados), ao lado do gerador de vídeo do próprio Muse — a escolha do gerador é por cena, conforme cota e adequação. Motivo da adoção (Sérgio, 2026-12-29): economizar a cota do Muse para orquestração e direção.
- **acesso**: web, flow.google.com, na sessão do Chrome do Mac logada na conta Google do Sérgio.
- **conta_plano**: Google AI Pro ativo; saldo conferido em 2026-12-29: 1.250 créditos, redefinição mensal em 1º de janeiro às 12:21.
- **custo**: por clipe — Veo 3.1 Lite 10 créditos (720p, 4–8 s), Fast 20, Quality 100 (~125 clipes Lite por ciclo).
- **entradas**: prompts dirigidos pelo Muse + quadros-chave de referência (design original das personagens).
- **saidas**: MP4 integrados via Assets/StreamingAssets/Cinematics/, pelas frentes de integração do executor.
- **ferramenta_tools**: nenhuma
- **licencas_observacoes**: Sora não é opção — a OpenAI descontinuou o produto em 2026 (app/site em abril, API em setembro); nenhum plano do ChatGPT gera vídeo. Invariantes de produção das cinemáticas, em qualquer gerador: Yuna no design original, de 5 anos (nunca redesenhada nem amadurecida); Nanda loira, de vestido/asas/brilho azuis, na escala do jogo (~0,42 da Yuna); widescreen 16:9; clipes mudos com a música da fase por baixo (exceção: o pesadelo, com seu ruído próprio); balões de diálogo compostos por fora do vídeo, com as falas canônicas e avanço automático; encode compacto na receita do piloto aprovado (960×542, H.264 CRF 32, sem áudio).
- **status**: ativo
