"""Gera um mesh 3D texturizado no servidor Hunyuan3D (Gradio) para a Fase 5 (DreamWorld)
e converte o GLB retornado em OBJ + textura PNG nativa da Unity (sem depender de glTFast).

Uso (um asset por chamada, para respeitar o limite de 5 minutos por tarefa):
    python3 tools/dreamworld_hunyuan.py NOME [--faces 8000] [--seed 1234]

Entrada:  Assets/Art/DreamWorld/Concepts/NOME.png
Saidas:
    Assets/Art/DreamWorld/Meshes/NOME.obj
    Assets/Art/DreamWorld/Textures/T_NOME_Albedo.png
    Evidence/DreamWorld/HunyuanGlb/NOME.glb
Manifest: Assets/Art/DreamWorld/Meshes/dreamworld_mesh_manifest.json
"""
import argparse
import json
import os
import sys
import time

import numpy as np
import requests
import trimesh

SERVER = "http://wingame.tail41d881.ts.net:42018/"
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CONCEPTS = os.path.join(ROOT, "Assets", "Art", "DreamWorld", "Concepts")
MESHES = os.path.join(ROOT, "Assets", "Art", "DreamWorld", "Meshes")
TEXTURES = os.path.join(ROOT, "Assets", "Art", "DreamWorld", "Textures")
GLB_ARCHIVE = os.path.join(ROOT, "Evidence", "DreamWorld", "HunyuanGlb")
MANIFEST = os.path.join(MESHES, "dreamworld_mesh_manifest.json")


def upload(path):
    with open(path, "rb") as handle:
        response = requests.post(SERVER + "gradio_api/upload", files={"files": handle}, timeout=60)
    response.raise_for_status()
    return response.json()[0]


def call(endpoint, data):
    response = requests.post(SERVER + "gradio_api/call/" + endpoint, json={"data": data}, timeout=60)
    response.raise_for_status()
    event_id = response.json()["event_id"]
    stream = requests.get(SERVER + "gradio_api/call/" + endpoint + "/" + event_id, stream=True, timeout=600)
    event = None
    for raw in stream.iter_lines(decode_unicode=True):
        if raw.startswith("event:"):
            event = raw[6:].strip()
        elif raw.startswith("data:") and event in ("complete", "error"):
            payload = raw[5:].strip()
            if event == "error":
                raise RuntimeError(endpoint + " failed: " + payload)
            return json.loads(payload)
    raise RuntimeError(endpoint + " stream ended without result")


def load_manifest():
    if not os.path.exists(MANIFEST):
        return {"server": SERVER, "assets": {}}
    with open(MANIFEST, "r", encoding="utf-8") as handle:
        return json.load(handle)


def save_manifest(data):
    with open(MANIFEST, "w", encoding="utf-8") as handle:
        json.dump(data, handle, indent=2, ensure_ascii=False)


def extract_mesh_and_texture(glb_path, obj_path, tex_path):
    scene = trimesh.load(glb_path, force="scene")
    meshes = list(scene.geometry.values()) if isinstance(scene, trimesh.Scene) else [scene]
    if not meshes:
        raise RuntimeError("No geometry found in " + glb_path)

    if len(meshes) == 1:
        mesh = meshes[0]
    else:
        mesh = trimesh.util.concatenate(meshes)

    # Normalize pivot: center X/Z, sit bottom on Y=0, normalize max extent to 1.0
    bounds = mesh.bounds
    center = (bounds[0] + bounds[1]) * 0.5
    size = bounds[1] - bounds[0]
    max_dim = float(np.max(size))
    if max_dim > 1e-6:
        mesh.apply_translation([-center[0], -bounds[0][1], -center[2]])
        mesh.apply_scale(1.0 / max_dim)

    has_texture = False
    visual = getattr(mesh, "visual", None)
    mat = getattr(visual, "material", None)
    img = None
    if mat is not None:
        img = getattr(mat, "baseColorTexture", None) or getattr(mat, "image", None)
    if img is not None:
        img.convert("RGBA").save(tex_path)
        has_texture = True

    obj_text = trimesh.exchange.obj.export_obj(mesh, include_normals=True, include_texture=True, mtl_name=None)
    with open(obj_path, "w", encoding="utf-8") as handle:
        handle.write(obj_text)

    return {
        "vertices": int(len(mesh.vertices)),
        "faces": int(len(mesh.faces)),
        "has_texture": has_texture,
        "normalized_size": [round(float(v), 4) for v in (mesh.bounds[1] - mesh.bounds[0])],
    }


def find_file_url(obj):
    if isinstance(obj, str):
        if obj.startswith("http://") or obj.startswith("https://"):
            return obj
        if obj.endswith((".glb", ".gltf", ".obj")):
            return SERVER + "gradio_api/file=" + obj
        return None
    if isinstance(obj, dict):
        if isinstance(obj.get("url"), str) and obj["url"]:
            return obj["url"]
        if isinstance(obj.get("path"), str) and obj["path"]:
            return SERVER + "gradio_api/file=" + obj["path"]
        for key in ("value", "file", "data"):
            if key in obj:
                found = find_file_url(obj[key])
                if found:
                    return found
        for val in obj.values():
            found = find_file_url(val)
            if found:
                return found
    if isinstance(obj, list):
        for item in obj:
            found = find_file_url(item)
            if found:
                return found
    return None


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("name")
    parser.add_argument("--faces", type=int, default=8000)
    parser.add_argument("--seed", type=int, default=1234)
    parser.add_argument("--steps", type=int, default=5)
    parser.add_argument("--octree", type=int, default=256)
    args = parser.parse_args()

    source = os.path.join(CONCEPTS, args.name + ".png")
    if not os.path.exists(source):
        sys.exit("concept image missing: " + source)

    os.makedirs(MESHES, exist_ok=True)
    os.makedirs(TEXTURES, exist_ok=True)
    os.makedirs(GLB_ARCHIVE, exist_ok=True)

    started = time.time()
    uploaded = upload(source)
    image = {"path": uploaded, "meta": {"_type": "gradio.FileData"}, "orig_name": os.path.basename(source)}
    result = call("generation_all", [
        None, image, None, None, None, None,
        args.steps, 5.0, args.seed, args.octree, True, args.faces, False,
    ])
    white_mesh, textured_mesh = result[0], result[1]
    stats = result[3] if len(result) > 3 else None
    print("generated", round(time.time() - started), "s")

    url = find_file_url(textured_mesh) or find_file_url(white_mesh)
    if not url:
        raise RuntimeError("No downloadable mesh url found in result[:2]: " + json.dumps(result[:2], ensure_ascii=False)[:1000])
    glb_target = os.path.join(GLB_ARCHIVE, args.name + ".glb")
    with requests.get(url, timeout=180) as response:
        response.raise_for_status()
        with open(glb_target, "wb") as handle:
            handle.write(response.content)
    print("saved glb", glb_target, os.path.getsize(glb_target), "bytes")

    obj_target = os.path.join(MESHES, args.name + ".obj")
    tex_target = os.path.join(TEXTURES, "T_" + args.name + "_Albedo.png")
    mesh_info = extract_mesh_and_texture(glb_target, obj_target, tex_target)
    print("converted obj", obj_target, mesh_info, "total", round(time.time() - started), "s")

    manifest = load_manifest()
    manifest["assets"][args.name] = {
        "obj": os.path.relpath(obj_target, ROOT),
        "texture": os.path.relpath(tex_target, ROOT) if mesh_info["has_texture"] else None,
        "glb_source": os.path.relpath(glb_target, ROOT),
        "source_image": os.path.relpath(source, ROOT),
        "endpoint": "/generation_all (textured glb -> obj + albedo png)",
        "steps": args.steps,
        "seed": args.seed,
        "octree_resolution": args.octree,
        "target_faces": args.faces,
        "mesh_info": mesh_info,
        "stats": stats if isinstance(stats, (dict, list, str)) else str(stats),
        "generated_at": time.strftime("%Y-%m-%dT%H:%M:%S"),
    }
    save_manifest(manifest)


if __name__ == "__main__":
    main()
