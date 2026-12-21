#!/usr/bin/env python3
# Varredura absoluta "nada de subir na parede" — FlowerHouse
# (ordem de Sergio, 2026-12-21 17:52 -03, diario #3417/#3418):
# "Elimine completa e absolutamente, tanto da parte verde quanto
# vermelha, subir naquela parede. Nada de subir na parede — segue
# o contorno do chao."
#
# Metodo (o mesmo da auditoria do guardrail, regra canonica 24, e
# da analise de alcancabilidade pos-remocao):
#   - mascara do mundo reconstruida dos paineis classificados
#     (mask_casa_classes.npy / mask_jardim_classes.npy, painel do
#     jardim vence em Z >= 28) SEM a sobreposicao dos tabuleiros
#     das passarelas (revogadas); grade de 0,05 m;
#   - CONJUNTO A (modelo da mascara): centros caminhaveis = celula
#     CHAO (classe 1) OU celula de DUVIDA do classificador, dentro
#     do retangulo jogavel e fora de qualquer obstaculo do layout
#     atual expandido pelo raio dela (0,36 m) — TODOS os
#     componentes (o inundado a partir da entrada E os isolados:
#     o isolado de hoje pode ser conectado amanha, e a ordem dele
#     cobre verde e vermelho);
#   - CONJUNTO B (modelo so-layout, metrica C da auditoria):
#     centros na grade dentro dos limites encolhidos por
#     0,44+0,35 m e fora de (obstaculos + regioes de nao-chao)
#     expandidos por 0,44 m — controle para posicoes que o layout
#     puro alcanca mas o conjunto A nao reivindica;
#   - em cada posicao, mede-se a area (m2) do DISCO DOS PES
#     (r = 0,44 m, o disco solido da auditoria) e da PROJECAO DO
#     CORPO (billboard 55 graus: andar X +-0,70 m, Z [0, +2,06 m];
#     admirar X +-0,77 m, Z [0, +2,17 m]) sobre cada classe de
#     nao-chao da mascara: 2 VEGETACAO (sebe/folhagem), 3 OBJETO
#     (silhuetas de estruturas: trelica, arco, postes, fonte,
#     moveis), 4 AGUA, 5 FUNDO (cenario: fundo ilustrado da
#     trelica ao norte do portao e fora do retangulo jogavel).
#     "Parede/cenario vertical" = classes 3 e 5, mais a sebe
#     (classe 2) nas zonas de parede (slots D1, faixa do fundo,
#     bordas do contorno).
#
# Saidas: resultado_parede.json (medidas completas por componente
# e zona) + piores_posicoes.csv.

import csv
import json
import os
import re

import numpy as np
from scipy import ndimage
from scipy.signal import fftconvolve

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
AUDIT = os.path.join(REPO, "docs", "ia", "flowerhouse-audit-guardrail-2026-12-21")
LAYOUT_CS = os.path.join(
    REPO, "Assets", "Scripts", "Runtime", "FlowerHouse", "Core",
    "Catalog", "FlowerHouseLayout.cs")

CHAO, VEG, OBJ, AGUA, FUNDO = 1, 2, 3, 4, 5
GIRL_RADIUS = 0.36
SOLID_R = 0.44
GIRL_START = (0.0, 3.4)
STEP = 0.05
WORLD_W = 31.2
PLAY = (-12.6, 12.6, 1.2, 72.5)

PANELS = {
    "casa":   dict(npy="mask_casa_classes.npy",   W=2732, H=4096,
                   zmax=39.4, depth=42.4),
    "jardim": dict(npy="mask_jardim_classes.npy", W=1296, H=1952,
                   zmax=75.0, depth=47.0),
}
DOUBT_PANELS = {
    "casa":   dict(npy="mask_casa_duvidas.npy",   W=2732, H=4096,
                   zmax=39.4, depth=42.4),
    "jardim": dict(npy="mask_jardim_duvidas.npy", W=1296, H=1952,
                   zmax=75.0, depth=47.0),
}


def _sample_panels(panel_cfgs, folder):
    grids = {}
    gx = np.arange(-15.6, 15.6, STEP)
    gz = np.arange(-3.0, 75.0, STEP)
    for name, cfg in panel_cfgs.items():
        grids[name] = (np.load(os.path.join(folder, cfg["npy"])), cfg)
    out = np.zeros((len(gz), len(gx)), dtype=np.uint8)
    for iz, z in enumerate(gz):
        name = "jardim" if z >= 28.0 else "casa"
        labels, cfg = grids[name]
        wz = z + STEP / 2
        py = int((cfg["zmax"] - wz) / cfg["depth"] * cfg["H"])
        row = labels[min(max(py, 0), cfg["H"] - 1)]
        pxs = ((gx + STEP / 2 + WORLD_W / 2) / WORLD_W * cfg["W"]).astype(int)
        out[iz] = row[np.clip(pxs, 0, cfg["W"] - 1)]
    return out, gx, gz


# ----------------------------------------------------------------- layout
SPEC_RE = re.compile(
    r'new FlowerHouseObstacleSpec\("([^"]+)",\s*(-?[\d.]+)f,\s*(-?[\d.]+)f,'
    r'\s*(-?[\d.]+)f,\s*(-?[\d.]+)f,\s*(-?[\d.]+)f,([^)]*)\)')
POI_RE = re.compile(
    r'new FlowerPoiSpec\("([^"]+)",\s*(-?[\d.]+)f,\s*(-?[\d.]+)f,'
    r'\s*FlowerRarity\.\w+(?:,\s*standRadius:\s*([\d.]+)f)?')


def _section(lines, start_marker, end_marker):
    out, inside = [], False
    for ln in lines:
        if start_marker in ln:
            inside = True
        if inside:
            out.append(ln)
        if inside and end_marker in ln:
            break
    return "".join(out)


def parse_layout():
    with open(LAYOUT_CS, encoding="utf-8") as fh:
        lines = fh.readlines()
    obs_txt = _section(lines, "var obstacles = new List<FlowerHouseObstacleSpec>",
                       "var pois = new List<FlowerPoiSpec>")
    poi_txt = _section(lines, "var pois = new List<FlowerPoiSpec>",
                       "var nonFloorRegions = new List<FlowerHouseObstacleSpec>")
    reg_txt = _section(lines, "var nonFloorRegions = new List<FlowerHouseObstacleSpec>",
                       "return new FlowerHouseLayout(")

    def specs(txt):
        out = []
        for m in SPEC_RE.finditer(txt):
            out.append(dict(
                id=m.group(1), cx=float(m.group(2)), cz=float(m.group(3)),
                hw=float(m.group(4)), hd=float(m.group(5)),
                veg="isVegetation: true" in m.group(6)))
        return out

    obstacles = specs(obs_txt)
    regions = specs(reg_txt)
    pois = [dict(id=m.group(1), x=float(m.group(2)), z=float(m.group(3)),
                 stand_radius=float(m.group(4)) if m.group(4) else 1.0)
            for m in POI_RE.finditer(poi_txt)]
    return obstacles, regions, pois


# ------------------------------------------------------------------ zonas
def zone_of(x, z):
    ax = abs(x)
    if z < 28.0:
        return "casa"
    if 57.3 <= z <= 68.6 and 10.4 <= ax <= 12.6:
        return "slot_D1"
    if z >= 68.6:
        return "faixa_fundo_portao"
    if 54.5 <= z < 68.6 and ax <= 3.6:
        return "bolso_norte"
    if 54.5 <= z < 57.3 and ax >= 9.0:
        return "volta_hortensias"
    if 28.0 <= z < 41.0:
        return "terraco"
    if ax >= 11.0 and 41.0 <= z < 57.3:
        return "anel_borda_muro"
    if ax < 4.6 and 41.0 <= z < 54.5:
        return "vao_sul_fonte"
    return "anel_fonte"


WALL_ZONES = {"slot_D1", "faixa_fundo_portao", "anel_borda_muro"}


def main():
    world, gx, gz = _sample_panels(PANELS, AUDIT)
    doubt, _, _ = _sample_panels(DOUBT_PANELS, AUDIT)
    doubt = doubt > 0
    obstacles, regions, pois = parse_layout()
    print(f"obstaculos={len(obstacles)} regioes={len(regions)} pois={len(pois)}")
    assert len(pois) == 20

    GX, GZ = np.meshgrid(gx + STEP / 2, gz + STEP / 2)
    playable = (GX >= PLAY[0]) & (GX <= PLAY[1]) & (GZ >= PLAY[2]) & (GZ <= PLAY[3])

    def blocked_by(specs, expand):
        b = np.zeros(world.shape, dtype=bool)
        for ob in specs:
            b |= ((np.abs(GX - ob["cx"]) <= ob["hw"] + expand)
                  & (np.abs(GZ - ob["cz"]) <= ob["hd"] + expand))
        return b

    # ---------------- Conjunto A: modelo da mascara, todos os componentes
    walk_a = ((world == CHAO) | doubt) & playable & ~blocked_by(obstacles, GIRL_RADIUS)
    walk_a2 = ((world == CHAO) | doubt) & playable & ~blocked_by(
        obstacles + regions, GIRL_RADIUS)
    print("conjunto A (so obstaculos) celulas:", int(walk_a.sum()),
          "| com regioes:", int(walk_a2.sum()))

    structure = np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]])
    labels, ncomp = ndimage.label(walk_a, structure=structure)
    siz, six = (int(round((GIRL_START[1] - gz[0]) / STEP)),
                int(round((GIRL_START[0] - gx[0]) / STEP)))
    start_label = labels[siz, six]
    assert start_label > 0
    sizes = ndimage.sum_labels(walk_a, labels, index=np.arange(1, ncomp + 1))
    comps = []
    for idx in np.argsort(sizes)[::-1]:
        cells = int(sizes[idx])
        if cells < 20:
            break
        comp = labels == (idx + 1)
        czs, cxs = np.where(comp)
        comps.append(dict(
            label=int(idx + 1), inundado=bool(idx + 1 == start_label),
            celulas=cells, area_m2=round(cells * STEP * STEP, 2),
            x_range=[round(float(gx[cxs.min()]), 2), round(float(gx[cxs.max()]), 2)],
            z_range=[round(float(gz[czs.min()]), 2), round(float(gz[czs.max()]), 2)],
            celulas_chao=int((world[comp] == CHAO).sum()),
            celulas_duvida=int((doubt[comp]).sum())))
    print("componentes A:", json.dumps(comps, ensure_ascii=False))

    # ---------------- Conjunto B: modelo so-layout (metrica C da auditoria)
    inset = SOLID_R + 0.35
    walk_b = (GX >= PLAY[0] + inset) & (GX <= PLAY[1] - inset) \
        & (GZ >= PLAY[2] + inset) & (GZ <= PLAY[3] - inset) \
        & ~blocked_by(obstacles + regions, SOLID_R)
    print("conjunto B celulas:", int(walk_b.sum()))

    # ---------------- medidas de sobreposicao por classe
    CELL = STEP * STEP
    r_cells = int(SOLID_R / STEP)
    yy, xx = np.mgrid[-r_cells:r_cells + 1, -r_cells:r_cells + 1]
    disc_kernel = (((xx * STEP) ** 2 + (yy * STEP) ** 2) <= SOLID_R ** 2).astype(np.float32)

    disc_maps = {}
    sat = {}
    for cls in (VEG, OBJ, AGUA, FUNDO):
        m = (world == cls)
        disc_maps[cls] = fftconvolve(m.astype(np.float32), disc_kernel,
                                     mode="same") * CELL
        s = np.zeros((m.shape[0] + 1, m.shape[1] + 1), dtype=np.int64)
        s[1:, 1:] = np.cumsum(np.cumsum(m.astype(np.int64), axis=0), axis=1)
        sat[cls] = s

    def rect_area(cls, iz, ix, hw_m, north_m):
        # retangulo X [cx-hw, cx+hw], Z [cz, cz+north] em celulas
        ix0 = int(round((gx[ix] - hw_m - gx[0]) / STEP))
        ix1 = int(round((gx[ix] + hw_m - gx[0]) / STEP))
        iz0 = iz
        iz1 = int(round((gz[iz] + north_m - gz[0]) / STEP))
        ix0 = min(max(ix0, 0), world.shape[1])
        ix1 = min(max(ix1, 0), world.shape[1])
        iz0 = min(max(iz0, 0), world.shape[0])
        iz1 = min(max(iz1, 0), world.shape[0])
        if ix1 <= ix0 or iz1 <= iz0:
            return 0.0
        s = sat[cls]
        return float(s[iz1, ix1] - s[iz0, ix1] - s[iz1, ix0] + s[iz0, ix0]) * CELL

    def measure(mask, nome):
        izs, ixs = np.where(mask)
        rows = []
        for iz, ix in zip(izs, ixs):
            x, z = float(gx[ix] + STEP / 2), float(gz[iz] + STEP / 2)
            row = dict(x=round(x, 2), z=round(z, 2), zone=zone_of(x, z),
                       comp=int(labels[iz, ix]) if nome == "A" else 0)
            for cls, nm in ((VEG, "veg"), (OBJ, "obj"), (AGUA, "agua"), (FUNDO, "fundo")):
                row[f"disco_{nm}"] = round(float(disc_maps[cls][iz, ix]), 4)
                row[f"corpo_{nm}"] = round(rect_area(cls, iz, ix, 0.70, 2.06), 4)
                row[f"admire_{nm}"] = round(rect_area(cls, iz, ix, 0.77, 2.17), 4)
            rows.append(row)
        return rows

    rows_a = measure(walk_a, "A")
    rows_b = measure(walk_b & ~walk_a, "B")  # so o que B tem e A nao tem
    print(f"posicoes A={len(rows_a)} B\\A={len(rows_b)}")

    with open(os.path.join(HERE, "piores_posicoes.csv"), "w", newline="",
              encoding="utf-8") as fh:
        wtr = csv.DictWriter(fh, fieldnames=["conjunto"] + list(rows_a[0].keys()))
        wtr.writeheader()
        for r in rows_a:
            wtr.writerow(dict(conjunto="A", **r))
        for r in rows_b:
            wtr.writerow(dict(conjunto="B", **r))

    # ---------------- agregacao por componente x zona (conjunto A)
    comp_name = {}
    for c in comps:
        comp_name[c["label"]] = "inundado" if c["inundado"] else \
            f"isolado_{c['x_range'][0]}_{c['z_range'][0]}"

    def agg(rows, filtro_comp=None):
        out = {}
        for r in rows:
            if filtro_comp is not None and comp_name.get(r["comp"]) != filtro_comp:
                continue
            key = (comp_name.get(r["comp"], "?"), r["zone"])
            a = out.setdefault(key, dict(
                posicoes=0, disco_fundo_max=0.0, disco_fundo_n=0,
                disco_obj_max=0.0, disco_obj_n=0, disco_veg_max=0.0,
                disco_veg_n=0, disco_agua_max=0.0,
                corpo_fundo_max=0.0, corpo_fundo_n=0,
                corpo_obj_max=0.0, corpo_veg_max=0.0,
                admire_fundo_max=0.0, admire_obj_max=0.0,
                admire_veg_max=0.0, piores=[]))
            a["posicoes"] += 1
            for nm in ("fundo", "obj", "veg"):
                a[f"disco_{nm}_max"] = max(a[f"disco_{nm}_max"], r[f"disco_{nm}"])
                if r[f"disco_{nm}"] > 0.01:
                    a[f"disco_{nm}_n"] += 1
                a[f"corpo_{nm}_max"] = max(a[f"corpo_{nm}_max"], r[f"corpo_{nm}"])
                a[f"admire_{nm}_max"] = max(a[f"admire_{nm}_max"], r[f"admire_{nm}"])
            a["disco_agua_max"] = max(a["disco_agua_max"], r["disco_agua"])
            if r["corpo_fundo"] > 0.01:
                a["corpo_fundo_n"] += 1
            wall = r["disco_fundo"] + r["disco_obj"] + (
                r["disco_veg"] if r["zone"] in WALL_ZONES else 0.0)
            a["piores"].append((round(wall, 4), r["x"], r["z"],
                                r["disco_fundo"], r["disco_obj"], r["disco_veg"],
                                r["corpo_fundo"], r["corpo_obj"], r["corpo_veg"]))
        for a in out.values():
            a["piores"] = sorted(a["piores"], reverse=True)[:6]
        return {f"{k[0]}|{k[1]}": v for k, v in sorted(out.items())}

    result = dict(
        metodo="conjunto A: centros em celula CHAO/duvida, jogavel, fora de "
               "obstaculos+0,36 (todos os componentes); conjunto B: modelo "
               "so-layout da auditoria (limites -0,79, obstaculos+regioes+0,44) "
               "menos A. Disco r=0,44; corpo andar +-0,70/+2,06; admirar "
               "+-0,77/+2,17. Classes: 2 VEG, 3 OBJ, 4 AGUA, 5 FUNDO.",
        componentes=comps,
        conjunto_b_extra_posicoes=len(rows_b),
        agregado_a=agg(rows_a),
        agregado_b_fora_de_a=None)

    # Agregado do excedente de B: onde o layout puro alcanca e A nao
    if rows_b:
        agg_b = {}
        for r in rows_b:
            key = r["zone"]
            a = agg_b.setdefault(key, dict(
                posicoes=0, disco_fundo_max=0.0, disco_obj_max=0.0,
                disco_veg_max=0.0, corpo_fundo_max=0.0, piores=[]))
            a["posicoes"] += 1
            for nm in ("fundo", "obj", "veg"):
                a[f"disco_{nm}_max"] = max(a[f"disco_{nm}_max"], r[f"disco_{nm}"])
            a["corpo_fundo_max"] = max(a["corpo_fundo_max"], r["corpo_fundo"])
            wall = r["disco_fundo"] + r["disco_obj"]
            a["piores"].append((round(wall, 4), r["x"], r["z"],
                                r["disco_fundo"], r["disco_obj"], r["disco_veg"]))
        for a in agg_b.values():
            a["piores"] = sorted(a["piores"], reverse=True)[:6]
        result["agregado_b_fora_de_a"] = agg_b

    with open(os.path.join(HERE, "resultado_parede.json"), "w",
              encoding="utf-8") as fh:
        json.dump(result, fh, ensure_ascii=False, indent=2)

    # Resumo legivel
    print("\n=== AGREGADO A (componente | zona) ===")
    for k, a in result["agregado_a"].items():
        print(f"{k}: n={a['posicoes']} discoFUNDO max={a['disco_fundo_max']} "
              f"(n>0,01={a['disco_fundo_n']}) discoOBJ max={a['disco_obj_max']} "
              f"(n>0,01={a['disco_obj_n']}) discoVEG max={a['disco_veg_max']} "
              f"(n>0,01={a['disco_veg_n']}) corpoFUNDO max={a['corpo_fundo_max']} "
              f"corpoOBJ max={a['corpo_obj_max']} corpoVEG max={a['corpo_veg_max']}")
        for p in a["piores"][:3]:
            if p[0] > 0:
                print(f"    pior parede: {p}")
    if result["agregado_b_fora_de_a"]:
        print("\n=== EXCEDENTE B (layout puro fora de A) ===")
        for k, a in result["agregado_b_fora_de_a"].items():
            print(f"{k}: n={a['posicoes']} discoFUNDO max={a['disco_fundo_max']} "
                  f"discoOBJ max={a['disco_obj_max']} discoVEG max={a['disco_veg_max']}")
            for p in a["piores"][:3]:
                if p[0] > 0:
                    print(f"    pior parede: {p}")


if __name__ == "__main__":
    main()
