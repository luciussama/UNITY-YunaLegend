#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Auditoria FlowerHouse — Guardrail regra 24: MAPA DE INVASÃO.

Cruza a máscara por pixel da arte (mask_mundo_classes.npy, grade de
0,05 m, arte efetiva) com a colisão atual (AABBs de FlowerHouseLayout,
extraídos do C# por regex) e quantifica onde a silhueta visual pintada
se estende além da colisão — os lugares onde a Yuna "se esconde" nos
objetos e "entra nas flores".

Métricas:
  A. por obstáculo: silhueta atribuída (componente conexo de não-chão
     tocando o interior do AABB), área fora do AABB e transbordo
     (overhang) por lado (N/S/E/O), em metros;
  B. por obstáculo: na posição legal mais próxima (centro dela sobre o
     retângulo AABB+0,44), a maior área do disco sólido (r=0,44) sobre
     não-chão pintado;
  C. global (modelo Core): centros alcançáveis (fora de AABBs+0,44,
     dentro dos limites encolhidos 0,44+0,35) cujo disco de 0,44 m
     toca não-chão pintado — contagem e piores casos;
  D. global: projeção do corpo do sprite no plano do chão (billboard
     inclinado a 55°: corpo ocupa X ±0,70 m e Z [0, +2,06 m] a partir
     dos pés; admire: ±0,77 / +2,17 m) intersectando não-chão pintado;
  E. stands dos POIs: disco do stand x não-chão; corpo a partir do
     centro do stand nas 4 direções;
  F. rota do QaPilot: fração do trajeto sobre não-chão pintado.

Saídas: mapa_invasao.csv, invasao_global.json, recortes/*.png
"""
import csv
import json
import os
import re

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
ART = os.path.join(REPO, "Assets", "Art", "FlowerHouse", "Resources", "FlowerHouse")
REC = os.path.join(HERE, "recortes")
os.makedirs(REC, exist_ok=True)

CHAO, VEG, OBJ, AGUA, FUNDO = 1, 2, 3, 4, 5
STEP = 0.05
GX0, GZ0 = -15.6, -3.0
SOLID_R = 0.44           # GirlRadius 0.36 + 0.08 (ApplyExternalGirlStep)
BOUND_INSET = SOLID_R + 0.35
PLAY = (-12.6, 12.6, 1.2, 72.5)

world = np.load(os.path.join(HERE, "mask_mundo_classes.npy"))
H, W = world.shape
nonfloor = world != CHAO
CELL = STEP * STEP


def cell_of(wx, wz):
    return int((wx - GX0) / STEP), int((wz - GZ0) / STEP)


def world_of_cell(ix, iz):
    return GX0 + (ix + 0.5) * STEP, GZ0 + (iz + 0.5) * STEP


# ---------------- layout (regex sobre o C#) ----------------
src = open(os.path.join(REPO, "Assets/Scripts/Runtime/FlowerHouse/Core/Catalog/FlowerHouseLayout.cs"),
           encoding="utf-8").read()
OBS = []
for m in re.finditer(
        r'new FlowerHouseObstacleSpec\("([^"]+)",\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?,'
        r'\s*blocksFairyFlight: (true|false)(?:,\s*isVegetation: (true|false))?\)', src):
    OBS.append(dict(id=m.group(1), cx=float(m.group(2)), cz=float(m.group(3)),
                    hw=float(m.group(4)), hd=float(m.group(5)), veg=(m.group(7) == "true")))
# NonFloorRegions repetem ids com prefixo nonfloor_ — separar
OBSTACLES = [o for o in OBS if not o["id"].startswith("nonfloor_")]
NONFLOOR_REGIONS = [o for o in OBS if o["id"].startswith("nonfloor_")]
POIS = []
for m in re.finditer(
        r'new FlowerPoiSpec\("([^"]+)",\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?,\s*FlowerRarity\.\w+,\s*standRadius: ([\d.]+)f?', src):
    POIS.append(dict(id=m.group(1), x=float(m.group(2)), z=float(m.group(3)), r=float(m.group(4))))
print(f"obstaculos={len(OBSTACLES)} regioes_nonfloor={len(NONFLOOR_REGIONS)} pois={len(POIS)}")


def inside_aabb(wx, wz, o, expand=0.0):
    return abs(wx - o["cx"]) < o["hw"] + expand and abs(wz - o["cz"]) < o["hd"] + expand


# ---------------- A/B: por obstáculo ----------------
rows = []
for o in OBSTACLES:
    x0, x1 = o["cx"] - o["hw"] - 1.2, o["cx"] + o["hw"] + 1.2
    z0, z1 = o["cz"] - o["hd"] - 1.2, o["cz"] + o["hd"] + 1.2
    ix0, iz0 = cell_of(x0, z0)
    ix1, iz1 = cell_of(x1, z1)
    ix0, iz0 = max(ix0, 0), max(iz0, 0)
    ix1, iz1 = min(ix1, W - 1), min(iz1, H - 1)
    sub_nf = nonfloor[iz0:iz1 + 1, ix0:ix1 + 1]
    # sementes: não-chão dentro do AABB
    seed = np.zeros_like(sub_nf)
    for iz in range(sub_nf.shape[0]):
        for ix in range(sub_nf.shape[1]):
            wx, wz = world_of_cell(ix0 + ix, iz0 + iz)
            if inside_aabb(wx, wz, o, 0.0):
                seed[iz, ix] = sub_nf[iz, ix]
    comp, n = ndimage.label(sub_nf, structure=np.ones((3, 3)))
    keep = set(np.unique(comp[seed])) - {0}
    silh = np.isin(comp, list(keep)) if keep else np.zeros_like(sub_nf)
    # área da silhueta fora do AABB
    outside_area = 0.0
    over = dict(N=0.0, S=0.0, E=0.0, W=0.0)
    ys, xs = np.where(silh)
    for iy, ix in zip(ys, xs):
        wx, wz = world_of_cell(ix0 + ix, iz0 + iy)
        if inside_aabb(wx, wz, o, 0.0):
            continue
        outside_area += CELL
        over["N"] = max(over["N"], wz - (o["cz"] + o["hd"]))
        over["S"] = max(over["S"], (o["cz"] - o["hd"]) - wz)
        over["E"] = max(over["E"], wx - (o["cx"] + o["hw"]))
        over["W"] = max(over["W"], (o["cx"] - o["hw"]) - wx)
    # B: disco na posição legal mais próxima (perímetro de AABB+0,44)
    best = 0.0
    per = []
    steps = np.arange(-o["hw"] - SOLID_R, o["hw"] + SOLID_R + 1e-6, 0.05)
    for t in steps:
        per.append((o["cx"] + t, o["cz"] - o["hd"] - SOLID_R))
        per.append((o["cx"] + t, o["cz"] + o["hd"] + SOLID_R))
    stepsz = np.arange(-o["hd"] - SOLID_R, o["hd"] + SOLID_R + 1e-6, 0.05)
    for t in stepsz:
        per.append((o["cx"] - o["hw"] - SOLID_R, o["cz"] + t))
        per.append((o["cx"] + o["hw"] + SOLID_R, o["cz"] + t))
    r_cells = int(SOLID_R / STEP)
    yy, xx = np.mgrid[-r_cells:r_cells + 1, -r_cells:r_cells + 1]
    disc = (xx * STEP) ** 2 + (yy * STEP) ** 2 <= SOLID_R ** 2
    for (cx, cz) in per:
        # posição precisa ser legal: fora de TODOS os AABBs+0,44
        legal = all(not inside_aabb(cx, cz, q, SOLID_R) for q in OBSTACLES)
        if not legal:
            continue
        ix, iz = cell_of(cx, cz)
        x0c, x1c = ix - r_cells, ix + r_cells + 1
        z0c, z1c = iz - r_cells, iz + r_cells + 1
        if x0c < 0 or z0c < 0 or x1c > W or z1c > H:
            continue
        area = float((nonfloor[z0c:z1c, x0c:x1c] & disc).sum() * CELL)
        best = max(best, area)
    rows.append(dict(id=o["id"], veg=o["veg"],
                     silhueta_fora_aabb_m2=round(outside_area, 3),
                     over_N=round(max(over["N"], 0.0), 2), over_S=round(max(over["S"], 0.0), 2),
                     over_E=round(max(over["E"], 0.0), 2), over_W=round(max(over["W"], 0.0), 2),
                     disco_max_sobre_naochao_m2=round(best, 3)))

with open(os.path.join(HERE, "mapa_invasao.csv"), "w", newline="", encoding="utf-8") as f:
    wtr = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
    wtr.writeheader()
    wtr.writerows(rows)

# ---------------- grade de centros alcançáveis (modelo Core) ----------------
gx = np.arange(PLAY[0] + BOUND_INSET, PLAY[1] - BOUND_INSET + 1e-6, 0.10)
gz = np.arange(PLAY[2] + BOUND_INSET, PLAY[3] - BOUND_INSET + 1e-6, 0.10)
GX, GZ = np.meshgrid(gx, gz)
reachable = np.ones_like(GX, dtype=bool)
for o in OBSTACLES:
    reachable &= ~((np.abs(GX - o["cx"]) < o["hw"] + SOLID_R) & (np.abs(GZ - o["cz"]) < o["hd"] + SOLID_R))

# integral image do não-chão para interseções rápidas
sat = np.zeros((H + 1, W + 1), dtype=np.int64)
sat[1:, 1:] = np.cumsum(np.cumsum(nonfloor.astype(np.int64), axis=0), axis=1)


def rect_nonfloor_area(x0, z0, x1, z1):
    ix0, iz0 = cell_of(x0, z0)
    ix1, iz1 = cell_of(x1, z1)
    ix0, iz0 = max(ix0, 0), max(iz0, 0)
    ix1, iz1 = min(ix1, W), min(iz1, H)
    if ix1 <= ix0 or iz1 <= iz0:
        return 0.0
    return float(sat[iz1, ix1] - sat[iz0, ix1] - sat[iz1, ix0] + sat[iz0, ix0]) * CELL


# C: disco dos pés via transformada de distância (área via convolução FFT)
from scipy.signal import fftconvolve
r_cells = int(SOLID_R / STEP)
yy, xx = np.mgrid[-r_cells:r_cells + 1, -r_cells:r_cells + 1]
disc_kernel = (((xx * STEP) ** 2 + (yy * STEP) ** 2) <= SOLID_R ** 2).astype(np.float32)
disc_area_map = fftconvolve(nonfloor.astype(np.float32), disc_kernel, mode="same") * CELL

feet_bad = []
body_bad = []
BODY_HW, BODY_N = 0.70, 2.06
centers = np.argwhere(reachable)
for (iy, ix) in centers:
    cx, cz = GX[iy, ix], GZ[iy, ix]
    cix, ciz = cell_of(cx, cz)
    da = float(disc_area_map[ciz, cix])
    if da > 0:
        feet_bad.append((da, round(float(cx), 2), round(float(cz), 2)))
    ba = rect_nonfloor_area(cx - BODY_HW, cz, cx + BODY_HW, cz + BODY_N)
    if ba > 0:
        body_bad.append((ba, round(float(cx), 2), round(float(cz), 2)))

feet_bad.sort(reverse=True)
body_bad.sort(reverse=True)
total_centers = int(reachable.sum())
global_stats = dict(
    centros_alcancaveis_grade_010m=total_centers,
    area_alcancavel_m2=round(total_centers * 0.01, 1),
    centros_disco_sobre_naochao=len(feet_bad),
    pct_disco=round(100.0 * len(feet_bad) / max(total_centers, 1), 2),
    piores_disco=feet_bad[:15],
    centros_corpo_sobre_naochao=len(body_bad),
    pct_corpo=round(100.0 * len(body_bad) / max(total_centers, 1), 2),
    piores_corpo=body_bad[:15],
)
print(json.dumps(global_stats, indent=1))

# E: stands
stand_rows = []
for p in POIS:
    disc_area = rect_nonfloor_area(p["x"] - p["r"], p["z"] - p["r"], p["x"] + p["r"], p["z"] + p["r"])
    # (aprox. quadrada do disco do stand — limite superior)
    body_worst = 0.0
    for (dx, dz) in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        if dz == 1:
            a = rect_nonfloor_area(p["x"] - 0.77, p["z"], p["x"] + 0.77, p["z"] + 2.17)
        elif dz == -1:
            a = rect_nonfloor_area(p["x"] - 0.77, p["z"] - 2.17, p["x"] + 0.77, p["z"])
        elif dx == 1:
            a = rect_nonfloor_area(p["x"], p["z"] - 0.77, p["x"] + 2.17, p["z"] + 0.77)
        else:
            a = rect_nonfloor_area(p["x"] - 2.17, p["z"] - 0.77, p["x"], p["z"] + 0.77)
        body_worst = max(body_worst, a)
    stand_rows.append(dict(id=p["id"], x=p["x"], z=p["z"], stand_r=p["r"],
                           stand_quadrado_sobre_naochao_m2=round(disc_area, 3),
                           corpo_admire_pior_direcao_m2=round(body_worst, 3)))
global_stats["stands"] = stand_rows

with open(os.path.join(HERE, "invasao_global.json"), "w", encoding="utf-8") as f:
    json.dump(global_stats, f, indent=2, ensure_ascii=False)
print("stands ok")
