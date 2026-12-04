# Plano de melhoria de materiais e texturas — Brinquedão

## Instrução para a IA executora

Este documento é um handoff de execução. A tarefa é melhorar a leitura e a
qualidade visual dos materiais do Brinquedão, não redesenhar a fase. Siga as
etapas e os gates de revisão abaixo; não avance para uma etapa visual dependente
sem a aprovação humana da entrega anterior.

O usuário definiu a abordagem **híbrida: albedo pintado à mão com propriedades
PBR específicas por material**. “Qualidade AAA” significa acabamento, detalhe e
leitura de material de alto nível dentro da assinatura ilustrada de Yuna Legend;
não significa converter a fase em fotorealismo.

## Problema relatado pela QA

As texturas atuais parecem simples e lavadas. Há áreas de cor sólida sem
variação de superfície, e não é possível distinguir visualmente plástico,
borracha e madeira, entre outros materiais.

## Diagnóstico técnico inicial

A inspeção encontrou estes fatores prováveis:

- [`PlaygroundScenery.cs`](../../Assets/Scripts/Runtime/Brinquedao/Runtime/PlaygroundScenery.cs)
  cria em runtime uma textura genérica de `256×256` para acabamentos de vinil e
  borracha. Variações de cor reutilizam essas mesmas texturas, portanto a
  variação visual vem principalmente de tintas planas e ruído.
- O método `PlaceTreat` substitui todos os slots de material de cada modelo
  importado pelo mesmo material recebido. Isso apaga diferenças entre
  superfícies e submateriais do objeto.
- Os materiais padrão dos modelos em
  [`Resources/BrinquedaoTinyTreats/Materials`](../../Assets/Art/Brinquedao/Resources/BrinquedaoTinyTreats/Materials)
  estão sem mapa BaseMap atribuído.
- Há texturas pintadas existentes no projeto que podem servir como referência
  de estilo, por exemplo
  [`T_Furniture_Wood_Painted.png`](../../Assets/Materials/T_Furniture_Wood_Painted.png).
  Não as aplique indiscriminadamente em superfícies incompatíveis.

Confirme o estado atual dos arquivos, da cena e dos materiais antes de editar:
o checkout pode ter sido alterado desde este diagnóstico.

## Direção visual obrigatória

- Manter a assinatura de livro de contos ilustrado à mão: albedo com pinceladas
  de aquarela/guache, grão delicado de papel/tela, variação tonal rica e
  sombras/acento pintados que reforcem a forma.
- Evitar cores chapadas, tons esbranquiçados/desaturados, contraste lavado,
  ruído procedural genérico como substituto de pintura, tiling evidente e
  excesso de desgaste que faça os brinquedos parecerem sujos ou realistas
  demais.
- Dar a cada material uma resposta visual própria na câmera de gameplay:
  diferença de cor, textura, roughness/smoothness e highlights deve continuar
  perceptível na distância normal de jogo.
- O desgaste deve ser localizado e coerente com uso infantil: bordas tocadas,
  pequenos riscos, abrasão em pontos de contato, emendas ou marcas de molde.
  Não usar uma camada uniforme de manchas sobre tudo.
- Não alterar a identidade visual aprovada, a paleta geral, a iluminação global
  ou o tratamento de outras fases para compensar mapas fracos.

### Guia de superfície

| Família | Leitura visual esperada |
| --- | --- |
| Plástico pintado / vinil | Cor viva, variação pintada e marcas de molde/emenda discretas; brilho controlado, sem aparência de metal ou plástico branco lavado. |
| Borracha | Mais fosca e visualmente densa que o plástico; grão fino, abrasão localizada e highlights baixos, sem brilho plástico. |
| Madeira pintada | Veios legíveis pintados à mão, tonalidade coerente com o brinquedo, desgaste de tinta nas bordas e verniz somente onde o objeto justificar. |
| Metal | Reservar metallic para peças realmente metálicas; mostrar pintura, ferragens e riscos pequenos sem transformar o objeto inteiro em metal. |
| Tecido/rede ou vidro | Incluir somente se o inventário confirmar essas superfícies; respeitar trama/fibra ou transparência, sem aplicar o albedo opaco das outras famílias. |

O inventário determina quais famílias existem de fato e quais mapas são
necessários. Não criar mapas ou materiais para superfícies que não aparecem na
fase.

## Escopo e limites

**Dentro do escopo**

- Materiais e texturas visíveis na fase Brinquedão.
- Criação de assets de material próprios do projeto e sua atribuição correta às
  superfícies dos objetos.
- Ajustes locais de albedo, normal e resposta PBR quando necessários e
  compatíveis com o shader URP existente.

**Fora do escopo**

- Alterar percurso, layout, geometria, colisores, física, controles, câmera,
  gameplay, progressão ou áudio.
- Alterar iluminação global, pós-processamento global, shaders compartilhados
  por outras fases ou materiais de outras fases.
- Reescrever ou sobrescrever fontes do pacote Tiny Treats. O pacote declara
  licença CC0; mantenha os originais e crie overrides/assets do projeto em
  caminhos próprios.
- Fazer uma conversão para PBR fotorealista ou usar normal/metallic maps só para
  cumprir uma lista técnica. Cada mapa deve melhorar a leitura real do material.

## Sequência de execução e gates de revisão

### 0. Coordenar antes de editar

1. Rodar `python3 tools/cold_start.py` e aplicar o roteamento vigente de
   `SKILLS.md` / `ROLES.md`.
2. Consultar novamente o registro de agentes e o estado do worktree.
3. O cold start de 04/12/2026 encontrou o job `#340`,
   `fase07-brinquedao-vertical-slice`, ativo e reservando
   `Assets/Scripts/Runtime/Brinquedao`, além da cena e outros arquivos. O arquivo
   [`PlaygroundScenery.cs`](../../Assets/Scripts/Runtime/Brinquedao/Runtime/PlaygroundScenery.cs)
   e `Assets/Art/Brinquedao/` também estavam não rastreados.
4. **Não editar, sobrescrever ou mesclar arquivos cobertos por essa reserva.**
   Verificar o estado atual; se a reserva continuar aberta, coordenar liberação
   ou handover explícito com o dono humano/da tarefa. Não assumir posse por
   tempo decorrido. Adquirir a reserva própria antes de qualquer edição.

### 1. Fazer baseline e mapa de materiais

- Abrir a cena/câmera real do Brinquedão e capturar baseline atual sem modificar
  fontes.
- Inventariar cada objeto visível, renderer, slot/material, UV, textura,
  shader, smoothness e import settings. Anotar o material físico esperado em
  cada superfície; não inferir que todos os submeshes de um objeto são do mesmo
  material.
- Separar a geometria gerada por `PlaygroundScenery` dos modelos importados
  carregados por `Resources`.
- Registrar limitações de UV, escala de textura, luz e distância de câmera que
  possam afetar a leitura.
- Guardar a captura e o inventário como evidência de baseline.

### 2. Produzir um único piloto de plástico pintado

- Escolher uma superfície proeminente e representativa, como uma seção da
  estrutura/escorregador, confirmada pelo inventário.
- Criar um albedo próprio do projeto com pintura manual e detalhe proporcional
  à escala UV e à câmera real.
- Configurar somente os canais de superfície que agregarem leitura (por
  exemplo, normal sutil e smoothness de plástico pintado). Usar metallic zero
  para plástico.
- Avaliar a escala, mipmaps, filtragem, compressão e sRGB/linear corretos para
  cada mapa; não decidir resolução antes de conferir UV e distância de jogo.
- Apresentar captura de Unity na mesma câmera e condições do baseline. Esperar
  revisão humana explícita antes de produzir ou integrar a próxima família.

### 3. Criar e revisar cada família separadamente

Depois da aprovação do piloto:

1. Criar o material de **madeira** e sua textura, apresentá-lo isoladamente e
   aguardar revisão humana.
2. Criar o material de **borracha** e sua textura, apresentá-lo isoladamente e
   aguardar revisão humana.
3. Para cada outra família identificada no inventário (por exemplo,
   tecido/rede ou metal), produzir uma entrega separada e aguardar sua própria
   revisão.

Não agrupar materiais distintos numa única aprovação agregada. Se a revisão
pedir alteração, iterar somente a entrega rejeitada e reapresentá-la.

### 4. Integrar somente materiais aprovados

- Salvar novos assets em uma pasta própria e versionada do projeto, por exemplo
  `Assets/Materials/Brinquedao/`; confirmar o caminho e a reserva antes de criar.
- Atribuir material por superfície/submesh, preservando slots que já representam
  materiais diferentes. Não substituir todos os slots de `Renderer` por um
  único material.
- Substituir a textura genérica compartilhada em runtime apenas na medida
  necessária para usar os materiais aprovados; não remover comportamento de
  gameplay nem mexer em geometria/colisores.
- Usar mecanismo de carregamento compatível com Runtime (não depender de
  `AssetDatabase` em runtime) e evitar criar texturas/materials transitórios
  desnecessários por frame ou por objeto.
- Não tocar no runtime reservado até o gate de coordenação da etapa 0 estar
  resolvido.

### 5. Validar e registrar evidências

- Reabrir a cena na câmera real do jogo e capturar as superfícies na escala de
  gameplay, em quadro estático e durante movimento.
- Comparar com o baseline sob a mesma câmera, exposição e iluminação. Confirmar
  leitura inequívoca de plástico, borracha e madeira, sem áreas lavadas, cores
  chapadas, UV esticado, seams, tiling óbvio ou excesso de ruído.
- Confirmar que os materiais corretos permanecem atribuídos aos submeshes e que
  a cena continua renderizando sem material ausente/rosa.
- Verificar custo de memória de textura e renderização para o alvo do projeto;
  registrar resolução, formato/import settings e qualquer custo relevante.
- Como esta tarefa não deve alterar gameplay/física, não ampliar para refatoração
  de mecânicas. Se houver alteração inevitável em código Runtime, executar os
  testes pertinentes e um smoke test da cena; reportar exatamente o que foi
  executado.
- Guardar capturas atuais e metadados/fontes em `Evidence/` conforme a skill
  `yuna-visual-validation`. Builds ou testes verdes não substituem a revisão
  visual humana.

## Critérios de aceite

- Madeira, plástico e borracha — e demais superfícies realmente presentes —
  são distinguíveis na câmera de gameplay, não apenas em zoom do Inspector.
- Os albedos têm variação pintada, marcas de uso localizadas e detalhe coerente
  com a assinatura ilustrada; não há cor sólida esbranquiçada/lavada.
- Roughness/smoothness e normal reforçam a identidade de cada material sem
  exagero especular, metálico ou relevo falso.
- UVs e escala de textura não apresentam distorção, repetição evidente ou
  perda de detalhe na distância normal de jogo.
- A composição, paleta e identidade geral da fase permanecem coerentes com
  Yuna Legend; nenhuma mudança de iluminação global ou fase não relacionada.
- Cada família visual teve revisão humana individual antes da integração
  dependente; QA recebeu evidência atual da cena Unity.
- O dono entrega arquivos alterados, caminho das evidências, validações
  executadas e limitações pendentes, sem declarar aprovações que não ocorreram.

## Papéis e skills a aplicar

- `Art Director Agent`: definir/guardar a direção visual e avaliar coerência.
- `Game Artist Agent`: autoria e refinamento de albedos pintados e detalhes de
  uso.
- `Environment Artist Agent`: leitura material dos brinquedos e superfícies do
  cenário.
- `Technical Artist Agent`: UVs, import settings, materiais e integração na
  Unity.
- `QA Agent`: revisão visual/técnica na câmera real e evidências.
- Skills: `yuna-project`, `imagegen` para mapas raster se a ferramenta integrada
  estiver disponível, e `yuna-visual-validation`.

## Relatório final esperado

Entregar uma tabela curta por família com asset/material, superfícies que usam,
revisão humana recebida, evidência, validações e limitações. Marcar como
pendente qualquer família ou aprovação ainda não concluída.