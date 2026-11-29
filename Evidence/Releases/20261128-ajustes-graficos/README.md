# Ajustes graficos integrados ? 28/11/2026

Integra o rig 2D e a articulacao de pulo de Yuna preparados pelo Antigravity com as correcoes Codex de retry inicial, luz lunar rebatida, alcance suave de Nanda e cartas de fundo sem interferencia na camera. Preserva as demais alteracoes de cena e materiais da branch.

- Unity 6000.3.28f1; snapshot isolado dos 4091 arquivos de Assets, Packages e ProjectSettings, conferido novamente antes do commit.
- EditMode completo: **270/270**.
- PlayMode selecionado: **7/7** cenarios, incluindo smoke do menu e das seis fases, ToyRoom, salto/retry da fase1 e cartas desktop/mobile.
- GPU do halo, em validacao anterior dos mesmos fontes: **2/2**; pico central e sprite de Nanda preservados, periferia ampliada e queda suave. Evidencias em `Evidence/Stage1MoonBounce/HaloNanda`.
- Cartas: material de cenario fixo e referencia de camera preservada durante colapso; acompanhamento normal do apoio seguinte. Evidencias em `Evidence/Stage1MoonBounce/CardsBackground`.
- WebGL compilada com `YunaLegend.EditorScripts.WebCiBuild.Build`; sete cenas habilitadas; Novo jogo WebGL conserva a primeira fase. Gzip dos tres pacotes conferido integralmente; hashes em `build-manifest.json`.
- Sem execucao no navegador nem nova validacao em aparelho OLED nesta release. Capturas de iluminacao sao imagens Unity estacionarias de comparacao, sem retoque.

Os backups `Assets/_Recovery` e as copias/capturas locais preexistentes de `Evidence/DreamForestEntrance` foram preservados fora do commit. A branch `ajustes-graficos` sera mantida. Merge local solicitado; nenhum push ou deploy remoto incluido.
