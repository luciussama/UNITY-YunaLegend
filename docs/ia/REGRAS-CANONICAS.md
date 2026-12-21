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
16. **A Yuna nunca anda sobre objetos nem entra/some na vegetação.** Colisão
    é medida na arte pintada de cada obstáculo; vegetação recebe margem de
    0,5 m além da folhagem pintada. A prova é uma varredura: nenhum ponto
    alcançável pode cair dentro da vegetação pintada.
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

## E. Áudio

22. **Tema musical é por fase**, como os assets gráficos (regra 1): a
    FlowerHouse tem tema barroco próprio (cover do tema da City com
    cravos, contrabaixo orquestral, viola no ritmo e violino solo) — tema de
    outra fase nunca vira o tema definitivo de uma fase.
