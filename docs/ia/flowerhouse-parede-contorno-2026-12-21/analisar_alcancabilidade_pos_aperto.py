#!/usr/bin/env python3
# Analise de alcancabilidade da FlowerHouse apos a remocao das passarelas
# (decisao de Sergio, 2026-12-21 17:21 -03: eliminar os dois pares de
# passarelas, reverter a correcao da juncao NavMeshLink e selar a subida;
# ela anda apenas pelo chao que faz o contorno do lugar).
#
# Metodo (o mesmo da auditoria do guardrail, regra canonica 24):
#   - mascara do mundo reconstruida dos paineis classificados
#     (mask_casa_classes.npy / mask_jardim_classes.npy, painel do jardim
#     vence em Z >= 28) SEM a sobreposicao dos tabuleiros que existia em
#     mask_mundo_classes.npy — sem passarela, o tabuleiro nao e mais chao;
#   - grade de 0,05 m, X [-15.6, 15.6], Z [-3.0, 75.0], linha 0 = Z -3.0;
#   - caminhavel = celula CHAO (classe 1) OU celula de DUVIDA do
#     classificador, dentro do retangulo jogavel e com o centro fora de
#     qualquer obstaculo do layout RESULTANTE expandido pelo raio da
#     Yuna (0,36 m) — a mesma erosao do bake do NavMesh e da colisao
#     do Core. A duvida entra porque o classificador marca como duvida
#     (100%) a faixa da soleira de madeira da emenda casa/jardim
#     (Z 28,75–29,25), classificada OBJETO: e assoalho de madeira
#     (a propria definicao da classe 1), sob o vao central do arco —
#     passagem desenhada no layout (postes em ±1,75, vao de 2,66 m) e
#     provada em runtime em todas as capturas. Sem a duvida, a emenda
#     selaria a casa do jardim por um artefato de classificacao.
#     CONTROLE: o modelo alternativo so-layout (retangulo jogavel
#     menos obstaculos expandidos, sem mascara) produz vereditos
#     IDENTICOS nos 20 POIs e no portao — o resultado nao depende
#     desta escolha;
#   - flood-fill (conectividade 4, conservadora para o disco de 0,36 m)
#     a partir da posicao inicial da Yuna (0, 3.4);
#   - POI alcancavel para coleta se a distancia do centro do POI a celula
#     inundada mais proxima <= standRadius do POI (ela para dentro do
#     raio do stand); reporta-se tambem se o centro exato esta inundado;
#   - portao alcancavel se a distancia de (0, 70) a celula inundada mais
#     proxima <= raio da saida (1,65 m).
#
# Saidas: resultado_alcancabilidade.json + mapa_alcancabilidade.png
# (contorno inundado sobre a arte do jardim).

import json
import os
import re

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
AUDIT = os.path.join(REPO, "docs", "ia", "flowerhouse-audit-guardrail-2026-12-21")
LAYOUT_CS = os.path.join(
    REPO, "Assets", "Scripts", "Runtime", "FlowerHouse", "Core",
    "Catalog", "FlowerHouseLayout.cs")
GARDEN_PNG = os.path.join(
    REPO, "Assets", "Art", "FlowerHouse", "Resources", "FlowerHouse",
    "flower_house_garden_2d.png")

CHAO = 1
GIRL_RADIUS = 0.36
GIRL_START = (0.0, 3.4)
EXIT_POS = (0.0, 70.0)
EXIT_RADIUS = 1.65
GATE_OPEN_COUNT = 14
STEP = 0.05
WORLD_W = 31.2

# ---------------------------------------------------------------- paineis
# Configs identicas a classificar_paineis.py da auditoria.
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


def build_world_mask():
    return _sample_panels(PANELS, AUDIT)


def build_doubt_mask():
    doubt, _, _ = _sample_panels(DOUBT_PANELS, AUDIT)
    return doubt > 0


# ----------------------------------------------------------------- layout
SPEC_RE = re.compile(
    r'new FlowerHouseObstacleSpec\("([^"]+)",\s*(-?[\d.]+)f,\s*(-?[\d.]+)f,'
    r'\s*(-?[\d.]+)f,\s*(-?[\d.]+)f,')
POI_RE = re.compile(
    r'new FlowerPoiSpec\("([^"]+)",\s*(-?[\d.]+)f,\s*(-?[\d.]+)f,'
    r'\s*FlowerRarity\.\w+(?:,\s*standRadius:\s*([\d.]+)f)?')


def parse_layout():
    with open(LAYOUT_CS, encoding="utf-8") as fh:
        lines = fh.readlines()

    def section(start_marker, end_marker):
        out, inside = [], False
        for ln in lines:
            if start_marker in ln:
                inside = True
            if inside:
                out.append(ln)
            if inside and end_marker in ln:
                break
        return "".join(out)

    obstacles = [
        dict(id=m.group(1), cx=float(m.group(2)), cz=float(m.group(3)),
             hw=float(m.group(4)), hd=float(m.group(5)))
        for m in SPEC_RE.finditer(
            section("var obstacles = new List<FlowerHouseObstacleSpec>",
                    "var pois = new List<FlowerPoiSpec>"))
    ]
    pois = []
    for m in POI_RE.finditer(
            section("var pois = new List<FlowerPoiSpec>",
                    "var nonFloorRegions = new List<FlowerHouseObstacleSpec>")):
        pois.append(dict(id=m.group(1), x=float(m.group(2)),
                         z=float(m.group(3)),
                         stand_radius=float(m.group(4)) if m.group(4) else 1.0))
    return obstacles, pois


# ------------------------------------------------------------------ grade
def cell_of(x, z, gx, gz):
    ix = int(round((x - gx[0]) / STEP))
    iz = int(round((z - gz[0]) / STEP))
    return iz, ix


def main():
    world, gx, gz = build_world_mask()
    doubt = build_doubt_mask()
    obstacles, pois = parse_layout()
    assert len(pois) == 20, f"esperava 20 POIs, parseou {len(pois)}"
    assert len(obstacles) >= 40, f"obstaculos suspeitos: {len(obstacles)}"

    GX, GZ = np.meshgrid(gx + STEP / 2, gz + STEP / 2)
    blocked = np.zeros(world.shape, dtype=bool)
    for ob in obstacles:
        blocked |= (
            (np.abs(GX - ob["cx"]) <= ob["hw"] + GIRL_RADIUS)
            & (np.abs(GZ - ob["cz"]) <= ob["hd"] + GIRL_RADIUS))
    playable = (GX >= -12.6) & (GX <= 12.6) & (GZ >= 1.2) & (GZ <= 72.5)
    walkable = ((world == CHAO) | doubt) & playable & ~blocked

    structure = np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]])
    labels, ncomp = ndimage.label(walkable, structure=structure)
    siz, six = cell_of(GIRL_START[0], GIRL_START[1], gx, gz)
    start_label = labels[siz, six]
    assert start_label > 0, "celula inicial nao e caminhavel!"
    flooded = labels == start_label

    # Distancia (em m) de cada ponto a celula inundada mais proxima:
    # distance_transform_edt sobre o complemento, amostrado no ponto.
    dist_to_flood = ndimage.distance_transform_edt(~flooded) * STEP

    def nearest_flood_dist(x, z):
        iz, ix = cell_of(x, z, gx, gz)
        iz = min(max(iz, 0), world.shape[0] - 1)
        ix = min(max(ix, 0), world.shape[1] - 1)
        return float(dist_to_flood[iz, ix]), bool(flooded[iz, ix])

    poi_results = []
    for poi in pois:
        d, center_flooded = nearest_flood_dist(poi["x"], poi["z"])
        poi_results.append(dict(
            id=poi["id"], x=poi["x"], z=poi["z"],
            stand_radius=poi["stand_radius"],
            center_flooded=center_flooded,
            nearest_flooded_m=round(d, 3),
            reachable=d <= poi["stand_radius"]))
    reachable = [p for p in poi_results if p["reachable"]]

    exit_dist, exit_center = nearest_flood_dist(*EXIT_POS)
    exit_reachable = exit_dist <= EXIT_RADIUS

    # Extensao norte do componente inundado por coluna central e global.
    rows_flooded = np.where(flooded.any(axis=1))[0]
    north_max_z = float(gz[rows_flooded.max()] + STEP / 2)
    # Faixa da espinha (|X| <= 1.0): ate onde o inundado sobe.
    spine_cols = (np.abs(gx + STEP / 2) <= 1.0)
    spine_rows = np.where(flooded[:, spine_cols].any(axis=1))[0]
    spine_max_z = float(gz[spine_rows.max()] + STEP / 2)
    # Area inundada e maior componente caminhavel NAO inundado (bolso).
    sizes = ndimage.sum_labels(
        walkable, labels, index=np.arange(1, ncomp + 1))
    order = np.argsort(sizes)[::-1]
    others = []
    for idx in order:
        if idx + 1 == start_label:
            continue
        cells = int(sizes[idx])
        if cells < 100:
            break
        comp = labels == (idx + 1)
        czs, cxs = np.where(comp)
        others.append(dict(
            area_m2=round(cells * STEP * STEP, 2),
            x_range=[round(float(gx[cxs.min()]), 2),
                     round(float(gx[cxs.max()]), 2)],
            z_range=[round(float(gz[czs.min()]), 2),
                     round(float(gz[czs.max()]), 2)]))

    # Fronteira norte do inundado por setor (anel oeste / espinha /
    # anel leste): ate onde o contorno medido leva em cada corredor.
    sectors = {}
    for name, sel in (("anel_oeste", (gx + STEP / 2) < -4.0),
                      ("espinha", np.abs(gx + STEP / 2) <= 4.0),
                      ("anel_leste", (gx + STEP / 2) > 4.0)):
        rows = np.where(flooded[:, sel].any(axis=1))[0]
        sectors[name] = round(float(gz[rows.max()] + STEP / 2), 2)

    result = dict(
        metodo="flood-fill 4-conn sobre mascara (CHAO ou duvida do "
               "classificador) sem overlay de tabuleiros, dentro do "
               "retangulo jogavel, menos obstaculos do layout "
               "resultante expandidos por 0,36 m; grade 0,05 m; "
               "modelo so-layout de controle com vereditos identicos",
        fronteira_norte_por_setor=sectors,
        obstaculos_parseados=len(obstacles),
        area_inundada_m2=round(float(flooded.sum()) * STEP * STEP, 2),
        norte_maximo_inundado_z=round(north_max_z, 2),
        norte_maximo_espinha_z=round(spine_max_z, 2),
        pois=poi_results,
        pois_alcancaveis=len(reachable),
        pois_alcancaveis_ids=[p["id"] for p in reachable],
        pois_inalcancaveis_ids=[p["id"] for p in poi_results
                                if not p["reachable"]],
        portao=dict(x=EXIT_POS[0], z=EXIT_POS[1], raio=EXIT_RADIUS,
                    centro_inundado=exit_center,
                    distancia_celula_inundada_m=round(exit_dist, 3),
                    alcancavel=exit_reachable),
        conta_conclusao=dict(
            abre_com=GATE_OPEN_COUNT,
            alcancaveis=len(reachable),
            conta_satisfeita=len(reachable) >= GATE_OPEN_COUNT),
        componentes_caminhaveis_isolados=others)
    with open(os.path.join(HERE, "resultado_alcancabilidade.json"),
              "w", encoding="utf-8") as fh:
        json.dump(result, fh, ensure_ascii=False, indent=2)

    draw_map(world, flooded, walkable, gx, gz, poi_results,
              exit_reachable, exit_dist)
    print(json.dumps({k: result[k] for k in
                      ("pois_alcancaveis", "pois_inalcancaveis_ids",
                       "norte_maximo_inundado_z", "norte_maximo_espinha_z",
                       "area_inundada_m2")}, ensure_ascii=False))
    print("portao:", result["portao"])
    print("isolados:", others)


# ------------------------------------------------------------------- mapa
def draw_map(world, flooded, walkable, gx, gz, poi_results,
             exit_reachable, exit_dist):
    art = Image.open(GARDEN_PNG).convert("RGB")
    W, H = art.size  # painel do jardim: X [-15.6, 15.6], Z [28, 75]

    def to_px(x, z):
        return ((x + 15.6) / 31.2 * W, (75.0 - z) / 47.0 * H)

    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    # Celulas da grade dentro do painel do jardim (Z >= 28).
    iz0 = int(round((28.0 - gz[0]) / STEP))
    sub_flood = flooded[iz0:]
    sub_walk = walkable[iz0:]
    # Desenha por varredura de linhas (retangulos por corrida) para o
    # PNG nao explodir: inundado = verde translucido; caminhavel
    # isolado (bolso/slots) = vermelho translucido.
    for r in range(sub_flood.shape[0]):
        z = gz[iz0 + r] + STEP / 2
        y0 = (75.0 - (z + STEP / 2)) / 47.0 * H
        y1 = (75.0 - (z - STEP / 2)) / 47.0 * H
        for arr, color in ((sub_flood[r], (30, 200, 90, 110)),
                           (sub_walk[r] & ~sub_flood[r],
                            (230, 40, 40, 110))):
            run_start = None
            for c in range(len(arr)):
                if arr[c] and run_start is None:
                    run_start = c
                if run_start is not None and (
                        not arr[c] or c == len(arr) - 1):
                    cend = c if not arr[c] else c + 1
                    x0 = (gx[run_start] + 15.6) / 31.2 * W
                    x1 = (gx[cend - 1] + STEP + 15.6) / 31.2 * W
                    od.rectangle([x0, y0, x1, y1], fill=color)
                    run_start = None
    art = Image.alpha_composite(art.convert("RGBA"), overlay)
    d = ImageDraw.Draw(art)
    # Contorno do componente inundado no jardim: borda das celulas.
    edge = flooded & ~ndimage.binary_erosion(
        flooded, structure=np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]]))
    ez, ex = np.where(edge[iz0:])
    for r, c in zip(ez, ex):
        x, z = gx[c] + STEP / 2, gz[iz0 + r] + STEP / 2
        if 28.0 <= z <= 75.0:
            px, py = to_px(x, z)
            d.point((px, py), fill=(0, 120, 40, 255))
    # POIs.
    for p in poi_results:
        px, py = to_px(p["x"], p["z"])
        color = (20, 160, 60) if p["reachable"] else (220, 30, 30)
        r = 16
        d.ellipse([px - r, py - r, px + r, py + r], outline=color, width=6)
        d.ellipse([px - 5, py - 5, px + 5, py + 5], fill=color)
    # Portao.
    px, py = to_px(*EXIT_POS)
    color = (20, 160, 60) if exit_reachable else (220, 30, 30)
    rr = EXIT_RADIUS / 31.2 * W
    d.ellipse([px - rr, py - rr, px + rr, py + rr], outline=color, width=8)
    d.line([px - 22, py - 22, px + 22, py + 22], fill=color, width=8)
    d.line([px - 22, py + 22, px + 22, py - 22], fill=color, width=8)
    art.convert("RGB").save(os.path.join(HERE, "mapa_alcancabilidade.png"))
    print("mapa salvo; portao dist:", exit_dist)


if __name__ == "__main__":
    main()
