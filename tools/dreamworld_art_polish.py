"""Polimento de assets da Fase 5 (DreamWorld) — Plano de Acao do Game Artist Agent (P0 + P1 + P2):
1. Decimacao UV-safe das malhas .obj de 40.000 faces para o orcamento WebGL (1.800-3.800 faces)
   e atualizacao de dreamworld_mesh_manifest.json.
2. Geracao das texturas pictoricas 2D/VFX (Lua pintada, Halo radial suave, Nuvens noturnas,
   Gradiente de ceu estrelado, Nevoa do abismo, Esporos suaves, Asas translucidas, Sombra de contato,
   Fita de vento, e recorte alfa do conceito dw_dandelion.png para billboard 2.5D).
3. Recorte de fundo chroma-key (#FF00FF) para os novos sprites 2D de Yuna e Nanda se presentes.
"""
import json
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import trimesh

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CONCEPTS = os.path.join(ROOT, "Assets", "Art", "DreamWorld", "Concepts")
MESHES = os.path.join(ROOT, "Assets", "Art", "DreamWorld", "Meshes")
TEXTURES = os.path.join(ROOT, "Assets", "Art", "DreamWorld", "Textures")
SPRITES = os.path.join(ROOT, "Assets", "Art", "DreamWorld", "Sprites")
GLB_ARCHIVE = os.path.join(ROOT, "Evidence", "DreamWorld", "HunyuanGlb")
MANIFEST = os.path.join(MESHES, "dreamworld_mesh_manifest.json")

FACE_BUDGETS = {
    "dw_grass_stalk": 1800,
    "dw_thorn_branch": 2000,
    "dw_rest_leaf": 2000,
    "dw_mushroom": 2200,
    "dw_floating_island": 2400,
    "dw_clearing_ground": 3200,
    "dw_glider_leaf": 2400,
    "dw_beetle": 3600,
    "dw_bee": 3600,
    "dw_spider": 3200,
}


def decimate_mesh_uv_safe(mesh, target_faces):
    """Decima malha preservando UVs via fast_simplification (se disponivel) ou vertex clustering."""
    if len(mesh.faces) <= target_faces:
        return mesh

    uv = None
    if hasattr(mesh.visual, "uv") and mesh.visual.uv is not None and len(mesh.visual.uv) == len(mesh.vertices):
        uv = np.asarray(mesh.visual.uv, dtype=np.float32)

    try:
        import fast_simplification
        ratio = max(0.02, min(0.95, 1.0 - (target_faces / float(len(mesh.faces)))))
        verts = np.asarray(mesh.vertices, dtype=np.float32)
        faces = np.asarray(mesh.faces, dtype=np.int32)
        new_verts, new_faces = fast_simplification.simplify(verts, faces, target_reduction=ratio)

        # Transfer UVs by nearest original vertex (fast vectorized chunked lookup)
        new_uv = None
        if uv is not None and len(new_verts) > 0:
            new_uv = np.zeros((len(new_verts), 2), dtype=np.float32)
            chunk = 512
            for start in range(0, len(new_verts), chunk):
                end = min(len(new_verts), start + chunk)
                diff = verts[None, :, :] - new_verts[start:end, None, :]
                dist2 = np.einsum("ijk,ijk->ij", diff, diff)
                nearest = np.argmin(dist2, axis=1)
                new_uv[start:end] = uv[nearest]

        out = trimesh.Trimesh(vertices=new_verts, faces=new_faces, process=False)
        if new_uv is not None:
            out.visual = trimesh.visual.TextureVisuals(uv=new_uv)
        return out
    except Exception as exc:
        print("  fast_simplification fallback:", exc)
        # Watertight UV-seam-aware clustering:
        # 1. Compute one canonical 3D position per spatial voxel (zero cracks!)
        # 2. Keep separate vertex entries per (spatial voxel, UV bucket) (zero UV seam smearing!)
        bounds = mesh.bounds
        ext = np.maximum(bounds[1] - bounds[0], 1e-4)
        grid = max(12, int(round(math.sqrt(target_faces * 0.16))))
        coords = np.floor(((mesh.vertices - bounds[0]) / ext) * grid).astype(np.int64)
        stride = grid + 2
        spatial_keys = coords[:, 0] + coords[:, 1] * stride + coords[:, 2] * (stride * stride)
        _, spatial_inv = np.unique(spatial_keys, return_inverse=True)
        n_spatial = int(spatial_inv.max()) + 1
        spatial_pos = np.zeros((n_spatial, 3), dtype=np.float32)
        spatial_counts = np.bincount(spatial_inv).astype(np.float32)
        for ax in range(3):
            spatial_pos[:, ax] = np.bincount(spatial_inv, weights=mesh.vertices[:, ax]) / spatial_counts

        if uv is not None:
            uv_bucket = np.floor(np.clip(uv, 0.0, 0.999) * 8.0).astype(np.int64)
            keys = spatial_inv * 64 + uv_bucket[:, 0] * 8 + uv_bucket[:, 1]
        else:
            keys = spatial_inv
        _, first_idx, inv = np.unique(keys, return_index=True, return_inverse=True)
        new_verts = spatial_pos[spatial_inv[first_idx]]
        new_uv = uv[first_idx] if uv is not None else None
        mapped_faces = inv[mesh.faces]
        valid = (
            (mapped_faces[:, 0] != mapped_faces[:, 1])
            & (mapped_faces[:, 1] != mapped_faces[:, 2])
            & (mapped_faces[:, 0] != mapped_faces[:, 2])
        )
        out = trimesh.Trimesh(vertices=new_verts, faces=mapped_faces[valid], process=False)
        if new_uv is not None:
            out.visual = trimesh.visual.TextureVisuals(uv=new_uv)
        return out


def optimize_all_meshes():
    with open(MANIFEST, "r", encoding="utf-8") as handle:
        manifest = json.load(handle)

    for name, budget in FACE_BUDGETS.items():
        glb_path = os.path.join(GLB_ARCHIVE, name + ".glb")
        obj_path = os.path.join(MESHES, name + ".obj")
        if not os.path.exists(glb_path):
            print("skip missing glb:", name)
            continue

        scene = trimesh.load(glb_path, force="scene")
        geoms = list(scene.geometry.values()) if isinstance(scene, trimesh.Scene) else [scene]
        mesh = geoms[0] if len(geoms) == 1 else trimesh.util.concatenate(geoms)

        bounds = mesh.bounds
        center = (bounds[0] + bounds[1]) * 0.5
        size = bounds[1] - bounds[0]
        max_dim = float(np.max(size))
        if max_dim > 1e-6:
            mesh.apply_translation([-center[0], -bounds[0][1], -center[2]])
            mesh.apply_scale(1.0 / max_dim)

        decimated = decimate_mesh_uv_safe(mesh, budget)
        obj_text = trimesh.exchange.obj.export_obj(decimated, include_normals=True, include_texture=True, mtl_name=None)
        with open(obj_path, "w", encoding="utf-8") as handle:
            handle.write(obj_text)

        info = {
            "vertices": int(len(decimated.vertices)),
            "faces": int(len(decimated.faces)),
            "has_texture": True,
            "normalized_size": [round(float(v), 4) for v in (decimated.bounds[1] - decimated.bounds[0])],
            "optimized_for_webgl": True,
        }
        if name in manifest.get("assets", {}):
            manifest["assets"][name]["mesh_info"] = info
            manifest["assets"][name]["target_faces"] = budget
        print(f"decimated {name}: {len(mesh.faces)} -> {len(decimated.faces)} faces ({len(decimated.vertices)} verts)")

    # Mark dw_dandelion as replaced by 2.5D illustrated billboard card
    if "dw_dandelion" in manifest.get("assets", {}):
        manifest["assets"]["dw_dandelion"]["replaced_by_25d_card"] = "Assets/Art/DreamWorld/Textures/T_DreamDandelion_Card.png"
        manifest["assets"]["dw_dandelion"]["mesh_info"]["faces"] = 2
        manifest["assets"]["dw_dandelion"]["mesh_info"]["optimized_for_webgl"] = True

    with open(MANIFEST, "w", encoding="utf-8") as handle:
        json.dump(manifest, handle, indent=2, ensure_ascii=False)


def generate_painted_textures():
    os.makedirs(TEXTURES, exist_ok=True)
    rng = np.random.default_rng(42)

    # 1. T_DreamMoon_Painted.png (512x512 watercolor moon with soft craters & feathered rim)
    size = 512
    yy, xx = np.mgrid[0:size, 0:size]
    nx = (xx - size * 0.5) / (size * 0.44)
    ny = (yy - size * 0.5) / (size * 0.44)
    r = np.sqrt(nx * nx + ny * ny)
    alpha = np.clip((1.0 - r) / 0.06, 0.0, 1.0)
    # Soft watercolor crater blotches
    crater = np.zeros((size, size), dtype=np.float32)
    for cx, cy, cr, depth in [
        (-0.28, -0.18, 0.24, 0.14),
        (0.22, -0.25, 0.19, 0.12),
        (0.14, 0.20, 0.28, 0.15),
        (-0.35, 0.26, 0.17, 0.11),
        (0.02, -0.02, 0.15, 0.09),
        (-0.08, 0.38, 0.14, 0.10),
    ]:
        d = np.sqrt((nx - cx) ** 2 + (ny - cy) ** 2)
        crater += depth * np.clip(1.0 - (d / cr), 0.0, 1.0) ** 1.6
    # Subtle grain + spherical shading
    shade = np.clip(1.0 - 0.18 * (r ** 2) - crater, 0.62, 1.0)
    rgba = np.zeros((size, size, 4), dtype=np.uint8)
    rgba[..., 0] = np.clip(shade * 228, 0, 255).astype(np.uint8)
    rgba[..., 1] = np.clip(shade * 240, 0, 255).astype(np.uint8)
    rgba[..., 2] = np.clip(shade * 255, 0, 255).astype(np.uint8)
    rgba[..., 3] = np.clip(alpha * 255, 0, 255).astype(np.uint8)
    Image.fromarray(rgba, "RGBA").filter(ImageFilter.GaussianBlur(1.2)).save(
        os.path.join(TEXTURES, "T_DreamMoon_Painted.png")
    )

    # 2. T_DreamMoonHalo.png (512x512 smooth radial additive halo)
    r2 = np.sqrt(((xx - size * 0.5) / (size * 0.49)) ** 2 + ((yy - size * 0.5) / (size * 0.49)) ** 2)
    glow = np.clip(1.0 - r2, 0.0, 1.0) ** 2.4
    halo = np.zeros((size, size, 4), dtype=np.uint8)
    halo[..., 0] = np.clip(110 + glow * 90, 0, 255).astype(np.uint8)
    halo[..., 1] = np.clip(165 + glow * 75, 0, 255).astype(np.uint8)
    halo[..., 2] = 255
    halo[..., 3] = np.clip(glow * 185, 0, 255).astype(np.uint8)
    Image.fromarray(halo, "RGBA").save(os.path.join(TEXTURES, "T_DreamMoonHalo.png"))

    # 3. T_DreamCloud.png (512x256 soft translucent nocturnal cloud)
    cw, ch = 512, 256
    cloud = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cloud)
    for cx, cy, rx, ry, a in [
        (140, 148, 105, 48, 82),
        (235, 122, 120, 62, 105),
        (345, 142, 110, 50, 86),
        (260, 158, 165, 42, 92),
    ]:
        draw.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(138, 178, 228, a))
    cloud = cloud.filter(ImageFilter.GaussianBlur(18))
    cloud.save(os.path.join(TEXTURES, "T_DreamCloud.png"))

    # 4. T_DreamAbyssFog.png (512x256 vertical gradient mist covering the lower abyss)
    fog = np.zeros((256, 512, 4), dtype=np.uint8)
    fy = np.linspace(0.0, 1.0, 256)[:, None]
    fx = np.linspace(0.0, math.pi * 4.0, 512)[None, :]
    wave = 0.06 * np.sin(fx) + 0.04 * np.cos(fx * 1.7)
    fa = np.clip(np.maximum(0.0, fy + wave) ** 1.55, 0.0, 1.0)
    fog[..., 0] = 30
    fog[..., 1] = 68
    fog[..., 2] = 112
    fog[..., 3] = np.clip(fa * 238, 0, 255).astype(np.uint8)
    Image.fromarray(fog, "RGBA").save(os.path.join(TEXTURES, "T_DreamAbyssFog.png"))

    # 5. T_DreamSky_Gradient.png (1024x512 starry deep indigo-to-cyan-mist backdrop)
    sw, sh = 1024, 512
    sky = np.zeros((sh, sw, 4), dtype=np.uint8)
    t = np.linspace(0.0, 1.0, sh)[:, None]
    # Top: deep midnight indigo (10, 16, 44) -> Mid: indigo (20, 38, 78) -> Horizon: misty teal-blue (34, 72, 114)
    sky[..., 0] = np.clip(10 + 24 * (t ** 1.3), 0, 255).astype(np.uint8)
    sky[..., 1] = np.clip(16 + 56 * (t ** 1.4), 0, 255).astype(np.uint8)
    sky[..., 2] = np.clip(44 + 72 * (t ** 1.2), 0, 255).astype(np.uint8)
    sky[..., 3] = 255
    sky_img = Image.fromarray(sky, "RGBA")
    sdraw = ImageDraw.Draw(sky_img)
    for _ in range(180):
        sx = int(rng.integers(8, sw - 8))
        sy = int(rng.integers(8, int(sh * 0.72)))
        sr = int(rng.choice([1, 1, 1, 2]))
        brightness = int(rng.integers(150, 255))
        sdraw.ellipse((sx - sr, sy - sr, sx + sr, sy + sr), fill=(brightness, min(255, brightness + 15), 255, 220))
    sky_img.save(os.path.join(TEXTURES, "T_DreamSky_Gradient.png"))

    # 6. T_DreamSpore_Soft.png (128x128 soft radial bioluminescent spore dot)
    sp = 128
    syy, sxx = np.mgrid[0:sp, 0:sp]
    sr = np.sqrt(((sxx - 64.0) / 60.0) ** 2 + ((syy - 64.0) / 60.0) ** 2)
    sg = np.clip(1.0 - sr, 0.0, 1.0) ** 2.0
    spore = np.zeros((sp, sp, 4), dtype=np.uint8)
    spore[..., 0] = np.clip(170 + sg * 85, 0, 255).astype(np.uint8)
    spore[..., 1] = np.clip(235 + sg * 20, 0, 255).astype(np.uint8)
    spore[..., 2] = 255
    spore[..., 3] = np.clip(sg * 255, 0, 255).astype(np.uint8)
    Image.fromarray(spore, "RGBA").save(os.path.join(TEXTURES, "T_DreamSpore_Soft.png"))

    # 7. T_DreamContactShadow.png (128x128 soft dark indigo elliptical contact shadow)
    sh_a = np.clip(1.0 - sr, 0.0, 1.0) ** 1.8
    cshadow = np.zeros((sp, sp, 4), dtype=np.uint8)
    cshadow[..., 0] = 8
    cshadow[..., 1] = 14
    cshadow[..., 2] = 34
    cshadow[..., 3] = np.clip(sh_a * 175, 0, 255).astype(np.uint8)
    Image.fromarray(cshadow, "RGBA").save(os.path.join(TEXTURES, "T_DreamContactShadow.png"))

    # 8. T_DreamWing_Translucent.png (256x128 iridescent insect wing with delicate veins)
    wing = Image.new("RGBA", (256, 128), (0, 0, 0, 0))
    wdraw = ImageDraw.Draw(wing)
    wdraw.ellipse((10, 16, 246, 112), fill=(190, 232, 255, 145), outline=(225, 246, 255, 210), width=3)
    wdraw.line((18, 64, 230, 58), fill=(220, 245, 255, 185), width=2)
    wdraw.line((70, 62, 175, 32), fill=(210, 240, 255, 150), width=2)
    wdraw.line((85, 63, 185, 92), fill=(210, 240, 255, 150), width=2)
    wing = wing.filter(ImageFilter.GaussianBlur(0.8))
    wing.save(os.path.join(TEXTURES, "T_DreamWing_Translucent.png"))

    # 9. T_DreamWindRibbon.png (256x64 soft horizontal wind streak for Leaf Glider)
    wr = np.zeros((64, 256, 4), dtype=np.uint8)
    wy = np.abs(np.linspace(-1.0, 1.0, 64))[:, None]
    wx = np.linspace(0.0, 1.0, 256)[None, :]
    wa = (np.clip(1.0 - wy, 0.0, 1.0) ** 2.2) * np.sin(wx * math.pi)
    wr[..., 0] = 175
    wr[..., 1] = 225
    wr[..., 2] = 255
    wr[..., 3] = np.clip(wa * 170, 0, 255).astype(np.uint8)
    Image.fromarray(wr, "RGBA").save(os.path.join(TEXTURES, "T_DreamWindRibbon.png"))

    # 10. T_DreamDandelion_Card.png (clean alpha cutout from dw_dandelion.png concept!)
    dand_src = os.path.join(CONCEPTS, "dw_dandelion.png")
    if os.path.exists(dand_src):
        im = Image.open(dand_src).convert("RGBA")
        arr = np.array(im, dtype=np.float32)
        # Background of concept is near-white/light-gray neutral; detect border color
        border = np.concatenate([arr[0, :, :3], arr[-1, :, :3], arr[:, 0, :3], arr[:, -1, :3]], axis=0)
        bg = np.median(border, axis=0)
        dist = np.sqrt(np.sum((arr[:, :, :3] - bg[None, None, :]) ** 2, axis=2))
        a = np.clip((dist - 16.0) / 36.0, 0.0, 1.0)
        arr[:, :, 3] = a * 255.0
        # Slight cool moonlight tint so it integrates into nocturnal forest
        arr[:, :, 0] *= 0.82
        arr[:, :, 1] *= 0.92
        arr[:, :, 2] = np.clip(arr[:, :, 2] * 1.06, 0, 255)
        Image.fromarray(arr.astype(np.uint8), "RGBA").save(
            os.path.join(TEXTURES, "T_DreamDandelion_Card.png")
        )
    print("Generated all 10 painted 2D/VFX textures in", TEXTURES)


def cutout_magenta_sprites():
    if not os.path.isdir(SPRITES):
        return
    for raw_name in ("Nanda_Sleeping_HumanScale_raw.png", "Yuna_Climb_Pose_raw.png", "Yuna_Glide_Pose_raw.png"):
        raw_path = os.path.join(SPRITES, raw_name)
        if not os.path.exists(raw_path):
            continue
        out_path = os.path.join(SPRITES, raw_name.replace("_raw.png", ".png"))
        im = Image.open(raw_path).convert("RGBA")
        arr = np.array(im, dtype=np.float32)
        r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
        # Chroma-key magenta removal (high R, low G, high B) + edge despill
        magenta_score = np.minimum(r, b) - g
        alpha = np.clip(1.0 - (magenta_score - 35.0) / 55.0, 0.0, 1.0)
        # Despill edges
        spill = magenta_score > 15.0
        arr[spill, 0] = np.minimum(arr[spill, 0], g[spill] + 25.0)
        arr[spill, 2] = np.minimum(arr[spill, 2], g[spill] + 25.0)
        arr[:, :, 3] = alpha * 255.0
        # Crop to tight non-transparent bounding box with small padding
        ys, xs = np.where(alpha > 0.15)
        if len(xs) > 0 and len(ys) > 0:
            pad = 12
            x0, x1 = max(0, int(xs.min()) - pad), min(arr.shape[1], int(xs.max()) + pad)
            y0, y1 = max(0, int(ys.min()) - pad), min(arr.shape[0], int(ys.max()) + pad)
            arr = arr[y0:y1, x0:x1]
        Image.fromarray(arr.astype(np.uint8), "RGBA").save(out_path)
        print("Cutout sprite saved:", out_path, arr.shape[:2])


if __name__ == "__main__":
    optimize_all_meshes()
    generate_painted_textures()
    cutout_magenta_sprites()
