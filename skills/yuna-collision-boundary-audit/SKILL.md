---
name: yuna-collision-boundary-audit
description: Auditoria em nivel de pixel/subpixel, dos limites de fases desenhadas a mao de Yuna Legend: classifica o desenho base (chao, vegetacao, objeto, agua, fundo), confronta cada colisao com a silhueta pintada e prova no runtime que a personagem nao invade o que nao e chao. ATIVA SOMENTE QUANDO SERGIO PEDE (decisao dele de 2026-12-21: a verificacao primaria e o playtest dele; esta skill e ferramenta sob demanda). Duvida nunca se resolve por suposicao — escala para Sergio via Muse coordenador (regra canonica 26).
---

# Yuna — auditoria de limites e colisão em fases desenhadas à mão

Skill **sob demanda** (criada a pedido de Sérgio em 2026-12-21; gatilho alterado por ele no mesmo dia). Use junto de
`yuna-project` e `yuna-visual-validation`. Vale principalmente — mas não só —
para fases cuja arte é pintura plana (painéis desenhados à mão, como a
FlowerHouse). A referência de verdade é **o desenho base aprovado**, nunca o
modelo de caixas.

## Ativação

- **Somente quando Sérgio pedir.** Decisão dele (2026-12-21 20:09): a
  verificação primária de coerência visual é o **playtest dele** (ele avalia
  em minutos, melhor que a auditoria); esta skill NÃO é mais portão de
  entrega nem roda automaticamente após entregas, builds ou mudanças de
  arte/layout/colisão.
- Quando ele pedir, execute o procedimento completo abaixo e registre.
- Entregas seguem o fluxo rápido: vídeo curto de evidência + APK para o
  playtest dele (regra canônica 29).

## Procedimento

1. **Máscara do desenho base.** Classifique por pixel, em resolução nativa,
   cada painel da fase nas classes CHÃO, VEGETAÇÃO, OBJETO (silhueta visual
   inteira, não só a base), ÁGUA e FUNDO/CENÁRIO. Registre o método (regras de
   cor, limpeza, calibração) de forma executável e reproduzível. Fronteira que
   a classificação não fecha com certeza vira **banda de dúvida declarada**
   (com a incerteza em metros), nunca uma decisão silenciosa.
2. **Colisão × silhueta.** Confronte cada obstáculo/AABB do layout com a
   silhueta pintada correspondente: onde a pintura se estende além da colisão,
   há invasão possível — quantifique (m², posição) e guarde recortes da arte
   como evidência. Onde a colisão cobre pintura de chão, há caminho morto —
   quantifique também.
3. **Posições visíveis.** Projete o corpo real da personagem (altura,
   meia-largura e projeção do billboard medidos das tiras de sprite) sobre a
   máscara: pés sobre a classe do ponto e corpo contra as silhuetas ao redor,
   em todas as posições alcançáveis (grade fina) e em todos os pontos de
   interesse (stands, rotas, saídas).
4. **Prova no runtime.** A varredura do modelo NÃO basta. Execute a captura
   com registro de posição frame a frame e confira cada posição contra a
   máscara (regra canônica 24). Divergência runtime × modelo é hipótese a
   decidir com a captura, nunca certeza afirmada sem ela.
5. **Critério de julgamento.** É chão somente a superfície que o desenho
   mostra como apoio: pedra, madeira, degrau — e estrutura construída que É
   chão (passarela elevada com corrimão, regra 23). Não é chão: vegetação,
   solo/terra de canteiro, grama de canteiro, água e fundo ilustrado. Área sem
   caminho pintado nem estrutura que justifique a passagem é **inalcançável**
   (regra 16). Personagens desenham sempre acima do cenário (regra 25) — isso
   resolve oclusão, não autoriza pisar fora do chão.

## Protocolo de dúvida (regra canônica 26)

- Diante de qualquer dúvida real — classe de uma região, fronteira, critério
  de tolerância, intenção de uma passagem — a auditoria **para naquele
  ponto**, formula a dúvida com recorte da arte, coordenadas e as leituras
  possíveis, e a entrega ao **Muse coordenador**, que a transmite a Sérgio e
  devolve a decisão de como prosseguir.
- A skill tem **autonomia para perguntar** a qualquer momento; não tem
  autonomia para decidir a dúvida sozinha.
- A decisão de Sérgio é registrada (regras canônicas e diário) e a auditoria
  continua a partir dela. "Não sei" declarado vale mais que chute executado.

## Entregável e portão

- Relatório versionado em `docs/ia/` com: máscara e método, mapa de invasão
  quantificado, lista de dúvidas (abertas e decididas, com a decisão e a
  data) e o resultado da prova no runtime.
- **Portão:** entrega com dúvida aberta, ou com invasão fora de tolerância
  expressamente aprovada por Sérgio, está **reprovada** — não se entrega
  build dessa fase até fechar (regra 24).
