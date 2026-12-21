# Dúvidas da auditoria FlowerHouse (Guardrail regra 24)

Áreas onde a leitura da arte **não** fecha sozinha. Nada aqui foi
decidido em silêncio: cada item diz o que foi medido, o que continua
ambíguo e qual é a pergunta para o Sérgio. As regiões formais estão em
`duvidas_regioes.json` (285 componentes ≥ 0,05 m² na casa e 122 no
jardim, a maioria banda de fronteira); os mapas visuais estão em
`mask_casa_duvidas.png` e `mask_jardim_duvidas.png` (laranja).

## D1 — Os slots ao lado dos bancos não são pedra contínua na arte
Os slots (X ±[10.4, 12.6], Z 57.3–68.6) foram medidos nas rodadas
anteriores como "pedra pintada de ~1,1 m". A leitura por pixel desta
auditoria encontra pedra **em sombra e descontínua**, misturada com
solo e sebe: os pontos de rota do piloto (±11.6, 58.8) caem em pixels
lidos como vegetação/solo, e ao norte de Z ≈ 67.4 os dois slots são
**sebe pintada** — os pontos de rota (±11.8, 68.0) e (±11.8, 71.6)
estão dentro de folhagem/fundo ilustrado (recortes
`chk_slot_norte_w.png`, `chk_slot_norte_e.png`).
**Pergunta:** o slot deveria ser uma faixa de pedra contínua? Se sim,
a arte atual não a pinta — é caso de repintar a faixa, de aceitar a
rota como está (ela para em Z 67.5, ver #3386) ou de mover o elo
slot→portão para outra solução (regra 23)?

## D2 — Bordas de pedra dos canteiros: chão ou parte do canteiro?
Os canteiros têm uma borda/apron de pedra pintada. Ela lê como pedra
(chão) por pixel, mas não forma rede contínua com os caminhos, então
a máscara **não** a classificou como chão (ficou como dúvida, não
como piso). Nas rodadas anteriores, stands foram colocados sobre
"avental de pedra".
**Pergunta:** a Yuna pode pisar na borda de pedra dos canteiros, ou a
borda pertence ao canteiro (proibida)?

## D3 — Madeira de móvel × assoalho são a mesma cor
A base de madeira da ilha central (e o madeira de bancos/mesas) tem a
mesma família de cor do assoalho. Por pixel, é impossível separar
"assoalho" de "base de móvel de madeira" sem leitura de região. A
base da ilha se estende **0,5–1,15 m além** do AABB de folhagem na
face sul (recorte `chk_ilha_sul.png`): na aproximação máxima, o disco
dela (0,44 m) sobrepõe 0,243 m² da silhueta da ilha.
**Pergunta:** vale a regra "madeira de móvel é OBJETO em qualquer
lugar" (aí a máscara precisa de separação por região desenhada, não
por pixel) ou a base da ilha é tratada como exceção visual aceitável?

## D4 — Onde termina o caminho do portão e começa a ilustração?
A faixa do fundo da treliça foi bloqueada como cenário em
|X| ≥ 2.15, Z ≥ 68.6 (medida das rodadas anteriores). A borda real é
orgânica: ±0,3 m ao redor dessa fronteira é dúvida declarada no mapa.
**Pergunta:** a fronteira adotada (vão central de 4,3 m) está certa
para o seu olho, ou o vão pintado é mais estreito/largo?

## D5 — O anel de pedra da fonte é chão?
O anel da bacia (r = 4.31 ± 0,3 m) mistura pedra da borda, água e
sombra. A máscara marca o anel inteiro como dúvida.
**Pergunta:** ela pode pisar na borda de pedra da fonte, ou a fonte
inteira (incl. borda) é objeto intocável? (Hoje o AABB da fonte cobre
o círculo até r ≈ 4.31, ou seja, na prática ela não pisa no anel.)

## D6 — Tufos de grama e pétalas pintados SOBRE as pedras do caminho
Há tufos de grama, pétalas e folhas pintados sobre as pedras dos
caminhos. Por pixel são "vegetação"; visualmente são decoração do
piso. Eles inflam a faixa "> 0" da auditoria do disco (84,5% dos
centros têm *algum* pixel não-chão no disco), mas **não** explicam as
violações grandes: 21,4% dos centros têm > 0,05 m² de disco sobre
não-chão e 8,4% têm > 0,15 m².
**Pergunta:** confirma a tolerância proposta — ignorar ruído de
decoração até ~0,03 m² e tratar > 0,05 m² como invasão de verdade?

## D7 — Quanto o corpo dela pode cobrir os objetos "atrás" dela?
O corpo do sprite projeta 2,02–2,17 m para o norte dos pés e
±0,61–0,77 m para os lados (medido do alfa das tiras). Como os
painéis são planos e ela desenha sempre por cima deles, o corpo
cobre pintura de objetos/canteiros ao norte em 91,6% das posições
alcançáveis (algum nível); > 0,5 m² de cobertura em 16,1% das
posições; nos stands de admirar, o pior caso cobre 1,96 m²
(poi_garden_arc_south_w). Parte disso é a linguagem 2,5D normal
(ela na frente do que está atrás); parte é o "se esconde no meio das
flores" do playtest.
**Pergunta:** qual é a regra aceitável? (a) só os pés importam;
(b) o corpo não pode cobrir flores/objetos quando ela está parada
admirando; (c) o corpo não pode cobrir em nenhum caso — o que
exigiria margens de ~2,2 m ao norte de tudo e inviabiliza vários
corredores/stands atuais.

## D8 — Vidros azul-esverdeados das janelas da casa
122.694 px na área visível do painel da casa são vidro de janela
(azul-esverdeado), lidos entre os candidatos a água/vegetação/objeto.
São cenário de parede (não-chão em qualquer leitura) — só afeta a
pureza semântica da máscara, não a segurança. Registrado para
transparência; nenhuma decisão é necessária a menos que a máscara
precise ser semanticamente pura.

## D9 — A porta pintada no painel da casa não é visível no jogo
O painel da casa cobre Z −3,0–39,4, mas o painel do jardim
(sortingOrder −199 > −200) cobre a arte da casa em Z 28–39,4. A
porta pintada da casa (Z 27,98–33,66) e tudo o que a máscara da casa
diz nessa faixa **não é o que o jogador vê**; a máscara do mundo usa
o jardim nessa faixa. Os obstáculos `back_bench_*` (Z até 28,5)
avançam 0,5 m sobre a arte do jardim. Registrado; só importa se os
painéis mudarem.

## D10 — Postes de madeira sobre a pedra leem como "chão de madeira"
Os postes das lanternas e os tocos das velas são madeira pintada
sobre pedra: dentro dos AABBs deles, a máscara lê madeira = chão.
Isso não cria invasão (o AABB manda), mas significa que a máscara,
sozinha, não prova a posição dos postes — a prova deles continua
sendo o AABB medido. Os bojos de plantas ao redor das velas
(`garden_candle_bulge_*`) já foram a correção disso no layout; na
aproximação legal mais próxima do bojo oeste, o disco dela ainda
sobrepõe 0,405 m² de não-chão pintado em (−1.46, 61.11) — as plantas
do bojo derramam para oeste além do AABB, sobre o caminho do portão.

## D11 — A sombra-cartoon dos obstáculos não está na máscara
O runtime desenha, para cada AABB, uma sombra falsa de
2,04×/2,02× o tamanho do AABB, deslocada (+0,22, −0,28) m, a
sortingOrder −120. Ela se estende ~0,3 m para sudeste de cada
obstáculo, sobre o chão. É só visual, mas faz parte do que o olho lê
como "objeto".
**Pergunta:** a sombra conta como parte do objeto para o critério
"não invadir", ou é ignorável?
