# Ticket #8 — Piloto multi-view da Yuna, rodada 1

**Resultado: parcial, reprovado na avaliação visual. Não integrar.** O piloto existe e preserva o retarget Humanoid, mas esta rodada não satisfaz integralmente o ticket. A cena de produção, Azul e Amarela permaneceram intactas. Sem merge ou push.

Branch: `feat/ticket8-yuna-multiview-pilot`, criada de `feat/teatro-danca-refino`. Sessão: `codex-20261230-ticket8-yuna`.

## Rota executada

TripoSR local reconstruiu a **frente nova** em resolução 256. TripoSR não fez inferência multi-view nativa. As vistas lateral e traseira aprovadas entraram depois: medidas de silhueta ajustaram a profundidade do crânio/bochechas; um volume separado definiu o rabo traseiro centrado e afunilado; projeções das três imagens foram assadas em UV 4096² no Blender 4.3 (`bpy`). Não foi utilizado SF3D.

A tentativa de reconstruir/projetar todo o corpo criou artefatos laterais. A candidata entregue é **híbrida**: conserva topologia e textura corporais atuais, regenera cabeça/cabelo e reutiliza os 22 ossos Mixamo atuais sem mudar suas poses de repouso. Pesos foram transferidos da superfície canônica, limitados a quatro influências; cabelo segue Head. Uma ponte cervical recebe Neck/Head. Ferramenta reproduzível: `tools/yuna_multiview_pilot.py` (`prepare` no venv TripoSR; `build` no venv rig-mac).

As imagens originais continuam em `/Users/sergio/Documents/claude-tarefas/assets-views-dancarinas/`. Caminhos e SHA-256 completos estão em `Evidence/Theatre/Ticket8-Yuna/references.json` e `generation.json`.

## O que melhora e o que falha

| Ponto | Resultado observado na Unity |
| --- | --- |
| Rabo lateral | Volume passou para trás, centrado, com raiz afunilada e elástico vermelho na textura. Não aprova, por si, o padrão completo de cabelo. |
| Perfil | Passou a usar a vista lateral aprovada como restrição geométrica e fonte de cor. Ainda tem distorções e transições que descaracterizam o rosto. |
| Cachos | Volume amplo com ondulações e textura das referências. Não reproduz individualmente a geometria dos cachos soltos aprovados; cabelo sem movimento secundário. |
| Pescoço | A ponte fecha parte da abertura, mas há fragmentos/emendas e deformação visual ruim ao olhar para cima. **Falha impeditiva de integração.** |
| Laterais/costas | Cabelo recebe as vistas novas. Corpo mantém a textura anterior: o borrado lateral/costas corporal **não foi resolvido**. |

Não atingiu a fidelidade visual exigida. Precisa de retopologia facial/cervical contínua, UVs e correspondência de marcos entre vistas antes de uma candidata apta à aprovação. O teste numérico de rig não aprova essas deformações visuais.

## Validação real

Unity **6000.3.28f1**, com piloto importado e prefab isolado:

- EditMode global: **1.336 passaram, zero falhas**.
- PlayMode Teatro: **3 passaram, zero falhas, 7 testes opt-in ignorados**; portanto não são dez testes executados. Inclui novo teste do próprio prefab piloto: **17 estados Mixamo/clumsy × 9 fases = 153 amostras**, estado correto confirmado e malha sem coordenadas não finitas. Diferença máxima de posições dos ossos: **0,000002298 m**.
- Bench Editor adicional: **357 amostras dos 17 estados**, Avatar válido/Humanoid e diferença máxima **0,000002365 m**.
- Modelo: **49.381 vértices, 85.975 polígonos**, 22 ossos, zero vértices sem peso, máximo quatro influências.
- Houve crash nativo do Burst ao reimportar FBX; log preservado. Repetições e suítes usaram `--burst-disable-compilation` apenas no processo, sem mudar configuração versionada. Não comprova estabilidade com Burst habilitado.

Capturas são renders atuais da Unity em bench Editor, com `BakeMesh` da pose corrente, mesmo shader Unlit/câmera para ambos e sem áudio. Não são validação de gameplay WebGL nem teste no palco com o piloto substituído. A textura 4096² também exige medir memória/performance antes de integração mobile.

## Entregáveis locais

Pasta: `Evidence/Theatre/Ticket8-Yuna/` (fora do Git).

- `yuna-multiview-pilot.glb`: standalone, textura embutida, sem animações/áudio.
- `yuna-multiview-pilot.fbx` + `yuna-multiview-albedo.png`.
- `01-front.png` a `07-fall.png`: atual à esquerda, piloto à direita; frente/perfil/costas, pescoço acima frontal/lateral, pose do clipe breakdance-uprock e queda.
- `08-concept-front.png` a `10-concept-back.png`: referência aprovada à esquerda, piloto Unity à direita.
- `contact-sheet.png`, XMLs/logs das suítes, validações de rig/GLB e tentativas rejeitadas em `rejected-v1/` e `rejected-v4/`.

Prefab e fontes versionáveis ficam exclusivamente em `Assets/Art/Theatre/Pilots/YunaMultiview/`; menu de revisão em `Yuna Legend/Theatre/Review Ticket 8 Yuna Pilot`. Nenhuma cena nova foi cadastrada ou salva.

**Board:** não foi possível mover o card: a especificação não identifica serviço/URL do board; a informação foi solicitada durante a execução e não foi recebida. O ticket continua incompleto; não marcar Done. Encerrar esta rodada por falha visual e liberar suas reservas não representa aceite do piloto.
