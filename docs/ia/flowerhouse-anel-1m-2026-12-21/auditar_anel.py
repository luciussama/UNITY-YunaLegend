#!/usr/bin/env python3
# Auditoria da area alterada pelo encolhimento do anel de canteiros
# (-1,0 m/lado; decisao de Sergio 2026-12-21 18:21, arte aprovada as
# 18:37) -- skill yuna-collision-boundary-audit aplicada a area da
# mudanca, sobre a pintura NOVA ja integrada ao painel do repo.
#
# Metodo (o mesmo da auditoria do guardrail, regra canonica 24):
#   - o painel do jardim do REPO (ja com a arte nova) e reclassificado
#     pelo classificador da auditoria (classificar_paineis.py); a casa
#     vem dos .npy da auditoria; mascara do mundo em grade de 0,05 m;
#   - layout parseado do FlowerHouseLayout.cs ATUAL (segmentos
#     garden_arc_* ja recuados);
#   - caminhavel = CHAO ou duvida, no retangulo jogavel, centro fora
#     de qualquer obstaculo expandido pelo raio dela (0,36 m);
#     flood-fill a partir da entrada (0, 3,4);
#   - larguras livres do anel pelo mesmo modelo do mock
#     (corridor_profile de analisar_canteiro_central);
#   - invasao na banda do anel: para cada centro inundado da banda
#     lateral (Z 41,0-59,5, |X| >= 4,35), area do DISCO DOS PES
#     (r = 0,44 m) e da PROJECAO DO CORPO andando (X +-0,70 m,
#     Z [0, +2,06 m]) sobre cada classe de nao-chao da mascara nova;
#   - diagnostico por banda: area de VEGETACAO pintada fora de
#     qualquer AABB de obstaculo (a mesma metrica, nos dois estados,
#     vive em comparar_anel.py).
#
# Saidas: resultado_anel.json + mapa_anel.png nesta pasta.

import importlib.util
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
AUDIT = os.path.join(REPO, "docs", "ia",
                     "flowerhouse-audit-guardrail-2026-12-21")
MOCK = os.path.expanduser(
    "~/workspace/proactivity/canteiro-central-mock-2026-12-21")
ART_DIR = os.path.join(
    REPO, "Assets", "Art", "FlowerHouse", "Resources", "FlowerHouse")

CHAO, VEG, OBJ, AGUA, FUNDO = 1, 2, 3, 4, 5
STEP = 0.05
SOLID_R = 0.44


def load_mod(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    mod = importlib.util.module_from_spec(spec)
    sys.modules[name] = mod
    spec.loader.exec_module(mod)
    return mod


an = load_mod("an", os.path.join(MOCK, "analisar_canteiro_central.py"))
vc = load_mod("vc", os.path.join(MOCK, "verificar_candidata.py"))
cp = load_mod("cp", os.path.join(AUDIT, "classificar_paineis.py"))


def disc_offsets(r):
    offs = []
    n = int(np.ceil(r / STEP))
    for dz in range(-n, n + 1):
        for dx in range(-n, n + 1):
            if (dx * STEP) ** 2 + (dz * STEP) ** 2 <= r * r + 1e-9:
                offs.append((dz, dx))
    return offs


def body_offsets():
    # andando: X +-0,70 m, Z [0, +2,06 m] a partir dos pes (pior caso
    # olhando para o norte, o mesmo da auditoria do guardrail)
    offs = []
    for dz in range(0, int(2.06 / STEP) + 1):
        for dx in range(-int(0.70 / STEP), int(0.70 / STEP) + 1):
            offs.append((dz, dx))
    return offs


def area_over(world, iz, ix, offs, classes):
    cnt = 0
    for dz, dx in offs:
        z, x = iz + dz, ix + dx
        if 0 <= z < world.shape[0] and 0 <= x < world.shape[1]:
            if world[z, x] in classes:
                cnt += 1
    return cnt * STEP * STEP


def main():
    # ---- 1. classifica o painel NOVO do repo (jardim) ---------------
    labels, doubt, stats, _ = cp.classify_panel(
        "jardim", cp.PANELS["jardim"])
    print("painel do repo classificado:", stats["classes_px"],
          "duvida_px:", stats["duvida_px"])
    world, doubt_w, gx, gz = vc.sample_world(labels, doubt)

    # ---- 2. layout atual + flood-fill -------------------------------
    obstacles, pois = an.parse_layout()
    segs = an.arc_segments(obstacles)
    assert len(segs) == 17, len(segs)
    ev = an.evaluate(world, doubt_w, obstacles, pois, gx, gz, segs)
    walk = an.walkable_grid(world, doubt_w, obstacles, gx, gz)
    flooded, _ = an.flood_from_start(walk, gx, gz)

    # ---- 3. invasao na banda do anel --------------------------------
    disc = disc_offsets(SOLID_R)
    body = body_offsets()
    xs = gx + STEP / 2
    zs = gz + STEP / 2
    band = flooded & (np.abs(xs)[None, :] >= 4.35) \
        & (zs[:, None] >= 41.0) & (zs[:, None] <= 59.5)
    centers = np.argwhere(band)
    rows = []
    for iz, ix in centers:
        rows.append(dict(
            x=round(float(xs[ix]), 2), z=round(float(zs[iz]), 2),
            disco_veg=round(area_over(world, iz, ix, disc, (VEG,)), 4),
            disco_naochao=round(area_over(
                world, iz, ix, disc, (VEG, OBJ, AGUA, FUNDO)), 4),
            corpo_veg=round(area_over(world, iz, ix, body, (VEG,)), 4),
            corpo_naochao=round(area_over(
                world, iz, ix, body, (VEG, OBJ, AGUA, FUNDO)), 4)))
    def stats_for(key):
        v = np.array([r[key] for r in rows]) if rows else np.array([0.0])
        return dict(max=round(float(v.max()), 4),
                    media=round(float(v.mean()), 4),
                    pct_acima_0_05=round(
                        float(100.0 * (v > 0.05).mean()), 2),
                    pct_acima_0_15=round(
                        float(100.0 * (v > 0.15).mean()), 2))
    piores = sorted(rows, key=lambda r: -r["disco_veg"])[:10]
    anel = dict(
        centros=len(rows),
        disco_veg=stats_for("disco_veg"),
        disco_naochao=stats_for("disco_naochao"),
        corpo_veg=stats_for("corpo_veg"),
        corpo_naochao=stats_for("corpo_naochao"),
        piores_disco_veg=piores)

    # ---- 4. VEG pintada fora de qualquer AABB, por banda ------------
    # Diagnostico bem-definido (substitui uma tentativa de medir a
    # borda pintada por corrida de VEG a partir da ancora, que
    # atravessava massas vizinhas -- lobulo do terraco, sebe -- e foi
    # descartada): area de VEGETACAO na banda de Z de cada segmento,
    # |X| em [4,35, 12,6], fora de TODOS os AABBs de obstaculo. Inclui
    # franjas de outras massas da banda (lobulo, sebe) -- e a mesma
    # metrica nos dois estados em comparar_anel.py.
    GX, GZ = np.meshgrid(xs, zs)
    covered = np.zeros(world.shape, dtype=bool)
    for ob in obstacles:
        covered |= (np.abs(GX - ob["cx"]) <= ob["hw"]) \
            & (np.abs(GZ - ob["cz"]) <= ob["hd"])
    margem = []
    for s in sorted(segs, key=lambda s: (s["side"], s["cz"])):
        band = (GZ >= s["cz"] - s["hd"]) & (GZ <= s["cz"] + s["hd"]) \
            & (np.abs(GX) >= 4.35) & (np.abs(GX) <= 12.6)
        v = (world == VEG) & band & ~covered
        margem.append(dict(
            id=s["id"], z_de=round(s["cz"] - s["hd"], 2),
            z_ate=round(s["cz"] + s["hd"], 2),
            veg_fora_de_aabb_m2=round(float(v.sum()) * STEP * STEP, 3)))

    # ---- 5. mapa -----------------------------------------------------
    art = Image.open(os.path.join(
        ART_DIR, "flower_house_garden_2d.png")).convert("RGB")
    W, H = art.size
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(ov)
    for iz, z in enumerate(gz):
        wz = z + STEP / 2
        if wz < 28.0:
            continue
        py = int((75.0 - wz) / 47.0 * H)
        for ix in np.where(flooded[iz])[0]:
            px = int((xs[ix] + 15.6) / 31.2 * W)
            dr.point((px, py), fill=(40, 220, 90, 130))
    for s in segs:
        x0 = (s["cx"] - s["hw"] + 15.6) / 31.2 * W
        x1 = (s["cx"] + s["hw"] + 15.6) / 31.2 * W
        y0 = (75.0 - (s["cz"] + s["hd"])) / 47.0 * H
        y1 = (75.0 - (s["cz"] - s["hd"])) / 47.0 * H
        dr.rectangle((x0, y0, x1, y1), outline=(255, 60, 60, 255))
    Image.alpha_composite(art.convert("RGBA"), ov).convert(
        "RGB").save(os.path.join(HERE, "mapa_anel.png"))

    out = dict(
        larguras_finais=ev["perfil_livre"],
        secoes_livres_m=ev["secoes_livres_m"],
        pois_alcancaveis=ev["pois_alcancaveis"],
        pois=ev["pois"],
        portao_dist_m=ev["portao_dist_m"],
        portao_alcancavel=ev["portao_alcancavel"],
        fronteira_norte_por_setor=ev["fronteira_norte_por_setor"],
        area_inundada_m2=ev["area_inundada_m2"],
        anel_invasao=anel,
        veg_fora_de_aabb_por_segmento=margem)
    with open(os.path.join(HERE, "resultado_anel.json"), "w",
              encoding="utf-8") as fh:
        json.dump(out, fh, ensure_ascii=False, indent=2)
    print(json.dumps({k: out[k] for k in (
        "secoes_livres_m", "pois_alcancaveis", "portao_dist_m",
        "portao_alcancavel", "fronteira_norte_por_setor",
        "area_inundada_m2")}, ensure_ascii=False))
    print("anel:", json.dumps(anel, ensure_ascii=False)[:600])
    print("VEG fora de AABB por banda:",
          {m["id"]: m["veg_fora_de_aabb_m2"] for m in margem})


if __name__ == "__main__":
    main()
