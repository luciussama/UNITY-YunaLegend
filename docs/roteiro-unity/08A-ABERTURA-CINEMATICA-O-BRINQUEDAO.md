# Documento 08A — Cinemática de abertura de O Brinquedão

## Parecer de direção

A abertura devolve a iniciativa a Yuna depois do Pesadelo. Primeiro ela respira e aceita a companhia de Nanda. Depois faz uma pergunta, recebe uma promessa e decide correr. O convite dá sentido à primeira descida jogável. A revelação precisa mostrar para onde Yuna quer ir antes de entregar o controle.

A montagem completa dura **35 s** em entrada isolada pelo seletor ou em reinício explícito da fase. Na passagem contínua do Pesadelo, entrar no **beat 4** sobre o último quadro do piquenique, preservando o enquadramento, a posição dos olhares e a ambiência. Essa versão dura **20 s** sem avanço manual. A timeline atual de despertar já contém as três primeiras falas da abertura. Preservar sua montagem e usar a origem da transição para escolher a emenda. Na retomada de um checkpoint e no retry de gameplay, ir direto ao ponto jogável salvo.

## Arte e atuação

- **Piquenique:** luz quente de fim de tarde, sombra macia e verde em aquarela. A toalha ocupada e o balanço das folhas devolvem familiaridade ao quadro antes de Nanda sugerir a brincadeira.
- **Brinquedão:** compor a revelação em camadas, com entrada acolchoada e primeiro escorregador facilmente reconhecíveis. Usar albedo pintado em aquarela e guache, grão de papel e reflexos suaves para distinguir plástico, borracha e madeira. Repetir as cores e os volumes que o jogador verá na câmera lateral. A prova de materiais segue a revisão própria do projeto.
- **Yuna:** três estados de atuação. Encolhida, com mãos nos joelhos. De pé, atenta, ainda com uma dúvida. Por fim, sorriso aberto e mãos juntas, com o peso já indo para o primeiro passo. Preservar roupa, silhueta e proporções. Preparar o último gesto para a primeira passada do rig.
- **Nanda azul:** vestido, asas translúcidas, luz e partículas em azul luminoso suave. As asas têm batimento independente do deslocamento do corpo. O voo de convite leva o olhar até a entrada do parque e termina com Nanda indicando a direção da corrida.

## Roteiro técnico

Os tempos abaixo são relativos à entrada completa. **Mínimo** é a janela de leitura livre de avanço manual e deve ser validada em tela pequena. Após esse tempo, clique, toque ou comando de avanço levam ao próximo beat. A reprodução automática usa a duração nominal. Na emenda do Pesadelo, subtrair 15 s dos tempos dos beats 4–7.

| Beat e tempo | Mínimo | Voz e fala | Enquadramento, atuação e áudio |
|---|---:|---|---|
| **1 · 0–5 s** | 2,4 s | `Narrator` — “O grito tinha passado.<br>O medo, ainda não.” | Plano médio baixo na toalha. Yuna abraça os joelhos. Nanda paira à esquerda com luz suave. Aproximação quase imperceptível. Brisa e pássaros distantes, com espaço para o respiro de Yuna. |
| **2 · 5–10 s** | 2,0 s | `Yuna` — “Eu não gostei daquele sonho…” | Mesmo eixo, câmera alguns centímetros mais perto. Yuna levanta os olhos antes da cabeça. Nanda mantém a posição e o olhar. Ambiência contínua, sem acento musical. |
| **3 · 10–15 s** | 2,2 s | `Nanda` — “Já passou, Yuna. Estou aqui com você.” | Plano de duas. Nanda chega perto do rosto e estabiliza o voo. Yuna solta o abraço dos joelhos. Um brilho azul breve acompanha a aproximação. Assentar a composição que a emenda herdará do Pesadelo. |
| **4 · 15–22 s** | 3,8 s | `Nanda` — “Vamos ao Brinquedão? A gente pode correr pelas pontes e voar nos tobogãs!” | Abrir o quadro e acompanhar Nanda da esquerda para a direita em um arco com pequena pirueta. Ela termina apontando para a entrada fora de quadro. Yuna levanta a cabeça e começa a se erguer. Cintilação azul no gesto, seguida de brisa. |
| **5 · 22–26 s** | 1,7 s | `Yuna` — “Você vai comigo?” | Voltar a um plano médio de duas, com Yuna de pé. Ela procura o olhar de Nanda e espera a resposta antes de virar para o parque. A ambiência sustenta a pequena pausa. |
| **6 · 26–30 s** | 1,8 s | `Nanda` — “Até o último escorregador!” | Cortar sobre o gesto da fada para revelar o Brinquedão ensolarado. Nanda permanece à direita no novo quadro. Yuna junta as mãos e abre um sorriso. Começar a introdução da faixa do Brinquedão em volume baixo. |
| **7 · 30–35 s** | 2,6 s | `Narrator` — “Naquele convite cabia<br>um pouquinho de coragem.” | Aproximação suave até a entrada. Yuna solta as mãos, inclina o corpo e dá o primeiro passo. A câmera pousa no eixo lateral e Nanda abre espaço para a corrida. A música sobe gradualmente e atravessa o primeiro frame jogável. |

As quebras de linha dos beats 1 e 7 são poéticas. Nos demais, deixar a quebra a cargo do apresentador. Usar como fonte textual a seção 3 do [Documento 08](08-CAPITULO-2-PARTE-4-O-BRINQUEDAO-FINAL.md). A correspondência dos beats 1–3 com o final do Pesadelo também foi confirmada em `DreamWorldNightmareWakeTimeline`.

## Diálogo, montagem e devolução do controle

- Aplicar `DialogueVoice` e resolver os nomes apenas via `DialogueVoicePolicy`. Para `Narrator`, ocultar o cabeçalho e colapsar sua altura. Usar papel-creme `HudTheme.Paper`, tinta `HudTheme.Ink` e Lato (`YunaUiSans`) com pelo menos **14 px lógicos**. Nome em negrito e fala no mesmo eixo esquerdo.
- Medir a caixa pelo texto renderizado. Usar apenas o ícone discreto `HudTheme.EnsureCornerTapCue`, com `raycastTarget = false`. Reservar somente o canto do ícone e preservar foco e acessibilidade. Nenhuma instrução textual de avanço aparece em tela.
- Validar em 1280×720, 1920×1080, 390×844 e 844×390. Respeitar `Screen.safeArea`. Em retrato, recompor as camadas do quadro para preservar os dois rostos, o gesto do convite e o início do escorregador. Reusar `MobileDialoguePresenter` para a apresentação mobile.
- Na emenda do Pesadelo, sustentar a posição das duas personagens no primeiro frame do beat 4. Na troca da toalha pelo parque, manter a direção do gesto e da luz. Usar a faixa `brinquedao-blues-shuffle-metal-80s` na revelação e conservar a reprodução na devolução do controle.
- No corte para `PlaygroundStage`, alinhar câmera, orientação, escala aparente e primeiro ponto de apoio. Trocar a apresentação pela `PicnicYunaRigView` no primeiro passo, com apenas uma Yuna visível no quadro. Consumir o comando de avanço para que ele não se converta em pulo no primeiro frame jogável.

## Inventário e integração futura

| Uso | Reúso confirmado ou produção proposta |
|---|---|
| Emenda e base do piquenique | `PicnicWakeRelief` para a emenda. `picnic-without-yuna-v1` como fundo limpo quando a atuação estiver em camadas independentes. |
| Nanda | `nanda-blue-atlas` do Piquenique. Verificar se os quadros disponíveis cobrem o gesto de apontar e a pirueta. |
| Yuna | `PicnicYunaRigView` para o primeiro passo e poses aproveitáveis. Produzir poses ilustradas adicionais se o rig não transmitir a atuação sentada, atenta e empolgada. |
| Revelação do parque | Novo quadro ensolarado com camadas e composição responsiva. Usar a entrada existente como referência de cor, forma e direção de movimento. |
| Áudio | Trilha da fase já disponível. Selecionar ambiência, respiro e cintilação nos recursos do projeto ou produzir somente os efeitos faltantes. |

Na implementação futura, manter a timeline pura e testável em `YunaLegend.Brinquedao.Core`, com view adaptadora em `YunaLegend.Brinquedao.Runtime`. Reutilizar os componentes canônicos de apresentação. Expor os eventos de abertura, emenda e primeiro frame jogável ao QA opt-in (`?qa=1&qa_autoplay=1`). Usar os quatro formatos de tela da seção anterior para capturar entrada isolada, emenda e devolução do controle em `Evidence/`.

A futura revisão deve confirmar as sete falas, os dois tempos nominais, as janelas de leitura, o narrador implícito, a ausência de textos de instrução, a continuidade do áudio e a troca de personagem sem sobreposição. A validação deste roteiro é documental. O comportamento visual e sonoro depende da implementação futura.
