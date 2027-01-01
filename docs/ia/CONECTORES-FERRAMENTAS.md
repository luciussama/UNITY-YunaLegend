# Conector de Ferramentas Externas (Regra 37)

Catálogo canônico das ferramentas externas homologadas para produção de assets no projeto **Yuna Legend**.
Toda ferramenta externa deve constar aqui e em [`tools/external_tools.json`](../../tools/external_tools.json) antes de ser utilizada.

---

## `mixamo-mocap` — Adobe Mixamo (Animação Mocap Humanoid)

- **Site oficial:** `https://www.mixamo.com`
- **Categoria:** Captura de movimento (mocap) e biblioteca de animações 3D Humanoid.
- **Uso no projeto:** Fonte oficial de animações reais de dança para a **Fase 9 — Teatro (Parte 2 "A Peça")**, com retarget automático Humanoid do Unity para os três avatares aprovados (`DancerYuna`, `DancerAzul`, `DancerAmarela`).
- **Fluxo canônico de entrada (curadoria humana):**
  1. O usuário seleciona e baixa os clipes diretamente em `mixamo.com` no formato **FBX for Unity (`.fbx`)**, preferencialmente `Without Skin` (se vier `With Skin`, o importador extrai apenas o `AnimationClip`).
  2. Os arquivos baixados são salvos em: `/Users/sergio/Downloads/MixamoDanca/`.
  3. O importador `YunaLegend.EditorScripts.TheatreDanceMixamoImporter` copia os FBXs para `Assets/Art/Theatre/Resources/TheatreDance/Animations/Mixamo/`, configura `Rig = Humanoid` (`CreateFromThisModel` + retarget automático no Animator compartilhado), registra os estados no `TheatreDanceDancer.controller` preservando o GUID e atualiza `Assets/Art/Theatre/Resources/TheatreDance/mixamo-manifest.json`.
- **Switch A/B:** O sistema procedural anterior (frases R6) permanece intacto atrás de `TheatreDanceAnimationSource` (`Mixamo` / `Procedural`).
- **Observação de branch:** Criado no local canônico na branch `feat/teatro-danca-refino` em 2026-12-30 (para merge futuro com `docs/conector-ferramentas-externas`).
