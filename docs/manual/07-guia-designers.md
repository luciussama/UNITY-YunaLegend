# 07 — Guia para designers

## A direção em uma página

- **Essência (regra 34):** TDAH e impactos sensoriais. Yuna está
  **atrasada para a peça** e se distrai com beleza, cheiro e barulho.
  Toda decisão visual/mecânica serve ao cabo de guerra entre a
  curiosidade dela e o pastoreio da fada Nanda.
- **Tom:** conto de fadas europeu noturno nas fases 3D atuais — pedra,
  madeira, luz quente de lampião contra azul de lua; a FlowerHouse é o
  jardim sensorial diurno/crepuscular das flores.
- **Quem aprova é o Sérgio**, olhando: desenho sobre imagem, print de
  julgamento e playtest são as superfícies de decisão. Nada de arte nova
  entra sem passar por ele (regra 5) — na exceção delegada da regra 5,
  assets gratuitos (CC0) podem ser aplicados antes, e a aprovação dele
  recai sobre o resultado, no playtest.

## Regras de fase estão congeladas (regra 35)

Fase aprovada não se redesenha por iniciativa própria — nem regra, nem
desenho. Se algo aprovado regrediu, é defeito: restaura-se o aprovado.
Revisitar qualquer coisa exige pedido explícito dele. As regras vigentes
de cada fase estão em `docs/ia/REGRAS-CANONICAS.md` (seções D–F para a
FlowerHouse; decisões da Cidade registradas no diário e neste manual).

## O fluxo de arte (§13 do AGENTS.md)

1. **Briefing:** qual material/superfície, aparência pretendida, canais
   necessários (albedo, normal…).
2. **Referências:** Sérgio pesquisa e fornece as imagens — ou delega a
   pesquisa explicitamente (aconteceu em 2026-12-22, férias: a pesquisa
   foi delegada, **o julgamento continuou dele**: ele aprovou as
   candidatas e trocou uma antes da aplicação).
3. **Gerar/montar → mostrar → aprovar → integrar.** Nessa ordem — salvo a
   exceção delegada da regra 5 (assets gratuitos aplicados por delegação
   expressa, aprovados no resultado/playtest).
4. **Assets são por fase** (regra 1): referência, textura e pipeline de
   uma fase não migram para outra.

## Especificação de texturas (o que funciona aqui)

- PNG **2048×2048**, **seamless** nas 4 bordas, **albedo sem luz/sombra
  assada**, **normal map em OpenGL (Y+)**.
- Licença livre com registro em `THIRD_PARTY_LICENSES.md`. Fontes já
  usadas e aprovadas: **Poly Haven (CC0)** e **Wikimedia Commons (CC0)**.
- Aplicação preserva `.meta`/GUID (troca o arquivo, não o asset) e
  confere os overrides Android/WebGL.
- Estado atual da Cidade: paralelepípedo irregular na rua, petit-pavé
  quadrado nas calçadas, lajes quentes na praça, folhagem fotográfica
  nos arbustos — tudo CC0, aplicado em 2026-12-22.

## Modelos 3D: o que dá e o que não dá

- Os personagens são **fotogrametria** (ex.: Yuna tem albedo de
  1024×1024 para o corpo inteiro) — detalhe que não foi capturado não
  pode ser "descomprimido". Melhoria de rosto, quando aprovada, é por
  **decal ilustrado** preso ao osso da cabeça (proposta de pé).
- O rosto da Yuna é **esculpido virado ~26,6°** no asset original
  (medido nas normais da malha); o código compensa no osso da cabeça
  (`ModelFaceYawCompensationDegrees`) e um teste mede o asset importado
  para a constante nunca descasar. **Não "corrija" o modelo sem falar
  com o time** — a compensação e o teste andam juntos.
- Cenário da Cidade é **procedural por código** (views construtoras):
  forma nova nasce de matemática pura no Core + captura de julgamento
  (ex.: arbustos em cachos com ruído determinístico e miolo escuro —
  nada de esferas perfeitas, que leem como desenho animado).

## Sistemas estéticos vigentes (Cidade Noturna)

- **Céu:** domo que segue a câmera com textura pintada em código —
  gradiente, ~750 estrelas determinísticas e lua a partir da luz
  direcional (`CitySkyView`).
- **Pós:** Volume global em runtime — ACES, Bloom contido, vinheta,
  `LiftGammaGain` azulado nas sombras (a técnica de "levantar os
  escuros sem matar as poças de luz"; exposição ≤ +0,25 EV).
- **Luz:** lua é a única direcional com sombra; lampiões têm spots de
  sombra sob **orçamento dinâmico** (só os 6 mais próximos da Yuna
  projetam, reavaliado 4×/s) — qualidade sem custo fixo. A luz da fada é
  difusa tipo "LED com difusor" (alcance 14 m, sem cone).
- **Névoa:** cor casada com o horizonte do céu e início além do primeiro
  plano (perspectiva aérea) — névoa clara sozinha **não** ilumina
  bolsões próximos; quem faz isso é o lift de sombras no grading.

## Como julgar uma entrega

1. **Print primeiro** quando o pedido é visual — o Sérgio decide no
   print antes do APK existir.
2. **Playtest é o veredito** (regra 30): o APK é a prova; auditoria de
   pixels só quando ele pede.
3. Feedback dele vira **regra numerada** quando é princípio (ex.:
   regras 33–36 nasceram de playtests) — registre no mesmo trabalho.
