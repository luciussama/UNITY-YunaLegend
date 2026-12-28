# Contrato central de legendas e diálogos

Decisão do usuário em 13/12/2026: todas as legendas, falas e narrações devem possuir um contrato e uma controladora centralizados.

## Autoridade única

- `YunaLegend.Dialogue.Core.DialoguePresentationContract`: contrato puro, sem Unity; define tamanhos lógicos, largura responsiva, margens, espaçamentos e posição comum.
- `YunaLegend.Presentation.DialoguePresentationController`: aplica o contrato a todos os quadros registrados, em desktop/mobile, após os controllers de fase. Respeita área segura, escala efetiva do canvas e dimensões CSS em WebGL, inclusive Retina. Empilha quadros simultâneos.
- `YunaLegend.Presentation.DialoguePanelView.Bind(panel, speaker, body, role)`: vínculo explícito entre o quadro da fase e a controladora. Não depende do nome dos GameObjects. O papel padrão é `Dialogue`; narração poética usa `DialoguePresentationRole.PoeticNarration`.

A fase fornece conteúdo, voz canônica e visibilidade do GameObject. Avanço, comandos e tempo de leitura seguem [CONTRATO-COMANDOS-DIALOGOS-CINEMATICAS.md](CONTRATO-COMANDOS-DIALOGOS-CINEMATICAS.md). Não deve escrever posição, dimensões, fonte, estilo ou cor dos textos/quadro após o vínculo. Ocultar um nome usa GameObject inativo ou texto vazio. A apresentação controla `Text.enabled` e não altera as ações dos botões. O conteúdo integral e as quebras narrativas são preservados.

## Apresentação

Fonte Lato compartilhada por `HudTheme.DefaultFont`; cartão de papel claro, texto escuro e nome em negrito. Desktop: corpo18px e nome16px lógicos. Mobile: corpo16px e nome14px lógicos. Piso absoluto14px; sem best-fit para encolher falas. Largura máxima640px desktop e440px mobile, com margem mínima12px de cada lado. Posição superior central, após margem de64px lógicos em todas as telas e orientações. Arredondamento de12px lógicos, independente do CanvasScaler. Padding14px e distância nome/corpo5px, somente quando houver nome.

Altura medida pelo texto renderizado, sem rodapé vazio. Nome e corpo compartilham eixo esquerdo; narração poética explicitamente declarada e sem cabeçalho mantém corpo centralizado. Quando há nome ou cabeçalho, ambos os textos compartilham o eixo esquerdo. Narrador implícito, sem rótulo e sem linha reservada. Único ícone discreto no canto via `HudTheme.EnsureCornerTapCue`, sem interceptar clique; a fase mantém a disponibilidade do avanço. Se o conteúdo exceder a altura segura disponível, o corpo completo permanece acessível por rolagem, sem reduzir fonte ou cortar texto permanentemente.

## Integração e verificação

Usar os componentes compartilhados, nunca outro apresentador local. Alterações futuras de aparência e posição devem ocorrer no contrato/controladora. `MobileDialoguePresenter` permanece como compatibilidade de UI antiga/dicas e ignora quadros registrados; não é a autoridade das legendas ativas. Títulos de capítulos, HUD de objetivos e textos de resultados não são quadros de diálogo.

As vozes continuam regidas por `DialogueVoice` e `DialogueVoicePolicy`. Preservar os contratos permanentes das seções11 e12 de `AGENTS.md`. Validar textos curtos/longos, narração sem nome, quadros simultâneos, escala, rolagem e avanço. Telemetria `dialogue_layout` só existe com QA opt-in e permite conferir os tamanhos reais na build WebGL localhost.

### Densidade nativa macOS (28/12/2026)

`LogicalPixelDensity` consulta a escala de backing da janela nativa macOS; os tamanhos canônicos são pontos lógicos, não pixels do framebuffer Retina. A controladora converte antes de compensar o CanvasScaler. Em Retina2x, corpo18/nome16 lógicos requerem36/32 pixels físicos. WebGL mantém a razão framebuffer/CSS; mobile mantém a normalização lógica compartilhada. Testes devem fornecer densidade física independente do tamanho lógico e do CanvasScaler.
