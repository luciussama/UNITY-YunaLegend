# Repaginação visual do Brinquedão

**Direção criativa:** recuperar a leitura de um brinquedão ilustrado construído com peças de verdade. As capturas anteriores definem o piso de qualidade para silhueta, acabamento e uso da cor. A aprovação exige também corrigir os problemas estruturais e de composição apontados na revisão atual.

## O que deve ficar claro na câmera de jogo

1. **Detalhes e cor.** Turquesa, coral e amarelo quente nos equipamentos jogáveis. Distinguir lona fosca, borracha densa, vinil costurado, madeira e corda pelo acabamento, textura e forma. Colocar juntas e costuras onde as peças realmente se encontram. Manter desgaste discreto, na escala em que ele contribui para a leitura.
2. **Fundo.** Construir um parque interno reconhecível. Organizar torres, galerias, passarelas e escorregadores em conjuntos conectados. Fechar os volumes com arcos e teto, deixando espaço visual perto da linha de corrida. Redes e fios precisam terminar em apoios visíveis ou sair da composição.
3. **Pontes.** Dar leitura diferente às passarelas acolchoadas e às pontes de madeira. Nas pontes do castelo, mostrar tábuas individualizadas, cabo com flecha, amarrações e continuidade do piso na soleira. Nos trechos com piranhas, manter a leitura das tábuas e a visão de baixo da ponte.
4. **Castelo.** Dar forma ao conjunto com torreões, arco, pátio jogável e saída de ponte. Trabalhar espessura do acolchoamento, bordas, encaixes entre base e pilares e apoio visível. A arquitetura deve ser reconhecível no enquadramento lateral, sem cobrir Yuna com a fachada.
5. **Trampolins.** Distinguir três volumes: lona escura tensionada, proteção colorida dividida em gomos e armação rígida com pés. Deixar fixações perceptíveis pelo lado da câmera. A lona afunda no contato e recupera a forma no rebote, com a base estável e o apoio alinhado à Yuna.
6. **Trecho dos triângulos.** Enquadrar a boca do tubo, a cunha e a zona de pouso em uma sequência clara. A pista tem módulos acolchoados vivos, enquanto o salão tem arcos, iluminação suave e espaço atrás dos obstáculos. Cunhas baixas e foscas com marcas diagonais. O impacto continua parecendo um tropeço.

## Ordem e responsabilidade das entregas

| Etapa | Responsável e recorte | Ponto de aprovação |
|---|---|---|
| **0. Referência de comparação** | QA captura o estado atual na câmera real e separa as referências enviadas pelo usuário. Usar a [inspeção estática existente](../../Evidence/BrinquedaoTexturas/BASELINE.md) como inventário, atualizando o que mudou. | Capturas de partida, metadados de câmera e identificação de cada trecho. |
| **1. Piloto de material** | Arte e integração técnica tratam apenas o piso e a proteção de um trecho curto da descida inicial. Usar a ordem e as revisões individuais do [plano de texturas](PLANO-TEXTURAS-BRINQUEDAO.md). | Textura, costura e contorno perceptíveis na escala normal. Aprovação humana da amostra antes de produzir famílias dependentes. |
| **2. Piloto de construção** | Ambiente monta uma torre com saída para uma ponte de madeira com os materiais aprovados. Testar o arco, o encontro entre pisos e o apoio das cordas. | Castelo, porta e ponte reconhecíveis lado a lado com a referência. Yuna cruza a soleira sem ocultação indevida. |
| **3. Piloto de trampolim** | Ambiente e integração técnica tratam um trampolim de chão, com fixações, base e deformação sincronizada com o contato. | Lona, proteção e armação legíveis. Captura contínua do pouso, compressão e rebote. |
| **4. Piloto de composição** | Direção de arte e ambiente tratam a saída do tubo até o primeiro triângulo. Montar um salão com volumes e paleta definitivos para o trecho. | Identificação da saída, do obstáculo e do pouso na câmera de jogo, com distância de reação preservada. |
| **5. Expansão e revisão** | Reutilizar módulos aprovados para as demais torres, pontes e trampolins. Variar o fundo por trecho. QA revisa percurso inteiro, incluindo descidas, Nanda, piranhas, pontes que cedem e desfecho. | Nenhuma regressão de leitura, oclusão, contato, timing, checkpoints ou desempenho. Aprovação final em movimento. |

O Diretor Criativo decide composição e tom. A Direção de Arte aprova cada piloto visual e encaminha a revisão humana. O artista de ambiente é responsável pela leitura dos conjuntos e pela conexão entre peças. O artista técnico cuida de integração, UVs, luz local e custo de renderização. O Level Designer confere apoio, leitura do obstáculo e continuidade do percurso. QA documenta a comparação e valida o comportamento durante a travessia.

## Integração e evidência

- Pontos de integração atuais em `PlaygroundScenery`: `Deck` e `Bridge` para passarelas, `BuildCastle`, `BuildToyTower` e `BuildWoodBridge` para o castelo, `BuildFinalePad` e a lona gigante em `BuildEpilogue` para trampolins, `BuildTube` e `BuildTriangle` na reta, `Background` para composição do salão.
- Antes de trocar uma peça, marcar a superfície de apoio e o limite de visibilidade na câmera. Preservar trajetória, colisões, posição dos triângulos, tempos das pontes e checkpoints. Qualquer mudança mecânica necessária deve ter justificativa e verificação próprias.
- Para cada piloto, registrar lado a lado a referência enviada, o estado atual e a proposta em Unity, com o mesmo enquadramento de jogo entre as duas capturas do projeto. Incluir passagem em movimento, desktop e mobile relevante. Guardar os arquivos em `Evidence/`. Código compilado e testes verdes são evidência técnica. O aceite de arte depende da câmera real.
- As reservas abertas são #340 para o runtime da fase e #349 para o baseline de materiais. Usar essas atividades em seus respectivos escopos e coordenar recursos compartilhados antes de editar. A produção visual começa pela captura de referência, ainda pendente no ambiente de teste.
