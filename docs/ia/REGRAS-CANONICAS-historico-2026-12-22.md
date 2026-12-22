# Regras Canônicas do Projeto — TEXTO INTEGRAL ANTERIOR À REVISÃO DE 2026-12-22

> **Arquivo histórico.** Este é o texto completo das regras como estava antes
> da revisão de Sérgio em 2026-12-22 (36 regras avaliadas: 28 válidas,
> 3 alteradas, 5 aposentadas). O documento vivo é `REGRAS-CANONICAS.md`;
> este arquivo preserva as redações e os históricos originais para consulta.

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
    *Adendo (2026-12-22, regra 32): a porta não exige mais flores — os
    14/20 desta válvula são só o gatilho interno de relaxamento do piso,
    não uma condição de saída.*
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

    *Adendo — selo norte dos slots (2026-12-21, fecha as dúvidas
    D1/G1 da auditoria): vendo o quadro da captura refO — a Yuna no
    fim norte do slot oeste, encostada na treliça/sebe — Sérgio
    decidiu: ali não há caminho nem estrutura que justifique a
    subida; sem escada nem passarela, o trecho é sebe e fica
    INACESSÍVEL. Corte medido na máscara da auditoria por
    componente, no canal de cada slot: o último trecho contínuo de
    chão atravessando o canal (1,25–1,30 m) está em Z 64,25–64,75;
    de Z 65,0 em diante o maior trecho contínuo é ≤ 0,30 m (bordas
    de pedra do canteiro e da base do muro) e some em 66,5; de 68,6
    é o fundo ilustrado. Selo: regiões `nonfloor_slot_north_w/e` +
    obstáculos gêmeos `garden_slot_seal_north_w/e`, X ±[11.0,
    12.6], Z [65.0, 68.6] (constante `SlotNorthSealCutZ` do
    layout). Os pontos de rota do piloto ao norte do corte e sobre
    o backdrop saíram da rota, e nenhum alvo de seguir/admirar
    projeta mais para dentro da zona; com o selo, o piloto nem
    mira mais o fim do slot — para no corte. Os stands mais ao
    norte (arco norte, Z 58,15; bancos, Z 58,2) ficam ao sul do
    corte: piso de progresso e válvula de liberação não dependem
    de nada na zona selada. Princípio permanente, válido para a
    fase inteira: **onde a arte não mostra caminho nem estrutura
    que justifique a passagem, a área é inalcançável — nunca rota
    "porque a caixa deixava".** A passarela horizontal veio
    (aprovada por Sérgio em 2026-12-21 16:14; aplicação na
    regra 23): a aterrissagem no slot ficou no eixo Z 64,6 — a
    faixa de pedra medida (64,25–64,75) sob o tabuleiro — e o
    selo recuou para a borda norte da estrutura (65,8), nunca ao
    norte dela sem estrutura.*

    *Adendo — princípio do contorno e revogação das passarelas
    (2026-12-21 17:21, decisão de Sérgio vendo o vídeo do
    checkpoint das passarelas): "Elimine por completo essa ponte
    e essa passagem para subir. Essa área vai ser inteiramente
    inacessível e ela vai andar apenas pelo chão que faz o
    contorno do lugar." Executado no mesmo dia, sem commit,
    aguardando o checkpoint dele: os dois pares de passarelas
    (vertical e horizontal) foram eliminados por completo —
    sprites, tabuleiros-chão, corrimãos e as partições dos
    canteiros; a volta das hortênsias e os canteiros do portão
    voltaram a ser regiões de não-chão inteiras; a correção da
    junção slot↔passarela (NavMeshLink) foi revertida por não
    ter mais objeto; o selo norte voltou ao corte integral de
    65,0. **Princípio do contorno (permanente): a Yuna anda
    apenas pelo chão que faz o contorno do lugar — onde o
    contorno medido não chega, a área é inteiramente
    inacessível, ainda que exista chão pintado isolado além da
    barreira.** Flood-fill sobre a máscara da auditoria com o
    layout resultante (docs/ia/flowerhouse-remocao-passarelas-
    2026-12-21/): **16 dos 20 POIs seguem alcançáveis** (casa
    inteira, terraço e vão sul do jardim); **o bolso norte
    (arco norte ±2,6/58,15 e bancos ±1,9/58,2) e o portão
    (0, 70) ficaram sem caminho** — a célula alcançável mais
    próxima do portão está a 17,17 m. A conta de conclusão é
    satisfeita (16 alcançáveis ≥ 14 exigidas): o que falta é o
    caminho, não a conta. NENHUM rebalanceamento foi feito: se
    o norte reabre (repintura, estrutura nova, portão movido)
    ou se a fase passa a concluir com o que o contorno alcança,
    é decisão de Sérgio no checkpoint, com flood-fill novo
    acompanhando qualquer mudança.*

    *Adendo — princípio absoluto "nada de subir na parede" e
    varredura total (2026-12-21 17:52, ordem de Sérgio sobre o
    mapa de alcançabilidade): "Elimine completa e absolutamente,
    tanto da parte verde quanto da vermelha, subir naquela
    parede. Nada de subir na parede — segue o contorno do chão."
    **Princípio absoluto (permanente, fase inteira): é proibido
    a Yuna ter apoio sobre pintura de parede/sebe/treliça/fundo
    em QUALQUER zona — no componente alcançável (verde) e nos
    componentes isolados (vermelho), porque o isolado de hoje
    pode ser conectado amanhã; o movimento segue estritamente o
    contorno do chão de pedra/madeira medido.** A varredura
    executada no mesmo dia (máscara da auditoria, grade 0,05 m,
    TODOS os componentes caminháveis; disco dos pés r = 0,44 m
    e projeção do corpo medidos por classe; relatório em
    docs/ia/flowerhouse-parede-contorno-2026-12-21/) achou e
    apertou, com medida antes/depois: (1) **os canais dos slots
    (zona D1) não são chão** — a pintura do canal é a face do
    muro de pedra com trepadeira e o encosto dos bancos
    (recortes da arte), 100% das células das tiras são dúvida
    do classificador e o disco cobria em média 0,19–0,27 m² de
    não-chão por posição (só 7–10% das posições com o disco
    limpo): o selo dos slots desceu até a face norte da volta
    das hortênsias e o canal inteiro, de Z 57,3 ao backdrop
    (68,6), é um bloco só de sebe inalcançável
    (garden_slot_seal_south_w/e + regiões gêmeas; as tiras
    isoladas de 2,97 m² por lado sumiram do modelo, sem tocar
    o contorno); (2) **as luminárias de parede da casa**
    (±11,6, 13,7) avançavam sobre a borda do assoalho além
    das pilastras e havia centros caminháveis pousando na
    pintura da lâmpada (disco até 0,47/0,36 m² de OBJETO):
    obstáculos wall_lamp_w/e cobrem as silhuetas pintadas e o
    disco não alcança mais a pintura (máximo da casa caiu de
    0,47 para 0,11 m², resíduo genérico de silhuetas). Flood-
    fill pós-aperto: **os mesmos 16 POIs alcançáveis e o portão
    no mesmo estado (17,17 m)** — os apertos não mudaram a
    alcançabilidade do contorno; a área inundada caiu 5,06 m²,
    exatamente as faixas de dúvida junto às luminárias.
    Registrado SEM aperto, com medida, para a decisão dele no
    checkpoint do portão: o fim do caminho do portão além do
    disco da saída (Z > 71,65) tem o disco sobre a pintura da
    treliça/fundo (até 0,29 m²) — é o corredor da saída, cuja
    sorte está na decisão pendente do portão; dentro da faixa
    de trabalho da saída (Z ≤ 71,65) o disco sobre FUNDO é
    ≤ 0,0175 m² (derrame da borda orgânica, dúvida D4). Corpo
    sobre a pintura do fundo só existe na cena do portão
    (praça, até 1,32 m², pés limpos) — família da dúvida D7,
    que segue aberta e é dele.*

    *Adendo — anel de canteiros encolhido em 1,0 m/lado
    (2026-12-21, ideia de Sérgio às 18:05, variante aprovada
    às 18:21 e arte de produção aprovada às 18:37): medidos,
    os corredores laterais do anel ao redor da fonte tinham
    só 0,60 m livres típicos (gargalos de 0,40 m nos
    escalonamentos e 0,25 m na volta) — era onde ela raspava,
    travava e oscilava. A pintura nova recuou a folhagem em
    direção à fonte e os 17 segmentos `garden_arc_w/e_s1..s9`
    recuaram juntos, com a borda interna ancorada em
    |X| = 4,35 e a margem de +0,5 m sobre a pintura nova
    preservada (recuo de 1,0 m; o s1 leste, de AABB curta,
    recuou 0,45 m); os stands não se mexeram. Medido no
    layout final: anel livre típico 1,60 m, escalonamento
    1,40 m, volta 1,25 m, mínima aberta 1,25 m; exposição do
    disco dos pés à pintura de canteiro na banda caiu
    (média 0,0251 → 0,0199 m²) sem invasão nova — o pior
    ponto é o mesmo canto de degrau s2/s3 já quantificado
    (0,378 → 0,385 m²). **Os mesmos 16 POIs alcançáveis e o
    portão no mesmo estado (sem caminho): encolher o anel
    não reabre o norte** — a distância da célula alcançável
    mais próxima do portão mudou de 17,17 m para 16,68 m só
    porque o componente alcançável cresceu dentro do anel;
    as fronteiras por setor são idênticas e a decisão do
    norte segue com ele. Relatório:
    docs/ia/flowerhouse-anel-1m-2026-12-21/.*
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
    **ESTADO (2026-12-21 17:21): as duas aplicações abaixo foram
    REVOGADAS por Sérgio no checkpoint — vendo o vídeo da travessia
    completa, ele eliminou as passarelas e a passagem de subida e
    instituiu o princípio do contorno (regra 16): a área do norte
    é inteiramente inacessível. As estruturas foram removidas do
    layout, do cenário e das rotas. Esta regra fica como registro
    histórico da técnica e do desenho aprovado; ela NÃO autoriza
    reintroduzir passarela nenhuma sem decisão nova e explícita
    dele.**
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
    *Aplicação (2026-12-21, par horizontal): aprovado por Sérgio às
    16:14 do mesmo dia, o segundo par cruza os canteiros do portão
    atrás dos bancos, do slot lateral à espinha central de pedra —
    tabuleiro de 9,8 × 2,4 m (eixo L-O) centrado em (±7.4, 64.6),
    geometria medida na máscara da auditoria (eixo = face norte
    pintada dos bancos, 63,4, + meia-profundidade 1,2; apoios sobre
    a faixa de pedra do slot, Z 64,25–64,75, e sobre a praça da
    espinha); canteiros do portão partidos na faixa do tabuleiro
    (Z [63.4, 65.8]), corrimãos de 0,10 m nas bordas longitudinais
    sobre o vão (2,34 m entre faces), mesmo asset rotacionado 90°
    em resolução cheia, leste espelhado. Com a estrutura no lugar,
    o selo norte dos slots (regra 16) recuou para a borda norte do
    tabuleiro (65,8): ao norte da passarela a sebe segue
    inalcançável. A fase voltou a completar no harness (as 8 falhas
    de conclusão da baseline fecharam; relatório em
    docs/ia/flowerhouse-passarelas-horizontais-2026-12-21/).*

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

## Regra 26 — "Não sei" declarado vence chute executado (Sérgio, 2026-12-21)

**Assumir "não sei" é preferível a fazer algo sem certeza.** Diante de dúvida real — na arte, na geometria, no comportamento — a IA declara a dúvida e pergunta a Sérgio ANTES de executar; nunca preenche a lacuna com uma suposição silenciosa, uma exceção não documentada ou uma área liberada "porque parecia caminho". Vale para todas as IAs do projeto e reforça a regra 24 (auditoria da FlowerHouse: os corredores ao norte eram sebe pintada e a rota subia nela como se fosse caminho — o erro nasceu de assumir, sem declarar, que slot medido em caixa era caminho na arte).

## Regra 27 — Human in the loop: checkpoints em vídeo e dúvida sempre com Sérgio (2026-12-21)

**Sérgio participa do trabalho enquanto ele anda, não só na entrega final.** Em trabalho visual/de gameplay, a cada checkpoint relevante (correção aplicada, travessia nova, comportamento alterado) a IA manda um **vídeo curto da parte sendo trabalhada** para o olhar dele — o olhar humano dele enxerga correções que a IA não pensa. Isso NÃO substitui a prova completa nem o playtest final; é participação contínua. E reforça a regra 26: **na dúvida, sempre incluí-lo** — dúvida não se resolve sozinho nem se adia para a entrega.

**Emenda (Sérgio, 2026-12-21 22:58):** a ordem permanente de mandar vídeo de evidência está **cancelada** — vídeo de evidência/checkpoint **só quando Sérgio pedir explicitamente**. O padrão de entrega volta a ser o da regra 30: o APK direto para o playtest dele, sem vídeo automático acompanhando. A parte da dúvida continua valendo: na dúvida, incluí-lo — com texto/pergunta, não com vídeo não pedido.

## Regra 28 — "Se está difícil demais, é porque está errado": parar e discutir (Sérgio, 2026-12-21)

**Ditados de Sérgio, desenvolvedor: "se está difícil é porque está errado."** Esforço desproporcional é um SINAL, não um obstáculo a vencer na teimosia. Quando uma solução começa a empilhar remendos — exceção sobre exceção, segunda estrutura para salvar a primeira, hack para costurar o que o sistema rejeita, tentativas repetidas da mesma abordagem — a IA **para, declara a dificuldade com honestidade e discute a saída com Sérgio antes de continuar**, trazendo alternativas mais simples (inclusive remover a funcionalidade ou mudar o desenho). Caso canônico: as passarelas da FlowerHouse — a revisão chão-somente selou o bolso → passarela vertical (exceção) → segundo selo → passarela horizontal → grafo do NavMesh partido → elos de costura; cada remendo "resolvia" o problema criado pelo remendo anterior, e a leitura certa era a do olhar dele: a ponte não pertencia àquele lugar. Vale para todas as IAs do projeto, em código, design e processo.

## Regra 29 — Evidência rápida primeiro, validação pesada depois (Sérgio, 2026-12-21)

**Decisão de Sérgio sobre o processo de entrega:** o checkpoint visual (vídeo/captura da cena) chega PRIMEIRO, por uma rota leve e curta (captura de 30–60 s, poucos frames, minutos), para o olho dele julgar sem esperar a bateria inteira. A validação pesada (suítes completas, auditorias, flood-fill, EditMode do Mac) corre DEPOIS, sem segurar a evidência — e seus resultados chegam em seguida, com o mesmo rigor. Nada muda no padrão de prova para build/APK (regra 24 continua sendo o portão da entrega); o que muda é a ORDEM: ver primeiro, validar em seguida. Nasceu da constatação dele de que montar evidências tinha ficado lento demais (ciclos de 40+ min) — aplicação da regra 28 ao próprio processo.

## Regra 30 — O playtest do Sérgio é a verificação primária; a auditoria de pixels é sob demanda (Sérgio, 2026-12-21)

**Decisão de Sérgio (2026-12-21 20:09):** o ciclo de provas automáticas virou overengineering — ele verifica jogando em ~5 minutos o que a bateria de auditorias levava horas, tokens e bateria para provar, e avalia melhor. Novo modelo: (1) a entrega é **vídeo curto de evidência + APK**, direto para o playtest dele; (2) a skill `yuna-collision-boundary-audit` **fica mantida, mas só dispara quando ele pede** — não é mais portão automático de entrega; (3) suítes de teste do código seguem como higiene normal de build, sem a camada de auditorias visuais por pixel a cada entrega. A regra 24 permanece como princípio de qualidade (não entregar fase com invasão conhecida), mas o juiz primário da coerência visual é o olho dele no playtest.

## Regra 31 — Desenvolvimento via multi-agentes no Antigravity; Muse coordena e verifica (Sérgio, 2026-12-21)

**Decisão de Sérgio (2026-12-21 20:13):** o trabalho de desenvolvimento do projeto deve ser dividido em **multi-agentes com o Gemini no Antigravity IDE** (no Mac dele), que executam as frentes pesadas. O Muse **coordena, distribui as tarefas, confere o que foi produzido e fala com o Sérgio** — em vez de executar tudo com os próprios agentes. Motivo dele: preservar a cota do Muse para o que ele considera mais importante, em especial a **verificação da busca de emprego**; desenvolvimento é delegável, a coordenação e o juízo não. Salvaguardas que continuam valendo para o Gemini: verificar tudo que ele tocar (lição do episódio Turbo), branch própria, diário, e nenhum commit/merge sem o rito de aprovação.

**Adendo (Sérgio, 2026-12-21 20:17) — a divisão de papéis:** o Gemini é o **executor** (trabalho braçal: implementar, rodar, gerar); o **Muse é a inteligência** — arquiteta tudo, distribui as frentes, decide e tem a **palavra final** sobre qualquer entrega. Nada que o executor produzir vale como pronto sem a revisão e o aceite do Muse.

## Regra 32 — A porta sempre sai: pisou na entrada, faz a transição (Sérgio, 2026-12-22)

**Decisão de Sérgio (2026-12-22, playtest do jardim11):** "se a menina pisou na entrada da porta, já faz a transição pra fora da casa. Se não ela continua indo e voltando e não sai da casa." E o desenho por trás, nas palavras dele: "é um cabo de guerra entre a curiosidade da criança e a necessidade de sair da casa. A inteligência artificial deve tentar visitar o máximo de flores possível e o objetivo da fada é de pastoreio, ou seja, levar a menina pra fora da casa a todo custo. Não existe necessidade nenhuma da menina visitar número X ou Y de flores."

**A regra:** a saída da FlowerHouse dispara pela POSIÇÃO da Yuna na zona da porta (o raio da saída em torno do ponto da porta), em QUALQUER estado — seguindo a fada, distraída com flores, em fuga de inseto — e SEM exigência de flores despertadas. Substitui o desenho da Rodada B (porta condicionada ao estado FollowingFairy + 14/20 no Normal): o evento `ExitBlocked` e a bolha "Ainda há flores dormindo…" foram removidos, e `RequiredAwakenedForExit` sobrevive apenas como referência interna da válvula anti-soft-lock da regra 14. A corrida de saída do jardim11 (fada na zona do portão → o destino do seguimento é a porta) continua valendo como ajuda de pastoreio no trecho final. A curiosidade dela segue governada pelas regras de movimento e pelo piso de progresso (regras 14–16): ela visita o máximo de flores que o pastoreio permitir — quem decide a hora de sair é a fada, levando-a até a porta.

## Regras 33–35 — Porta absoluta, essência sensorial e regras aprovadas congeladas (Sérgio, 2026-12-22)

**Ditadas por Sérgio em 2026-12-22 11:12, após o playtest do jardim13 (ela travava na saída da porta da FlowerHouse), para serem seguidas à risca e na ordem: em conflito, vale a de maior prioridade (33 > 34 > 35).**

**Regra 33 (prioridade máxima) — Toda vez que a personagem encosta na porta de saída, ela sai da fase.** É o reforço da regra 32 com força de prioridade: a porta não é só uma regra de disparo (o `CheckGoalReached` por posição já existia e estava intacto) — é uma garantia de ALCANCE no jogo real. Qualquer mecânica de pastoreio, chegada, foco ou destrave que faça a Yuna circular na frente da porta sem pisar na zona viola esta regra, mesmo que a regra 32 esteja tecnicamente cumprida no código. Correção do mesmo dia (diário #3469+): a corrida de saída engata com a fada na zona do portão (raio 5,5 m) + dentro do raio de chamado, sem anel de distância da Yuna; a "chegada na fada" exige deslocamento real ≥ 1,0 m no seguimento; e a imobilidade com a fada ao alcance não conta como travamento. Provado de ponta a ponta no runtime real (cena + NavMesh): chamado → pastoreio → portão → `GoalReached`.

**Regra 34 — A essência é o TDAH e os impactos sensoriais, não "cheire todas as flores".** Nas palavras dele: "O jogo não é um 'cheire todas as flores'. A ideia é tratar a essência do TDAH, de uma menina que está atrasada para a peça do teatro, mas acha as flores lindas demais! Fica distraída com os impactos sensoriais (cheiro, cores) e se esquece da peça de teatro. A essência aqui é trabalhar os impactos sensoriais (barulho demais atrapalha se locomover, a beleza e os cheiros das flores atrapalham chegar ao objetivo.) Você se perde em regras superficiais de jogabilidade e esquece de trabalhar a essência." Toda decisão de desenho da FlowerHouse (e das fases sensoriais) se julga por esta essência: distração sensorial versus o objetivo (a peça), nunca por contabilidade de flores ou regras superficiais de jogabilidade.

**Regra 35 — Regra de fase aprovada não se revisita.** Nas palavras dele: "Pare de revisar regras que estão prontas. Se eu aprovei o final de uma fase, não tem motivo algum para você rever aquela regra, ao menos que eu peça." Regra aprovada por ele está congelada: não se reabre, não se "melhora" e não se revalida por iniciativa do agente. Regressão comprovada em playtest não é revisão — é defeito, e se corrige restaurando exatamente o comportamento aprovado.

## Regra 36 — Seguir a fada não é absoluto: a distração quebra o seguimento (Sérgio, 2026-12-22)

**Decisão de Sérgio (2026-12-22, playtest do jardim15):** "legal que ela segue a fada, mas eu acho ruim que ela siga a fada o tempo todo, ainda mais quando não está no easy. Tem que seguir a fada por algum tempo, mas em alguns momentos ela deve parar de seguir a fada e procurar admirar a flor mais próxima. É o equilíbrio finíssimo entre seguir a fada e admirar as flores." É a regra 34 (a essência é o TDAH) aplicada ao seguimento — e revisita, a pedido dele, a decisão de 2026-12-21 de que "flor nenhuma distrai no meio da perseguição": aquela decisão corrigiu o vai-e-volta do jardim9, mas com o seguimento confiável ela matou a distração.

**A regra:** durante o seguimento (estado FollowingFairy), passado um tempo seguindo, a distração vence e ela vai admirar a flor MAIS PRÓXIMA (`SelectNearestFlowerPoi`). O atraso varia por chamado de forma determinística (razão áurea sobre o total de chamados; a simulação não usa RNG): **Normal 3,2–6,6 s; Easy 6,5–11,5 s** (no Easy ela segue por bem mais tempo — a quebra frequente é exigência fora do Easy). Exceções absolutas: (1) na **corrida de saída** a quebra NÃO se aplica — na porta manda a regra 33; (2) a **chegada na fada** (com deslocamento real, regra do jardim13) continua encerrando o seguimento antes da quebra quando ela alcança a fada primeiro; (3) o abandono por fada fora do raio (foco queimando) segue como está. O pastoreio continua sendo cabo de guerra (regra 32): chamado → ela segue um tempo → a flor a rouba → novo chamado.
