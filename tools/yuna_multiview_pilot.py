#!/usr/bin/env python3
"""Ticket 8: reproducible Yuna-only multi-view pilot (no production replacement).
prepare: TripoSR venv (rembg). build: rig-mac venv (bpy).
Head/hair colour comes from the three supplied references; the existing body texture is retained.
"""
import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Evidence/Theatre/Ticket8-Yuna'
ASSET = ROOT / 'Assets/Art/Theatre/Pilots/YunaMultiview'
REFERENCES = Path('/Users/sergio/Documents/claude-tarefas/assets-views-dancarinas')


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def prepare():
    import numpy as np
    from PIL import Image
    import rembg
    session = rembg.new_session()
    info = {}
    for view, filename in [('front', 'yuna-neutra.png'), ('side', 'yuna-lado.webp'), ('back', 'yuna-costas.webp')]:
        source = REFERENCES / filename
        image = rembg.remove(Image.open(source).convert('RGB'), session=session)
        target = OUT / (view + '.png')
        image.save(target)
        mask = np.asarray(image)[:, :, 3] > 128
        yy, xx = np.where(mask)
        info[view] = dict(source=str(source), sha256=sha(source),
                          bbox=[int(xx.min()), int(yy.min()), int(xx.max()), int(yy.max())],
                          size=list(image.size))
    (OUT / 'references.json').write_text(json.dumps(info, indent=2))
    print(json.dumps(info, indent=2))


def build():
    import bpy
    import bmesh
    import numpy as np
    from PIL import Image
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    from scipy.ndimage import gaussian_filter1d, distance_transform_edt
    ASSET.mkdir(parents=True, exist_ok=True)
    info = json.loads((OUT / 'references.json').read_text())
    images = {k: np.asarray(Image.open(OUT / (k + '.png')).convert('RGBA')) for k in info}
    for key, rgba in images.items():
        invalid = rgba[:, :, 3] < 128
        nearest = distance_transform_edt(invalid, return_distances=False, return_indices=True)
        extended = rgba[nearest[0], nearest[1], :3]
        Image.fromarray(extended).save(OUT / (key + '-extended.png'))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    baseline_path = ROOT / 'Assets/Art/Theatre/Resources/TheatreDance/Models/yuna-rigada.fbx'
    bpy.ops.import_scene.fbx(filepath=str(baseline_path))
    arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
    baseline = max((o for o in bpy.context.scene.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    arm.animation_data_clear()
    arm.name = 'Armature'
    baseline_vertices = [baseline.matrix_world @ v.co for v in baseline.data.vertices]
    tree = BVHTree.FromPolygons(baseline_vertices, [list(p.vertices) for p in baseline.data.polygons])
    baseline_faces = list(baseline.data.polygons)
    old_weights = [{baseline.vertex_groups[g.group].name: g.weight for g in v.groups} for v in baseline.data.vertices]
    bones = {b.name: [list(b.head_local), list(b.tail_local)] for b in arm.data.bones}
    height = max(v.z for v in baseline_vertices)
    original_objects = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(OUT / 'reconstruction/0/mesh.glb'))
    mesh = max((o for o in bpy.context.scene.objects if o not in original_objects and o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    points = np.array([[p.z, -p.x, -p.y] for p in (mesh.matrix_world @ v.co for v in mesh.data.vertices)])
    points[:, 2] -= points[:, 2].min()
    points *= height / points[:, 2].max()
    # Match the front silhouette's global centre and horizontal span. Y remains depth.
    fb = info['front']['bbox']
    pixel_scale = height / (fb[3] - fb[1])
    points[:, 0] -= (points[:, 0].min() + points[:, 0].max()) / 2
    points[:, 0] *= ((fb[2] - fb[0]) * pixel_scale) / np.ptp(points[:, 0])
    # Side-view coordinates are measured from the approved neck pivot at pixel x=756.
    sb = info['side']['bbox']
    side_scale = height / (sb[3] - sb[1])
    side_y = -0.02634943
    side_pivot = 756.
    mask = images['side'][:, :, 3] > 128
    rows = np.arange(mask.shape[0])
    left = np.array([np.flatnonzero(row)[0] if row.any() else np.nan for row in mask])
    right = np.array([np.flatnonzero(row)[-1] if row.any() else np.nan for row in mask])
    valid = np.isfinite(left)
    left = gaussian_filter1d(np.interp(rows, rows[valid], left[valid]), 1.2)
    right = gaussian_filter1d(np.interp(rows, rows[valid], right[valid]), 1.2)
    # The scalp and ponytail are separate volumes. Their row landmarks are measured
    # in the supplied front/side/back images, in source pixels (not a new concept).
    head = points[:, 2] > .685
    bins = np.round(points[:, 2] / .004).astype(int)
    face_rows = [175, 220, 300, 380, 440, 480, 510, 540, 570]
    face_width = [8, 95, 139, 140, 128, 110, 78, 44, 35]
    scalp_back_rows = [185, 220, 300, 400, 460, 510, 550, 580]
    scalp_back_x = [850, 900, 905, 875, 850, 820, 810, 805]
    fit_count = 0
    for band in np.unique(bins[head]):
        ids = np.flatnonzero((bins == band) & head)
        if len(ids) < 3:
            continue
        z = float(np.mean(points[ids, 2]))
        row = int(np.clip(sb[3] - z / side_scale, sb[1], sb[3]))
        near = side_y + (left[row] - side_pivot) * side_scale
        far = side_y + (np.interp(row, scalp_back_rows, scalp_back_x) - side_pivot) * side_scale
        lo, hi = np.min(points[ids, 1]), np.max(points[ids, 1])
        t = np.clip((points[ids, 1] - lo) / max(hi - lo, .001), 0, 1)
        blend = min(1., max(0., (z - .685) / .045))
        points[ids, 1] = (1-blend) * points[ids, 1] + blend * (near + t * (far-near))
        frow = fb[3] - z/pixel_scale
        desired = np.interp(frow, face_rows, face_width) * pixel_scale
        old_width = max(np.max(np.abs(points[ids, 0])), .001)
        points[ids, 0] *= (1-blend) + blend * desired / old_width
        # The front-view eyes must sit behind the nose in the side reference.
        # Keep a curved cheek, rather than projecting frontal features onto a slab.
        if .735 < z < .88:
            cheek = near + .11 * np.clip(np.abs(points[ids, 0]) / max(desired,.01),0,1)**2
            points[ids, 1] = np.maximum(points[ids, 1], cheek)
        fit_count += len(ids)
    # Sculpt a continuous lobed rear tail from the measured back/side extents.
    # Broad wave frequencies prevent the dense small-curl silhouette of the old model.
    tail_rows = np.linspace(235., 630., 112)
    tail_width = np.interp(tail_rows, [235, 270, 320, 400, 480, 550, 610, 630], [24, 46, 90, 165, 165, 125, 52, 1])
    tail_front = np.interp(tail_rows, [235, 280, 350, 440, 520, 600, 630], [905, 900, 855, 850, 865, 925, 970])
    tail_back = np.interp(tail_rows, [235, 280, 350, 440, 520, 600, 630], [945, 1030, 1090, 1098, 1060, 1020, 972])
    tail_points = []
    tail_faces = []
    import math
    segments = 96
    for ring, row in enumerate(tail_rows):
        z = (sb[3]-row)*side_scale
        mid = side_y + ((tail_front[ring]+tail_back[ring])*.5-side_pivot)*side_scale
        depth = max(.001, (tail_back[ring]-tail_front[ring])*.5*side_scale)
        for j in range(segments):
            angle = 2*math.pi*j/segments
            u = ring / (len(tail_rows)-1)
            envelope = math.sin(math.pi*u)**.5
            lobes = 1 + envelope*(.055*math.sin(angle*7 + u*17) + .035*math.sin(angle*11-u*12))
            tail_points.append((tail_width[ring]*pixel_scale*math.cos(angle)*lobes,
                                mid+depth*math.sin(angle)*lobes, z))
            if ring:
                a = (ring-1)*segments+j
                b = (ring-1)*segments+(j+1)%segments
                c = ring*segments+(j+1)%segments
                d = ring*segments+j
                tail_faces.append((a,b,c,d))
    tail_faces.append(tuple(reversed(range(segments))))
    tail_faces.append(tuple((len(tail_rows)-1)*segments+j for j in range(segments)))
    hair_ids = range(len(tail_points))
    # Apply world coordinates, no transform on the skinned mesh or armature.
    mesh.matrix_world.identity()
    for v, p in zip(mesh.data.vertices, points):
        v.co = p
    mesh.name = 'YunaMultiviewPilot'
    mesh.data.update()
    smooth_group = mesh.vertex_groups.new(name='AuthoringRelaxation')
    for v in mesh.data.vertices:
        if .60 < v.co.z < .94:
            smooth_group.add([v.index], .65, 'REPLACE')
    smooth = mesh.modifiers.new('RelaxScalpAndShoulders', 'SMOOTH')
    smooth.vertex_group = smooth_group.name
    smooth.factor = .7
    smooth.iterations = 8
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    # Retain the production body's proven topology. Only the head is regenerated.
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < .735], context='VERTS')
    bm.to_mesh(mesh.data)
    bm.free()
    body = baseline.copy()
    body.data = baseline.data.copy()
    bpy.context.collection.objects.link(body)
    body.name = 'CanonicalBody'
    remove = [v.index for v in body.data.vertices
              if (sum(g.weight for g in v.groups if body.vertex_groups[g.group].name == 'mixamorig:Head') > .5
                  and not (abs(v.co.x) < .045 and -.08 < v.co.y < .04 and v.co.z < .75))
              or v.co.z > .75]
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in remove], context='VERTS')
    bm.to_mesh(body.data)
    bm.free()
    body.modifiers.clear()
    body.parent = None
    tag = body.data.attributes.new(name='CanonicalBody', type='FLOAT', domain='POINT')
    for value in tag.data:
        value.value = 1.
    # A skinned cervical bridge overlaps the canonical neck and regenerated jaw.
    # Both ends follow their corresponding bones, closing the gap in neck extension.
    neck_points = []
    neck_faces = []
    for ring in range(24):
        u = ring/23
        z = .655 + .10*u
        for j in range(64):
            angle = 2*math.pi*j/64
            neck_points.append((-.008 + (.035+.011*u)*math.cos(angle),
                                -.025-.012*u + (.032+.027*u)*math.sin(angle), z))
            if ring:
                neck_faces.append(((ring-1)*64+j,(ring-1)*64+(j+1)%64,ring*64+(j+1)%64,ring*64+j))
    neck_data = bpy.data.meshes.new('CervicalBridge')
    neck_data.from_pydata(neck_points, [], neck_faces)
    tag = neck_data.attributes.new(name='CervicalBridge', type='FLOAT', domain='POINT')
    for value in tag.data:
        value.value = 1.
    neck = bpy.data.objects.new('CervicalBridge', neck_data)
    bpy.context.collection.objects.link(neck)
    tail_data = bpy.data.meshes.new('CentredPonytailSurface')
    tail_data.from_pydata(tail_points, [], tail_faces)
    tag = tail_data.attributes.new(name='RearTail', type='FLOAT', domain='POINT')
    for value in tag.data:
        value.value = 1.
    tail = bpy.data.objects.new('CentredPonytail', tail_data)
    bpy.context.collection.objects.link(tail)
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    tail.select_set(True)
    body.select_set(True)
    neck.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.join()
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    # Inverse-distance transfer of the current rig. Head/hair are rigidly assigned to
    # Head to prevent rear hair borrowing shoulder weights in extreme poses.
    mesh.vertex_groups.clear()
    for bone in arm.data.bones:
        mesh.vertex_groups.new(name=bone.name)
    distances = []
    for v in mesh.data.vertices:
        hit, normal, index, distance = tree.find_nearest(v.co)
        face = baseline_faces[index]
        # Inverse-distance interpolation over the hit face is stable at UV seams.
        weighted = {}
        denom = 0.
        for vertex_index in face.vertices:
            weight = 1. / max((v.co - baseline_vertices[vertex_index]).length, .00001) ** 2
            denom += weight
            for name, value in old_weights[vertex_index].items():
                weighted[name] = weighted.get(name, 0.) + value * weight
        if mesh.data.attributes['CanonicalBody'].data[v.index].value < .5 and (v.co.z > .72 or (v.co.z > .67 and v.co.y > .075)):
            weighted = {'mixamorig:Head': 1.}
        if mesh.data.attributes['CervicalBridge'].data[v.index].value > .5:
            u = float(np.clip((v.co.z-.685)/.05,0,1))
            weighted = {'mixamorig:Neck':1-u, 'mixamorig:Head':u}
        top = sorted(weighted.items(), key=lambda p: p[1], reverse=True)[:4]
        total = sum(w for _, w in top)
        for name, weight in top:
            mesh.vertex_groups[name].add([v.index], weight/total, 'REPLACE')
        distances.append(distance)
    mesh.parent = arm
    modifier = mesh.modifiers.new('CanonicalMixamoRig', 'ARMATURE')
    modifier.object = arm
    # Bake smoothly weighted orthographic projections into one ordinary UV atlas.
    # This removes per-triangle view switches. No colour is synthesized.
    mesh.data.materials.clear()
    material = bpy.data.materials.new('YunaMultiview')
    material.use_nodes = True
    mesh.data.materials.append(material)
    legacy_uv = [tuple(uv.uv) for uv in mesh.data.uv_layers['UVMap'].data]
    for name in [layer.name for layer in mesh.data.uv_layers]:
        mesh.data.uv_layers.remove(mesh.data.uv_layers[name])
    for key in ['front', 'back', 'side']:
        mesh.data.uv_layers.new(name=key)
    counts = dict(front=0, back=0, side=0)

    def project(key, p):
        box = info[key]['bbox']
        scale = height / (box[3] - box[1])
        centre = (box[0] + box[2]) / 2
        if key == 'side':
            pivot = side_pivot
            if abs(p.x) > .14 and .43 < p.z < .685:
                pivot = np.interp(p.z, [.43,.49,.55,.60,.685], [555,590,650,700,756])
            return pivot + (p.y - side_y) / scale, box[3] - p.z / scale
        py = box[3] - p.z/scale
        if .65 < p.z < .77 and abs(p.x) < .055 and -.10 < p.y < .04:
            py = np.clip(py,535,565)
        return centre + (-1 if key == 'back' else 1)*p.x/scale, py

    colours = mesh.data.color_attributes.new(name='ViewWeights', type='FLOAT_COLOR', domain='POINT')
    for vertex in mesh.data.vertices:
        p = vertex.co
        # Smooth surface sectors. Side projection covers the full model; arm
        # landmarks compensate for its different pose in the approved profile.
        nx,ny,nz = vertex.normal
        weights = np.array([max(-ny,0.)**6, max(ny,0.)**6, abs(nx)**6])
        if weights.sum() < .001:
            weights = np.array([1.,0.,0.])
        if mesh.data.attributes['RearTail'].data[vertex.index].value > .5 and p.y > .14:
            weights[0] = 0.
        # Suppress projections outside the approved cutout to avoid paper fringes.
        for i,key in enumerate(['front', 'back', 'side']):
            px,py = project(key,p)
            alpha = images[key][int(np.clip(py,0,1599)), int(np.clip(px,0,1599)),3]/255
            weights[i] *= alpha**4
        if weights.sum() < .001:
            weights = np.array([1.,0.,0.])
        if mesh.data.attributes['CervicalBridge'].data[vertex.index].value > .5:
            weights = np.array([1.,0.,0.])
        weights /= weights.sum()
        counts[['front','back','side'][int(np.argmax(weights))]] += 1
        fallback = 0.
        if mesh.data.attributes['CanonicalBody'].data[vertex.index].value > .5:
            fallback = 1.
            weights[2] = 0.
            weights /= max(weights.sum(), .001)
        colours.data[vertex.index].color = (*(weights*(1-fallback)),fallback)
    for face in mesh.data.polygons:
        face.use_smooth = True
        for loop in face.loop_indices:
            p = mesh.data.vertices[mesh.data.loops[loop].vertex_index].co
            for key in ['front', 'back', 'side']:
                px,py = project(key,p)
                mesh.data.uv_layers[key].data[loop].uv = (px/1600, 1-py/1600)
    legacy = mesh.data.uv_layers.new(name='LegacyUV')
    for loop, uv_value in zip(legacy.data, legacy_uv):
        loop.uv = uv_value
    mesh.data.uv_layers.new(name='BakedUV')
    mesh.data.uv_layers.active_index = 4
    mesh.data.uv_layers['BakedUV'].active_render = True
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.003)
    bpy.ops.object.mode_set(mode='OBJECT')
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    nodes.clear()
    output = nodes.new('ShaderNodeOutputMaterial')
    emission = nodes.new('ShaderNodeEmission')
    links.new(emission.outputs[0], output.inputs['Surface'])
    attribute = nodes.new('ShaderNodeVertexColor')
    attribute.layer_name = 'ViewWeights'
    split = nodes.new('ShaderNodeSeparateColor')
    links.new(attribute.outputs['Color'], split.inputs['Color'])
    products = []
    for i,key in enumerate(['front', 'back', 'side']):
        uv_node = nodes.new('ShaderNodeUVMap')
        uv_node.uv_map = key
        tex = nodes.new('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(str(OUT/(key+'-extended.png')))
        tex.extension = 'EXTEND'
        links.new(uv_node.outputs['UV'],tex.inputs['Vector'])
        multiply = nodes.new('ShaderNodeVectorMath')
        multiply.operation = 'SCALE'
        links.new(tex.outputs['Color'],multiply.inputs[0])
        links.new(split.outputs[i],multiply.inputs['Scale'])
        products.append(multiply.outputs[0])
    addition = nodes.new('ShaderNodeVectorMath')
    addition.operation = 'ADD'
    links.new(products[0], addition.inputs[0])
    links.new(products[1], addition.inputs[1])
    total = nodes.new('ShaderNodeVectorMath')
    total.operation = 'ADD'
    links.new(addition.outputs[0], total.inputs[0])
    links.new(products[2], total.inputs[1])
    legacy_coordinates = nodes.new('ShaderNodeUVMap')
    legacy_coordinates.uv_map = 'LegacyUV'
    legacy_texture = nodes.new('ShaderNodeTexImage')
    legacy_texture.image = bpy.data.images.load(str(ROOT/'Assets/Art/Theatre/Resources/TheatreDance/Models/Textures/yuna_albedo.png'))
    links.new(legacy_coordinates.outputs['UV'],legacy_texture.inputs['Vector'])
    legacy_product = nodes.new('ShaderNodeVectorMath')
    legacy_product.operation = 'SCALE'
    links.new(legacy_texture.outputs['Color'],legacy_product.inputs[0])
    links.new(attribute.outputs['Alpha'],legacy_product.inputs['Scale'])
    combined = nodes.new('ShaderNodeVectorMath')
    combined.operation = 'ADD'
    links.new(total.outputs[0],combined.inputs[0])
    links.new(legacy_product.outputs[0],combined.inputs[1])
    links.new(combined.outputs[0], emission.inputs['Color'])
    atlas_path = ASSET/'yuna-multiview-albedo.png'
    atlas = bpy.data.images.new('YunaBakedMultiview', width=4096, height=4096)
    target = nodes.new('ShaderNodeTexImage')
    target.image = atlas
    nodes.active = target
    bpy.context.scene.render.engine = 'CYCLES'
    bpy.context.scene.cycles.samples = 1
    bpy.context.scene.render.bake.margin = 12
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.bake(type='EMIT')
    atlas.filepath_raw = str(atlas_path)
    atlas.file_format = 'PNG'
    atlas.save()
    nodes.clear()
    output = nodes.new('ShaderNodeOutputMaterial')
    shader = nodes.new('ShaderNodeBsdfPrincipled')
    shader.inputs['Roughness'].default_value = .85
    texture = nodes.new('ShaderNodeTexImage')
    texture.image = atlas
    links.new(texture.outputs['Color'],shader.inputs['Base Color'])
    links.new(shader.outputs[0], output.inputs['Surface'])
    # Export just the baked UV. Auxiliary projections are internal authoring data.
    for name in [layer.name for layer in mesh.data.uv_layers]:
        if name != 'BakedUV':
            mesh.data.uv_layers.remove(mesh.data.uv_layers[name])
    mesh.data.uv_layers.active_index = 0
    mesh.data.uv_layers[0].active_render = True
    # Export only pilot and unchanged canonical armature. Production mesh excluded.
    bpy.data.objects.remove(baseline, do_unlink=True)
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    fbx = ASSET / 'yuna-multiview-pilot.fbx'
    bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, object_types={'ARMATURE', 'MESH'},
        add_leaf_bones=False, bake_anim=False, path_mode='STRIP', axis_forward='-Z', axis_up='Y',
        primary_bone_axis='Y', secondary_bone_axis='X', armature_nodetype='NULL',
        mesh_smooth_type='FACE', apply_scale_options='FBX_SCALE_ALL')
    glb = OUT / 'yuna-multiview-pilot.glb'
    bpy.ops.export_scene.gltf(filepath=str(glb), use_selection=True, export_format='GLB', export_animations=False)
    import shutil
    shutil.copy2(fbx, OUT / fbx.name)
    shutil.copy2(atlas_path, OUT / atlas_path.name)
    report = dict(route='Hybrid: canonical body topology + TripoSR regenerated head fitted to approved side + centred rear tail + three-view bake with canonical body texture fallback + unchanged Mixamo rig',
        references=info, sourceRigSha256=sha(baseline_path), bones=bones, vertices=len(mesh.data.vertices),
        faces=len(mesh.data.polygons), fittedHeadVertices=fit_count, centredRearHairVertices=len(hair_ids),
        dominantProjectionVertices=counts, rigTransferMaxDistance=max(distances), zeroWeightVertices=sum(not v.groups for v in mesh.data.vertices),
        maxInfluences=max(len(v.groups) for v in mesh.data.vertices), height=height,
        fbxSha256=sha(fbx), glbSha256=sha(glb), textureSha256=sha(atlas_path),
        limitations=['Side views are orthographic approximations; hidden side mirrored.', 'Projection seams and hair/scalp segmentation require visual review.',
                    'Hair follows Head rigidly; no secondary hair dynamics.', 'Current canonical skeleton and body topology retained; body colour falls back to approved existing texture, so original blur remains.'])
    (OUT / 'generation.json').write_text(json.dumps(report, indent=2))
    print(json.dumps({k:v for k,v in report.items() if k not in ['bones', 'references']}, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('mode', choices=['prepare', 'build'])
    options = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    {'prepare': prepare, 'build': build}[options.mode]()
