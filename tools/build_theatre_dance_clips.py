#!/usr/bin/env python3
"""Author the Theatre's original dance gestures, not choreography copied from a game.
Run with the documented bpy 4.3 Python environment. Input is the approved Yuna
rigged GLB; only animation FBXs and Blender QA previews are written.
"""
import argparse
import math
from pathlib import Path
import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

ROOT = Path(__file__).resolve().parents[1]
PARSER = argparse.ArgumentParser()
PARSER.add_argument('--rig', type=Path, required=True)
PARSER.add_argument('--clip', choices=['floor-touch'])
PARSER.add_argument('--previews', type=Path, default=ROOT / 'Evidence/teatro-danca-refino/blender')
ARGS = PARSER.parse_args()
OUTPUT = ROOT / 'Assets/Art/Theatre/Resources/TheatreDance/Animations'
ARGS.previews.mkdir(parents=True, exist_ok=True)

def world_rot_to_bone_local_quat(bone, world_rot_mat):
    """
    Convert a desired world-space delta rotation (3x3 Matrix) into the pose bone's
    local rotation_quaternion, accounting for the bone's rest matrix_local.
    """
    m = bone.matrix_local.to_3x3()
    local_mat = m.inverted() @ world_rot_mat @ m
    return local_mat.to_quaternion()


def world_offset_to_bone_local_loc(bone, world_vec):
    """Convert a desired world-space translation Vector into pose bone local location."""
    m = bone.matrix_local.to_3x3()
    return m.inverted() @ world_vec


def rot_world(pitch_x_deg=0.0, roll_neg_y_deg=0.0, yaw_z_deg=0.0):
    """
    Build a 3x3 world rotation matrix using intuitive anatomical axes in Blender:
      - pitch_x_deg: around +X (char-left). + bends torso forward / bends knee back; - swings thigh forward.
      - roll_neg_y_deg: around -Y (forward). + raises LeftArm / tilts torso to char-right; - raises RightArm / tilts torso to char-left.
      - yaw_z_deg: around +Z (up). + turns character toward char-left (screen-right); - turns toward char-right (screen-left).
    """
    rx = Matrix.Rotation(math.radians(pitch_x_deg), 3, Vector((1.0, 0.0, 0.0)))
    ry = Matrix.Rotation(math.radians(roll_neg_y_deg), 3, Vector((0.0, -1.0, 0.0)))
    rz = Matrix.Rotation(math.radians(yaw_z_deg), 3, Vector((0.0, 0.0, 1.0)))
    return rz @ ry @ rx


def reset_pose(arm):
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = Quaternion((1.0, 0.0, 0.0, 0.0))
        pb.location = Vector((0.0, 0.0, 0.0))
        pb.scale = Vector((1.0, 1.0, 1.0))


def apply_pose(arm, pose_spec):
    """
    pose_spec: dict mapping bone short name (without 'mixamorig:') to:
      - (pitch_x, roll_neg_y, yaw_z) in degrees
      - and optional special key '_hips_offset': (dx, dy, dz) in world meters
    """
    reset_pose(arm)
    hips_offset = pose_spec.get("_hips_offset")
    if hips_offset is not None:
        pb = arm.pose.bones["mixamorig:Hips"]
        pb.location = world_offset_to_bone_local_loc(pb.bone, Vector(hips_offset))

    for short_name, angles in pose_spec.items():
        if short_name.startswith("_"):
            continue
        full_name = f"mixamorig:{short_name}"
        pb = arm.pose.bones.get(full_name)
        if pb is None:
            raise KeyError(f"Bone not found: {full_name}")
        px, ry, yz = angles
        wmat = rot_world(px, ry, yz)
        pb.rotation_quaternion = world_rot_to_bone_local_quat(pb.bone, wmat)


def keyframe_all(arm, frame):
    for pb in arm.pose.bones:
        pb.keyframe_insert(data_path="rotation_quaternion", frame=frame)
        if pb.name == "mixamorig:Hips":
            pb.keyframe_insert(data_path="location", frame=frame)


def mirror_pose(pose_spec):
    """Mirror a pose horizontally (screen-left <-> screen-right)."""
    out = {}
    if "_hips_offset" in pose_spec:
        dx, dy, dz = pose_spec["_hips_offset"]
        out["_hips_offset"] = (-dx, dy, dz)

    for k, v in pose_spec.items():
        if k.startswith("_"):
            continue
        px, ry, yz = v
        # Swap Left <-> Right bone names
        if k.startswith("Left"):
            mk = "Right" + k[4:]
        elif k.startswith("Right"):
            mk = "Left" + k[5:]
        else:
            mk = k
        # Horizontal mirror flips roll (-Y) and yaw (+Z), keeps pitch (+X)
        out[mk] = (px, -ry, -yz)
    return out


NEUTRAL_READY = {
    "_hips_offset": (0.0, 0.0, 0.0),
    "Spine": (2, 0, 0),
    "Spine2": (-2, 0, 0),
    "LeftArm": (0, 16, -6),
    "LeftForeArm": (0, 14, -18),
    "RightArm": (0, -16, 6),
    "RightForeArm": (0, -14, 18),
    "LeftUpLeg": (-4, 3, 0),
    "LeftLeg": (8, 0, 0),
    "LeftFoot": (-4, 0, 0),
    "RightUpLeg": (-4, -3, 0),
    "RightLeg": (8, 0, 0),
    "RightFoot": (-4, 0, 0),
}

def ensure_quaternion_continuity(action):
    """Ensure quaternion fcurves take the shortest path except intentional 360° spins."""
    # Group quaternion fcurves by bone path
    groups = {}
    for fc in action.fcurves:
        if fc.data_path.endswith("rotation_quaternion"):
            groups.setdefault(fc.data_path, {})[fc.array_index] = fc

    for path, comps in groups.items():
        if len(comps) != 4:
            continue
        # For non-Hips bones, ensure consecutive keyframes have positive dot product
        # (For Hips in improviso we intentionally want continuous +360° spin!)
        if '["mixamorig:Hips"]' in path and action.name == "improviso":
            continue
        n = len(comps[0].keyframe_points)
        prev = None
        for i in range(n):
            q = Quaternion((
                comps[0].keyframe_points[i].co[1],
                comps[1].keyframe_points[i].co[1],
                comps[2].keyframe_points[i].co[1],
                comps[3].keyframe_points[i].co[1],
            ))
            if prev is not None and prev.dot(q) < 0.0:
                q = -q
                for idx, val in enumerate((q.w, q.x, q.y, q.z)):
                    comps[idx].keyframe_points[i].co[1] = val
            prev = q

    for fc in action.fcurves:
        for kp in fc.keyframe_points:
            kp.interpolation = "BEZIER"
            kp.handle_left_type = "AUTO_CLAMPED"
            kp.handle_right_type = "AUTO_CLAMPED"
        fc.update()



def pose(**changes):
    result = dict(NEUTRAL_READY)
    result.update(changes)
    return result


# Local joint deltas in anatomical world axes, using the approved Mixamo rig.
SWAY = pose(Hips=(0, 16, 0), Spine=(0, -12, 0), Head=(0, -5, 0),
            LeftArm=(0, 35, 0), RightArm=(0, -48, 0), _hips_offset=(-0.045, 0, -0.01))
ROLL = pose(Hips=(12, 12, 14), Spine=(-10, -9, -8), LeftArm=(0, 50, 0), RightArm=(0, -50, 0))
CROUCH = pose(LeftUpLeg=(-38, 5, 0), RightUpLeg=(-38, -5, 0), LeftLeg=(70, 0, 0),
              RightLeg=(70, 0, 0), LeftFoot=(-32, 0, 0), RightFoot=(-32, 0, 0), _hips_offset=(0, 0, -0.11))
JUMP = pose(LeftArm=(-5, 100, 0), RightArm=(-5, -100, 0), LeftUpLeg=(-15, 8, 0),
            RightUpLeg=(-15, -8, 0), LeftLeg=(35, 0, 0), RightLeg=(35, 0, 0), _hips_offset=(0, 0, 0.12))
SNAP = pose(LeftArm=(0, 35, -20), LeftForeArm=(-20, 25, -80), LeftHand=(0, 0, -15),
            RightArm=(0, -50, 20), Hips=(0, 8, -8), Head=(0, -8, -12))
# Approved dancers have 22 bones and no finger joints: snap uses wrist timing.
CLAP_OPEN = pose(LeftArm=(-30, 70, 0), RightArm=(-30, -70, 0), LeftForeArm=(-35, 0, 0), RightForeArm=(-35, 0, 0))
CLAP = pose(LeftArm=(-65, 20, -25), RightArm=(-65, -20, 25), LeftForeArm=(-10, 0, -40), RightForeArm=(-10, 0, 40))
SIDE = pose(Hips=(0, 0, 90), LeftArm=(0, 65, 0), RightArm=(0, -65, 0), LeftUpLeg=(-20, 0, 0), LeftLeg=(35, 0, 0))
BACK = pose(Hips=(0, 0, 180), LeftArm=(0, 80, 0), RightArm=(0, -80, 0), LeftUpLeg=(-15, 0, 0), LeftLeg=(30, 0, 0))
FLOOR = pose(Hips=(40, 0, 0), Spine=(28, 0, 0), Spine1=(12, 0, 0), Head=(-22, 0, 0),
             LeftUpLeg=(-72, 10, 0), RightUpLeg=(-72, -10, 0), LeftLeg=(118, 0, 0), RightLeg=(118, 0, 0),
             LeftFoot=(-42, 0, 0), RightFoot=(-42, 0, 0), LeftArm=(0, 8, 0), RightArm=(0, -8, 0),
             LeftForeArm=(0, 0, 0), RightForeArm=(0, 0, 0), _hips_offset=(0, 0, -0.24))
SPIN = pose(Hips=(8, 16, 110), Spine=(8, -10, 0), Head=(-15, 8, 0), LeftArm=(0, 108, 0),
            RightArm=(0, -85, 0), LeftUpLeg=(-55, 20, 0), LeftLeg=(15, 0, 0))
SIT = pose(Hips=(-15, 0, 0), Spine=(15, 0, 0), Head=(0, 15, 0), LeftUpLeg=(-100, 15, 0),
           RightUpLeg=(-85, -18, 0), LeftLeg=(20, 0, 0), RightLeg=(30, 0, 0),
           LeftArm=(15, 35, 0), RightArm=(15, -35, 0), _hips_offset=(0, 0, -0.32))
MARCH = pose(LeftArm=(0, 90, 0), RightArm=(0, -90, 0), LeftUpLeg=(-75, 0, 0),
             LeftLeg=(85, 0, 0), Spine=(-5, 0, 0), Head=(15, 0, 0))
IDEA = pose(LeftArm=(0, 45, 0), LeftForeArm=(-10, 20, -110), RightArm=(0, -90, 0),
            Hips=(0, 18, 15), Head=(0, -18, -15))
DIVE = pose(Hips=(15, 0, 0), Spine=(30, 0, 0), LeftArm=(-85, 10, 0), RightArm=(-85, -10, 0),
            LeftUpLeg=(-35, 0, 0), RightUpLeg=(30, 0, 0), RightLeg=(65, 0, 0), Head=(-25, 0, 0))
SHOE = pose(LeftUpLeg=(-75, 10, 0), LeftLeg=(10, 0, 0), LeftFoot=(25, 0, 0),
            LeftArm=(-20, 40, -20), RightArm=(-25, -40, 20), Head=(25, 0, -20), Spine=(8, 0, 0))
CONFUSED = pose(LeftArm=(0, 120, 0), LeftForeArm=(0, 0, -115), LeftHand=(0, 0, -20),
                Head=(8, -20, 0), RightArm=(0, -45, 0))
CAT = pose(LeftArm=(0, 135, 0), RightArm=(0, -135, 0), LeftForeArm=(0, 0, -115), RightForeArm=(0, 0, 115),
           LeftHand=(0, 0, 30), RightHand=(0, 0, -30), LeftUpLeg=(0, 48, 0), LeftLeg=(15, 0, 0), Head=(-5, 8, 0))

N = NEUTRAL_READY
CLIPS = {
    'hip-sway': (60, [(0,N), (15,SWAY), (30,N), (45,mirror_pose(SWAY)), (60,N)]),
    'hip-roll': (60, [(0,N), (12,ROLL), (24,mirror_pose(ROLL)), (36,pose(Hips=(-12, -12, -14), Spine=(10, 9, 8))), (48,ROLL), (60,N)]),
    'beat-jump': (60, [(0,N), (7,CROUCH), (15,JUMP), (23,CROUCH), (30,N), (37,CROUCH), (45,JUMP), (53,CROUCH), (60,N)]),
    'finger-snap': (60, [(0,N), (10,SNAP), (15,pose(**{**SNAP, 'LeftHand': (0,0,20)})), (25,N), (40,mirror_pose(SNAP)), (45,mirror_pose(pose(**{**SNAP, 'LeftHand':(0,0,20)}))), (60,N)]),
    'clap': (60, [(0,N), (8,CLAP_OPEN), (15,CLAP), (23,CLAP_OPEN), (30,N), (38,CLAP_OPEN), (45,CLAP), (53,CLAP_OPEN), (60,N)]),
    'side-turn': (60, [(0,N), (15,SIDE), (30,SIDE), (45,pose(Hips=(0,0,45))), (60,N)]),
    'back-turn': (60, [(0,N), (12,SIDE), (24,BACK), (36,BACK), (48,SIDE), (60,N)]),
    'floor-touch': (60, [(0,N), (10,CROUCH), (24,FLOOR), (36,FLOOR), (50,CROUCH), (60,N)]),
}
for name, peak in [('spin',SPIN),('sit',SIT),('back',pose(**{**BACK,'LeftUpLeg':(-65,10,0),'RightArm':(0,-100,0)})),
                   ('march',MARCH),('idea',IDEA),('dive',DIVE),('shoe',SHOE),('confused',CONFUSED),('cat',CAT)]:
    CLIPS['error-'+name] = (30, [(0,N), (9,peak), (18,peak), (25,CROUCH if name=='sit' else N), (30,N)])


def solve_hand_targets(arm, targets):
    # Temporary Blender IK authoring only. Bake evaluated rotations into the FBX;
    # the Unity runtime needs no IK component or scene target objects.
    constraints = []
    targets_objects = []
    for side, position in targets.items():
        target = bpy.data.objects.new('AuthoringHandTarget', None)
        bpy.context.scene.collection.objects.link(target)
        target.location = arm.matrix_world @ Vector(position)
        bone_name = side if side.endswith('Foot') else side+'Hand'
        hand = arm.pose.bones['mixamorig:'+bone_name]
        constraint = hand.constraints.new('IK')
        constraint.target = target
        constraint.chain_count = 3
        constraint.use_tail = False
        constraints.append((hand, constraint))
        targets_objects.append(target)
    bpy.context.view_layer.update()
    evaluated = arm.evaluated_get(bpy.context.evaluated_depsgraph_get())
    matrices = {b.name: evaluated.pose.bones[b.name].matrix.copy() for b in arm.pose.bones}
    for bone, constraint in constraints:
        bone.constraints.remove(constraint)
    for obj in targets_objects:
        bpy.data.objects.remove(obj, do_unlink=True)
    for bone in arm.pose.bones:
        bone.matrix = matrices[bone.name]
    bpy.context.view_layer.update()


def export(name, end, frames):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(ARGS.rig))
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    scene = bpy.context.scene
    scene.render.fps = 60
    scene.frame_start, scene.frame_end = 0, end
    arm.animation_data_clear()
    arm.animation_data_create()
    action = bpy.data.actions.new(name=name)
    arm.animation_data.action = action
    for frame, spec in frames:
        scene.frame_set(frame)
        apply_pose(arm, spec)
        bpy.context.view_layer.update()
        if name == 'floor-touch':
            targets = {}
            if spec == FLOOR:
                targets.update({'Left': (0.16,-0.22,0.025), 'Right': (-0.16,-0.22,0.025)})
            for side in ('Left', 'Right'):
                foot = arm.pose.bones['mixamorig:'+side+'Foot']
                position = foot.head.copy()
                position.z = foot.bone.head_local.z
                targets[side+'Foot'] = position
            solve_hand_targets(arm, targets)
            for side in ('Left', 'Right'):
                foot = arm.pose.bones['mixamorig:'+side+'Foot']
                flat = foot.bone.matrix_local.copy()
                flat.translation = targets[side+'Foot']
                foot.matrix = flat
            bpy.context.view_layer.update()
        elif spec == CAT:
            solve_hand_targets(arm, {'Left': (0.10,-0.06,0.84), 'Right': (-0.12,-0.06,0.84)})
        elif spec == CONFUSED:
            solve_hand_targets(arm, {'Left': (0.07,-0.03,0.84)})
        elif spec == CLAP:
            solve_hand_targets(arm, {'Left': (0.018,-0.24,0.59), 'Right': (-0.018,-0.24,0.59)})
        keyframe_all(arm, frame)
    ensure_quaternion_continuity(action)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT/(name+'.fbx')), use_selection=True,
        object_types={'ARMATURE'}, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        armature_nodetype='NULL', bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=1,
        bake_anim_simplify_factor=0, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL')
    scene.frame_set(end // 2)
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 8
    scene.render.resolution_x = 360
    scene.render.resolution_y = 360
    scene.render.resolution_percentage = 100
    camera = bpy.data.objects.new('QA Camera', bpy.data.cameras.new('QA Camera'))
    scene.collection.objects.link(camera)
    camera.location = (0, -2.0, 0.45)
    camera.rotation_euler = (Vector((0, 0, 0.4)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = 1.1
    scene.camera = camera
    light = bpy.data.objects.new('QA Light', bpy.data.lights.new('QA Light', 'SUN'))
    scene.collection.objects.link(light)
    light.rotation_euler = Euler((0.5, -0.3, 0.3))
    light.data.energy = 3
    scene.render.filepath = str(ARGS.previews/(name+'.png'))
    bpy.ops.render.render(write_still=True)
    print('DANCE_CLIP_OK', name, end/60, flush=True)


if __name__ == '__main__':
    for name, (end, frames) in CLIPS.items():
        if ARGS.clip and name != ARGS.clip:
            continue
        export(name, end, frames)
