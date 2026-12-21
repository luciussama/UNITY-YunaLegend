# Skills compartilháveis — Yuna Legend

Este é o catálogo de procedimentos e capacidades reutilizáveis para IAs que
trabalham neste projeto. As instruções ficam em `skills/`, junto de suas
referências, recursos e licenças. Papéis organizacionais e personas ficam
separados em [ROLES.md](ROLES.md) e `roles/`; um papel define responsabilidades,
enquanto uma skill descreve como executar uma atividade.

## Como consultar

1. Leia [AGENTS.md](AGENTS.md) quando estiver no checkout e aplique [yuna-request-routing](skills/yuna-request-routing/SKILL.md) a cada pedido. Para atuar no checkout, siga também [yuna-project](skills/yuna-project/SKILL.md).
2. Consulte o estado e o diário no checkout; escolha somente as skills necessárias
   ao pedido atual na tabela abaixo. Skills descrevem procedimentos, não aprovam
   tarefas, imagens ou mudanças por conta própria.
3. Consulte [ROLES.md](ROLES.md) quando a tarefa exigir atribuir responsabilidades
   ou critérios de revisão a um papel.
4. Se a IA não reconhecer o formato `SKILL.md`, abra-o como Markdown e siga as
   instruções. Os campos YAML identificam a skill; não exigem um programa especial.

| Skill incluída | Quando consultar | Requisitos de execução |
| --- | --- | --- |
| [yuna-request-routing](skills/yuna-request-routing/SKILL.md) | Resolver skills e papéis a cada pedido e avisar quando faltar uma entrada exigida | Acesso a SKILLS.md, ROLES.md e aos documentos apontados |
| [agent-coordination](skills/agent-coordination/SKILL.md) | Engenharia do registro de agentes, reservas idempotentes e concorrência por assunto | Python 3; banco central do diário; sem dependências externas |
| [yuna-project](skills/yuna-project/SKILL.md) | Entrada no projeto, C#/Unity, coordenação, diário, implementação e retomada | Checkout do projeto; Python 3 ou cliente SQLite; Unity quando a tarefa exigir |
| [imagegen](skills/imagegen/SKILL.md) | Criar/editar pinturas, personagens, poses, sprites e conceitos raster | Ferramenta de geração/edição de imagens disponível no ambiente; fallback de API somente conforme a própria skill |
| [yuna-visual-validation](skills/yuna-visual-validation/SKILL.md) | Rever animação, câmera, contato, apoios, cenas de prova e evidência em movimento | Unity e ferramentas de captura/análise adequadas; controle de UI quando necessário |
| [yuna-localhost-autoplay](skills/yuna-localhost-autoplay/SKILL.md) | Servir build local, disponibilizar porta/URL e executar toda verificacao de gameplay em WebGL Auto-Play | Node.js, build Unity WebGL e navegador/executor de testes |
| [yuna-webgl](skills/yuna-webgl/SKILL.md) | Exportar, servir, testar ou publicar a build Web da Unity | Unity com suporte WebGL; Node para o servidor local; acesso ao destino somente para publicação autorizada |
| [audiovisual-parity-audit](skills/audiovisual-parity-audit/SKILL.md) | Auditar paridade visual/sonora entre a referência autorizada e a implementação Unity | Unity, captura/observação visual e ferramentas de medição adequadas |
| [yuna-collision-boundary-audit](skills/yuna-collision-boundary-audit/SKILL.md) | Auditoria pos-entrega obrigatoria dos limites de fases desenhadas a mao: mascara por pixel do desenho base, colisao x silhueta, prova no runtime e protocolo de duvida | Desenho base da fase; Python 3; Unity e captura quando a prova exigir |

As três skills `yuna-*` são instruções próprias deste projeto. `imagegen` é uma
cópia integral da skill de autoria fornecida pelo ambiente, com licença e recursos
preservados. [SOURCES.json](skills/SOURCES.json) registra origem, data e hashes.

## Manter as skills disponíveis

Cadastre cada skill na tabela acima e vincule seu `SKILL.md`. Para nomes
alternativos aprovados, registre-os na descrição da entrada. A lista é a fonte
de verdade para o roteamento. A pasta da skill pode existir mesmo quando sua
entrada estiver fora do catálogo.

## Usar em outra IA

Forneça este arquivo como entrada, junto de [ROLES.md](ROLES.md), `skills/` e
`roles/`. Uma mensagem de encaminhamento suficiente é:

> Neste checkout de UNITY-YunaLegend, leia AGENTS.md, SKILLS.md, ROLES.md e a
> skill yuna-project. Aplique yuna-request-routing a cada pedido. Consulte o estado e o diário antes de atuar. Carregue
> somente as skills pertinentes e consulte os papéis aplicáveis à tarefa.

Os caminhos de projeto mencionados nas skills são relativos à raiz do checkout,
identificada por `AGENTS.md`, `Assets/`, `Packages/` e `ProjectSettings/`. Se as
skills forem instaladas em outro diretório, mantenha essa resolução pela raiz
do jogo, não pelo diretório global de skills da IA.

As instruções podem ser compartilhadas; ferramentas, contas e permissões precisam
existir no ambiente receptor. Copiar `SKILL.md` não instala Unity, um gerador de
imagens, controle de Windows ou um backend do Codex. Use as ferramentas equivalentes
do provedor e registre o que foi realmente possível validar. Quando houver skills
de controle de computador no ambiente, leia também suas instruções antes de usar UI.

## Compartilhar e atualizar

No checkout, gere um arquivo ZIP com as instruções e todos os recursos incluídos:

```powershell
python tools/package_project_skills.py
```

Saída padrão: `Build/Exports/yuna-legend-instructions.zip`. O ZIP contém os
catálogos `SKILLS.md` e `ROLES.md`, as pastas `skills/` e `roles/` e um manifesto
SHA256. A pasta `Build/` é saída local; o conteúdo fonte versionável permanece
nos catálogos, em `skills/` e `roles/` e no exportador.

O pacote é de instruções de autoria. Para executar tarefas do jogo, quem o recebe
precisa também do checkout com os documentos, ferramentas, evidências e diário
canônicos citados. O ZIP não leva banco do diário, assets do jogo, credenciais,
builds ou caches. Arquivos internos de exemplo da skill não são uma licença para
publicar ou consumir APIs fora da autorização recebida.

Ao atualizar uma skill própria, preserve o escopo e valide seus links/frontmatter.
Ao atualizar o snapshot `imagegen`, confira a licença e os recursos referenciados,
registre a nova origem/hashes em `skills/SOURCES.json` e gere novamente o ZIP.
Não grave progresso corrente nas skills: ele pertence ao estado e ao diário.
