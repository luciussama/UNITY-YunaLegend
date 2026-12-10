---
name: yuna-request-routing
description: Interpretar todo pedido ou correção de rumo no projeto Yuna Legend, resolver skills e papéis nos catálogos oficiais, aplicar os selecionados e avisar sobre lacunas ou ambiguidades.
---

# Rotear pedidos no Yuna Legend

## Consultar a fonte oficial a cada mensagem

1. Identifique o objetivo, as entregas, as restrições e eventuais mudanças em relação ao pedido em andamento. Diferencie invocações do usuário de nomes citados em anexos, exemplos, prompts a editar ou texto a analisar.
2. Consulte o [catálogo de skills](../../SKILLS.md) e o [catálogo de papéis](../../ROLES.md). Siga os links do catálogo de papéis até os títulos e responsabilidades dos papéis individuais. Só uma entrada cadastrada ou um papel definido num documento de papéis vinculado pelo catálogo pode ser selecionado. Se um catálogo estiver inacessível, declare que o roteamento daquela categoria não pôde ser verificado.
3. Resolva as duas categorias independentemente. Skill define como executar. Papel define responsabilidades e critérios de avaliação. Confirme que os documentos selecionados existem e leia as instruções e os trechos pertinentes antes de agir. Se uma continuação tiver o mesmo escopo, reaproveite as instruções já lidas se a fonte não mudou. Aplique as restrições do projeto e os pedidos do usuário.

## Resolver o que o usuário escreveu

- Priorize nomes oficiais e aliases registrados. Aceite traduções inequívocas, flexões, diferenças de acentuação, caixa, hífen e erros de digitação reconhecíveis. Confirme pelo escopo do papel ou da skill. Um alias tem a categoria da entrada à qual foi atribuído.
- Quando a categoria estiver explícita, como “use a skill X”, procure dentro dela. Se só houver um papel com sentido semelhante, informe a distinção e proponha esse papel pelo nome. Aplique a proposta quando for compatível com o pedido e a invocação ausente não for uma condição obrigatória.
- **Se o usuário não nomear um papel ou uma skill, infira a categoria omitida.** Use o objetivo, o tipo de entrega e as ações pedidas para comparar os escopos das entradas oficiais. Aplique as correspondências claras sem pedir confirmação. Combine entradas complementares quando o pedido envolver disciplinas distintas. Uma consulta simples pode dispensar um papel especializado ou uma skill adicional.
- **Se a escolha continuar ambígua, peça ao usuário para decidir.** Apresente os nomes oficiais das opções plausíveis e explique em uma frase o que muda na entrega com cada uma. Se faltar contexto para identificar as opções, peça a informação que resolve a dúvida. Aguarde a decisão antes de executar a parte que depende dela e prossiga com as partes independentes.
- Para pedidos com várias disciplinas, explicite o que cada papel deve entregar. Um papel, por si, não é autorização para criar subagentes.

## Avisar quando faltar uma entrada

Se o usuário invocar uma entrada sem correspondência segura, ou se uma parte essencial exigir especialização ausente, diga qual skill ou papel falta, para qual entrega ele seria necessário e qual entrada existente pode cobrir parte do trabalho. Avise antes da etapa afetada. Continue com as partes autorizadas e cobertas pelo catálogo. Pause a parte dependente quando o usuário tiver tornado a entrada obrigatória ou quando não for possível executar corretamente sem ela.

Use os nomes oficiais ao comunicar uma seleção quando isso ajudar o usuário a conferi-la. Alterações de catálogo, novos aliases, instalação de skills ou criação de papéis dependem de pedido do usuário. A existência de uma ferramenta no ambiente não equivale a cadastrá-la como skill do projeto.

## Exemplos de roteamento

| Pedido | Resolução |
| --- | --- |
| “Como diretor artístico e level design, planeje a continuação do Brinquedão.” | Art Director Agent e Level Designer Agent. Aplique yuna-project ao escopo de planejamento. |
| “Valide a cena no navegador usando WebGL.” | QA Agent, yuna-localhost-autoplay, yuna-webgl e, se houver inspeção de câmera ou animação, yuna-visual-validation. |
| “Use a skill sr developer para criar o save.” | Avise que a skill “sr developer” não está cadastrada. Sugira yuna-project como skill e Engine Programmer Agent como papel. Observe se a skill nomeada é uma condição obrigatória. |
| “Melhore este prompt: ‘Aja como Diretor de Cinemática’.” | Edite o texto conforme o pedido. O papel citado pertence ao prompt que está sendo editado. |
| “Melhore o Brinquedão.” | Pergunte se a prioridade é a aparência, com Art Director Agent, ou o percurso e a dificuldade, com Level Designer Agent. Aguarde a escolha para editar a fase. |
