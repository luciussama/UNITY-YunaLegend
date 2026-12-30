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

## 10. Resumo de bolso

Precisa de 3D? **Desenho neutro frente+costas → TripoSR (malha) → textura
por projeção com silhueta (Antigravity) → MIA (rig Mixamo) → Blender (FBX +
clips) → Unity Humanoid + Animator pelo julgamento.** Sem token HF, sem
pose-swap 2D, sem bounding-box.
