# Plano: Roteiro da Cinemática de Abertura do Brinquedão

## Objetivo
Criar um documento de roteiro técnico e artístico em Markdown (`.md`) para refazer a cena de abertura da fase **O Brinquedão** (`Brinquedao_Gameplay` em `UNITY-YunaLegend`), resgatando o arco emocional e os 7 beats do projeto legado (`repos/legendGirl`), porém **100% adaptado à estética, aos contratos de diálogo e ao pipeline 2,5D ilustrado** consolidados em todas as cenas do projeto atual.

---

## Diagnóstico do Legado vs. Projeto Atual

### O que existia no legado (`repos/legendGirl`)
- **Fonte:** `src/js/brinquedao/brinquedaoStory.js` (`BRINQUEDAO_INTRO`), `src/js/brinquedao/brinquedaoCinematic.js` (`renderBrinquedaoCinematic`) e `assets/art/brinquedao/prompts-brinquedao-v1.json`.
- **Estrutura:** 7 beats (35s totais) divididos em dois cenários:
  - **Beats 1 a 5 (0s–26s):** Piquenique ensolarado (`picnic-without-yuna-v1.png`), Yuna passando da postura encolhida/assustada (`pose 0`) para de pé, ouvindo com esperança (`pose 1`); Nanda voando da esquerda (`x=700`) para a direita (`x=1060`) no Beat 4 ao fazer o convite.
  - **Beats 6 e 7 (26s–35s):** Revelação ensolarada do Brinquedão (`garden-brinquedao-v1.png`), Yuna empolgada com mãos juntas e sorriso aberto (`pose 2`), Nanda à direita apontando o início da brincadeira.
- **Lacunas estéticas do legado frente ao projeto atual:**
  - Nanda ainda tinha aparência/brilho dourado-âmbar no legado; no projeto atual ela é **obrigatoriamente azul** (`AGENTS.md` §3).
  - O legado exibia rótulo `"Narrador"` e prompts textuais de avanço; no projeto atual o narrador é **implícito** (`AGENTS.md` §12) e prompts textuais são **proibidos** (`AGENTS.md` §11).
  - Em `UNITY-YunaLegend`, a fase `Brinquedao_Gameplay` (`PlaygroundStage.cs`) hoje inicia direto na corrida, sem a abertura narrativa.

### Ponto de Atenção Crítico — Continuidade com o Final do Pesadelo
Ao inspecionar `DreamWorldNightmareWakeTimeline.cs` (fim da fase `DreamWorld_Gameplay`), os **Beats 3, 4 e 5** do despertar já reproduzem exatamente os **Beats 1, 2 e 3** da abertura legada do Brinquedão:
- *"O grito tinha passado. / O medo, ainda não."*
- *"Eu não gostei daquele sonho…"*
- *"Já passou, Yuna. Estou aqui com você."*

> [!IMPORTANT]
> **Decisão de continuidade para alinhar antes/durante a escrita do roteiro:**
> O roteiro prevê os **7 beats canônicos completos** (para quando `Brinquedao_Gameplay` é aberto isoladamente pelo seletor de fases ou reinício), mas incluirá uma **diretriz explícita de emenda contínua** com `DreamWorld_Gameplay`: quando o jogador vier diretamente do final do Pesadelo, a abertura pode iniciar a partir do **Beat 4** (*"Vamos ao Brinquedão?..."*) sobre o mesmo quadro `PicnicWakeRelief` — ou, alternativamente, manter os 7 beats completos no Brinquedão e encerrar o `DreamWorld` no Beat 2 (*"Era a toalha. Era o sol..."*).

---

## Estrutura Proposta para o Roteiro em Markdown

O roteiro será criado em:
- **`/Users/sergio/repos/UNITY-YunaLegend/docs/roteiro-unity/08A-ABERTURA-CINEMATICA-O-BRINQUEDAO.md`**

Seguindo o padrão de `roles/cinematic-director.md`, `docs/roteiro-unity/08-CAPITULO-2-PARTE-4-O-BRINQUEDAO-FINAL.md` e os contratos vigentes (`AGENTS.md` §§3, 10, 11, 12 + `PADRAO-UNIFICADO-FASES-25D.md` + `PLANO-TEXTURAS-BRINQUEDAO.md`), o documento conterá:

1. **Cabeçalho e Parecer de Direção Cinemática**
   - Papel dramático da abertura (ponte emocional do terror do pesadelo para a catarse lúdica do Brinquedão).
   - Avaliação de valor agregado, coerência estética/tonal com as Fases 1–6 e nota de continuidade com `DreamWorldNightmareWakeTimeline`.
2. **Direção de Arte, Iluminação e Paleta (Padrão Atual)**
   - Assinatura de livro ilustrado 2,5D (aquarela/guache, grão de papel, luz solar quente de fim de tarde, zero fotorealismo ou vetor chapado).
   - Identidade canônica de **Yuna** (três poses de atuação + transição para `PicnicYunaRigView` 2D esqueletal) e **Nanda Azul** (vestido, asas translúcidas e partículas em azul luminoso suave — sem brilho âmbar/dourado).
   - Harmonia visual entre a cena ilustrada de revelação do Brinquedão e a estética híbrida (albedo pintado à mão + leitura de plástico, borracha e madeira) da fase jogável.
3. **Roteiro Técnico / Shot List (7 Beats — 35s)**
   - Tabela resumo e detalhamento plano a plano (Beats 1 a 7):
     - Enquadramento e movimento de câmera (Ken Burns sutil, corte/dissolve do Piquenique para o Brinquedão, zoom suave de respiro sem quebras).
     - Atuação e coreografia de Yuna e Nanda Azul (incluindo o voo de convite no Beat 4 e batimento independente das asas).
     - Fala exata preservada, tipada com `DialogueVoice` (`Narrator`, `Yuna`, `Nanda`) e regra de **Narrador Implícito** nos Beats 1 e 7.
     - Duração total, tempo mínimo de leitura (`Minimum`) para avanço manual e marcações de áudio/SFX/música.
4. **Contrato de Interface, Diálogos e Responsividade (Desktop + Mobile)**
   - Cartão papel-creme (`HudTheme.Paper`), tinta ameixa (`HudTheme.Ink`), fonte `Lato` (`YunaUiSans`), piso absoluto `>= 14px` lógicos.
   - Zero instruções textuais de avanço; apenas o ícone discreto `HudTheme.EnsureCornerTapCue` (`raycastTarget = false`).
   - Enquadramento responsivo em `16:9` desktop (`1280×720`, `1920×1080`) e mobile retrato (`390×844`) e paisagem (`844×390`) respeitando `Screen.safeArea`, sem sobrepor os rostos de Yuna ou Nanda.
5. **Direção de Áudio e Transição Cinemática → Gameplay**
   - Ambiência inicial de jardim ensolarado (brisa e pássaros suaves), cintilação mágica azul no convite (Beat 4) e entrada gradual da trilha `brinquedao-blues-shuffle-metal-80s` (ou tema da fase) conduzindo sem corte brusco até o primeiro frame jogável em `PlaygroundStage`.
6. **Inventário de Assets (Reúso vs. Novos) e Referência Arquitetural**
   - O que já existe e pode ser reutilizado (`PicnicWakeRelief`, `picnic-without-yuna-v1`, `nanda-blue-atlas` / `NandaBlue`, `PicnicYunaRigView`, `HudTheme`, `MobileDialoguePresenter`, `DialogueVoice`).
   - Quais ilustrações novas precisarão ser geradas/pintadas no estilo atual (ex.: poses de atuação da Yuna no piquenique/convite se não forem feitas com o rig 2D, e o plano de revelação ensolarada do Brinquedão alinhado aos materiais da fase atual).
   - Diretriz arquitetural enxuta (sem código): timeline pura em `YunaLegend.Brinquedao.Core` + view adaptadora em `YunaLegend.Brinquedao.Runtime` + suporte a `?qa=1&qa_autoplay=1` e critérios de validação visual em `Evidence/`.

---

## Verificação Planejada
- Revisar o arquivo final `08A-ABERTURA-CINEMATICA-O-BRINQUEDAO.md` contra:
  1. Fidelidade aos 7 diálogos e momentos do legado (`brinquedaoStory.js` e `brinquedaoCinematic.js`).
  2. Conformidade 100% com `AGENTS.md` §§3, 10, 11, 12 (Nanda azul, `DialogueVoice`, narrador implícito, zero texto de instrução, fonte >= 14px, Clean Architecture).
  3. Coerência com `08-CAPITULO-2-PARTE-4-O-BRINQUEDAO-FINAL.md`, `PLANO-TEXTURAS-BRINQUEDAO.md` e `DreamWorldNightmareWakeTimeline.cs`.
  4. Zero linhas de código C#/JS no roteiro (padrão *White-Room* dos documentos de `docs/roteiro-unity/`).

---

## Pontos para Sua Confirmação
Antes de gerar o arquivo final:
1. **Local do arquivo:** Confirmar se deseja salvar em `docs/roteiro-unity/08A-ABERTURA-CINEMATICA-O-BRINQUEDAO.md` (dentro de `repos/UNITY-YunaLegend`).
2. **Continuidade com o final do Pesadelo (`DreamWorld`):** Prefere manter os **7 beats completos** no roteiro com uma nota de emenda opcional a partir do Beat 4 (para evitar repetição quando vier direto do Pesadelo), ou já definir uma única opção preferida?
