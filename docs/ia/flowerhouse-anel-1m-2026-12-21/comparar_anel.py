#!/usr/bin/env python3
# Comparacao antes/depois do encolhimento do anel (-1,0 m/lado):
# mesma metrica de invasao (disco dos pes r = 0,44 m e projecao do
# corpo andando) sobre a banda lateral do anel, no estado anterior
# (mascara da auditoria do guardrail + segmentos garden_arc_* com a
# geometria pre-encolhimento, restaurada da tabela registrada) e no
# estado novo (painel do repo reclassificado + layout atual).
# Diagnostico adicional, nos dois estados: area de VEGETACAO pintada
# na banda de cada segmento fora de QUALQUER AABB de obstaculo
# (pintura que nenhum bloqueio cobre = risco real de invasao).
#
# Saida: comparacao_anel.json nesta pasta.

import importlib.util
import json
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
AUDIT = os.path.join(REPO, "docs", "ia",
                     "flowerhouse-audit-guardrail-2026-12-21")
MOCK = os.path.expanduser(
    "~/workspace/proactivity/canteiro-central-mock-2026-12-21")

CHAO, VEG, OBJ, AGUA, FUNDO = 1, 2, 3, 4, 5
STEP = 0.05
SOLID_R = 0.44

# Geometria pre-encolhimento dos garden_arc_* (cx, cz, hw, hd) --
# estado da arvore imediatamente antes desta integracao (a frente de
# remocao/selos nao tocou o anel); confere com o shrink log: face
# externa antiga = face nova + recuo (1,0 m; e_s1: 0,45 m).
OLD_ARC = {
    "garden_arc_e_s1": (4.825, 42.04, 0.475, 0.96),
    "garden_arc_e_s2": (5.475, 44.6, 1.125, 1.6),
    "garden_arc_e_s3": (6.025, 46.95, 1.675, 0.75),
    "garden_arc_e_s4": (6.775, 48.7, 2.425, 1.0),
    "garden_arc_e_s5": (6.925, 50.55, 2.575, 0.85),
    "garden_arc_e_s6": (6.625, 52.0, 2.275, 0.6),
    "garden_arc_e_s7": (6.325, 54.1, 1.975, 1.5),
    "garden_arc_e_s8": (7.425, 56.6, 3.075, 1.0),
    "garden_arc_e_s9": (7.725, 58.55, 3.375, 0.95),
    "garden_arc_w_s1": (-5.475, 44.485, 1.125, 1.715),
    "garden_arc_w_s2": (-6.025, 46.95, 1.675, 0.75),
    "garden_arc_w_s3": (-6.775, 48.7, 2.425, 1.0),
    "garden_arc_w_s4": (-6.925, 50.55, 2.575, 0.85),
    "garden_arc_w_s5": (-6.625, 52.0, 2.275, 0.6),
    "garden_arc_w_s6": (-6.325, 54.1, 1.975, 1.5),
    "garden_arc_w_s7": (-7.425, 56.6, 3.075, 1.0),
    "garden_arc_w_s8": (-7.725, 58.55, 3.375, 0.95),
}


def load_mod(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    mod = importlib.util.module_from_spec(spec)
    sys.modules[name] = mod
    spec.loader.exec_module(mod)
    return mod


an = load_mod("an", os.path.join(MOCK, "analisar_canteiro_central.py"))
au = load_mod("au", os.path.join(HERE, "auditar_anel.py"))


def band_metrics(world, doubt, obstacles, gx, gz):
    walk = an.walkable_grid(world, doubt, obstacles, gx, gz)
    flooded, _ = an.flood_from_start(walk, gx, gz)
    xs = gx + STEP / 2
    zs = gz + STEP / 2
    band = flooded & (np.abs(xs)[None, :] >= 4.35) \
        & (zs[:, None] >= 41.0) & (zs[:, None] <= 59.5)
    disc = au.disc_offsets(SOLID_R)
    body = au.body_offsets()
    rows = []
    for iz, ix in np.argwhere(band):
        rows.append((
            au.area_over(world, iz, ix, disc, (VEG,)),
            au.area_over(world, iz, ix, disc, (VEG, OBJ, AGUA, FUNDO)),
            au.area_over(world, iz, ix, body, (VEG,)),
            au.area_over(world, iz, ix, body, (VEG, OBJ, AGUA, FUNDO)),
            round(float(xs[ix]), 2), round(float(zs[iz]), 2)))
    def st(v):
        v = np.array(v) if v else np.array([0.0])
        return dict(max=round(float(v.max()), 4),
                    media=round(float(v.mean()), 4),
                    pct_acima_0_05=round(float(100 * (v > 0.05).mean()), 2),
                    pct_acima_0_15=round(float(100 * (v > 0.15).mean()), 2))
    return dict(
        centros=len(rows),
        disco_veg=st([r[0] for r in rows]),
        disco_naochao=st([r[1] for r in rows]),
        corpo_veg=st([r[2] for r in rows]),
        corpo_naochao=st([r[3] for r in rows]),
        piores_disco_veg=[dict(x=r[4], z=r[5], disco_veg=r[0])
                          for r in sorted(rows, key=lambda r: -r[0])[:5]])


def veg_uncovered(world, obstacles, gx, gz, segs):
    """m2 de VEG na banda de cada segmento fora de qualquer AABB."""
    xs = gx + STEP / 2
    zs = gz + STEP / 2
    GX, GZ = np.meshgrid(xs, zs)
    covered = np.zeros(world.shape, dtype=bool)
    for ob in obstacles:
        covered |= (np.abs(GX - ob["cx"]) <= ob["hw"]) \
            & (np.abs(GZ - ob["cz"]) <= ob["hd"])
    out = {}
    for s in segs:
        band = (GZ >= s["cz"] - s["hd"]) & (GZ <= s["cz"] + s["hd"]) \
            & (np.abs(GX) >= 4.35) & (np.abs(GX) <= 12.6)
        v = (world == VEG) & band & ~covered
        out[s["id"]] = round(float(v.sum()) * STEP * STEP, 3)
    return out


def main():
    obstacles_new, pois = an.parse_layout()
    segs_new = an.arc_segments(obstacles_new)
    obstacles_old = []
    for ob in obstacles_new:
        ob = dict(ob)
        if ob["id"] in OLD_ARC:
            ob["cx"], ob["cz"], ob["hw"], ob["hd"] = OLD_ARC[ob["id"]]
        obstacles_old.append(ob)
    segs_old = an.arc_segments(obstacles_old)

    # estado antigo: mascara da auditoria (pintura velha)
    world_o, gx, gz = an._sample_panels(an.PANELS)
    doubt_o, _, _ = an._sample_panels(an.DOUBT_PANELS)
    doubt_o = doubt_o > 0
    ev_o = an.evaluate(world_o, doubt_o, obstacles_old, pois, gx, gz,
                       segs_old)
    m_o = band_metrics(world_o, doubt_o, obstacles_old, gx, gz)
    veg_o = veg_uncovered(world_o, obstacles_old, gx, gz, segs_old)

    # estado novo: painel do repo reclassificado (pintura nova)
    cp = load_mod("cp", os.path.join(AUDIT, "classificar_paineis.py"))
    vc = load_mod("vc", os.path.join(MOCK, "verificar_candidata.py"))
    labels, doubt, stats, _ = cp.classify_panel(
        "jardim", cp.PANELS["jardim"])
    world_n, doubt_n, gx, gz = vc.sample_world(labels, doubt)
    ev_n = an.evaluate(world_n, doubt_n, obstacles_new, pois, gx, gz,
                       segs_new)
    m_n = band_metrics(world_n, doubt_n, obstacles_new, gx, gz)
    veg_n = veg_uncovered(world_n, obstacles_new, gx, gz, segs_new)

    out = dict(
        antes=dict(
            secoes_livres_m=ev_o["secoes_livres_m"],
            perfil_tipica_e=ev_o["perfil_livre"]["e"]["tipica_mediana_m"],
            perfil_tipica_w=ev_o["perfil_livre"]["w"]["tipica_mediana_m"],
            pois_alcancaveis=ev_o["pois_alcancaveis"],
            portao_dist_m=ev_o["portao_dist_m"],
            fronteira_norte_por_setor=ev_o["fronteira_norte_por_setor"],
            banda=m_o, veg_fora_de_aabb_m2=veg_o),
        depois=dict(
            secoes_livres_m=ev_n["secoes_livres_m"],
            perfil_tipica_e=ev_n["perfil_livre"]["e"]["tipica_mediana_m"],
            perfil_tipica_w=ev_n["perfil_livre"]["w"]["tipica_mediana_m"],
            pois_alcancaveis=ev_n["pois_alcancaveis"],
            portao_dist_m=ev_n["portao_dist_m"],
            fronteira_norte_por_setor=ev_n["fronteira_norte_por_setor"],
            banda=m_n, veg_fora_de_aabb_m2=veg_n))
    with open(os.path.join(HERE, "comparacao_anel.json"), "w",
              encoding="utf-8") as fh:
        json.dump(out, fh, ensure_ascii=False, indent=2)
    for nome, e in (("ANTES", out["antes"]), ("DEPOIS", out["depois"])):
        b = e["banda"]
        print(f"{nome}: tipica E {e['perfil_tipica_e']} W "
              f"{e['perfil_tipica_w']} | POIs {e['pois_alcancaveis']} "
              f"| portao {e['portao_dist_m']} | setores "
              f"{e['fronteira_norte_por_setor']}")
        print(f"  banda: centros {b['centros']} disco_veg "
              f"max {b['disco_veg']['max']} media {b['disco_veg']['media']} "
              f">0,05 {b['disco_veg']['pct_acima_0_05']}% "
              f">0,15 {b['disco_veg']['pct_acima_0_15']}% | corpo_veg "
              f"max {b['corpo_veg']['max']} media {b['corpo_veg']['media']}")
        print(f"  piores disco_veg: {b['piores_disco_veg']}")
        tot = sum(e["veg_fora_de_aabb_m2"].values())
        print(f"  VEG fora de AABB (soma das bandas): {tot:.3f} m2 | "
              f"por segmento: {e['veg_fora_de_aabb_m2']}")


if __name__ == "__main__":
    main()
