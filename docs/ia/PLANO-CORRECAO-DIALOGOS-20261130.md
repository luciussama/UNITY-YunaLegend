# Avaliação e plano de correção dos diálogos

Branch: `ajustes-fontes-dialogos`, criada de `main` em `c266c5d`, em 30/11/2026.

A tipografia compartilhada já usa Lato e estabelece o piso de 14 px lógicos, mas ainda há apresentações fora dessa política e caminhos de layout que podem deixar texto fora da caixa. A correção deve priorizar cobertura e ajuste ao conteúdo antes de refinar tamanhos e alinhamentos.

## Escopo e método

Avaliação pelo papel **UI/UX Designer Agent**, definido na [hierarquia de papéis do Estúdio](../../roles/studio-agents.md), com critérios de legibilidade, hierarquia, alinhamento, identidade de livro ilustrado e interação. QA e Art Director são papéis de revisão previstos para a execução do plano; não houve aprovação desses papéis nem revisão humana nesta entrega.

Inspeção estática dos apresentadores das seis fases, suas aberturas, narrações, avisos e finais, além da política e dos testes de tipografia. Esta é uma avaliação técnica da apresentação; a avaliação visual durante todo o gameplay permanece pendente. A tentativa de acesso à build local com `?qa=1&qa_autoplay=1` falhou porque o host de acesso ao navegador está indisponível. Não há capturas novas, medição visual ou comprovação de uma partida completa.

O plano sucede as correções dos registros 244, 251, 252 e 254. Nenhuma fonte, cena ou regra de gameplay foi alterada nesta entrega.

## Achados prioritários

| ID | Prioridade | Evidência no código | Impacto e correção proposta |
| --- | --- | --- | --- |
| A1 | P0 | `DreamEntranceView.cs:109–122` cria `EntranceNarration`, `LegacyAutoReading` e `LegacyAdvanceReading`, com textos auxiliares em 11. `EntrancePhaseMenuView.cs:49,75` define 11 e 13. Esses nomes de painel não estão em `MobileDialoguePresenter.PanelNames`. | A abertura da fase 6 escapa da normalização compartilhada. Remover instruções redundantes de avanço em favor do ícone vigente, aplicar o piso aos textos restantes e medir o tamanho lógico após a escala do canvas. Valores de fonte no código não são, sozinhos, medição de pixels finais. |
| A2 | P0 | `MobileDialoguePresenter.Layout` limita a altura a até 46% da altura lógica, mas `MeasureAndLayoutTexts` usa `VerticalWrapMode.Overflow`. Ao chegar a 14 px não há paginação. `ComputeExactPanelHeight` também pode limitar a caixa abaixo da altura necessária. | Risco de texto sair do papel ou cobrir conteúdo em falas longas. Introduzir resultado explícito de conteúdo que não cabe e paginação de apresentação, preservando texto, ordem e ações narrativas. Confirmar com corpus real e renderização. |
| A3 | P1 | `ComputeExactPanelHeight` retorna no mínimo `basePanelHeight`; o teste `ExactPanelHeight_GrowsOnlyWhenTextOverflows_WithZeroExcess` conserva 110 mesmo quando o conteúdo requer 96. | A caixa não fica necessariamente ajustada à fala curta. Separar altura mínima de ornamento da altura herdada; calcular altura a partir do conteúdo e dos respiros. Evitar chamar o resultado de “exato” enquanto houver piso arbitrário. |
| A4 | P1 | `StackSimultaneousPanels` agrupa por canvas e reposiciona usando a altura total da tela; não reaplica `Screen.safeArea` e a margem superior calculada em `Layout`. | Risco de sobrepor HUD, notch ou painéis de outro canvas. Resolver o conjunto em coordenadas de tela, respeitando todas as zonas reservadas. |
| A5 | P1 | Desktop normaliza fonte e desloca corpo em `ApplyDesktopCardPolish`; controllers locais também escrevem dimensões e fontes. `EnforceDesktopSpeakerBodySeparation` ignora pares com pais distintos. | Dois responsáveis pelo layout dificultam estabilidade. Usar um cálculo único e limites no mesmo espaço de coordenadas; testar muitos frames e troca de fala para detectar deriva ou oscilação. |
| A6 | P1 | `DreamEntranceView` centraliza cada linha; demais balões normalizados usam `UpperLeft`. O apresentador também substitui itálico e fonte de narrações. | Definir papéis distintos para fala, nome e narração, preservando composição poética deliberada. Confirmar lado a lado quais diferenças são intencionais antes de uniformizar. |
| A7 | P1 | Padrão unificado §5 prescreve 14 px, entrelinha 1, padding 6 e intervalo 2; política atual usa corpo 15, entrelinha 1,08, padding 8 e intervalo de nome 6. | Reconciliar implementação com o documento canônico antes de calibrar estilos. O piso absoluto permanece 14; qualquer revisão do padrão precisa ficar explícita. |
| A8 | P2 | Botões de avanço em Picnic e DreamForest usam `Selectable.Transition.None`. | Verificar feedback visível de foco/hover e navegação segundo a skill. Manter a área completa clicável e o ícone discreto, sem reintroduzir instruções extensas. |

Os achados A2, A4 e A5 descrevem riscos demonstrados pela estrutura do código; sua ocorrência visual em cada fala precisa de reprodução. A1, A3, A6, A7 e A8 registram configurações verificadas nos fontes, sem presumir seu aspecto final no dispositivo.

## Cobertura por fase

| Fase | Superfícies e momentos a verificar em execução | Foco da correção |
| --- | --- | --- |
| Quarto Escuro | Abertura, narração, tutoriais, castelo, porta falsa, retorno, morte/retry e saída. | Nome e corpo no mesmo eixo, faixa superior desktop, balão mobile fora dos apoios; conferir falas curtas e longas de `StageHudController`. |
| Quarto dos Brinquedos | Introdução, coleta/guarda, retornos dos brinquedos, investigação, espada e transição. | Compatibilizar canvas 1920×1080 com fontes lógicas; revisar `IntroPoeticNarrationCard`, `DialogueBox` e `PoeticNarration`, retrato e espaço do ícone. |
| Arena Imaginária | Apresentação, instruções, avisos durante combate, pausa, derrota/retry e desfecho. | Distinguir `Status_Hint` de diálogo; impedir colisão com vidas, títulos, controles e foco da luta. |
| Perseguição ao Urso | Entrada, dica de esquiva, perseguição, queda/retry e conversa final. | Conferir `DodgeHintBar` e `EndingDialogueCard`, wrapper `InnerCreamCard`, escala 1080 e reposicionamento do final. |
| Um Dia no Jardim | Introdução, falas intermediárias, status, pausa, derrota/retry e encerramento. | Estabilizar âncoras proporcionais de `DialogueBox` e regras de `ApplyMobile`; manter espaço para pular cena e HUD. |
| Jardim dos Sonhos | Abertura com Nanda, seleção interna, ato 1, planador, pesadelo, despertar, retry e final. | Integrar `EntranceNarration` e suas linhas ao contrato comum; depois revisar diálogo de `DreamForestHudController` e os avisos das demais etapas. |

## Ordem de execução

1. **Capturar a linha de base.** Com acesso visual restabelecido, registrar cada momento da matriz, incluindo fala mais longa de cada superfície. Inventariar o corpus efetivamente exibido, canvas, escala, fonte, tamanho lógico e retângulos. Preservar capturas originais em `Evidence/DialogueUx20261130/`; registrar commit e identidade da build. A cobertura estática atual não encerra esta etapa.
2. **Corrigir a abertura do Jardim dos Sonhos e a cobertura.** Eliminar tamanhos abaixo do piso, instruções redundantes e o desvio do contrato compartilhado. Usar descritor explícito de papel para painel/nome/corpo/narração; evitar ampliar listas de nomes indefinidamente. Preservar o seletor e os textos narrativos.
3. **Extrair cálculo puro de layout e transbordamento.** Entrada: medidas reais do texto, viewport lógico, área segura, ornamentos e zonas ocupadas. Saída: retângulos, tamanho tipográfico e necessidade de página adicional. Core sem engine; adaptador Unity mede glifos e aplica os resultados. Paginação só muda a apresentação e não pode disparar eventos narrativos adicionais.
4. **Unificar a hierarquia e o alinhamento.** Nome em negrito e corpo alinhados à esquerda, com respiros consistentes e ícone protegido. Narração mantém estilo próprio definido em dados. Reconciliar os tokens com o padrão canônico e ajustar caixas para falas curtas e longas. Remover escritas concorrentes de layout de forma incremental.
5. **Resolver ocupação da tela.** Aplicar área segura e zonas de HUD/personagens/controles ao conjunto de painéis, inclusive entre canvases. Verificar orientação, redimensionamento e abertura simultânea de aviso e diálogo.
6. **Validar e revisar visualmente.** Executar a matriz completa, comparar antes/depois em escala real e submeter as telas representativas à revisão humana antes de propagar uma escolha visual dependente. Só então preparar eventual release WebGL.

## Critérios de aceite e validação

- Todos os textos visíveis respeitam **14 px lógicos ou mais**, considerando a escala efetiva, inclusive menu interno, legendas, dicas e botões. Não resolver falta de espaço reduzindo abaixo do piso.
- Toda fala aparece integralmente, com acentos, pontuação e quebras preservados; sem corte, sobreposição entre nome e corpo, interseção com o ícone ou saída do fundo. Conteúdo excedente deve ter uma solução de paginação verificável.
- Caixas curtas não conservam vazio arbitrário; altura mínima deve ter justificativa visual. Personagens, próximo apoio e controles permanecem legíveis durante o movimento.
- Nome e corpo mantêm o mesmo eixo esquerdo; exceções de narração têm papel explícito. A troca de fala e 300 frames estáveis não provocam mudança cumulativa de posição, tamanho ou fonte.
- Avanço funciona por teclado e toque/clique; foco e hover são visíveis onde aplicáveis. Verificar suporte a gamepad conforme o contrato da skill e registrar eventuais lacunas existentes.
- Testar desktop em 1280×720, 1920×1080 e 2560×1440; mobile em 360×640, 390×844, 640×360 e 844×390 lógicos, com área segura e mudança de orientação. Emulação deve ser identificada; não equivale a teste em aparelho real.
- EditMode: limites tipográficos, conteúdo que não cabe, paginação, áreas seguras, várias caixas e estabilidade do cálculo. PlayMode: medir glifos e limites reais das seis fases, falas longas, pais aninhados, transições e entradas. Os testes existentes da política foram apenas lidos nesta auditoria.
- WebGL: usar `?qa=1&qa_autoplay=1&qa_scene=<cena>` e `&qa_arena_final=1` no corte final da Arena; registrar `[QA_EVENT]` e cobertura por momento. Autoplay pode pular falas ou encerrá-las rapidamente: capturar cada estado narrativo, sem tratar conclusão do piloto como prova visual de todos os textos. Verificar também uma execução sem QA.
- Evidência de aceite: capturas antes/depois lado a lado, referência visual aprovada à esquerda e render real à direita, vídeo das transições, resolução, escala, cena/beat e resultado por item. Imagem conceitual ou teste verde não substitui observação do gameplay.

## Primeira entrega proposta

Corrigir e apresentar a abertura do Jardim dos Sonhos em desktop e mobile, incluindo fala longa e menu interno. Ela concentra a exceção mais clara de cobertura e tamanhos. Após revisão dessa apresentação, aplicar o contrato às demais fases na ordem da matriz, preservando arte, física, textos, progressão e regras de início do WebGL.

## Primeira entrega para revisão

A abertura do Jardim dos Sonhos foi corrigida na branch `ajustes-fontes-dialogos`. Nome e corpo agora usam o mesmo eixo esquerdo; o texto é renderizado no canvas final para evitar a reamostragem do lettering junto da pintura. O corpo único substitui o antigo limite de oito linhas. A altura é medida pela Unity, os textos auxiliares redundantes deram lugar ao ícone e o menu interno usa o piso de 14 px. Quando aberto, o menu fica ao lado ou abaixo da fala, conforme o espaço disponível. A banda de enquadramento anterior dos atores é mantida quando a caixa diminui.

`EntranceDialogueLayout` contém o cálculo puro da primeira apresentação. A validação executada com Unity 6000.3.28f1 passou em **34/34 testes EditMode**, incluindo o fluxo automático dos sete beats e testes de fontes e layout. A fixture de renderização produziu 35 capturas em sete resoluções: quatro falas e o menu por resolução. As 28 apresentações de fala preservaram o conteúdo e os limites do papel durante 300 atualizações de layout cada; os sete menus passaram na checagem de não sobreposição com o diálogo.

Comparativos locais, com a apresentação anterior à esquerda e a candidata à direita:

- [Mobile retrato](../../Evidence/DialogueUx20261130/comparativo-390x844.png)
- [Mobile paisagem](../../Evidence/DialogueUx20261130/comparativo-844x390.png)
- [Desktop](../../Evidence/DialogueUx20261130/comparativo-1280x720.png)

As evidências em `Evidence/` permanecem locais, conforme `.gitignore`. O código da fixture fica em `Assets/Scripts/Tests/EditMode/UI/DialoguePreview/EntranceDialogueCapture.cs`. Para reproduzir, executar Unity em batch com `-executeMethod YunaLegend.DialoguePreview.EntranceDialogueCapture.Capture`; a variável `YUNA_DIALOGUE_CAPTURE` escolhe a pasta de saída.

Estas capturas são renders estacionários da Unity, com viewports mobile emulados. Não comprovam toque em aparelho, execução contínua do gameplay ou WebGL. Não houve build ou publicação WebGL. A captura da linha de base das outras cinco fases, o descritor compartilhado, a paginação geral, o empilhamento entre canvases, o feedback de foco e a matriz completa continuam pendentes.

**Revisão recebida:** o usuário respondeu “Ficou bom”, solicitou retirar as instruções de avanço de todos os quadros e reaproveitar o espaço, mantendo apenas o ícone discreto. Também solicitou formalizar essa decisão nas regras do projeto. O plano completo não está concluído.

## Regra permanente e remoção global das instruções

O contrato foi registrado na [seção 11 do AGENTS.md](../../AGENTS.md#11-contrato-permanente-de-apresentação-dos-diálogos-30112026) e vinculado ao padrão unificado. Ele vale para todas as fases atuais e futuras, proíbe instruções textuais de avanço e exige enquadramento pelo conteúdo, ícone discreto, fontes de pelo menos 14 px lógicos e verificação contra regressão.

A abertura do Quarto dos Brinquedos deixou de criar os dois textos de instrução e o espaço que reservavam. O apresentador compartilhado aplica a supressão a todos os tipos de diálogo no desktop e mobile; o layout desktop mede nome e corpo e descarta o rodapé herdado. No Jardim dos Sonhos, a altura deixou de incluir uma linha exclusiva para o ícone, que ocupa apenas o canto protegido do texto.

Validação desta revisão:

- **304/304 testes EditMode** passaram, incluindo 12 novos casos dos seis tipos de quadro em desktop/mobile, preservando texto e ação de avanço.
- **42/42 fixtures do apresentador compartilhado** passaram em sete resoluções: instruções ausentes, ícone único, texto dentro do papel, ação preservada e layout estável durante 300 atualizações por caso.
- **9/9 amostras da abertura real do Quarto dos Brinquedos**, em três viewports e três momentos narrativos, passaram sem recriar instruções e sem cortar o texto.
- **28 casos de fala da abertura do Jardim dos Sonhos** passaram novamente, com 300 atualizações estáveis cada e sete menus sem sobrepor o diálogo. As 35 capturas desta versão estão em `Evidence/DialogueUx20261130/candidate-no-prompts/`.

Evidências atuais: [Jardim dos Sonhos em retrato](../../Evidence/DialogueUx20261130/candidate-no-prompts/390x844-beat5.png), [Quadro de abertura do Quarto dos Brinquedos](../../Evidence/DialogueUx20261130/toyroom-cards/390x844-12.png) e [fixture desktop do apresentador compartilhado](../../Evidence/DialogueUx20261130/shared-cards/1280x720-IntroPoeticNarrationCard.png). As fixtures são verificações de apresentação, não comprovam uma partida integral das seis fases. A build WebGL não foi recompilada ou publicada nesta revisão.

Continuam pendentes no plano integral: descritor compartilhado de papéis, paginação de falas excedentes, empilhamento entre canvases, revisão completa do feedback de foco e matriz de gameplay/PlayMode/WebGL em todas as fases. A regra permanente e a remoção transversal das instruções estão implementadas e testadas nesta microentrega.
