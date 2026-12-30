# Playbook Canônico de Assets 3D (UNITY-YunaLegend)

Registro permanente do pipeline prático de criação, texturização, rig,
animação e integração de assets 3D no projeto (**Regra 38** de
`docs/ia/REGRAS-CANONICAS.md`). Todos os fatos abaixo foram verificados na
prática em **2026-12-29**, no Mac do Sérgio. O objetivo é que este
conhecimento — onde gerar, onde baixar, o que funciona e o que não funciona,
como melhorar a textura e como criar movimento com rig/animação — viva na
documentação canônica para qualquer IA que trabalhe com 3D no repositório.

---

## 1. Princípios

- **O pipeline vive no repositório, não na máquina — máquina nova se monta a
  partir deste documento.** O conhecimento de ferramentas, fontes oficiais,
  versões, pesos e etapas não pode morar num computador específico nem na
  memória de uma sessão de IA.
- **Cena de movimento fluido (dança, coreografia, gesto contínuo) =
  personagem 3D com esqueleto animado.** Troca de poses 2D (pose-swap por
  batida) vira slideshow com "aspecto de papel se movendo": reprovado pelo
  Sérgio duas vezes (2026-12-29, Parte 2 do Teatro).
- **Vídeo gerado NÃO serve para cena interativa** (não responde ao input do
  jogador).
- **O desenho 2D continua sendo a fonte do design:** quem desenha bem é o
  Tob; a malha nasce do desenho aprovado.

---

## 2. Pipeline canônico (ordem que funcionou)

```text
Desenho neutro (frente + costas)
  → Geração da malha
  → Repintura da textura
  → Rig (esqueleto)
  → Animação
  → Unity Humanoid
```

**QA obrigatório:** renders de verificação em **cada etapa** antes de
integrar.

---

## 3. Desenhos de entrada

- **A-pose neutra:** de frente, braços a ~45°, simétrica, corpo inteiro,
  fundo sólido de uma cor.
- **Vista de costas obrigatória:** gerar TAMBÉM a vista de costas do mesmo
  design aprovado (sem costas, a textura de trás é inventada pela IA e
  erra).

---

## 4. Geração da malha — o que funciona e o que não funciona

### TripoSR local no Mac — FUNCIONA
- **Instalação:** `~/triposr-mac` (venv Python 3.11).
- **Pesos:** `stabilityai/TripoSR` ABERTOS (MIT, ~1,68 GB, baixam
  automaticamente na 1ª execução).
- **Execução:** roda em **CPU** neste Mac (zero carga de GPU — bom para o
  MacBook Air).
- **Saída:** rodar com `--model-save-format glb` e **SEM** `--bake-texture`
  (com bake ele cospe OBJ disfarçado; sem bake, gera GLB de verdade com
  cores por vértice).
- **Orientação:** a malha nasce Z-up; girar **−90° em X** para ficar em pé
  (a frente aponta para **+X** depois da rotação).
- **Qualidade honesta:** base macia/"emborrachada", rosto de boneca sem
  traços finos, cabelo como massa, mãos simples — serve como base; a
  qualidade visual vem da etapa de textura.

### SF3D (`stable-fast-3d`) local no Mac — INSTALADO, MAS BLOQUEADO
- Ambiente pronto em `~/sf3d-mac`, porém os pesos são *gated* (download
  anônimo retorna `401 Unauthorized`; exige aceitar licença e ter conta).
- **Não usar enquanto não houver conta** — e **NÃO pedir token de Hugging
  Face ao Sérgio** (ele proibiu essa rota em 2026-12-29).

### Spaces do Hugging Face sem login — MURO
- ZeroGPU exige `Authorization: Bearer <HF_TOKEN>`; geração anônima pode
  até "completar" e entregar arquivo vazio (aconteceu com o SF3D). Não
  perca tempo tentando sem conta.

### Mapa de gates verificado (2026-12-29)

| Modelo | Status de acesso |
| --- | --- |
| `stabilityai/TripoSR` | **Aberto** |
| `microsoft/TRELLIS-image-large` (v1) | **Aberto** |
| `tencent/Hunyuan3D-2` | **Aberto** |
| `stabilityai/stable-fast-3d` | **FECHADO (gated)** |

### TRELLIS local
- **TRELLIS.2 local: inviável aqui** — pede ≥24 GB de VRAM (a RTX 5070 do
  PC tem 16 GB e o Mac tem 16 GB).
- **TRELLIS v1 (`microsoft/TRELLIS-image-large`):** cabe em 16 GB (ainda
  não testado).

### Hunyuan3D no PC do Sérgio (`wingame`)
- Servidor Gradio acessível via Tailscale, **porta 42018** — ver o Conector
  de Ferramentas Externas (**Regra 37**). Depende do PC ligado e conectado
  ao Tailscale.

### Serviços comerciais (Tripo, Meshy, Rodin etc.)
- O *free tier* normalmente é só para **ver**, não para usar (ex.: Tripo
  grátis = uso não comercial).
- **Exceção parcial:** Meshy (100 créditos/mês, exportação liberada,
  licença CC BY 4.0).
- Antes de usar qualquer serviço comercial, confirme a licença da saída.

---

## 5. Textura — como melhorar a qualidade (etapa decisiva)

### O que FUNCIONA (pipeline usado pelo Antigravity, aprovado)
1. Unwrap de UV com **xatlas**.
2. Projeção dos desenhos de frente e costas sobre a malha com **alinhamento
   por silhueta** (IoU medido **0,948–0,972**) e **clamp por linha**.
3. Preenchimento das áreas sem projeção por **dilatação** das cores
   vizinhas.
4. Atlas de **2048×2048**.
5. Exportar o GLB com textura de verdade e **sem** cor por vértice.
6. **QA obrigatório:** renders de **frente, costas e perfil** (as três
   vistas) antes de aprovar.

### O que NÃO funciona
- Projetar por **bounding box global** sem alinhar a silhueta — as
  proporções da malha diferem das do desenho e o resultado vira "confete"
  (piloto reprovado: IoU **0,69** na frente e **0,62** nas costas).

### Divisão de trabalho
- Repintura de textura é trabalho do **Antigravity** (ele já tinha refeito
  texturas muito bem na Cidade Noturna); o **Tob** desenha os insumos
  (frente/costas) e aprova os renders.

---

## 6. Rig — esqueleto e articulações

### Make-It-Animatable (MIA) local no Mac — FUNCIONA
- **Instalação:** `~/rig-mac` (Python 3.11, `torch 2.1.2`,
  `torch_cluster 1.6.3`, `pytorch3d 0.7.7`, `bpy 4.3.0`).
- **Entrada / Saída:** entra GLB texturizado; sai GLB rigado com **esqueleto
  padrão Mixamo de 52 ossos** (`mixamorig:*`) — `Hips`, `Spine`/`Chest`,
  **`Neck`, `Head`, `Shoulder` L/R, `Arm`, `ForeArm`, `Hand`**, `UpLeg`,
  **`Leg`, `Foot`, `ToeBase`** (+ dedos, desligáveis).
- São exatamente as articulações exigidas pelo Sérgio: **pescoço, ombros,
  cotovelos, pulsos, quadril, joelhos e pés**.
- Preserva textura e UVs.
- Os nomes `mixamorig:*` mapeiam direto para o **Unity Humanoid**.

### Armadilha verificada
- Sob saia ou vestido longo, o MIA pode deslocar os joelhos
  (`LeftLeg`/`RightLeg`) para fora/para a frente por causa do volume do
  tecido — **corrigir anatomicamente os joelhos antes de animar**, senão a
  dobra do passo fica errada.

### Licença
- O repositório indica MIT/Apache, mas o Space marca **CC-BY-NC-4.0** — para
  o projeto pessoal está ok; resolver antes de qualquer uso comercial.

---

## 7. Animação — criar o movimento

### Rotas válidas
- **(a) Clips por keyframing no Blender:** foi o que integrou a dança —
  *idle* balançando no BPM da música (**120 BPM** na Parte 2), um passo por
  direção, improviso cômico só da Yuna e reverência final.
- **(b) Mocap pronto (ex.: Mixamo):** retargetado pelo esqueleto
  `mixamorig` — rota natural de polimento.

### Integração no Unity
- **Animator dirigido pelo julgamento do jogo:**
  - acerto → passo da direção da seta;
  - erro/omissão → improviso da Yuna;
  - amiguinhas sempre no passo certo;
  - fim da música → reverência.
- A animação responde ao gameplay; **nunca pré-renderize a dança como
  vídeo**.
- **Conversão obrigatória para o Unity:** GLB com skin NÃO importa direto
  neste projeto — converter para **FBX via Blender headless**, preservando
  skin e textura; importar como **Humanoid** e conferir o Avatar (**22 ossos
  principais mapeados**).

---

## 8. Receitas de instalação no Mac (as flags que funcionaram — não reinventar)

- **Gerenciador:** `uv` (em `/Users/sergio/Library/Python/3.9/bin/uv` neste
  macOS) + **Python 3.11**.
- **`torch` × clang 21 (Xcode 26):** compilar com
  `CXXFLAGS`/`CFLAGS="-Wno-invalid-specialization -Wno-error=invalid-specialization"`
  (senão o build do `torch` quebra em `strong_type.h`).
- **CMake:** usar `CMAKE_POLICY_VERSION_MINIMUM=3.5` e **cmake 3.31.10** (o
  CMake 4.x rejeita o `pybind11` antigo do `xatlas`).
- **Versões que funcionaram:**
  - `torch 2.5.1` (SF3D / TripoSR)
  - `torch 2.1.2` (MIA)
- **Térmica do MacBook Air (sem ventoinha):** rodar **uma geração por vez**;
  conferir `pmset -g therm` antes e depois de uso pesado; nunca empilhar
  gerações ou builds pesados.

---

## 9. Registro de ferramentas

- Ferramenta externa de geração nova só se usa **DEPOIS** de registrada no
  Conector de Ferramentas Externas (**Regra 37**:
  `docs/ia/CONECTORES-FERRAMENTAS.md` + `tools/external_tools.json`) e com a
  receita anotada neste playbook.
- **Estado em 2026-12-29:**
  - `hunyuan3d-local` e `google-flow-veo` já registrados no Conector;
  - **TripoSR**, **Make-It-Animatable**, **SF3D** e **Blender** estão
    documentados AQUI e devem ser formalizados no registro do Conector
    quando a branch `docs/conector-ferramentas-externas` mergear.

---

## 10. Inventário: o que foi baixado, de onde, e onde está

Todos os caminhos e versões abaixo foram conferidos diretamente no disco do
Mac do Sérgio em **2026-12-29**.

### Ferramentas e ambientes

| Ferramenta | Versão (conferida) | Fonte oficial | Onde está instalado no Mac | Licença | Status |
| --- | --- | --- | --- | --- | --- |
| **TripoSR** | repo `107cefd`; Python `3.11.18`, `torch 2.5.1`, `torchmcubes 0.1.0`, `xatlas 0.0.9`, `trimesh 4.0.5`, `rembg 2.0.69`, `cmake 3.31.10` | GitHub `VAST-AI-Research/TripoSR`; pesos HF `stabilityai/TripoSR` (`model.ckpt`, ~1,68 GB / 1,6 GiB) + `u2net.onnx` (168 MB) | Repo e venv em `~/triposr-mac/` (`repo/`, `venv/`, `outputs/`); cache HF em `~/.cache/huggingface/hub/models--stabilityai--TripoSR`; máscara `rembg` em `~/.u2net/u2net.onnx` | MIT | **FUNCIONANDO (CPU)** |
| **SF3D (`stable-fast-3d`)** | repo `ff21fc4`; Python `3.11.18`, `torch 2.5.1`, `trimesh 4.4.1`, `rembg 2.0.57` | GitHub `Stability-AI/stable-fast-3d`; pesos HF `stabilityai/stable-fast-3d` (*gated*, **NÃO baixados**) | Repo e venv em `~/sf3d-mac/` (`repo/`, `venv/`, `inputs/`) | Stability AI Community License (pesos *gated*) | **INSTALADO, BLOQUEADO** (licença/token HF; proibido pedir token ao Sérgio) |
| **Make-It-Animatable (MIA)** | repo `edbe5b8`; Python `3.11.18`, `torch 2.1.2`, `torch-cluster 1.6.3`, `pytorch3d 0.7.7`, `bpy 4.3.0`, `trimesh 5.2.6`, `cmake 3.31.10` | GitHub `jasongzy/Make-It-Animatable`; checkpoints e esqueleto Mixamo de HF `jasongzy/Make-It-Animatable` | Repo e venv em `~/rig-mac/` (`repo/`, `venv/`); checkpoints (~2,2 GB: `bw.pth`, `bw_normal.pth`, `joints.pth`, `joints_coarse.pth`, `pose.pth`) em `~/rig-mac/repo/output/best/new/`; esqueleto Mixamo em `~/rig-mac/repo/data/Mixamo/bones.fbx` | MIT no repo (`LICENSE`); Space marca **CC-BY-NC-4.0** (ok para uso pessoal; resolver antes de uso comercial) | **FUNCIONANDO** |
| **Blender (via `bpy`)** | `bpy 4.3.0` (módulo Python; sem `/Applications/Blender.app` no Mac) | PyPI (`bpy`) / Blender Foundation (`blender.org`) | Dentro do venv do MIA em `~/rig-mac/venv` (uso headless para GLB→FBX e keyframing dos clips) | GPL-3.0-or-later | **FUNCIONANDO (headless)** |
| **uv** | `0.14.0` (`aarch64-apple-darwin`) | Astral (`github.com/astral-sh/uv`) | `/Users/sergio/Library/Python/3.9/bin/uv` | MIT / Apache-2.0 | **FUNCIONANDO** |
| **Pinokio** | `8.4.1` | GitHub Releases (`pinokiocomputer/pinokio`) | Instalador `~/Downloads/Pinokio-8.4.1-arm64.dmg` (155 MB); app em `/Applications/Pinokio.app` | MIT (app; cada ferramenta interna tem licença própria) | **INSTALADO, PENDENTE** (1ª abertura pede toque físico na caixa do macOS; não é caminho crítico) |
| **Hunyuan3D (servidor)** | Servidor Gradio local (`tencent/Hunyuan3D-2`) | GitHub `Tencent/Hunyuan3D-2` / HF `tencent/Hunyuan3D-2` | PC desktop do Sérgio (`wingame`), via Tailscale **porta 42018** — ver Conector de Ferramentas Externas (**Regra 37**, `tools/dreamworld_hunyuan.py`) | Tencent Hunyuan3D Community License (execução local) | **ATIVO** (depende de `wingame` ligado e no Tailscale) |

### Pastas das frentes, insumos, evidências e assets finais

- **Frentes de 2026-12-29 no Mac (insumos, scripts e evidências de QA):**
  - `~/triposr-mac/outputs/` — malhas base TripoSR (`{yuna,amarela,azul}/0/mesh.glb`).
  - `~/texturas-3d/` — pipeline de repintura por silhueta (`pipeline.py`, `render_qa.py`), desenhos e malhas de entrada (`inputs/`), GLBs texturizados (`outputs/{yuna,amarela,azul}-texturizada.glb`), 9 renders QA frente/costas/perfil (`evidence/`) e `RELATORIO.md`.
  - `~/rig-danca/` — frente de rig MIA (`inputs/` com os 3 GLBs texturizados, `outputs/{yuna,amarela,azul}-rigada.glb`, 9 renders QA em 3 poses em `evidence/` e `RELATORIO.md`).
  - `~/danca-3d/` — frente de conversão GLB→FBX, keyframing de clips e QA WebGL (`build_danca_3d_assets.py`, `run_qa_webgl.cjs`, `inputs/` com os 3 GLBs rigados, screenshots desktop + mobile portrait e `qa-results.json` em `evidence/`).
- **Assets finais integrados no repositório Unity (`UNITY-YunaLegend`):**
  - **Modelos FBX rigados:** `Assets/Art/Theatre/Resources/TheatreDance/Models/yuna-rigada.fbx`, `amarela-rigada.fbx` e `azul-rigada.fbx` (com texturas em `Models/Textures/{yuna,amarela,azul}_albedo.png`, pastas `.fbm/` e materiais em `Models/Materials/{yuna,amarela,azul}_3d.mat`).
  - **Prefabs Humanoid:** `Assets/Art/Theatre/Resources/TheatreDance/Models/DancerYuna.prefab`, `DancerAmarela.prefab` e `DancerAzul.prefab`.
  - **Animator e clips FBX:** `Assets/Art/Theatre/Resources/TheatreDance/Animations/TheatreDanceDancer.controller` e os 7 clips `idle-sway.fbx`, `passo-cima.fbx`, `passo-baixo.fbx`, `passo-esquerda.fbx`, `passo-direita.fbx`, `improviso.fbx` e `reverencia.fbx`.
  - **Scripts de integração da dança:** `Assets/Scripts/Runtime/Theatre/Runtime/Characters/TheatreDanceCast.cs`, `Assets/Scripts/Runtime/Theatre/Runtime/Stage/TheatreDanceController.cs` e `TheatreDanceFlow.cs`.
- **GLBs-fonte fora do repositório (workspace do Tob):**
  - No ambiente do Tob (`~/workspace`, fora do clone Git), a pasta `modelos-3d` versiona os GLBs-fonte por etapa (`triposr` / `texturizada` / `rigada`) de cada personagem. *(Conferido no disco: `/Users/sergio/workspace` não existe localmente neste Mac; aqui as cópias das três etapas residem em `~/triposr-mac/outputs/`, `~/texturas-3d/outputs/` e `~/rig-danca/outputs/`.)*

---

## 11. Reproduzir este pipeline no desktop (Windows)

**Hardware alvo:** desktop do Sérgio (`wingame`) — **Intel i7-12700 + RTX 5070 (16 GB de VRAM)**, **Windows 11 / Bazzite**.

Como o pipeline vive no repositório e não na máquina, montar o ambiente do zero no desktop segue este passo a passo:

1. **Clonar o projeto e ler a documentação canônica:** clonar `UNITY-YunaLegend` e ler integralmente este playbook (`docs/ia/ASSETS-3D.md`), a **Regra 38** (`docs/ia/REGRAS-CANONICAS.md`) e o **Conector de Ferramentas Externas (Regra 37)**.
2. **Instalar base e recriar os ambientes com CUDA:** instalar **Python 3.11**, **`uv`** e o **Blender oficial** (além de `bpy 4.3.0` no venv do MIA se for rodar scripts headless idênticos). Criar os venvs com as **mesmas versões** registradas na tabela da Seção 10, trocando o `torch` CPU/MPS do Mac pela **wheel CUDA** correspondente (ex.: `--index-url https://download.pytorch.org/whl/cu12x` compatível com a RTX 5070 e a versão do `torch`). Com a RTX habilitada, **TripoSR** e **Make-It-Animatable** deixam de forçar execução em CPU e rodam muito mais rápido em GPU.
3. **Sem as flags de contorno do macOS:** as flags da Seção 8 (`CXXFLAGS`/`CFLAGS="-Wno-invalid-specialization -Wno-error=invalid-specialization"` e `CMAKE_POLICY_VERSION_MINIMUM=3.5`) são **específicas do macOS com clang 21 / Xcode 26**. No **Windows**, compilações nativas usam **MSVC** (Visual Studio Build Tools) e essas flags de clang não se aplicam; no **Linux / Bazzite**, segue-se o caminho CUDA padrão documentado nos repositórios oficiais.
4. **Baixar os pesos das mesmas fontes oficiais do inventário:**
   - **TripoSR:** aberto (`stabilityai/TripoSR`), baixa automaticamente na primeira execução.
   - **Make-It-Animatable:** checkpoints e `data/Mixamo/bones.fbx` de `jasongzy/Make-It-Animatable`.
   - **SF3D (`stabilityai/stable-fast-3d`):** continua *gated* em qualquer máquina — sem conta, permanece bloqueado (e continua proibido pedir token HF ao Sérgio).
5. **O que o desktop destrava (que o Mac não aguenta):**
   - **TRELLIS v1 (`microsoft/TRELLIS-image-large`, aberto):** cabe nos 16 GB de VRAM e vira candidato real a malha de qualidade superior.
   - **Hunyuan3D-2 (`tencent/Hunyuan3D-2`, pesos abertos):** também vira candidato real a malha de maior qualidade — e o servidor local do Hunyuan3D já roda nesse próprio PC (`wingame`, Tailscale porta `42018`).
   - **TRELLIS.2 continua fora:** exige ≥24 GB de VRAM, acima dos 16 GB da RTX 5070.
6. **Disciplina de recursos no desktop:** a térmica (gargalo do MacBook Air sem ventoinha) deixa de limitar a execução; o novo teto passa a ser a **VRAM (16 GB)**. Portanto, **uma geração pesada por vez** continua sendo a regra obrigatória (não empilhar inferências simultâneas na GPU).
7. **Validação da montagem:** reproduzir o resumo de bolso (Seção 12) ponta a ponta com uma personagem já conhecida — por exemplo, a **Yuna** — e comparar os renders de QA (frente, costas e perfil da textura; 3 poses do rig; importação FBX Humanoid com 22 ossos mapeados no Unity) com as evidências já aprovadas.

---

## 12. Resumo de bolso

Precisa de 3D? **Desenho neutro frente+costas → TripoSR (malha) → textura
por projeção com silhueta (Antigravity) → MIA (rig Mixamo) → Blender (FBX +
clips) → Unity Humanoid + Animator pelo julgamento.** Sem token HF, sem
pose-swap 2D, sem bounding-box. Máquina nova? Monte a partir deste
documento (Seções 10 e 11).
