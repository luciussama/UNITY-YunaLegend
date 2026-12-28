# Theatre — Ato I v3

Implementação Unity nativa em `feat-teatro`, na cópia `UNITY-YunaLegend-teatro`.
A grade compartilhada `BeatGrid`/`BeatClock` permanece intacta: 117,42 BPM,
período 0,5108 s. A janela própria do Ato I v3 é ±150 ms no **pouso**;
as janelas genéricas anteriores da grade não governam esta mecânica.

`TheatreActOneMachine` avalia plataforma/tempo e chão (sempre falha).
O fluxo é `Entering → MusicStarts → Traversal → ActComplete`, com o ramo
`Traversal → Disturbance (1,4 s) → Traversal`. O adaptador interrompe a faixa
existente e a reinicia no compasso de `ato1-musica`, sem tela de derrota.
Facho móvel, timeout e recompensa lowpass da v2 não são acionados pelo Ato I.
Os helpers históricos continuam disponíveis para compatibilidade.

`TheatreRhythmRoute` fornece os apoios da rota, separados por um voo de uma
batida à velocidade normal. O builder reutiliza mesas e livros pintados, com
as superfícies próprias de cada objeto. A física 2D já existente no Teatro é
preservada; o salto recebe compensação da integração discreta da gravidade.
`TheatreActOneQaPilot` produz somente comandos normais, em modo opt-in.

A iluminação usa uma máscara analítica, sem novas texturas: breu azulado,
pools fixos, pulso por fase da batida, anel da próxima plataforma e halo azul
seguindo a fada. `FairyVisual` é o gancho para a arte final do Muse.
`FacepalmPose` é o gancho em cada ator/reação para a pose final; por enquanto,
os sprites atuais inclinam e balançam por transform. A plateia usa o flat
coletivo existente, sem inventar ilustrações novas.

Os slots `plof` e `vaia` usam efeitos **provisórios**, gerados pelo plugin Sound
em 24/12/2026 para esta implementação. Não são a arte/áudio final do Muse.
WAVs: `Assets/Art/Theatre/Resources/TheatreAudio/*-placeholder.wav`.
Estados de geração foram conservados localmente em `Evidence/teatro-ato1-v3/`.
Substituir os clipes nos mesmos slots; não alterar a lógica de falha.

Builder: `YunaLegend.EditorScripts.TheatreSceneBuilder.Build`.
APK: `TheatrePreviewBuild.Android` (usa `AndroidCiBuild`, todas as cenas
habilitadas). Preview QA local: `TheatrePreviewBuild.Web` e
`http://127.0.0.1:8080/?qa=1&qa_autoplay=1&qa_scene=Theatre_Gameplay`.
Para os cenários negativos, acrescentar `&qa_theatre=offbeat` ou
`&qa_theatre=floor`; cada um provoca uma falha e depois retoma o piloto normal.
Para emular o enquadramento mobile no navegador desktop, acrescentar
`&qa_theatre_mobile=1` (só tem efeito com QA Auto-Play). A câmera usa
`PicnicMobileCameraFraming`, com âncora vertical no apoio e suavização
exponencial. Sem mobile ou override QA explícito, a câmera desktop é preservada.
A seleção normal WebGL continua iniciando pela primeira fase.

## Ato I v4.1

A travessia entra e retorna do checkpoint em espera segura. O primeiro aperto
OnBeat inicia o auto-walk e ancora a proxima batida obrigatoria; apertos OffBeat
e omissao antes disso nao causam falha. O piloto aguarda duas batidas antes
de iniciar, inclusive no retry; seus erros intencionais ocorrem apos o inicio.

`TheatreMobileCameraFraming` define o enquadramento fechado (limite6,5un adiante)
para desktop e mobile. A aproximacao termina exatamente nesse enquadramento.
O ponto de espera fica no ponto de lancamento do primeiro salto, sobre o mesmo
palanque inicial, preservando a rota e o voo de uma batida sem o antigo trecho
de caminhada anterior ao primeiro pulo. Grade e janela continuam intactas.

Na queda, apenas as colisoes com os suportes suspensos sao ignoradas;
o chao continua ativo. As colisoes da rota sao restauradas na interrupcao
e antes do respawn, evitando que uma falha fique presa entre os apoios.

## Emenda v4.1 — 24/12/2026
Travessia sem auto-walk: o direcional é decorativo. Yuna repousa com pulso em cada apoio; somente um aperto OnBeat inicia o salto até o próximo centro. Silêncio não causa falha, mesmo após iniciar. OffBeat provoca queda/interrupção e checkpoint parado. QA `omission` agora prova espera longa (24 batidas) sem falhas e depois completa; `offbeat` mantém queda e recuperação. Grade e janela de 150 ms preservadas.


## Ato I v4.14 — descida única

A rota contém somente os apoios0–71, com a geometria da v4.13 congelada.
O próximo toque rítmico lança até a âncora da cortina (sentinela72, sem apoio).
Não existem plataformas72–89, apoio90, corda de deslize ou mecânica de rope slide.
A cortina de veludo e a poseB existentes formam um único percurso até `ato1-fim`.

`TheatreCurtainSlide` parametriza a curva por comprimento de arco. A distância
normalizada é `(t + 1.5t²)/2.5`, em10,5s: velocidade inicial positiva,
aceleração constante e velocidade final4× maior. `SpeedAt` expõe o perfil puro.
A inclinação segue a tangente, limitada a±30°. A câmera acompanha sem corte.

O estado `Sliding` ignora comandos e chão, preserva a música e termina uma vez.
Os checkpoints de apoio são18/36/54; `ato1-descida` retoma a cortina pelo topo.
As luzes decorativas74/82 conservam suas âncoras da v4.13, sem virar destinos.
A grade medida de228 batidas, janela±200ms, varas45–59 e tambores60/63/66/69
permanecem preservados. QA local: `happy`, `offbeat` e `offbeat_far`.
