# Regras Canônicas do Projeto

Registro permanente das regras decididas por Sérgio e das lições que custaram
correções. Vale para qualquer IA ou pessoa que trabalhe neste repositório.
Execuções vão no diário (`docs/ia/diario.sqlite3`); regras novas ou alteradas
são gravadas AQUI (ou no documento de regras da fase), nunca só na conversa.

Registrado em 2026-12-20, reunindo decisões de 2026-12-17 a 2026-12-20.

## A. Arquitetura e assets

1. **Assets gráficos e pipelines são POR FASE — jamais reaproveitar ou
   compartilhar entre fases.** Cada fase tem seus próprios assets, seu pipeline
   URP e seus requisitos de desempenho. Nunca degradar uma fase pelo custo de
   outra sem medir onde o custo está.
   *Origem: a otimização da City (commit f999def) desligou as sombras de luzes
   adicionais no pipeline COMPARTILHADO e quebrou a iluminação da ToyRoom.
   Correção: pipelines por fase + `PhasePipelineSwitcher` (main d2ee007).*
2. **Core puro, Runtime adapta.** A lógica de jogo vive no Core em C# puro
   (sem referências ao UnityEngine); o Runtime só adapta. Testes de regra vão
   no Core.
3. **Nada de `CreatePrimitive` em runtime.** Usar as malhas builtin pelo
   helper `BuiltinMeshes` (risco de stripping no WebGL e no Android).
4. **Mudança específica de mobile fica isolada por fonte de entrada.** O que é
   do touch (APK e WebGL mobile) não altera teclado/desktop — e isso é provado
   por teste, não presumido.
   *Origem: precisão do voo entre espinhos só no caminho touch (main d5acaa8).*
5. **Arte nova só com aprovação de Sérgio** (ver também §13 do AGENTS.md):
   gerar, mostrar, aprovar, integrar — nessa ordem.

## B. Rito de trabalho (todas as IAs)

6. **Toda execução é registrada no diário** em par planejado/concluído, com
   claim no registro de agentes antes de editar.
7. **Regra nova é gravada nos documentos do projeto** (este arquivo ou o
   documento da fase) no mesmo trabalho em que nasce. Conversa não é registro.
8. **Branch própria para cada trabalho, nunca direto na main.** Push, PR e
   merge só com aprovação explícita de Sérgio. Nenhuma alteração de código sem
   alinhamento prévio com ele.
9. **Movimento e animação se julgam por prévia em vídeo (MP4 em loop) antes
   do APK.** Instalar um APK para só então descobrir que o movimento está
   errado é oneroso para o jogador.
10. **Validação oficial roda no Mac de Sérgio** (Unity em batchmode via SSH):
    EditMode antes/depois de merge e captura runtime como prova de
    comportamento de gameplay.

## C. Dificuldade e balanceamento (decisões de Sérgio, 2026-12-20)

11. **Normal é moderado; Easy é fácil de verdade.** O modo Easy é global e
    TODAS as fases leem o mesmo toggle (a auditoria de 2026-12-20 achou 6 de
    10 fases que nunca o liam).
12. **Checkpoints só em pontos vitais.** HP só se recupera em checkpoints com
    bandeira desenhada (1–2 por fase); os demais checkpoints guardam só a
    posição.
13. **Assistência oculta:** após 3 falhas no mesmo trecho, a 4ª tentativa usa
    silenciosamente os parâmetros do Easy só naquele trecho (sem avisar o
    jogador e sem mudar o modo escolhido).

## D. FlowerHouse — movimento e navegação (regras de Sérgio)

14. **A Yuna nunca volta para trás.** Piso de progresso imposto também no
    controle real (runtime), não só na simulação: ela nunca anda abaixo de
    (flor despertada mais ao norte − 1,0 m). Vagar e admirar NÃO sobem o
    piso; só despertar flor nova ao norte sobe.
    *Cláusula de recuperação: quem está abaixo do piso sempre pode subir
    de volta a ele — o piso bloqueia descida, nunca a recuperação. Passo
    que sobe é sempre permitido, esteja ela abaixo, no piso ou acima dele.*
    *Válvula anti-soft-lock: se as flores alcançáveis acima do piso não
    bastarem para abrir o portão (14/20), o piso desce até a flor restante
    mais ao norte — volta dirigida, nunca vagueio livre para trás.*
    *Exceções únicas: fuga dos insetinhos e coreografia de saída.*
    *Origem: playtests de 2026-12-20 — regressão ao sul da ilha central e
    travamento na flor gêmea do arco sul com o piso bruto; e a trava do
    corredor leste da ilha (2026-12-21): 0,18 m abaixo do piso, o grampo
    anulava até a subida de volta e ela congelou a 1,18 m do stand.*
15. **Prioridade de resolução de travamento (ordem de Sérgio):**
    1º andar na horizontal (lateral); 2º, se a lateral for impossível, andar
    para CIMA (norte). Nunca resolver um travamento descendo.
    *"É melhor a personagem subir do que deixar o player travado na lateral."*
16. **A Yuna anda SOMENTE onde tem chão — e nunca sobre objetos nem
    dentro da vegetação.** Chão = madeira (assoalho) e pedra (caminhos,
    terraço, soleira, degraus, avental da fonte) medidos na arte pintada.
    NÃO-chão bloqueia igual à folhagem: solo/terra de canteiro, grama,
    terra da ilha, água da fonte e cenário pintado sem piso (o fundo
    ilustrado da treliça ao norte do portão). Ela pode admirar as flores
    — sempre a partir do stand sobre o chão, nunca entrando no canteiro
    para "chegar mais perto"; a fuga dos insetos também escolhe apenas
    stands sobre o chão. Vegetação recebe margem de 0,5 m além da
    folhagem pintada. A prova é a varredura sobre a máscara de chão:
    nenhum ponto alcançável pode cair dentro de região de não-chão
    medida nas artes (regiões codificadas em `NonFloorRegions` do
    layout, cada uma coberta por um obstáculo; teste
    `DefaultLayout_FloorOnlySweep_NoWalkablePointInsideMeasuredNonFloor`,
    que complementa a varredura anti-mato).
    *Origem: anti-mato de 2026-12-20 (só folhagem) endurecido pela
    ordem de Sérgio em 2026-12-21 — "ela tem que andar nessa fase
    inteira só onde realmente tem chão" — após constatar que ela
    admirava parada dentro do canteiro de lírios e cruzava por cima do
    canteiro ao sul dos bancos e do fundo pintado da treliça. A revisão
    mediu 1.221 células de 0,25 m alcançáveis sobre não-chão e as
    bloqueou; os stands do arco norte saíram de dentro do canteiro de
    lírios para o avental de pedra (±2,6, 58,15). Consequência: com a
    arte atual, o bolso norte (4 flores + portão) só era alcançável
    por esses dois trechos de não-chão. Sérgio decidiu a saída em
    2026-12-21: estrutura que É chão (regra 23) — as passarelas sobre
    a volta do canteiro resolveram o trecho do canteiro (o piloto
    cruza o tabuleiro e sobe o slot). Resta aberto o segundo trecho:
    do fim norte do slot ao vão do portão (~9,5 m ao longo do fundo
    ilustrado da treliça) não há chão nem estrutura, e o canteiro do
    portão fecha o lado leste do slot — o piloto para no fim do slot
    (−11.7, 67.5, com 14/20 despertadas) e a fase segue sem completar
    até Sérgio decidir esse elo (nova estrutura no mesmo desenho,
    repintar o trecho como caminho de pedra, ou mover o portão).*
17. **Destravamento automático:** sem deslocamento por 0,8 s com destino
    distante ⇒ repath; persistindo, sidestep — sempre seguindo a prioridade
    da regra 15.
18. **A fada nunca sai do enquadramento da câmera** ao voar (o voo é limitado
    ao retângulo visível).
19. **Chamado e temperamento:** relaxamento de 9 s entre chamados (bônus
    rítmico: chamado em até 0,4 s após o relaxamento ⇒ próximo em 7,5 s);
    a Yuna é um pouco teimosa (segue a 0,85×) e, quando não avança, pula
    lateralmente comentando com poesia.
    *Raio do chamado: 10,5 m no Normal e 13,0 m no Easy (decisão de
    2026-12-21). A fase cresceu de 27 m para 71,3 m de profundidade e o
    raio antigo (7,2/9,0) obrigava a fada a fazer shuttle até perto da
    Yuna para chamar — a fada guia a partir da flor de destino, não vai
    e volta.*
20. **Transições entre ambientes precisam fazer sentido visual.** Nada de
    emenda crua cortando a arte (a emenda casa/jardim fatiava a porta dupla
    pintada): usa-se um elemento de transição (arco com soleira e degraus),
    e porta aberta revela o ambiente real que existe atrás dela.
21. **Insetinhos:** do meio da fase em diante, admirar uma flor com insetos
    por 2 s pode soltá-los numa perseguição cômica; a Yuna foge em pose
    assustada ("Ahhh!") e a Nanda acalma ("Calma, Yuna, é só um bichinho").
23. **Travessia sobre não-chão se faz com estrutura que É chão — nunca
    com exceção.** Quando um trecho de não-chão precisa ser cruzado, a
    solução é uma estrutura de piso (passarela elevada com corrimão,
    ponte, soleira): a faixa sob a estrutura vira chão no layout, o
    não-chão ao redor segue bloqueado na extensão pintada, e os
    corrimãos impedem a descida lateral no meio do trecho. Jamais
    liberar a Yuna para pisar em canteiro/grama/cenário "só naquele
    trecho", e jamais encolher região medida para abrir passagem.
    *Aplicação (2026-12-21): duas passarelas simétricas sobre a volta
    do canteiro de hortênsias ao sul dos bancos — tabuleiro de
    2,4 × 4,6 m (eixo N-S) centrado em (±10.8, 55.9), degraus nas
    pontas sobre os caminhos de pedra; o canteiro (e o bojo da sebe
    h5) é partido na faixa do tabuleiro (X ±[9.6, 12.0]); corrimãos
    de 0,10 m sobre as bordas longitudinais com vão interno de
    2,34 m (1,62 m livres após a erosão do bake), cobrindo a volta
    em Z [54.4, 57.3]; arte em resolução cheia (sem downscale),
    sprite plano sobre o painel do jardim, leste espelhado. No
    trecho norte do tabuleiro a folhagem do arco s7/s8 avança sobre
    a faixa leste e o canal aperta para o lado oeste (0,75 m) — ela
    cruza sobre o tabuleiro, nunca sobre o canteiro. Origem: decisão
    de Sérgio em 2026-12-21 sobre a consequência da regra 16 —
    "um desenho elegante de saída que continue sendo chão sem
    destruir a arte (ponte/passarela sobre as flores)" — e aprovação
    do mock das passarelas no mesmo dia.*

## E. Áudio

22. **Tema musical é por fase**, como os assets gráficos (regra 1): a
    FlowerHouse tem tema barroco próprio (cover do tema da City com
    cravos, contrabaixo orquestral, viola no ritmo e violino solo) — tema de
    outra fase nunca vira o tema definitivo de uma fase.

## Regra 24 — Guardrail de entrega da FlowerHouse (Sérgio, 2026-12-21)

**Proibido entregar build desta fase sem mapear 100% do chão da fase e 100% de todas as posições visíveis (silhuetas dos objetos), e sem garantir que a Yuna não invade nenhum objeto.** A prova do modelo (varredura sobre AABBs) NÃO basta: a prova tem que ser contra a arte real (máscara por pixel dos dois painéis) e contra o runtime real (posições dela frame a frame na captura, conferidas contra a máscara). Não adivinhar e não assumir: área ambígua na arte é dúvida declarada e perguntada a Sérgio, nunca decidida em silêncio. Origem: playtest do jardim7 — ela ainda se escondia no meio dos objetos e entrava nas flores apesar da varredura verde do modelo.

## Regra 25 — Camada superior dos personagens e grama com efeito (Sérgio, 2026-12-21)

**Tratando o desenho como camadas, Yuna e Nanda desenham SEMPRE acima dos painéis e de qualquer objeto da fase, em qualquer Z** (as sombras de chão delas continuam baixas e fixas, coladas no piso). A matemática é a `FlowerHouseSortingPolicy` do Core (pisos 300 para a Yuna e 340+ para as peças da Nanda sobre a fórmula por Z). *Origem: hipótese H1 da auditoria da regra 24 — a fórmula por Z jogava o corpo da Yuna para trás do painel do jardim ao norte de Z 52,45 (e a fada ao norte de Z ~71): era desenho, não colisão. Decisão dele ao receber a auditoria: "traga a Yuna e a Nanda para a camada superior".*

**Grama/vegetação rasteira com efeito:** ele quer a Yuna podendo entrar em vegetação **se** um efeito vender a entrada (sem sensação de flutuar). Estado: protótipo atrás da flag QA aguardando o julgamento dele na captura — efeito (a) alfa na parte inferior do sprite + afundamento, dirigido pela classe do solo da máscara da auditoria (`GirlGrassEffect`/`FlowerHouseGroundMask`), julgado **viável**; efeito (b) "grama se abrindo" julgado **inviável** sobre pintura plana (só distorção ótica, spike no QA para ele ver). **Enquanto ele não aprovar o efeito e o escopo (dúvidas G1–G3 do relatório da rodada), a regra 16 vale integralmente: ela não entra em vegetação nenhuma, e nenhuma área nova foi liberada.** Se nenhum efeito for aprovado, a decisão dele (item 3) é definitiva: nunca entrar na vegetação. Reduzir a grama dos caminhos é o último fallback, o que ele menos aconselha. Relatório: `docs/ia/flowerhouse-efeitos-grama-2026-12-21/RELATORIO.md`.
