---
name: yuna-localhost-autoplay
description: Servir uma build Unity WebGL em localhost com porta e URL de Auto-Play QA; usar em toda verificacao de gameplay deste projeto e ao disponibilizar uma build local.
---

# Localhost com Auto-Play

Aplicar junto de [yuna-project](../yuna-project/SKILL.md). Para gerar ou atualizar a build, seguir [yuna-webgl](../yuna-webgl/SKILL.md). Resolver os caminhos a partir da raiz deste checkout.

## Disponibilizar a URL

Confirmar a pasta da build e sua correspondência com os fontes auditados. `WebGL/` é o destino de produção atual; `Build/WebPreview/` pode ser usado para uma exportação de avaliação. Não servir ponteiros Git LFS no lugar dos binários e não apresentar build antiga como validação de código novo.

Executar em uma sessão de terminal persistente:

```sh
node skills/yuna-localhost-autoplay/scripts/serve.cjs --build WebGL --port 8080 --scene City_Gameplay
```

O launcher reutiliza `tools/serve_web_preview.cjs`, escuta apenas em `127.0.0.1` e imprime a URL **depois** de o servidor confirmar a porta. A pasta, a porta e a cena são configuráveis. Sem `--scene`, a seleção inicial normal é preservada. Para validar o corte final da Arena, acrescentar `--arena-final`.

Exemplo de URL resultante:

```text
http://127.0.0.1:8080/?qa=1&qa_autoplay=1&qa_scene=City_Gameplay
```

Conferir HTTP 200 para o documento e carregamento dos arquivos Unity. Se a porta estiver ocupada, identificar o servidor existente e reutilizá-lo apenas se servir a build correta; caso contrário escolher outra porta e informar a URL efetiva. Não encerrar processos de outra sessão.

## Verificar gameplay

- Toda verificação de gameplay deve ocorrer na build WebGL em localhost, exclusivamente com o piloto QA Auto-Play opt-in. Testes EditMode/PlayMode e inspeção de código são complementares; não substituem essa execução.
- Abrir a URL com as ferramentas de navegador ou executor de testes disponíveis. A indisponibilidade de um conector não prova que todos os executores estejam indisponíveis: verificar alternativas locais autorizadas, sem pressupor caminhos pessoais de dependências.
- Confirmar nos logs `[QA_EVENT]` a ativação de QA, Auto-Play e a cena correta. Capturar console, erros, mudanças de estado e imagens atuais em `Evidence/<assunto>/`, identificando build, URL, viewport, orientação e resultado.
- Não conduzir a personagem manualmente, enviar direções aleatórias ou insistir em loops. Uma parada prevista pelas regras é esperada: verificar a transição e deixar o piloto prosseguir. Em bloqueio inesperado, preservar log/captura e diagnosticar; não mascarar o problema com teleporte ou alteração de estado.
- Se faltar piloto ou cenário determinístico para um caso negativo, registrar a lacuna; uma rota de sucesso não comprova que todas as rotas erradas estejam fechadas. Implementar cenários QA apenas no escopo autorizado e mantê-los opt-in.
- Definir prazo e condição de término antes da execução. Reavaliar qualquer processo com cinco minutos conforme AGENTS.md; encerrar testes concluídos ou sem progresso. Não declarar conclusão sem evento/estado final verificável.

## Entregar e encerrar

Informar a URL clicável, porta, pasta da build, estado real do servidor e evidências. Distinguir servidor disponível, fase carregada e percurso concluído. Ao disponibilizar uma URL ao usuário, manter o servidor ativo e informar como encerrá-lo; ao terminar um servidor temporário usado somente pelo agente, encerrá-lo. Registrar PID ou sessão e checkpoints no diário, sem criar arquivo paralelo de registro de agentes.

Não publicar na internet nem alterar o gameplay de produção para facilitar o teste. Se nenhum executor funcionar, informar o erro concreto e manter a validação pendente.
