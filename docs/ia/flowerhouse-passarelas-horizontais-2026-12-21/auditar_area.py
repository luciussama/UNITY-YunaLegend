#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Auditoria pos-integracao (skill yuna-collision-boundary-audit) da area
das passarelas horizontais da FlowerHouse (aprovadas 2026-12-21 16:14).

Cruza a mascara por pixel da auditoria do guardrail
(mask_mundo_classes.npy, grade 0,05 m) com a geometria NOVA do layout:
  - tabuleiros: X +/-[2.5, 12.3], Z [63.4, 65.8] (eixo 64,6) = CHAO
    por estrutura (regra 23) — celulas dentro do retangulo do
    tabuleiro contam como chao;
  - rotas literais do piloto QA (segmentos novos, oeste e leste).

Metricas:
  A. apoios: fracao de CHAO medido nas caixas de apoio das
     extremidades (faixa de pedra do slot; praca da espinha);
  B. pes: ao longo das rotas novas (passo 0,05 m), fracao do disco
     solido (r=0,44) sobre nao-chao PINTADO fora do tabuleiro;
  C. corpo (metrica da duvida D7, so registro): projecao do corpo
     (X +/-0,70; Z [0, +2,06] dos pes) sobre nao-chao pintado ao
     longo da travessia do tabuleiro;
  D. vao: area de canteiro pintado (VEG/OBJ) coberta pelos
     tabuleiros.
"""
import numpy as np

AUD = "/home/hatch/workspace/projects/UNITY-YunaLegend/docs/ia/flowerhouse-audit-guardrail-2026-12-21"
STEP = 0.05
GX0, GZ0 = -15.6, -3.0
CHAO = 1
world = np.load(f"{AUD}/mask_mundo_classes.npy")
H, W = world.shape
CELL = STEP * STEP
R = 0.44

DECKS = [(-12.3, -2.5, 63.4, 65.8), (2.5, 12.3, 63.4, 65.8)]

def in_deck(x, z):
    return any(x0 - 1e-9 <= x <= x1 + 1e-9 and z0 - 1e-9 <= z <= z1 + 1e-9
               for (x0, x1, z0, z1) in DECKS)

def cell(x, z):
    return int((x - GX0) / STEP), int((z - GZ0) / STEP)

def disc_nonfloor_frac(cx, cz):
    """Fracao do disco r=0,44 sobre nao-chao pintado, com o tabuleiro
    contado como chao (estrutura)."""
    xi0, zi0 = cell(cx - R, cz - R)
    xi1, zi1 = cell(cx + R, cz + R)
    tot = 0; bad = 0
    for zi in range(zi0, zi1 + 1):
        for xi in range(xi0, xi1 + 1):
            x = GX0 + (xi + 0.5) * STEP; z = GZ0 + (zi + 0.5) * STEP
            if (x - cx) ** 2 + (z - cz) ** 2 > R * R:
                continue
            tot += 1
            if world[zi, xi] != CHAO and not in_deck(x, z):
                bad += 1
    return bad / tot if tot else 0.0

def box_frac(x0, x1, z0, z1):
    xi0, xi1 = cell(x0, z0)[0], cell(x1, z1)[0]
    zi0, zi1 = cell(x0, z0)[1], cell(x1, z1)[1]
    sub = world[zi0:zi1, xi0:xi1]
    return {c: float((sub == c).mean()) for c in (1, 2, 3, 4, 5)}

print("== A. Apoios medidos (fracao por classe) ==")
for nome, box in [
    ("slot oeste  X[-12.3,-11.0] Z[64.25,64.75]", (-12.3, -11.0, 64.25, 64.75)),
    ("slot leste  X[ 11.0, 12.3] Z[64.25,64.75]", (11.0, 12.3, 64.25, 64.75)),
    ("espinha oes X[ -3.35,-2.5] Z[63.4,65.8] ", (-3.35, -2.5, 63.4, 65.8)),
    ("espinha les X[  2.5, 3.35] Z[63.4,65.8] ", (2.5, 3.35, 63.4, 65.8)),
]:
    f = box_frac(*box)
    print(f"  {nome}: CHAO={f[1]:.3f} VEG={f[2]:.3f} OBJ={f[3]:.3f} AGUA={f[4]:.3f} FUNDO={f[5]:.3f}")

print("== B. Pes sobre nao-chao pintado ao longo das rotas novas ==")
ROUTES = {
    "oeste": [(-11.6, 58.8), (-11.8, 60.0), (-11.75, 64.6), (-8.0, 64.6),
              (-4.6, 64.6), (-2.2, 64.6), (0.0, 64.0), (0.0, 70.0)],
    "leste": [(11.6, 58.8), (11.8, 60.0), (11.75, 64.6), (8.0, 64.6),
              (4.6, 64.6), (2.2, 64.6), (0.0, 64.0), (0.0, 70.0)],
}
for nome, pts in ROUTES.items():
    worst = 0.0; worst_at = None; over = 0; n = 0; deck_over = 0
    for (ax, az), (bx, bz) in zip(pts, pts[1:]):
        seg = max(abs(bx - ax), abs(bz - az))
        steps = max(1, int(seg / 0.05))
        for i in range(steps + 1):
            x = ax + (bx - ax) * i / steps; z = az + (bz - az) * i / steps
            fr = disc_nonfloor_frac(x, z)
            n += 1
            if fr > 0.001:
                over += 1
                if in_deck(x, z):
                    deck_over += 1
            if fr > worst:
                worst = fr; worst_at = (round(x, 2), round(z, 2))
    print(f"  {nome}: amostras={n} com contato={over} (centro sobre o tabuleiro: {deck_over}) "
          f"pior fracao={worst:.3f} em {worst_at}")

print("== C. Corpo projetado sobre a travessia (registro D7) ==")
for nome, xs in [("oeste", (-11.75, -2.2)), ("leste", (2.2, 11.75))]:
    areas = []
    x = xs[0]
    while (x - xs[1]) * (1 if xs[1] > xs[0] else -1) < 0:
        xi0, zi0 = cell(x - 0.70, 64.6)
        xi1, zi1 = cell(x + 0.70, 64.6 + 2.06)
        sub = world[zi0:zi1, xi0:xi1]
        areas.append(float((sub != CHAO).sum()) * CELL)
        x += 0.05 * (1 if xs[1] > xs[0] else -1)
    print(f"  {nome}: cobertura do corpo sobre nao-chao pintado: "
          f"media={np.mean(areas):.2f} m2, max={np.max(areas):.2f} m2 "
          f"(inclui o canteiro SOB o tabuleiro — ela passa por cima, na estrutura)")

print("== D. Vao sobre o canteiro pintado ==")
for (x0, x1, z0, z1) in DECKS:
    xi0, xi1 = cell(x0, z0)[0], cell(x1, z1)[0]
    zi0, zi1 = cell(x0, z0)[1], cell(x1, z1)[1]
    sub = world[zi0:zi1, xi0:xi1]
    veg_obj = float(((sub == 2) | (sub == 3)).sum()) * CELL
    print(f"  tabuleiro X[{x0},{x1}] Z[{z0},{z1}]: area total={(x1-x0)*(z1-z0):.2f} m2, "
          f"pintura VEG/OBJ sob o tabuleiro={veg_obj:.2f} m2")

print("== B2. Pes por segmento da rota (separacao honesta) ==")
SEGMENTS = {
    "oeste": [
        ("slot (58.8->embarque)", [(-11.6, 58.8), (-11.8, 60.0), (-11.75, 64.6)]),
        ("tabuleiro (embarque->desembarque)", [(-11.75, 64.6), (-8.0, 64.6), (-4.6, 64.6), (-2.2, 64.6)]),
        ("praca->bolso->portao", [(-2.2, 64.6), (0.0, 64.0), (0.0, 70.0)]),
    ],
    "leste": [
        ("slot (58.8->embarque)", [(11.6, 58.8), (11.8, 60.0), (11.75, 64.6)]),
        ("tabuleiro (embarque->desembarque)", [(11.75, 64.6), (8.0, 64.6), (4.6, 64.6), (2.2, 64.6)]),
        ("praca->bolso->portao", [(2.2, 64.6), (0.0, 64.0), (0.0, 70.0)]),
    ],
}
for lado, segs in SEGMENTS.items():
    for nome, pts in segs:
        worst = 0.0; over = 0; n = 0
        for (ax, az), (bx, bz) in zip(pts, pts[1:]):
            steps = max(1, int(max(abs(bx - ax), abs(bz - az)) / 0.05))
            for i in range(steps + 1):
                x = ax + (bx - ax) * i / steps; z = az + (bz - az) * i / steps
                fr = disc_nonfloor_frac(x, z)
                n += 1
                if fr > 0.001:
                    over += 1
                worst = max(worst, fr)
        print(f"  {lado} {nome}: amostras={n} com_contato={over} pior_fracao={worst:.3f}")

print("== E. Flood-fill do modelo (criterio do sim: expansao 0,36; grade 0,1 m; 8-conectividade) ==")
import re
LAY = "/home/hatch/workspace/projects/UNITY-YunaLegend/Assets/Scripts/Runtime/FlowerHouse/Core/Catalog/FlowerHouseLayout.cs"
src = open(LAY).read()
obs = []
for m in re.finditer(r'new FlowerHouseObstacleSpec\("([^"]+)",\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?', src):
    obs.append((float(m.group(2)), float(m.group(3)), float(m.group(4)), float(m.group(5))))
print(f"  obstaculos parseados do layout: {len(obs)}")

def flood(extra_block=None):
    from collections import deque
    step = 0.1; r = 0.36
    xs = np.arange(-12.6 + r, 12.6 - r + 1e-6, step)
    zs = np.arange(1.2 + r, 72.5 - r + 1e-6, step)
    nx, nz = len(xs), len(zs)
    blocked = np.zeros((nz, nx), dtype=bool)
    for (cx, cz, hw, hd) in obs:
        blocked |= (np.abs(xs[None, :] - cx) < hw + r) & (np.abs(zs[:, None] - cz) < hd + r)
    if extra_block is not None:
        (x0, x1, z0, z1) = extra_block
        blocked |= (xs[None, :] >= x0) & (xs[None, :] <= x1) & (zs[:, None] >= z0) & (zs[:, None] <= z1)
    def idx(x, z):
        return int(round((z - (1.2 + r)) / step)), int(round((x - (-12.6 + r)) / step))
    si, sj = idx(0.0, 3.4)
    seen = np.zeros_like(blocked); dq = deque([(si, sj)]); seen[si, sj] = True
    while dq:
        i, j = dq.popleft()
        for di in (-1, 0, 1):
            for dj in (-1, 0, 1):
                ii, jj = i + di, j + dj
                if 0 <= ii < nz and 0 <= jj < nx and not seen[ii, jj] and not blocked[ii, jj]:
                    seen[ii, jj] = True; dq.append((ii, jj))
    def reach(x, z):
        i, j = idx(x, z)
        return bool(seen[max(0, min(nz - 1, i)), max(0, min(nx - 1, j))])
    return reach(0.0, 64.0), reach(0.0, 70.0)

pocket, gate = flood()
print(f"  COM as passarelas: bolso (0,64) alcancavel={pocket}, portao (0,70) alcancavel={gate}")
pocket2, gate2 = flood(extra_block=(-12.3, -2.5, 63.4, 65.8))
pocket3, gate3 = flood(extra_block=(2.5, 12.3, 63.4, 65.8))
print(f"  SEM a faixa oeste (bloqueio extra na faixa): bolso={pocket2}, portao={gate2}")
print(f"  SEM a faixa leste (bloqueio extra na faixa): bolso={pocket3}, portao={gate3}")
print("  (v1 desta secao — grade 0,25 m, expansao 0,44, 4-conectividade — selava")
print("   ate COM as passarelas: criterio mais estrito que o do sim, descartado.)")
