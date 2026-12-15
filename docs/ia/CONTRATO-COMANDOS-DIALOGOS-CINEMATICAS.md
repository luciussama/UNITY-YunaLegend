# Contratos centrais de comandos de diálogos e cinemáticas

Decisão explícita do usuário: “Avanço automático após tempo de leitura, com comando para adiantar”. O comando deve funcionar por clique do mouse/trackpad, toque, Enter e Espaço em todas as fases. Cinemáticas têm contrato e controladora próprios.

## Diálogos

`YunaLegend.Dialogue.Core.DialogueCommandContract` define o tempo de leitura: mínimo2,5s, 14caracteres visíveis/s, pausa inicial0,65s e pequena pausa de pontuação. Tags de formatação não contam como leitura. `DialogueCommandController.ShouldAdvance(text, elapsed, requested, canAdvance)` é a única decisão de avanço de fala: automático no prazo ou antecipado por comando após200ms de disponibilidade. Uma ação narrativa obrigatória pode bloquear ambos pelo parâmetro `canAdvance`; não criar mínimos de leitura locais.

A fase fornece texto integral e idade do quadro; conserva os dados narrativos e aplica os efeitos da mudança de estado. Não mantém regras independentes de autoavanço ou leitura exclusiva de uma tecla. Textos silenciosos/ações sem fala não recebem autoavanço do controlador de diálogos.

## Entrada compartilhada

`YunaLegend.Presentation.NarrativeCommandInput` é o adaptador Unity exclusivo dos comandos narrativos. Captura uma amostra de hardware por frame e oferece:

- `Advance(context, qaRequested)`: adiantar fala por clique/toque/Enter/Espaço ou botão sul do gamepad.
- `Confirm(context, qaRequested)`: confirmação contextual, como começar um trecho ou abrir uma porta; não incluiR.
- `Retry(context, qaRequested)`: confirmação de tentativa após derrota, com os mesmos dispositivos e aliasR.
- `Skip(context)`: somente pedido explícito de pular a cinemática. Um clique comum não significa pular a cena inteira.
- `RequestAdvance/RequestConfirm/RequestRetry/RequestSkip`: callbacks UI apenas enfileiram; o owner consome a ação pelo adaptador.
- `RegisterAdvanceSurface(transform)`: marca uma superfície UI de continuação, sem alterar aparência.

Pointer é consumido na liberação. Um clique longo não avança no pressionamento e novamente na liberação. `NarrativePulseGate` impede duplicidade por frame e aliases UI/hardware; `NarrativePointerGesture` cancela arrastos e gestos iniciados nos controles. Mouse sintetizado após toque é filtrado. Não reutilizar avanço/retry como pulo ou ataque: bloquear gameplay no contexto narrativo e respeitar `ConsumedThisFrame` na transição. Advance/Skip são descartados durante pausa; retry/confirm de menus continuam disponíveis.

## Cinemáticas

`YunaLegend.Cinematics.Core.CinematicCommandContract` e `CinematicCommandController` são a autoridade própria desse domínio, em assembly puro. A decisão de leitura de uma fala delega ao contrato de diálogos. Caminhadas, cartelas, quedas, chegada, facepalm, fade e grito obrigatório conservam seus gates de ação; um pedido de adiantar fala não os pula. Skip é uma intenção distinta e pode ser recusada em ação obrigatória.

`AdvanceTimeline(authoredTime, delta, cueKey, text, cueEnd, requested, canAdvance)` mantém o playhead autorado na janela de fala pelo tempo comum de leitura, ou vai ao fim dessa janela quando um comando válido a antecipa. `VisualElapsed` continua alimentando asas, respiração e movimentos secundários durante a espera. Cada fala tem uma chave própria, inclusive duas falas no mesmo estágio; silêncio entre falas permanece uma ação temporal. APIs antigas de captura/scrub ficam como compatibilidade; não usá-las para contornar comandos em runtime.

## Integração e verificação

A apresentação continua em `DialoguePresentationContract`/`DialoguePresentationController`/`DialoguePanelView`. A controladora visual não lê entrada nem avança roteiro. A lógica normal não deve chamar APIs de automação de Editor/QA para mudar fase.

Toda fase nova integra os contratos, sem copiar leitores de teclado ou temporizadores. Preservar `DialogueVoice`, narrador implícito, tipografia e ícone discreto. Não inserir instruções textuais de avanço nos diálogos.

Os pilotos existentes passam pela mesma entrada para seus comandos de diálogo. `?qa=1&qa_autoplay=1&qa_controls=1` habilita auditoria com gestos reais e desliga apenas pedidos rápidos de avanço gerados pelo piloto; a leitura automática normal continua ativa. `qa_retry=1`, junto desse conjunto, cria o caso DreamWorld/barata no checkpoint legítimo anterior ao ataque, em modo normal, exclusivamente para testar retry. O piloto caminha e aguarda um ataque real; não injeta confirmação nem teleporta durante a execução. Sem essas opções, a experiência normal fica inalterada.

Validar avanço automático e antecipado, clique longo, toque/mouse sintetizado, Enter/Espaço, arrasto, bloqueio por ação obrigatória, retorno ao gameplay sem pulo/ataque residual e retry por pointer após a barata. Usar EditMode e WebGL localhost com Auto-Play opt-in; não declarar teste em dispositivo físico quando houve somente emulação.
