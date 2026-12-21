#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Auditoria FlowerHouse — Guardrail regra 24 (Sérgio, 2026-12-21).

Classifica por pixel os dois painéis pintados da fase (casa e jardim) em
resolução nativa nas classes:

    1 CHAO        madeira/pedra/degrau/tabuleiro onde a Yuna pode pisar
    2 VEGETACAO   folhagem, florações e o solo do canteiro onde elas vivem
    3 OBJETO      silhueta visual de móveis/estruturas (banco, vasos,
                  fonte, postes, treliça, velas, mesas...)
    4 AGUA        lâmina de água pintada (bacia da fonte)
    5 FUNDO       cenário: fora do retângulo jogável e o fundo ilustrado
                  da treliça ao norte do portão

Método (determinístico, sem ML): regras HSV por pixel -> resolução da
água pela bacia da fonte -> rede de chão por componentes conexos
semeados em pontos de chão conhecidos -> vegetação = folhagem+solo de
canteiro -> objeto = restante dentro do jogável -> fundo = fora do
jogável + faixa do backdrop -> juntas finas do piso absorvidas. O MAPA
DE DÚVIDAS marca: candidatos contestados (duas regras no mesmo pixel),
a banda de ±0,15 m de toda fronteira CHÃO x não-CHÃO, componentes de
"chão" sem semente, solo sem folhagem por perto e zonas lidas
visualmente (borda do backdrop, anel da bacia). Nada é decidido em
silêncio: as dúvidas são listadas para o Sérgio.

Mapeamento pixel->mundo (idêntico ao runtime, HerdingPhaseManager):
  casa:   sprite 31.2 x 42.4 m centrado em (0, 18.2) -> X[-15.6,15.6], Z[-3.0,39.4]
  jardim: sprite 31.2 x 47.0 m centrado em (0, 51.5) -> X[-15.6,15.6], Z[28.0,75.0]
  (linha 0 da imagem = norte = Z máximo; escala dos sprites é NÃO
  uniforme na casa: 87.6 px/m em X e 96.6 px/m em Z)

Saídas (nesta pasta):
  mask_casa_classes.png / mask_jardim_classes.png   (paleta de classes)
  mask_casa_duvidas.png  / mask_jardim_duvidas.png  (arte escurecida + dúvida laranja)
  mask_mundo_classes.png / mask_mundo_classes.npy   (grade 0.05 m, arte EFETIVA:
                                                     jardim sobre a casa em Z>=28,
                                                     tabuleiros das passarelas = CHÃO,
                                                     corrimãos = OBJETO)
  legenda_classes.json, duvidas_regioes.json, stats_classificacao.json
"""
import json
import os

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
ART = os.path.join(REPO, "Assets", "Art", "FlowerHouse", "Resources", "FlowerHouse")

CHAO, VEG, OBJ, AGUA, FUNDO = 1, 2, 3, 4, 5
PALETTE = {
    CHAO: (240, 220, 130),
    VEG: (30, 170, 60),
    OBJ: (220, 40, 40),
    AGUA: (40, 100, 230),
    FUNDO: (150, 60, 180),
}

PANELS = {
    "casa": dict(file="flower_house_map_2d.png", zmax=39.4, depth=42.4),
    "jardim": dict(file="flower_house_garden_2d.png", zmax=75.0, depth=47.0),
}
WORLD_W = 31.2
PLAY_MINX, PLAY_MAXX, PLAY_MINZ, PLAY_MAXZ = -12.6, 12.6, 1.2, 72.5

# Pontos de chão conhecidos (centros de stands, início, caminho do
# portão, anel da fonte) — sementes da rede de chão.
# (0, 61.3): fragmento do caminho central entre os bojos das velas —
# a pedra ali cai em sombra e desconecta da rede; a continuidade do
# caminho é visível na arte inteira (eixo fonte->portão).
# (±11.6, 58.8): slots de pedra ao lado dos bancos — medidos como
# pedra (~1,1 m) nas rodadas de colisão anteriores; a pedra do slot
# fica na sombra do muro/sebe e o classificador a lê como solo. As
# faixas dos slots entram TAMBÉM como zona de dúvida manual (abaixo):
# a semente registra o conhecimento prévio, a dúvida registra que a
# leitura por pixel, sozinha, não confirma pedra contínua ali.
FLOOR_ANCHORS = [
    (0.0, 3.4), (0.0, 10.4), (0.0, 22.5), (0.0, 31.0), (0.0, 44.0),
    (5.2, 50.6), (-5.2, 50.6), (0.0, 64.0), (0.0, 70.0), (0.0, 58.0),
    (-6.8, 5.0), (6.8, 9.8), (-7.8, 31.9), (7.8, 31.9),
    (0.0, 61.3), (11.6, 58.8), (-11.6, 58.8),
]


def world_of_pixel(px, py, W, H, zmax, depth):
    wx = (px + 0.5) / W * WORLD_W - WORLD_W / 2.0
    wz = zmax - (py + 0.5) / H * depth
    return wx, wz


def pixel_of_world(wx, wz, W, H, zmax, depth):
    px = int((wx + WORLD_W / 2.0) / WORLD_W * W)
    py = int((zmax - wz) / depth * H)
    return min(max(px, 0), W - 1), min(max(py, 0), H - 1)


def majority_filter(labels, size=3, passes=1):
    out = labels.copy()
    for _ in range(passes):
        for cls in (CHAO, VEG, OBJ, AGUA, FUNDO):
            pass
        # filtro de maioria genérico via contagem por classe
        counts = {}
        for cls in (CHAO, VEG, OBJ, AGUA, FUNDO):
            counts[cls] = ndimage.uniform_filter(
                (out == cls).astype(np.float32), size=size, mode="nearest")
        stacked = np.stack([counts[c] for c in (CHAO, VEG, OBJ, AGUA, FUNDO)])
        out = np.array((CHAO, VEG, OBJ, AGUA, FUNDO))[np.argmax(stacked, axis=0)]
    return out.astype(np.uint8)


def classify_panel(name, cfg):
    path = os.path.join(ART, cfg["file"])
    img = Image.open(path).convert("RGB")
    W, H = img.size
    hsv = np.asarray(img.convert("HSV")).astype(np.float32)
    hue = hsv[:, :, 0] * (360.0 / 255.0)
    sat = hsv[:, :, 1] / 255.0
    val = hsv[:, :, 2] / 255.0

    # grade de mundo por pixel (só Z varia por linha; X por coluna)
    xs = (np.arange(W) + 0.5) / W * WORLD_W - WORLD_W / 2.0
    zs = cfg["zmax"] - (np.arange(H) + 0.5) / H * cfg["depth"]
    WX = np.broadcast_to(xs[None, :], (H, W))
    WZ = np.broadcast_to(zs[:, None], (H, W))

    doubt = np.zeros((H, W), dtype=bool)

    # ---------- Estágio A: candidatos por regra HSV ----------
    water_c = (hue >= 183) & (hue <= 240) & (sat >= 0.20) & (val >= 0.22)
    # verde de verdade comeca em ~52 graus; 42-50 e amarelo (madeira
    # clara do assoalho) — a faixa antiga fazia o assoalho inteiro
    # "contestado" entre madeira e folhagem
    veg_green = (hue >= 52) & (hue <= 175) & (sat >= 0.20) & (val >= 0.10)
    veg_bloom = (hue >= 235) & (hue <= 352) & (sat >= 0.28) & (val >=  0.30)
    veg_blue = (hue >= 190) & (hue <= 240) & (sat >= 0.42) & (val >= 0.55)
    veg_c = veg_green | veg_bloom | veg_blue
    stone_c = (sat <= 0.30) & (val >= 0.32)
    wood_c = (hue >= 13) & (hue <= 48) & (sat >=  0.22) & (sat <= 0.80) & (val >= 0.20) & (val <= 0.90)
    # Pedra aquecida do jardim (hora dourada): os caminhos de pedra do
    # painel do jardim são creme/ouro — matiz 42-60, saturação
    # 0,30-0,44, valor alto. A primeira calibração não tinha esta
    # classe e lia o caminho do portão e os stands dos bancos como
    # OBJETO (falso positivo gigante, conferido nos recortes
    # chk_portao_65/chk_banco). Folhagem iluminada de mesma cor é o
    # conflito real: fica marcada como contestada (dúvida) e a rede
    # semeada decide por conectividade.
    warm_stone_c = (hue >= 28) & (hue <= 64) & (sat >= 0.08) & (sat <= 0.44) & (val >= 0.48)
    floor_c = stone_c | wood_c | warm_stone_c
    soil_c = (hue >= 8) & (hue <= 45) & (sat >= 0.15) & (sat <= 0.68) & (val < 0.34)

    # candidatos contestados (duas classes reivindicam o pixel) ->
    # dúvida desde já; a banda de fronteira entra no fim (estágio G)
    doubt |= veg_c & floor_c
    doubt |= water_c & veg_c & ~((hue >= 190) & (hue <= 240))
    doubt |= warm_stone_c & veg_c  # pedra dourada x folhagem iluminada

    labels = np.zeros((H, W), dtype=np.uint8)
    stats = {}

    # ---------- Estágio B: água (bacia da fonte e componentes grandes) ----------
    labels[:] = 0
    if name == "jardim":
        # A ÚNICA lâmina de água da fase é a bacia da fonte (a arte
        # não tem lago nem córrego — conferido na inspeção visual).
        # Azul fora da bacia é floração (hortênsias/orquídeas azuis) e
        # cai em VEGETAÇÃO pelo candidato veg_blue; uma versão anterior
        # deste estágio marcava aglomerados azuis >= 0,35 m2 como ÁGUA
        # e transformava canteiros de hortênsia em "lago" (19,5 m2).
        basin = (WX ** 2 + (WZ - 50.6) ** 2) <= 4.45 ** 2
        labels[water_c & basin] = AGUA
        stats["agua_candidatos_fora_da_bacia_px"] = int((water_c & ~basin).sum())
    else:
        stats["agua_candidatos_casa_px"] = int(water_c.sum())
        vis = WZ < 28.0
        stats["agua_candidatos_casa_area_visivel_px"] = int((water_c & vis).sum())

    # ---------- Estágio C: rede de chão por componentes semeados ----------
    floor_smooth = majority_filter(np.where(floor_c, CHAO, OBJ).astype(np.uint8), size=3, passes=1) == CHAO
    # ponte sobre as juntas: as linhas de junta fatiam o
    # assoalho/caminho em dezenas de componentes; dilatar o candidato
    # antes de rotular costura as peças (ponte de 0,09 m — a largura
    # típica do rejunte entre pedras do caminho; menor que qualquer
    # margem de segurança do layout, que é de 0,44 m)
    bridge_px = max(1, int(0.09 / (WORLD_W / W)))
    bridged = ndimage.binary_dilation(floor_smooth, iterations=bridge_px)
    comp, n = ndimage.label(bridged, structure=np.ones((3, 3)))
    px_area = (WORLD_W / W) * (cfg["depth"] / H)
    seeded = np.zeros(n + 1, dtype=bool)
    for (ax, az) in FLOOR_ANCHORS:
        px, py = pixel_of_world(ax, az, W, H, cfg["zmax"], cfg["depth"])
        # procura chão num raio de 0,75 m ao redor da âncora
        r = int(0.75 / (WORLD_W / W))
        x0, x1 = max(0, px - r), min(W, px + r)
        y0, y1 = max(0, py - r), min(H, py + r)
        ids = np.unique(comp[y0:y1, x0:x1])
        seeded[ids] = True
    seeded[0] = False
    sizes = ndimage.sum(floor_smooth, comp, range(0, n + 1))
    floor_net = seeded[comp] & floor_smooth
    labels[floor_net] = CHAO
    # componentes de "chão" NÃO semeados: manchas claras isoladas
    # (bordas de pedra dos canteiros, pétalas claras, reflexos) — não
    # viram chão sem prova; os PIXELS do componente viram dúvida
    unseeded = []
    for i in range(1, n + 1):
        if not seeded[i] and sizes[i] * px_area >= 0.05:
            ys, xs_ = np.where(comp == i)
            unseeded.append(dict(
                painel=name, area_m2=round(float(sizes[i] * px_area), 3),
                x_min=round(float(xs_.min() / W * WORLD_W - WORLD_W / 2), 2),
                x_max=round(float(xs_.max() / W * WORLD_W - WORLD_W / 2), 2),
                z_min=round(float(cfg["zmax"] - (ys.max() + 1) / H * cfg["depth"]), 2),
                z_max=round(float(cfg["zmax"] - ys.min() / H * cfg["depth"]), 2)))
            doubt[comp == i] = True
    stats["componentes_chao_nao_semeados"] = unseeded

    # ---------- Estágio D: vegetação = folhagem + solo do canteiro ----------
    veg_all = veg_c | soil_c
    veg_smooth = majority_filter(np.where(veg_all, VEG, OBJ).astype(np.uint8), size=3, passes=1) == VEG
    free = labels == 0
    labels[veg_smooth & free] = VEG
    # solo escuro longe de qualquer folhagem -> dúvida (terra batida?)
    soil_only = soil_c & ~ndimage.binary_dilation(veg_c, iterations=int(0.30 / (WORLD_W / W)))
    comp_s, ns = ndimage.label(soil_only & (labels == 0))
    soil_doubts = []
    if ns:
        sizes_s = ndimage.sum(soil_only, comp_s, range(1, ns + 1))
        for i, s in enumerate(sizes_s, start=1):
            if s * px_area >= 0.05:
                ys, xs_ = np.where(comp_s == i)
                soil_doubts.append(dict(
                    painel=name, area_m2=round(float(s * px_area), 3),
                    x_min=round(float(xs_.min() / W * WORLD_W - WORLD_W / 2), 2),
                    x_max=round(float(xs_.max() / W * WORLD_W - WORLD_W / 2), 2),
                    z_min=round(float(cfg["zmax"] - (ys.max() + 1) / H * cfg["depth"]), 2),
                    z_max=round(float(cfg["zmax"] - ys.min() / H * cfg["depth"]), 2)))
    stats["solo_sem_folhagem"] = soil_doubts
    labels[soil_c & (labels == 0)] = VEG  # solo de canteiro = região da vegetação

    # ---------- Estágio E: objeto = restante dentro do jogável ----------
    labels[labels == 0] = OBJ

    # ---------- Estágio F: fundo/cenário ----------
    outside = (WX < PLAY_MINX) | (WX > PLAY_MAXX) | (WZ < PLAY_MINZ) | (WZ > PLAY_MAXZ)
    labels[outside] = FUNDO
    if name == "jardim":
        backdrop = (np.abs(WX) >= 2.15) & (WZ >= 68.6) & (WZ <= 72.5)
        labels[backdrop] = FUNDO
        # faixa de borda do backdrop: dúvida (onde termina o caminho e
        # começa a ilustração é leitura visual, não limiar)
        band = ((np.abs(np.abs(WX) - 2.15) < 0.30) & (WZ >= 68.6) & (WZ <= 72.5)) | \
               ((np.abs(WZ - 68.6) < 0.30) & (np.abs(WX) >= 1.85) & (np.abs(WX) <= 12.6))
        doubt |= band
    if name == "jardim":
        rim = np.abs(np.sqrt(WX ** 2 + (WZ - 50.6) ** 2) - 4.31) < 0.30
        doubt |= rim  # borda da bacia: pedra da fonte ou água?
        # slots dos bancos: pedra em sombra entre o canteiro da base
        # do muro e o banco — leitura por pixel incerta (ver âncoras)
        for s in (1, -1):
            slot = (np.abs(WX - 11.6 * s) < 1.2) & (WZ >= 57.3) & (WZ <= 68.6)
            doubt |= slot

    # ---------- Estágio G: juntas do piso e banda de fronteira ----------
    # Linhas finas totalmente costuradas no chão (juntas entre tábuas
    # do assoalho / rejunte entre pedras do caminho, sombra de junta)
    # são textura do próprio piso, não silhueta: componente OBJ ou
    # VEG com largura inscrita < 0,05 m (fio de rejunte, não tufo —
    # tufo de grama tem largura maior e NÃO é absorvido) e >= 75% da
    # vizinhança imediata em CHÃO vira CHÃO. Documentado aqui.
    px_m_x = WORLD_W / W
    for target in (OBJ, VEG):
        comp_o, no = ndimage.label(labels == target)
        if not no:
            continue
        dist_in = ndimage.distance_transform_edt(labels == target) * px_m_x
        maxw = ndimage.maximum(dist_in, comp_o, range(1, no + 1)) * 2
        slices = ndimage.find_objects(comp_o)
        for i in range(1, no + 1):
            if maxw[i - 1] >= 0.05:
                continue
            sl = slices[i - 1]
            sub = comp_o[sl] == i
            dil = ndimage.binary_dilation(sub, iterations=2)
            ring = dil & ~sub
            lab_sub = labels[sl]
            if ring.sum() and (lab_sub[ring] == CHAO).mean() >= 0.75:
                lab_sub[sub] = CHAO
    # Banda de fronteira CHÃO x não-CHÃO (±0,15 m): é onde qualquer
    # erro de leitura da arte mora — dúvida declarada, não decidida.
    frontier = (labels == CHAO) & ndimage.binary_dilation(labels != CHAO, iterations=1)
    frontier |= (labels != CHAO) & ndimage.binary_dilation(labels == CHAO, iterations=1)
    r_px = max(1, int(0.15 / px_m_x))
    doubt |= ndimage.binary_dilation(frontier, iterations=r_px)

    stats["classes_px"] = {int(c): int((labels == c).sum()) for c in (CHAO, VEG, OBJ, AGUA, FUNDO)}
    stats["duvida_px"] = int(doubt.sum())
    return labels, doubt, stats, (W, H)


def save_palette_png(labels, path):
    out = np.zeros((*labels.shape, 3), dtype=np.uint8)
    for cls, rgb in PALETTE.items():
        out[labels == cls] = rgb
    Image.fromarray(out, "RGB").save(path)


def save_doubt_png(art_file, doubt, path):
    img = Image.open(art_file).convert("RGB")
    arr = (np.asarray(img).astype(np.float32) * 0.45).astype(np.uint8)
    arr[doubt] = (255, 128, 0)
    Image.fromarray(arr, "RGB").save(path)


def main():
    all_stats = {}
    masks = {}
    for name, cfg in PANELS.items():
        labels, doubt, stats, (W, H) = classify_panel(name, cfg)
        masks[name] = (labels, cfg, W, H)
        all_stats[name] = stats
        save_palette_png(labels, os.path.join(HERE, f"mask_{name}_classes.png"))
        save_doubt_png(os.path.join(ART, cfg["file"]), doubt, os.path.join(HERE, f"mask_{name}_duvidas.png"))
        np.save(os.path.join(HERE, f"mask_{name}_classes.npy"), labels)
        np.save(os.path.join(HERE, f"mask_{name}_duvidas.npy"), doubt)
        print(name, "ok", stats["classes_px"], "duvida_px", stats["duvida_px"])

    # ---------- Máscara do mundo (arte efetiva) em grade de 0.05 m ----------
    step = 0.05
    gx = np.arange(-15.6, 15.6, step)
    gz = np.arange(-3.0, 75.0, step)
    world = np.zeros((len(gz), len(gx)), dtype=np.uint8)
    for iz, z in enumerate(gz):
        # painel efetivo: jardim cobre Z>=28 (sortingOrder -199 > -200)
        name = "jardim" if z >= 28.0 else "casa"
        labels, cfg, W, H = masks[name]
        wz = z + step / 2
        py = int((cfg["zmax"] - wz) / cfg["depth"] * H)
        row = labels[min(max(py, 0), H - 1)]
        pxs = ((gx + step / 2 + WORLD_W / 2) / WORLD_W * W).astype(int)
        world[iz] = row[np.clip(pxs, 0, W - 1)]
    # passarelas: tabuleiro = CHÃO, corrimãos = OBJETO (prop em
    # (±10.8, 55.9), pegada 2.4 x 4.6; corrimãos nas bordas X do prop)
    def wrect(x0, x1, z0, z1):
        ix = (gx >= x0) & (gx < x1)
        iz = (gz >= z0) & (gz < z1)
        return np.ix_(iz, ix)
    for s in (1, -1):
        cx = 10.8 * s
        sl = wrect(min(cx - 1.2, cx + 1.2), max(cx - 1.2, cx + 1.2), 53.6, 58.2)
        world[sl] = CHAO
        for rx in (cx - 1.17, cx + 1.17):
            sl = wrect(rx - 0.06, rx + 0.06, 54.4, 57.3)
            world[sl] = OBJ
    np.save(os.path.join(HERE, "mask_mundo_classes.npy"), world)
    save_palette_png(world, os.path.join(HERE, "mask_mundo_classes.png"))
    all_stats["mundo"] = {int(c): int((world == c).sum()) for c in (CHAO, VEG, OBJ, AGUA, FUNDO)}
    print("mundo ok", all_stats["mundo"])

    with open(os.path.join(HERE, "stats_classificacao.json"), "w", encoding="utf-8") as f:
        json.dump(all_stats, f, indent=2, ensure_ascii=False)


if __name__ == "__main__":
    main()
