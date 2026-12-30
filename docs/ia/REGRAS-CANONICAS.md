# Regras Canônicas do Projeto

Registro permanente das regras decididas por Sérgio. Vale para qualquer IA
ou pessoa que trabalhe neste repositório. Execuções vão no diário
(`docs/ia/diario.sqlite3`); regras novas ou alteradas são gravadas AQUI (ou
no documento de regras da fase), nunca só na conversa.

**Revisão de Sérgio em 2026-12-22:** as 36 regras foram avaliadas uma a uma —
**28 válidas, 3 alteradas (5, 16, 21) e 5 aposentadas (9, 23, 24, 27, 31)**.
A numeração original é preservada para não quebrar referências em código,
testes e diário. O texto integral anterior à revisão (redações e históricos
completos) está arquivado em `REGRAS-CANONICAS-historico-2026-12-22.md`.

## A. Arquitetura e assets

1. **Assets gráficos e pipelines são POR FASE — jamais reaproveitar ou
   compartilhar entre fases.** Cada fase tem seus assets, seu pipeline URP e
   seus requisitos de desempenho. Nunca degradar uma fase pelo custo de outra
   sem medir onde o custo está. *(Origem: a otimização da City desligou as
   sombras no pipeline compartilhado e quebrou a ToyRoom; correção: pipelines
   por fase + `PhasePipelineSwitcher`.)*
2. **Core puro, Runtime adapta.** A lógica de jogo vive no Core em C# puro
   (sem referências ao UnityEngine); o Runtime só adapta. Testes de regra vão
   no Core.
3. **Nada de `CreatePrimitive` em runtime.** Usar as malhas builtin pelo
   helper `BuiltinMeshes` (risco de stripping no WebGL e no Android).
4. **Mudança específica de mobile fica isolada por fonte de entrada.** O que
   é do touch (APK e WebGL mobile) não altera teclado/desktop — e isso é
   provado por teste, não presumido.
5. **Arte nova só com aprovação de Sérgio** (ver também §13 do AGENTS.md):
   gerar, mostrar, aprovar, integrar — nessa ordem. **Exceção (2026-12-22):**
   quando Sérgio delegar expressamente (ex.: ele de férias, só com o
   celular), o agente pode pesquisar, baixar e aplicar assets gratuitos
   (CC0) por conta própria; a aprovação continua sendo dele, sobre o
   resultado aplicado, no playtest.

## B. Rito de trabalho (todas as IAs)

6. **Toda execução é registrada no diário** em par planejado/concluído, com
   claim no registro de agentes antes de editar.
7. **Regra nova é gravada nos documentos do projeto** (este arquivo ou o
   documento da fase) no mesmo trabalho em que nasce. Conversa não é
   registro.
8. **Branch própria para cada trabalho, nunca direto na main.** Push, PR e
   merge só com aprovação explícita de Sérgio. Nenhuma alteração de código
   sem alinhamento prévio com ele.
10. **Validação oficial roda no Mac de Sérgio** (Unity em batchmode via
    SSH): EditMode antes/depois de merge e captura runtime como prova de
    comportamento de gameplay.

## C. Dificuldade e balanceamento (decisões de Sérgio, 2026-12-20)

11. **Normal é moderado; Easy é fácil de verdade.** O modo Easy é global e
    TODAS as fases leem o mesmo toggle.
12. **Checkpoints só em pontos vitais.** HP só se recupera em checkpoints
    com bandeira desenhada (1–2 por fase); os demais guardam só a posição.
13. **Assistência oculta:** após 3 falhas no mesmo trecho, a 4ª tentativa
    usa silenciosamente os parâmetros do Easy só naquele trecho (sem avisar
    o jogador e sem mudar o modo escolhido).

## D. FlowerHouse — movimento e navegação (regras de Sérgio)

14. **A Yuna nunca volta para trás.** Piso de progresso também no controle
    real (runtime): ela nunca anda abaixo de (flor despertada mais ao
    norte − 1,0 m). Vagar e admirar NÃO sobem o piso; só despertar flor nova
    ao norte sobe. Quem está abaixo do piso sempre pode subir de volta a
    ele — o piso bloqueia descida, nunca a recuperação. **Válvula
    anti-soft-lock:** se as flores alcançáveis acima do piso não bastarem
    para abrir o portão, o piso desce até a flor restante mais ao norte —
    volta dirigida, nunca vagueio livre para trás. (Os 14/20 são só o
    gatilho interno desta válvula, não condição de saída — regra 32.)
    *Exceções únicas: fuga dos insetinhos e coreografia de saída.*
15. **Prioridade de resolução de travamento (ordem de Sérgio):** 1º andar
    na horizontal (lateral); 2º, se a lateral for impossível, andar para
    CIMA (norte). Nunca resolver um travamento descendo.
16. **A Yuna anda SOMENTE onde tem chão — e nunca sobre objetos nem dentro
    da vegetação.** Chão = madeira (assoalho) e pedra (caminhos, terraço,
    soleira, degraus, avental da fonte) medidos na arte pintada. NÃO-chão
    bloqueia igual à folhagem: solo/terra de canteiro, grama, terra da ilha,
    água da fonte e cenário pintado sem piso. Ela admira as flores sempre a
    partir do stand sobre o chão, nunca entrando no canteiro; a fuga dos
    insetos também escolhe apenas stands sobre o chão. Vegetação recebe
    margem de 0,5 m além da folhagem pintada. **Princípio do contorno:**
    onde a arte não mostra caminho nem estrutura que justifique a passagem,
    a área é inteiramente inacessível — nunca rota "porque a caixa deixava".
    **Princípio absoluto:** proibido apoio sobre pintura de
    parede/sebe/treliça/fundo em QUALQUER zona (alcançável ou isolada). A
    prova é a varredura sobre a máscara de chão: nenhum ponto alcançável
    pode cair dentro de região de não-chão medida nas artes (regiões em
    `NonFloorRegions`; teste
    `DefaultLayout_FloorOnlySweep_NoWalkablePointInsideMeasuredNonFloor`).
    *(O histórico medido completo — selo norte, passarelas revogadas, anel
    de canteiros — está no arquivo histórico da revisão de 2026-12-22.)*
17. **Destravamento automático:** sem deslocamento por 0,8 s com destino
    distante ⇒ repath; persistindo, sidestep — sempre seguindo a prioridade
    da regra 15.
18. **A fada nunca sai do enquadramento da câmera** ao voar (o voo é
    limitado ao retângulo visível).
19. **Chamado e temperamento:** relaxamento de 9 s entre chamados (bônus
    rítmico: chamado em até 0,4 s após o relaxamento ⇒ próximo em 7,5 s);
    raio do chamado de 10,5 m no Normal e 13,0 m no Easy; a Yuna é um pouco
    teimosa (segue a 0,85×) e, quando não avança, pula lateralmente
    comentando com poesia.
20. **Transições entre ambientes precisam fazer sentido visual.** Nada de
    emenda crua cortando a arte: usa-se um elemento de transição (arco com
    soleira e degraus), e porta aberta revela o ambiente real que existe
    atrás dela.
21. **Insetinhos (redação de Sérgio, 2026-12-22):** do meio da fase em
    diante, admirar uma flor com insetos por 2 s pode soltá-los numa
    perseguição cômica de **5 segundos**, em que a Yuna foge **correndo em
    círculo** em pose assustada ("Ahhh!") e a Nanda acalma no fim ("Calma,
    Yuna, é só um bichinho"). *A implementação deve ser ajustada a esta
    especificação (duração e corrida circular) em frente própria.*

## E. Áudio

22. **Tema musical é por fase**, como os assets gráficos (regra 1): cada
    fase tem tema próprio; tema de outra fase nunca vira o tema definitivo
    de uma fase.

## Regras transversais (24–36, na numeração original)

25. **Camada superior dos personagens:** tratando o desenho como camadas,
    Yuna e Nanda desenham SEMPRE acima dos painéis e de qualquer objeto da
    fase, em qualquer Z (as sombras de chão delas continuam baixas e fixas,
    coladas no piso). A matemática é a `FlowerHouseSortingPolicy` do Core
    (pisos 300 para a Yuna e 340+ para as peças da Nanda). **Grama com
    efeito:** ela só pode entrar em vegetação rasteira SE um efeito vender a
    entrada (protótipo QA: alfa na parte inferior do sprite + afundamento,
    julgado viável; "grama se abrindo" julgado inviável sobre pintura
    plana). Enquanto Sérgio não aprovar o efeito e o escopo, a regra 16
    vale integralmente: ela não entra em vegetação nenhuma.
26. **"Não sei" declarado vence chute executado.** Diante de dúvida real —
    na arte, na geometria, no comportamento — a IA declara a dúvida e
    pergunta a Sérgio ANTES de executar; nunca preenche a lacuna com
    suposição silenciosa, exceção não documentada ou área liberada "porque
    parecia caminho". Vale para todas as IAs do projeto.
28. **"Se está difícil demais, é porque está errado": parar e discutir.**
    Esforço desproporcional é um SINAL. Quando uma solução começa a empilhar
    remendos — exceção sobre exceção, segunda estrutura para salvar a
    primeira, tentativas repetidas da mesma abordagem — a IA para, declara a
    dificuldade com honestidade e discute a saída com Sérgio antes de
    continuar, trazendo alternativas mais simples (inclusive remover a
    funcionalidade ou mudar o desenho). Vale para todas as IAs, em código,
    design e processo. *(Caso canônico: as passarelas da FlowerHouse.)*
29. **Evidência rápida primeiro, validação pesada depois.** O checkpoint
    visual (captura leve, minutos) chega PRIMEIRO, para o olho de Sérgio
    julgar sem esperar a bateria inteira. A validação pesada (suítes
    completas, EditMode do Mac) corre DEPOIS, sem segurar a evidência, e
    seus resultados chegam em seguida, com o mesmo rigor.
30. **O playtest de Sérgio é a verificação primária; a auditoria de pixels
    é sob demanda.** A entrega é o APK direto para o playtest dele (vídeo de
    evidência só quando ele pedir explicitamente). A skill de auditoria
    visual fica mantida, mas só dispara quando ele pede — não é portão
    automático de entrega. Suítes de teste seguem como higiene normal de
    build. Como princípio de qualidade, não se entrega fase com invasão
    conhecida — mas o juiz primário da coerência visual é o olho dele no
    playtest.
32. **A porta sempre sai: pisou na entrada, faz a transição.** A saída da
    FlowerHouse dispara pela POSIÇÃO da Yuna na zona da porta, em QUALQUER
    estado (seguindo a fada, distraída, em fuga de inseto) e SEM exigência
    de flores despertadas. O desenho é um cabo de guerra: a IA tenta visitar
    o máximo de flores possível e o objetivo da fada é o pastoreio — levar
    a menina para fora a todo custo. Não existe número X ou Y de flores a
    visitar. `RequiredAwakenedForExit` sobrevive apenas como referência
    interna da válvula anti-soft-lock da regra 14.

## Regras 33–35 — Porta absoluta, essência sensorial e regras aprovadas congeladas

**Em conflito, vale a de maior prioridade (33 > 34 > 35).**

33. **(Prioridade máxima) Encostou na porta de saída, ela sai da fase.** A
    porta não é só uma regra de disparo — é uma garantia de ALCANCE no jogo
    real. Qualquer mecânica de pastoreio, chegada, foco ou destrave que faça
    a Yuna circular na frente da porta sem pisar na zona viola esta regra.
    *(Correção provada de 2026-12-22: corrida de saída engata com a fada na
    zona do portão — raio 5,5 m — sem anel de distância da Yuna; a "chegada
    na fada" exige deslocamento real ≥ 1,0 m; imobilidade com a fada ao
    alcance não conta como travamento.)*
34. **A essência é o TDAH e os impactos sensoriais, não "cheire todas as
    flores".** Nas palavras de Sérgio: "uma menina que está atrasada para a
    peça do teatro, mas acha as flores lindas demais! Fica distraída com os
    impactos sensoriais (cheiro, cores) e se esquece da peça de teatro."
    Toda decisão de desenho da FlowerHouse (e das fases sensoriais) se julga
    por esta essência: distração sensorial versus o objetivo (a peça), nunca
    por contabilidade de flores ou regras superficiais de jogabilidade.
35. **Regra de fase aprovada não se revisita.** Regra aprovada por Sérgio
    está congelada: não se reabre, não se "melhora" e não se revalida por
    iniciativa do agente — a menos que ele peça. Regressão comprovada em
    playtest não é revisão: é defeito, e se corrige restaurando exatamente o
    comportamento aprovado.

## Regra 36 — Seguir a fada não é absoluto: a distração quebra o seguimento

Durante o seguimento (estado FollowingFairy), passado um tempo seguindo, a
distração vence e ela vai admirar a flor MAIS PRÓXIMA
(`SelectNearestFlowerPoi`). O atraso varia por chamado de forma
determinística (razão áurea sobre o total de chamados; a simulação não usa
RNG): **Normal 3,2–6,6 s; Easy 6,5–11,5 s**. Exceções absolutas: (1) na
**corrida de saída** a quebra NÃO se aplica — na porta manda a regra 33;
(2) a **chegada na fada** (com deslocamento real, regra 33) continua
encerrando o seguimento antes da quebra quando ela alcança a fada primeiro;
(3) o abandono por fada fora do raio segue como está. O pastoreio continua
sendo cabo de guerra (regra 32): chamado → ela segue um tempo → a flor a
rouba → novo chamado.

## Regra 38 — Assets 3D seguem o pipeline canônico

**Pipeline canônico de assets 3D (decisão de Sérgio, 2026-12-29)** — *(Nota
de numeração: a Regra 37 — Conector de Ferramentas Externas — vive na branch
`docs/conector-ferramentas-externas`; a sequência 36 → 37 → 38 fecha quando
as duas branches mergearem.)*

- **(a) Movimento fluido é 3D com esqueleto:** cena de movimento fluido de
  personagem (dança, gestos contínuos) usa personagem 3D com esqueleto
  animado; 2D por troca de poses (pose-swap) está proibido para esse fim
  (aspecto de papel/slideshow, reprovado pelo Sérgio).
- **(b) Playbook obrigatório:** o pipeline completo, o mapa de ferramentas
  e as receitas verificadas vivem em `docs/ia/ASSETS-3D.md` e são de
  cumprimento obrigatório.
- **(c) Registro prévio de ferramentas novas:** ferramenta externa de
  geração nova só entra depois de registrada no Conector de Ferramentas
  Externas (Regra 37) e documentada em `docs/ia/ASSETS-3D.md`.
- **(d) QA visual obrigatório:** todo asset 3D exige renders de verificação
  (frente, costas, perfil e poses) antes de integrar ao projeto.

## Regra 39 — Validação antes de build: build é entrega, não checkpoint (economia de recursos sem perder segurança)

1. ORDEM OBRIGATÓRIA: implementação → compilação + testes automatizados → validação proporcional (abaixo) → builds finais, uma única vez. É proibido gerar executável antes da validação da qual ele depende: build gerada antes da última correção de código está DESCARTADA e isso deve constar no relatório.

2. VALIDAÇÃO PROPORCIONAL AO QUE MUDOU (usar os recursos com inteligência):
   - Só código/lógica: testes dirigidos ao que mudou durante o desenvolvimento; suíte completa uma vez, antes da entrega.
   - Visual, animação ou cena: prova visual barata PRIMEIRO (Editor/WebGL), com capturas apenas dos momentos-chave que mudaram — validação delta a cada ajuste, nunca a rodada visual completa repetida por ajuste pequeno.
   - Só documentação/regra: nenhuma build, nenhum WebGL, nenhuma suíte. Só conferência do diff.
   - Correção pontual depois de uma prova: revalidar somente o que foi afetado pela correção.

3. BUILD FINAL: depois da validação aprovada, gerar todas as plataformas pedidas na mesma passagem, uma vez. Depois da build, só é permitida a conferência barata de integridade (pacote válido, tamanho, versionCode, instala/abre) — nunca uma rodada de validação completa nova por cima de executável já gerado. Se uma validação de verdade reprovar depois que um build existe, o build está descartado (ver item 1) e a correção volta ao passo proporcional, sem buildar de novo até aprovar.

4. SEGURANÇA INTOCADA — nenhuma entrega sem, cumulativamente:
   (a) suíte de testes verde;
   (b) prova visual, quando a mudança for visual/de animação/de cena;
   (c) versionCode estritamente maior que o do último executável entregue (numeração nunca anda para trás; divergência aqui é bloqueio, não detalhe);
   (d) integridade do pacote final conferida.

5. ECONOMIA DE TOKENS E TEMPO: relatórios curtos e com números; logs resumidos (só a cauda relevante, nunca dump inteiro); capturas de tela só do necessário para provar; dúvidas ao humano agrupadas numa pergunta só; nenhuma etapa é repetida sem que uma mudança real a justifique — e a justificativa é citada no relatório.

## Regras aposentadas (revisão de 2026-12-22)

Texto integral e histórico no arquivo
`REGRAS-CANONICAS-historico-2026-12-22.md`. A numeração NÃO é reutilizada.

- **9 — Prévia em vídeo (MP4) antes do APK.** Aposentada: vídeo de evidência
  só quando Sérgio pede (incorporado à regra 30).
- **23 — Travessia sobre não-chão com estrutura que É chão.** Aposentada:
  as aplicações (passarelas) já tinham sido revogadas pelo próprio Sérgio;
  o princípio vivo é o do contorno, na regra 16.
- **24 — Guardrail de entrega com mapeamento de 100% do chão e das
  silhuetas.** Aposentada como portão automático: a auditoria de pixels é
  sob demanda (regra 30); o princípio de não entregar com invasão conhecida
  segue na regra 30.
- **27 — Human in the loop com checkpoints em vídeo.** Aposentada: a parte
  do vídeo já estava cancelada pela emenda da própria regra; o que vive é
  "na dúvida, incluí-lo" (regras 26 e 30).
- **31 — Desenvolvimento via multi-agentes no Antigravity.** Aposentada por
  Sérgio nesta revisão: a divisão Gemini-executor/Muse-inteligência não é
  mais a regra do projeto.
