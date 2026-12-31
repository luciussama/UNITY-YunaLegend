# Ticket #7/#12 — Re-UV por regiões + repintura (estado em 2026-12-31)

Documento de continuidade. Escreve o Tob (orquestrador) ao fim da jornada de 2026-12-31, por ordem do Sérgio: a frente fica documentada para ser retomada em 2027-01-04 sem depender de memória de conversa.

## Veredito do dia
- **Geometria dos modelos atuais: APROVADA** (playtest da build 436, 2026-12-31 15:23): os buracos/fendas (pescoço) sumiram; malhas fechadas, pesos íntegros.
- **Textura sobre o UV original: REPROVADA em definitivo** (playtests das builds 436 e 437). Causa-raiz medida: o UV original é um mosaico de projeção frontal com ~34% do atlas usado e ~10 px/cm uniformes. Repaint por texel, paletas limpas e travas de região esbarram no mesmo teto — NÃO insistir nessas rotas.
- **Rota vigente (decisão do Sérgio, 2026-12-31 17:06): RE-UV completo por regiões + repintura por projeção dos desenhos aprovados.**

## Piloto Yuna — resultado (2026-12-31, executor Codex via CLI, auditoria visual do Tob)
Pipeline (scripts preservados em Evidence/Theatre/Ticket7-ReUV-2026-12-31/):
1. Segmentação da malha em 7 regiões (ROSTO, CABELO, PESCOÇO/PEITO, VESTIDO, BRAÇOS, PERNAS/MEIAS, SAPATOS) por pesos de osso + posição + classe de cor.
2. UV novo por região: costuras nas fronteiras + atrás da cabeça + sob o queixo; unwrap angle-based por região (NÃO Smart Project); empacotamento com densidade deliberada.
3. Repintura por pixel (UV→3D baricêntrico → melhor vista dos desenhos aprovados, z-buffer próprio, peso normal·vista); fallback = cor de paleta da região (nunca o albedo antigo).
4. Rodada fix1: mistura de vistas com limiar de normal menor (fim das massas chapadas de cabelo/pernas), retalho de cachos no fallback do cabelo, mãos reclassificadas como pele, bleed/padding no atlas, fronteiras suavizadas.
5. Rodada fix2: inpainting local dos artefatos de costura do rosto (rasgo sob a boca, estrela no olho direito, franja do queixo).

Números do piloto: 33 ilhas; ocupação do atlas 91,4%; **rosto 48,0 px/cm** (era ~10); geometria/faces/pesos idênticos (delta máx. de posição 1,3e-07; ossos 22, delta de matriz 1,6e-05).
Avaliação: **o rosto ficou fiel ao desenho aprovado** (Sérgio, 2026-12-31 17:28: "Gostei do rosto"; prioridades dele registradas: testa e cabelo — atendidas na fix1). Resíduo conhecido: linha fina clara sob o queixo (documentada no report da fix2).

## Builds do dia
- 436 (repaint v3 nas 3): geometria aprovada, textura reprovada.
- 437 (paletas limpas nas 3): textura reprovada no geral (17:03).
- **438 (Yuna com re-UV fix2 + Azul/Amarela como na 437)**: build de fechamento do dia, entregue por túnel Cloudflare para o playtest do Sérgio. **O veredito da 438 é dele** — o #7 só fecha com a aprovação dele.

## Artefatos (duráveis, fora do /tmp)
- `Evidence/Theatre/Ticket7-ReUV-2026-12-31/piloto|fix1|fix2/` — FBX com UV novo, albedos de cada rodada, renders, reports, stats e TODOS os scripts do pipeline.
- Specs executadas: `/Users/sergio/Documents/claude-tarefas/spec-codex-t7-reuv-yuna-2026-12-31.md`, `...-fix1-...`, `...-fix2-...`.
- Rota de build reproduzível: `docs/ia/TICKET7-BUILD-ROUTE.md` + `tools/ticket7_build.sh` (troca de bytes preservando .meta/GUID; a 438 trocou também o FBX da Yuna pelo yuna-reuv.fbx, mantido o .meta).

## Continuação (retomada 2027-01-04) — issue específica no board
1. **Playtest da 438 pelo Sérgio** e veredito sobre a Yuna re-UV no jogo (critério válido é o APK em movimento, não still).
2. Se aprovado o caminho: **replicar o pipeline para Azul e Amarela** (segmentação própria de cada uma: tranças da Azul, puffs da Amarela) com as lições da Yuna já embutidas (limiar de normal menor, bleed, mãos=pele, inpainting de costura do rosto).
3. Polimento residual da Yuna: linha sob o queixo; revisão de perfil/costas em movimento.
4. Pendências antigas do #7 que NÃO foram tocadas hoje: articulações "pedaços de boneca" (leitura em movimento), saia em peça única (modelagem), cabelo v3 com volume (a geometria do rabo segue a lateral dos modelos originais; o padrão aprovado é rabo centrado atrás).
5. Pendências da Parte 2 fora do #7: batida 56 (Charleston × rig) e confirmação da grade (~119,76 BPM).

## Regras que valeram hoje (para quem retomar)
- Executores por CLI (codex exec), Tob orquestra e audita; código de saída 0 não é aprovação — aprovação é visual, e a final é do Sérgio no playtest.
- Nada de Evidence/ ou telemetria no git; modelos de produção no repo NÃO foram alterados hoje — o re-UV vive como candidato em Evidence até o veredito dele.
