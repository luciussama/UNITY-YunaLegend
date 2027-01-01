#!/usr/bin/env python3
"""Repair coincident UV seam weights and locally relax the canonical MIA skins.
Run with the documented rig-mac bpy Python. UVs/textures and bone rest poses stay intact.
Inputs are immutable canonical GLBs; repeating the command is deterministic.
"""
import argparse
import collections
import hashlib
import json
import math
from pathlib import Path

import bpy
import bmesh

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('--input', type=Path, default=Path.home() / 'rig-danca/outputs')
parser.add_argument('--output', type=Path, default=ROOT / 'Evidence/teatro-danca-refino/433/repaired-models')
args = parser.parse_args()
args.output.mkdir(parents=True, exist_ok=True)
report = {}

for name in ('yuna', 'azul', 'amarela'):
    source = args.input / f'{name}-rigada.glb'
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source))
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    mesh = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    arm.animation_data_clear()
    groups = collections.defaultdict(list)
    for vertex in mesh.data.vertices:
        groups[tuple(round(c, 5) for c in vertex.co)].append(vertex)
    repaired = 0
    for vertices in groups.values():
        if len(vertices) < 2:
            continue
        weights = collections.defaultdict(float)
        for vertex in vertices:
            for group in vertex.groups:
                weights[group.group] += group.weight / len(vertices)
        before = [{g.group: g.weight for g in v.groups} for v in vertices]
        repaired += int(any(sum(abs(w.get(k, 0) - weights.get(k, 0)) for k in set(w) | set(weights)) > .001 for w in before))
        for vertex in vertices:
            for group in list(vertex.groups):
                mesh.vertex_groups[group.group].remove([vertex.index])
            for group, weight in weights.items():
                mesh.vertex_groups[group].add([vertex.index], weight, 'REPLACE')
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.00003)
    bm.to_mesh(mesh.data)
    boundary_edges = sum(e.is_boundary for e in bm.edges)
    bm.free()
    neighbours = [set() for _ in mesh.data.vertices]
    for edge in mesh.data.edges:
        a, b = edge.vertices
        neighbours[a].add(b)
        neighbours[b].add(a)
    joint_names = ('Neck', 'Head', 'Spine2', 'LeftShoulder', 'RightShoulder', 'LeftArm', 'RightArm',
                   'LeftForeArm', 'RightForeArm', 'LeftHand', 'RightHand', 'LeftLeg', 'RightLeg')
    joints = [arm.data.bones['mixamorig:' + n].head_local for n in joint_names]
    masks = [max(0., 1. - min((v.co - p).length for p in joints) / .075) for v in mesh.data.vertices]
    weights = [{g.group: g.weight for g in v.groups} for v in mesh.data.vertices]
    for iteration in range(5):
        relaxed = []
        for i, weight in enumerate(weights):
            amount = masks[i] * .42
            if amount < .001 or not neighbours[i]:
                relaxed.append(weight)
                continue
            average = collections.defaultdict(float)
            for neighbour in neighbours[i]:
                for group, value in weights[neighbour].items():
                    average[group] += value / len(neighbours[i])
            relaxed.append({group: weight.get(group, 0.) * (1. - amount) + average.get(group, 0.) * amount
                            for group in set(weight) | set(average)})
        weights = relaxed
    for vertex, weight in zip(mesh.data.vertices, weights):
        top = sorted(weight.items(), key=lambda item: (-item[1], item[0]))[:4]
        total = sum(value for _, value in top)
        for group in list(vertex.groups):
            mesh.vertex_groups[group.group].remove([vertex.index])
        for group, value in top:
            mesh.vertex_groups[group].add([vertex.index], value / total, 'REPLACE')
    # Small sculpted pleats on the existing skirt shell, restricted to the outside of
    # the hip/hem annulus. No primitive overlay or new texture is introduced.
    hip = arm.data.bones['mixamorig:Hips'].head_local
    lower, upper = {'yuna': (.25, .43), 'azul': (.28, .49), 'amarela': (.24, .45)}[name]
    pleated = 0
    for vertex in mesh.data.vertices:
        x, y, z = vertex.co
        radius = math.hypot(x - hip.x, y - hip.y)
        if not lower < z < upper or radius <= .115:
            continue
        limb_weight = sum(group.weight for group in vertex.groups
                          if any(part in mesh.vertex_groups[group.group].name
                                 for part in ('Arm', 'Hand', 'Shoulder')))
        if limb_weight > .1:
            continue
        u = (z - lower) / (upper - lower)
        envelope = math.sin(math.pi * u) ** .65
        angle = math.atan2(y - hip.y, x - hip.x)
        relief = .007 * math.cos(14 * angle) * envelope
        vertex.co.x += relief * math.cos(angle)
        vertex.co.y += relief * math.sin(angle)
        pleated += 1
    for face in mesh.data.polygons:
        face.use_smooth = True
    # Topology changed: imported split normals no longer address the same corners.
    # Zero custom normals explicitly asks Blender to derive smooth surface normals.
    mesh.data.normals_split_custom_set([(0., 0., 0.)] * len(mesh.data.loops))
    mesh.data.update()
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    output = args.output / f'{name}-rigada.fbx'
    bpy.ops.export_scene.fbx(filepath=str(output), use_selection=True, object_types={'ARMATURE', 'MESH'},
        use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False,
        primary_bone_axis='Y', secondary_bone_axis='X', armature_nodetype='NULL',
        bake_anim=False, path_mode='STRIP', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL')
    report[name] = {'source': str(source), 'sourceSha256': hashlib.sha256(source.read_bytes()).hexdigest(),
        'repairedCoincidentGroups': repaired, 'physicalBoundaryEdges': boundary_edges,
        'vertices': len(mesh.data.vertices), 'jointRelaxationIterations': 5, 'pleatedVertices': pleated,
        'outputSha256': hashlib.sha256(output.read_bytes()).hexdigest()}
(args.output / 'repair.json').write_text(json.dumps(report, indent=2))
print(json.dumps(report, indent=2))
