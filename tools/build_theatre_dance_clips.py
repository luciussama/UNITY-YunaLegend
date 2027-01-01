#!/usr/bin/env python3
"""Author the Theatre's original dance gestures inspired by real human pop choreography
(Just Dance 120 BPM 8-count routines: Call Me Maybe, Pulse & Punch, Swirl & Swipe, Pop & Lock).

R3 Human-Tempo Direction (Art Director + Character Designer + Technical Artist):
  - ONE complete human gesture per 2-beat clip (1.0s at 120 BPM): smooth arc into pose,
    deliberate hold / breathe / soft knee groove, and calm return. NEVER 3-4 frantic
    extremes inside 1 second.
  - Strictly enforces biomechanical angular-velocity (deg/s) and amplitude (deg) limits
    on every joint across all 8 dance motifs. If any joint exceeds human limits, export fails.
  - Natural proximal-to-distal flow: Hips/Legs lead (0f) -> Spine/Chest (+1.5..+3.5f) ->
    Shoulders (+2f) -> Arms (+3f) -> ForeArms (+4.5f) -> Hands (+6.5f wrist lag),
    and Neck (+2f) -> Head (+3.5f).
"""
import argparse
import math
from pathlib import Path
import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

ROOT = Path(__file__).resolve().parents[1]
PARSER = argparse.ArgumentParser()
PARSER.add_argument('--rig', type=Path, required=True)
PARSER.add_argument('--clip', type=str, default=None, help='Optional single clip name to regenerate')
PARSER.add_argument('--only-r4', action='store_true', help='Only export the 20 new R4 dance motifs')
PARSER.add_argument('--only-r6', action='store_true', help='Only export the 14 new R6 8-beat full-body phrases')
PARSER.add_argument('--previews', type=Path, default=ROOT / 'Evidence/teatro-danca-refino/blender-r3')
ARGS = PARSER.parse_args()
OUTPUT = ROOT / 'Assets/Art/Theatre/Resources/TheatreDance/Animations'
ARGS.previews.mkdir(parents=True, exist_ok=True)


# ---------------------------------------------------------------------------
# Biomechanical human limits (verified automatically on every dance motif)
# ---------------------------------------------------------------------------

# (max_amplitude_deg, max_angular_velocity_deg_per_sec) per joint
HUMAN_LIMITS = {
    "Hips": (120.0, 260.0),          # Up to ~115 deg turn, smooth <= 260 deg/s
    "Spine": (24.0, 115.0),
    "Spine1": (20.0, 110.0),
    "Spine2": (20.0, 110.0),
    "Neck": (26.0, 130.0),
    "Head": (34.0, 150.0),
    "LeftShoulder": (16.0, 95.0),
    "RightShoulder": (16.0, 95.0),
    "LeftArm": (105.0, 240.0),
    "RightArm": (105.0, 240.0),
    "LeftForeArm": (95.0, 260.0),
    "RightForeArm": (95.0, 260.0),
    "LeftHand": (30.0, 200.0),
    "RightHand": (30.0, 200.0),
    "LeftUpLeg": (78.0, 220.0),
    "RightUpLeg": (78.0, 220.0),
    "LeftLeg": (122.0, 270.0),
    "RightLeg": (122.0, 270.0),
    "LeftFoot": (48.0, 220.0),
    "RightFoot": (48.0, 220.0),
    "LeftToeBase": (24.0, 160.0),
    "RightToeBase": (24.0, 160.0),
}

R4_NEW_MOTIFS = {
    "arm-wave", "face-frame", "camera-point", "stop-hand", "hair-whip",
    "body-roll", "shoulder-shimmy", "hip-circle",
    "step-touch-left", "grapevine", "chasse-slide", "kick-ball-change", "stage-march", "sunshine-reach",
    "pivot-turn", "spin-pose",
    "knee-drop", "plie-releve",
    "star-freeze", "swimmer-arms",
}

R6_PHRASE_NAMES = {
    "phrase-timber-intro",
    "phrase-timber-lasso-travel",
    "phrase-timber-chop-chorus",
    "phrase-verse-grapevine-wave",
    "phrase-verse-heel-swagger",
    "phrase-verse-chasse-frame",
    "phrase-prechorus-pivot-build",
    "phrase-prechorus-ripple-march",
    "phrase-chorus-party-bounce",
    "phrase-chorus-lasso-return",
    "phrase-verse2-smooth-circles",
    "phrase-bridge-level-drop",
    "phrase-bridge-kick-spin",
    "phrase-finale-showstopper",
}

DANCE_MOTIF_NAMES = {
    "hip-sway", "hip-roll", "beat-jump", "finger-snap",
    "clap", "side-turn", "back-turn", "floor-touch",
} | R4_NEW_MOTIFS | R6_PHRASE_NAMES


# ---------------------------------------------------------------------------
# Coordinate-space helpers
# ---------------------------------------------------------------------------

def world_rot_to_bone_local_quat(bone, world_rot_mat):
    m = bone.matrix_local.to_3x3()
    local_mat = m.inverted() @ world_rot_mat @ m
    return local_mat.to_quaternion()


def world_offset_to_bone_local_loc(bone, world_vec):
    m = bone.matrix_local.to_3x3()
    return m.inverted() @ world_vec


def rot_world(pitch_x_deg=0.0, roll_neg_y_deg=0.0, yaw_z_deg=0.0):
    rx = Matrix.Rotation(math.radians(pitch_x_deg), 3, Vector((1.0, 0.0, 0.0)))
    ry = Matrix.Rotation(math.radians(roll_neg_y_deg), 3, Vector((0.0, -1.0, 0.0)))
    rz = Matrix.Rotation(math.radians(yaw_z_deg), 3, Vector((0.0, 0.0, 1.0)))
    return rz @ ry @ rx


# ---------------------------------------------------------------------------
# Smooth human easing & proximal-to-distal lag
# ---------------------------------------------------------------------------

def ease_value(u, mode="quint"):
    u = max(0.0, min(1.0, u))
    if mode == "smooth":
        return u * u * (3.0 - 2.0 * u)
    if mode == "quint":
        # Silky slow-in & slow-out (zero jerk at endpoints)
        return u * u * u * (u * (6.0 * u - 15.0) + 10.0)
    if mode == "out_cubic":
        inv = 1.0 - u
        return 1.0 - inv * inv * inv
    if mode == "in_out_sine":
        return 0.5 - 0.5 * math.cos(math.pi * u)
    return u


# Proximal-to-distal phase lag (in frames at 60 FPS).
# Hands clearly arrive AFTER forearms and arms; head trails trunk softly.
BONE_LAG_FRAMES = {
    "_hips_offset": 0.0,
    "Hips": 0.0,
    "LeftUpLeg": 0.0,
    "LeftLeg": 0.0,
    "LeftFoot": 0.0,
    "LeftToeBase": 0.0,
    "RightUpLeg": 0.0,
    "RightLeg": 0.0,
    "RightFoot": 0.0,
    "RightToeBase": 0.0,
    "Spine": 1.5,
    "Spine1": 2.5,
    "Spine2": 3.5,
    "LeftShoulder": 2.0,
    "RightShoulder": 2.0,
    "LeftArm": 3.0,
    "RightArm": 3.0,
    "LeftForeArm": 4.5,
    "RightForeArm": 4.5,
    "LeftHand": 6.5,
    "RightHand": 6.5,
    "Neck": 2.0,
    "Head": 3.5,
}

ALL_BONES = list(HUMAN_LIMITS.keys())


def lerp3(a, b, t):
    return (
        a[0] + (b[0] - a[0]) * t,
        a[1] + (b[1] - a[1]) * t,
        a[2] + (b[2] - a[2]) * t,
    )


def sample_timeline_channel(keyframes, frame_f, key, default_val, end_frame=60.0):
    t = max(0.0, min(end_frame, frame_f))
    if t <= keyframes[0][0]:
        return keyframes[0][1].get(key, default_val)
    if t >= keyframes[-1][0]:
        return keyframes[-1][1].get(key, default_val)

    for i in range(len(keyframes) - 1):
        f0, p0, _ = keyframes[i]
        f1, p1, ease_mode = keyframes[i + 1]
        if f0 <= t <= f1:
            span = max(1e-6, float(f1 - f0))
            u = (t - f0) / span
            e = ease_value(u, ease_mode)
            v0 = p0.get(key, default_val)
            v1 = p1.get(key, default_val)
            return lerp3(v0, v1, e)

    return keyframes[-1][1].get(key, default_val)


def evaluate_pose_at_frame(keyframes, frame, end_frame, lag_scale=1.0):
    out = {}
    out["_hips_offset"] = sample_timeline_channel(
        keyframes, float(frame), "_hips_offset", (0.0, 0.0, 0.0), end_frame=float(end_frame)
    )
    for bone_name in ALL_BONES:
        lag = BONE_LAG_FRAMES.get(bone_name, 0.0) * lag_scale
        # Smoothly taper lag over 16 frames near clip boundaries so limbs never snap back
        edge = min(frame, end_frame - frame)
        edge_weight = max(0.0, min(1.0, edge / 16.0))
        t_bone = float(frame) - lag * edge_weight
        out[bone_name] = sample_timeline_channel(
            keyframes, t_bone, bone_name, (0.0, 0.0, 0.0), end_frame=float(end_frame)
        )
    return out


def validate_human_limits(name, end_frame, keyframes, lag_scale):
    """Verify every joint stays within human amplitude & angular velocity bounds."""
    if name not in DANCE_MOTIF_NAMES:
        return

    dt = 1.0 / 60.0
    prev_spec = None
    max_vel = {}
    max_amp = {}
    violations = []

    for frame in range(0, end_frame + 1):
        spec = evaluate_pose_at_frame(keyframes, frame, end_frame, lag_scale=lag_scale)
        for bone in ALL_BONES:
            ang = spec[bone]
            amp = max(abs(ang[0]), abs(ang[1]), abs(ang[2]))
            max_amp[bone] = max(max_amp.get(bone, 0.0), amp)
            if prev_spec is not None:
                prev_ang = prev_spec[bone]
                delta = math.sqrt(
                    (ang[0] - prev_ang[0]) ** 2
                    + (ang[1] - prev_ang[1]) ** 2
                    + (ang[2] - prev_ang[2]) ** 2
                )
                vel = delta / dt
                max_vel[bone] = max(max_vel.get(bone, 0.0), vel)
        prev_spec = spec

    for bone, (amp_lim, vel_lim) in HUMAN_LIMITS.items():
        if max_amp.get(bone, 0.0) > amp_lim + 1e-3:
            violations.append(f"{bone} amp={max_amp[bone]:.1f}deg > {amp_lim:.1f}deg")
        if max_vel.get(bone, 0.0) > vel_lim + 1e-3:
            violations.append(f"{bone} vel={max_vel[bone]:.1f}deg/s > {vel_lim:.1f}deg/s")

    peak_bone = max(max_vel, key=max_vel.get)
    print(
        f"HUMAN_LIMITS_CHECK {name}: peak_vel={max_vel[peak_bone]:.1f}deg/s ({peak_bone}), "
        f"hips_vel={max_vel['Hips']:.1f}deg/s, arm_vel={max(max_vel['LeftArm'], max_vel['RightArm']):.1f}deg/s",
        flush=True,
    )
    if violations:
        raise RuntimeError(f"Human biomechanical limit violated in '{name}': " + "; ".join(violations))


def reset_pose(arm):
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = Quaternion((1.0, 0.0, 0.0, 0.0))
        pb.location = Vector((0.0, 0.0, 0.0))
        pb.scale = Vector((1.0, 1.0, 1.0))


def apply_pose(arm, pose_spec):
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


def ensure_quaternion_continuity(action):
    groups = {}
    for fc in action.fcurves:
        if fc.data_path.endswith("rotation_quaternion"):
            groups.setdefault(fc.data_path, {})[fc.array_index] = fc

    for path, comps in groups.items():
        if len(comps) != 4:
            continue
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


# ---------------------------------------------------------------------------
# Relaxed Human Groove Stance (soft knees, natural arms, warm posture)
# ---------------------------------------------------------------------------

GROOVE_BASE = {
    "_hips_offset": (0.0, 0.0, -0.02),
    "Hips": (2, 0, 0),
    "Spine": (2, 0, 0),
    "Spine1": (-1, 0, 0),
    "Spine2": (-2, 0, 0),
    "Neck": (0, 0, 0),
    "Head": (-2, 0, 0),
    "LeftShoulder": (0, 3, 0),
    "RightShoulder": (0, -3, 0),
    "LeftArm": (-8, 22, -10),
    "LeftForeArm": (-8, 12, -22),
    "LeftHand": (0, 0, -5),
    "RightArm": (-8, -22, 10),
    "RightForeArm": (-8, -12, 22),
    "RightHand": (0, 0, 5),
    "LeftUpLeg": (-10, 4, 3),
    "LeftLeg": (20, 0, 0),
    "LeftFoot": (-10, 0, 0),
    "LeftToeBase": (0, 0, 0),
    "RightUpLeg": (-10, -4, -3),
    "RightLeg": (20, 0, 0),
    "RightFoot": (-10, 0, 0),
    "RightToeBase": (0, 0, 0),
}


def pose(**changes):
    result = dict(GROOVE_BASE)
    result.update(changes)
    return result


# ===========================================================================
# NAMED HUMAN DANCE VOCABULARY (Just Dance 120 BPM Reference)
# Each motif = ONE complete human gesture across 2 beats (1.0s) with Hold/Breathe.
# ===========================================================================

# 1. STEP-TOUCH & GINGA LATERAL (hip-sway) — Just Dance "Call Me Maybe" counts 5-6
# One smooth weight transfer to right leg, left hand on hip, right arm sweeping arc,
# gentle hold with soft knee bounce, then calm return.
SWAY_ACCENT = pose(
    _hips_offset=(-0.09, -0.01, -0.045),
    Hips=(3, 14, -10),
    Spine=(-1, -7, 5),
    Spine1=(-1, -5, 4),
    Spine2=(-2, -4, 3),
    Neck=(1, 3, -3),
    Head=(2, 8, -6),
    LeftShoulder=(0, 8, -4),
    RightShoulder=(0, -6, 4),
    # Right arm sweeps gracefully out; left hand rests near waist/hip
    RightArm=(-14, -62, 14),
    RightForeArm=(-10, -14, 22),
    RightHand=(0, -10, 14),
    LeftArm=(6, 22, -16),
    LeftForeArm=(-12, 10, -52),
    LeftHand=(0, 6, -10),
    # Right leg bears weight (bent knee); left leg touches toe lightly out
    RightUpLeg=(-18, -8, -5),
    RightLeg=(36, 0, 0),
    RightFoot=(-18, 4, 0),
    LeftUpLeg=(-6, 16, 8),
    LeftLeg=(14, 0, 0),
    LeftFoot=(14, -6, 0),
    LeftToeBase=(-12, 0, 0),
)
SWAY_BREATHE = pose(**{
    **SWAY_ACCENT,
    "_hips_offset": (-0.08, -0.01, -0.03),
    "RightArm": (-16, -68, 12),
    "RightHand": (0, -14, 18),
    "Head": (0, 9, -7),
})

# 2. ONDA DE BRACO & BALANCO DE QUADRIL (hip-roll) — Just Dance "Pop & Lock" counts 5-8
# One fluid figure-half hip arc (left -> center-front -> gentle settle) with a smooth
# single-arm wave (shoulder -> elbow -> wrist lag) and soft shoulder groove.
ROLL_LEFT = pose(
    _hips_offset=(0.08, -0.035, -0.045),
    Hips=(-8, -13, 12),
    Spine=(6, 7, -6),
    Spine1=(4, 5, -5),
    Spine2=(-4, 4, -4),
    Neck=(-2, -3, 3),
    Head=(-2, -7, 7),
    LeftShoulder=(0, 10, 4),
    RightShoulder=(0, -8, -4),
    LeftArm=(-18, 58, -14),
    LeftForeArm=(-12, 16, -24),
    LeftHand=(0, 10, -12),
    RightArm=(6, -24, 16),
    RightForeArm=(-12, -10, 52),
    RightHand=(0, -8, 12),
    LeftUpLeg=(-18, 8, 5),
    LeftLeg=(36, 0, 0),
    LeftFoot=(-18, -4, 0),
    RightUpLeg=(-16, -12, -8),
    RightLeg=(24, 0, 0),
    RightFoot=(10, 6, 0),
    RightToeBase=(-10, 0, 0),
)
ROLL_FOLLOW = pose(
    _hips_offset=(0.03, -0.015, -0.03),
    Hips=(-4, -5, 4),
    Spine=(3, 3, -2),
    Spine2=(-3, 2, -2),
    Head=(-2, -4, 4),
    LeftArm=(-14, 46, -10),
    LeftForeArm=(-10, 14, -18),
    LeftHand=(0, 14, -16),
    RightArm=(-10, -38, 12),
    RightForeArm=(-10, -12, 32),
    LeftUpLeg=(-14, 6, 4),
    LeftLeg=(28, 0, 0),
    LeftFoot=(-14, 0, 0),
    RightUpLeg=(-14, -6, -4),
    RightLeg=(28, 0, 0),
    RightFoot=(-14, 0, 0),
)

# 3. SALTO POP CONTIDO COM PLIE E RESPIRO (beat-jump) — Just Dance "Swirl & Swipe" count 8
# ONE cheerful human hop (never two jumps in 1s!): calm plie -> light hop with open V arms ->
# cushioned landing on beat 2 -> relaxed hold/breathe.
JUMP_PLIE = pose(
    _hips_offset=(0.02, 0.01, -0.075),
    Hips=(6, -4, 4),
    Spine=(5, 2, -2),
    Head=(3, -3, 2),
    LeftArm=(-14, 30, -14),
    LeftForeArm=(-10, 10, -30),
    RightArm=(-14, -30, 14),
    RightForeArm=(-10, -10, 30),
    LeftUpLeg=(-26, 7, 4),
    LeftLeg=(50, 0, 0),
    LeftFoot=(-20, 0, 0),
    RightUpLeg=(-24, -7, -4),
    RightLeg=(46, 0, 0),
    RightFoot=(-18, 0, 0),
)
JUMP_PEAK = pose(
    _hips_offset=(-0.02, -0.01, 0.10),
    Hips=(-5, 5, -5),
    Spine=(-4, -3, 3),
    Spine2=(-4, -2, 2),
    Neck=(-3, 2, -2),
    Head=(-6, 5, -4),
    LeftShoulder=(0, 10, -4),
    RightShoulder=(0, -10, 4),
    LeftArm=(-14, 58, -10),
    LeftForeArm=(-8, 12, -18),
    LeftHand=(0, 8, -8),
    RightArm=(-14, -58, 10),
    RightForeArm=(-8, -12, 18),
    RightHand=(0, -8, 8),
    # Asymmetric playful hop: left knee slightly lifted, right leg relaxed
    LeftUpLeg=(-30, 10, 6),
    LeftLeg=(48, 0, 0),
    LeftFoot=(6, 0, 0),
    RightUpLeg=(-10, -8, -4),
    RightLeg=(28, 0, 0),
    RightFoot=(6, 0, 0),
)
JUMP_LAND = pose(
    _hips_offset=(-0.05, -0.005, -0.065),
    Hips=(5, 7, -5),
    Spine=(3, -4, 4),
    Spine2=(-3, -3, 3),
    Neck=(-2, 3, -3),
    Head=(-3, 5, -4),
    LeftArm=(-14, 40, -12),
    LeftForeArm=(-10, 12, -24),
    RightArm=(-12, -42, 12),
    RightForeArm=(-10, -12, 22),
    RightUpLeg=(-26, -7, -4),
    RightLeg=(50, 0, 0),
    RightFoot=(-20, 0, 0),
    LeftUpLeg=(-20, 10, 5),
    LeftLeg=(38, 0, 0),
    LeftFoot=(-16, 0, 0),
)

# 4. MAO NO QUADRIL & ESTALO COM OLHAR (finger-snap) — Just Dance "Call Me Maybe" counts 3-4
# One stylish left-side snap: weight slides left, right hand on hip, left arm rises in
# graceful arc to shoulder/face height with wrist turn on beat 2, holds with head tilt.
SNAP_POSE = pose(
    _hips_offset=(0.085, -0.01, -0.04),
    Hips=(2, -13, 10),
    Spine=(-2, 7, -5),
    Spine1=(-2, 5, -4),
    Spine2=(-3, 3, -3),
    Neck=(-2, -5, 7),
    Head=(-3, -10, 14),
    LeftShoulder=(0, 11, -4),
    RightShoulder=(0, -5, 6),
    LeftArm=(-22, 62, -16),
    LeftForeArm=(-16, 18, -54),
    LeftHand=(0, 10, 10),
    RightArm=(8, -22, 18),
    RightForeArm=(-14, -10, 58),
    RightHand=(0, -8, 10),
    LeftUpLeg=(-18, 8, 5),
    LeftLeg=(34, 0, 0),
    LeftFoot=(-16, 0, 0),
    RightUpLeg=(-12, -14, -10),
    RightLeg=(22, 0, 0),
    RightFoot=(14, 6, 0),
    RightToeBase=(-12, 0, 0),
)
SNAP_HOLD = pose(**{
    **SNAP_POSE,
    "_hips_offset": (0.08, -0.01, -0.03),
    "LeftHand": (0, 14, -6),  # Wrist follows through gently after the snap
    "Head": (-4, -11, 16),
})

# 5. VARREDURA DE BRACOS EM ARCO & PALMA COM PAUSA (clap) — Just Dance "Pulse & Punch" counts 7-8
# One crisp celebratory clap on beat 2 preceded by a graceful arm sweep, followed by a clean hold.
CLAP_OPEN = pose(
    _hips_offset=(0.04, -0.01, -0.02),
    Hips=(-2, -5, 4),
    Spine=(-3, 3, -2),
    Spine2=(-4, 2, -2),
    Head=(-5, -4, 4),
    LeftArm=(-18, 44, -10),
    LeftForeArm=(-12, 12, -22),
    RightArm=(-18, -44, 10),
    RightForeArm=(-12, -12, 22),
    LeftUpLeg=(-12, 8, 4),
    LeftLeg=(24, 0, 0),
    LeftFoot=(-12, 0, 0),
    RightUpLeg=(-12, -8, -4),
    RightLeg=(24, 0, 0),
    RightFoot=(-12, 0, 0),
)
CLAP_HIT = pose(
    _hips_offset=(-0.06, -0.015, -0.05),
    Hips=(4, 11, -8),
    Spine=(3, -6, 5),
    Spine1=(2, -4, 3),
    Spine2=(-2, -3, 3),
    Neck=(2, 4, -4),
    Head=(5, 8, -6),
    LeftArm=(-42, 22, -22),
    LeftForeArm=(-12, 8, -36),
    RightArm=(-42, -22, 22),
    RightForeArm=(-12, -8, 36),
    RightUpLeg=(-20, -8, -5),
    RightLeg=(38, 0, 0),
    RightFoot=(-18, 0, 0),
    LeftUpLeg=(-18, 10, 6),
    LeftLeg=(28, 0, 0),
    LeftFoot=(12, 0, 0),
    LeftToeBase=(-12, 0, 0),
)

# 6. PASSO DIAGONAL DE PERFIL COM POSE (side-turn) — Just Dance "Swirl & Swipe" counts 3-4
# Smooth three-quarter diagonal turn (+64 deg yaw — well inside human speed limit),
# one arm sweeping out, head smiling back toward audience, clean hold & calm return.
SIDE_POSE = pose(
    _hips_offset=(0.08, -0.02, -0.05),
    Hips=(3, -10, 64),
    Spine=(-3, 6, -8),
    Spine1=(-3, 4, -8),
    Spine2=(-4, 4, -10),
    Neck=(-2, -3, -14),
    Head=(-3, -6, -24),  # Warm eye contact with audience
    LeftShoulder=(0, 10, -4),
    RightShoulder=(0, -8, 4),
    LeftArm=(-22, 72, -12),
    LeftForeArm=(-10, 14, -20),
    LeftHand=(0, 10, -10),
    RightArm=(10, -46, 16),
    RightForeArm=(-12, -12, 36),
    RightHand=(0, -8, 10),
    LeftUpLeg=(-24, 6, 4),
    LeftLeg=(44, 0, 0),
    LeftFoot=(-20, 0, 0),
    RightUpLeg=(8, -10, -6),
    RightLeg=(16, 0, 0),
    RightFoot=(14, 0, 0),
    RightToeBase=(-12, 0, 0),
)

# 7. GIRO GRACIOSO COM OLHAR POR CIMA DO OMBRO (back-turn)
# Smooth 74-degree opposite-side theatrical turn (strictly inside <=260 deg/s human limit),
# expressive over-the-shoulder glance at the audience, deliberate hold, and calm return.
BACK_POSE = pose(
    _hips_offset=(-0.07, -0.015, -0.05),
    Hips=(4, 10, -64),
    Spine=(-3, -6, 8),
    Spine1=(-3, -5, 8),
    Spine2=(-4, -4, 10),
    Neck=(-2, 4, 16),
    Head=(-3, 8, 26),  # Playful over-the-shoulder look back at audience
    LeftShoulder=(0, 10, -4),
    RightShoulder=(0, -10, 4),
    LeftArm=(-16, 68, -10),
    LeftForeArm=(-12, 14, -22),
    LeftHand=(0, 10, -10),
    RightArm=(-10, -58, 14),
    RightForeArm=(-14, -12, 32),
    RightHand=(0, -10, 10),
    LeftUpLeg=(-20, 8, 5),
    LeftLeg=(38, 0, 0),
    LeftFoot=(-18, 0, 0),
    RightUpLeg=(-8, -14, -8),
    RightLeg=(20, 0, 0),
    RightFoot=(14, 0, 0),
    RightToeBase=(-12, 0, 0),
)

# 8. DESCIDA TEATRAL CONTROLADA E SUBIDA EM ONDA (floor-touch)
# Controlled theatrical descent to floor touch on beat 2 (frame 30, hips -0.23m),
# clean hold smiling at audience, and calm unrolling rise back to base.
FLOOR_TOUCH_POSE = pose(
    _hips_offset=(0.0, -0.02, -0.23),
    Hips=(24, 3, -3),
    Spine=(16, -2, 2),
    Spine1=(8, -1, 1),
    Spine2=(0, 0, 0),
    Neck=(-18, 2, -2),
    Head=(-28, 4, -3),
    LeftArm=(-14, 14, 0),
    RightArm=(-14, -14, 0),
    LeftForeArm=(0, 0, 0),
    RightForeArm=(0, 0, 0),
    LeftUpLeg=(-58, 10, 4),
    RightUpLeg=(-56, -12, -5),
    LeftLeg=(90, 0, 0),
    RightLeg=(88, 0, 0),
    LeftFoot=(-32, 0, 0),
    RightFoot=(-32, 0, 0),
)


# ---------------------------------------------------------------------------
# 9 Error Reactions (preserved silhouettes & friendly human timing)
# ---------------------------------------------------------------------------

CROUCH_RECOVER = pose(
    _hips_offset=(0.0, 0.0, -0.09),
    Hips=(6, 0, 0),
    Spine=(4, 0, 0),
    Head=(2, 0, 0),
    LeftUpLeg=(-32, 6, 3),
    RightUpLeg=(-32, -6, -3),
    LeftLeg=(60, 0, 0),
    RightLeg=(60, 0, 0),
    LeftFoot=(-28, 0, 0),
    RightFoot=(-28, 0, 0),
)

SPIN = pose(
    _hips_offset=(0.04, 0.0, -0.03),
    Hips=(6, 14, 96),
    Spine=(6, -10, -4),
    Neck=(-4, 5, 6),
    Head=(-12, 10, 12),
    LeftArm=(-10, 96, -8),
    LeftForeArm=(-10, 12, -20),
    RightArm=(-8, -76, 12),
    LeftUpLeg=(-48, 18, 6),
    LeftLeg=(22, 0, 0),
)
SIT = pose(
    _hips_offset=(0.0, 0.03, -0.30),
    Hips=(-14, 4, 0),
    Spine=(14, -4, 0),
    Neck=(4, 6, -4),
    Head=(4, 16, -8),
    LeftUpLeg=(-96, 14, 6),
    RightUpLeg=(-82, -16, -6),
    LeftLeg=(22, 0, 0),
    RightLeg=(30, 0, 0),
    LeftArm=(14, 38, -10),
    RightArm=(14, -38, 10),
)
ERR_BACK = pose(
    _hips_offset=(-0.04, 0.0, -0.04),
    Hips=(4, 10, 140),
    Spine=(-4, -6, -6),
    Neck=(-4, 6, -16),
    Head=(-6, 10, -26),
    LeftArm=(-10, 82, -10),
    RightArm=(-10, -92, 12),
    LeftUpLeg=(-56, 10, 4),
    LeftLeg=(30, 0, 0),
)
MARCH = pose(
    _hips_offset=(0.03, -0.015, -0.03),
    Hips=(-4, -8, 6),
    Spine=(-4, 4, -4),
    Neck=(3, -3, 3),
    Head=(12, -6, 5),
    LeftArm=(-8, 86, -8),
    RightArm=(-8, -86, 8),
    LeftUpLeg=(-70, 6, 4),
    LeftLeg=(80, 0, 0),
)
IDEA = pose(
    _hips_offset=(-0.06, -0.01, -0.035),
    Hips=(2, 16, 12),
    Spine=(-4, -8, -6),
    Neck=(-2, -6, -6),
    Head=(-5, -14, -12),
    LeftArm=(-12, 48, -10),
    LeftForeArm=(-10, 18, -96),
    RightArm=(-8, -84, 10),
    RightUpLeg=(-16, -8, -4),
    RightLeg=(32, 0, 0),
)
DIVE = pose(
    _hips_offset=(0.0, -0.05, -0.05),
    Hips=(14, 0, 0),
    Spine=(24, 0, 0),
    Spine1=(8, 0, 0),
    Neck=(-8, 0, 0),
    Head=(-22, 4, -4),
    LeftArm=(-82, 12, -8),
    RightArm=(-82, -12, 8),
    LeftUpLeg=(-32, 6, 4),
    LeftLeg=(48, 0, 0),
    RightUpLeg=(28, -6, -4),
    RightLeg=(60, 0, 0),
)
SHOE = pose(
    _hips_offset=(0.04, 0.0, -0.03),
    Hips=(-4, -8, 6),
    Spine=(6, 4, -4),
    Neck=(6, 4, -6),
    Head=(22, 4, -18),
    LeftUpLeg=(-68, 10, 6),
    LeftLeg=(14, 0, 0),
    LeftFoot=(22, 0, 0),
    LeftArm=(-18, 42, -18),
    RightArm=(-22, -42, 18),
)
CONFUSED = pose(
    _hips_offset=(-0.05, 0.0, -0.035),
    Hips=(2, 10, -6),
    Spine=(2, -5, 4),
    Neck=(4, -8, 4),
    Head=(8, -18, 6),
    LeftArm=(-8, 102, -6),
    LeftForeArm=(0, 0, -96),
    LeftHand=(0, 0, -18),
    RightArm=(-6, -44, 10),
)
CAT = pose(
    _hips_offset=(0.05, -0.01, -0.03),
    Hips=(-2, -10, 6),
    Spine=(-2, 5, -4),
    Neck=(-2, 5, -4),
    Head=(-5, 10, -6),
    LeftArm=(-8, 108, 0),
    RightArm=(-8, -108, 0),
    LeftForeArm=(0, 0, -98),
    RightForeArm=(0, 0, 98),
    LeftHand=(0, 0, 24),
    RightHand=(0, 0, -24),
    LeftUpLeg=(-10, 42, 6),
    LeftLeg=(20, 0, 0),
)


# ---------------------------------------------------------------------------
# Clip Timelines: ONE human gesture per 2-beat clip (60 frames = 1.0s)
# Structure: Calm entry (0) -> Smooth arc to accent (26..30) -> Hold/Breathe (30..44) -> Calm return (60)
# ---------------------------------------------------------------------------

G = GROOVE_BASE

CLIPS = {
    'hip-sway': (60, 1.0, [
        (0, G, 'in_out_sine'),
        (26, SWAY_ACCENT, 'in_out_sine'),
        (36, SWAY_BREATHE, 'in_out_sine'),
        (60, G, 'in_out_sine'),
    ]),
    'hip-roll': (60, 1.0, [
        (0, G, 'in_out_sine'),
        (26, ROLL_LEFT, 'in_out_sine'),
        (38, ROLL_FOLLOW, 'in_out_sine'),
        (60, G, 'in_out_sine'),
    ]),
    'beat-jump': (60, 0.9, [
        (0, G, 'in_out_sine'),
        (14, JUMP_PLIE, 'in_out_sine'),
        (28, JUMP_PEAK, 'in_out_sine'),
        (42, JUMP_LAND, 'in_out_sine'),
        (60, G, 'in_out_sine'),
    ]),
    'finger-snap': (60, 1.0, [
        (0, G, 'in_out_sine'),
        (26, SNAP_POSE, 'in_out_sine'),
        (36, SNAP_HOLD, 'in_out_sine'),
        (60, G, 'in_out_sine'),
    ]),
    'clap': (60, 0.85, [
        (0, G, 'in_out_sine'),
        (14, CLAP_OPEN, 'in_out_sine'),
        (30, CLAP_HIT, 'in_out_sine'),
        (38, CLAP_HIT, 'in_out_sine'),
        (60, G, 'in_out_sine'),
    ]),
    'side-turn': (60, 0.9, [
        (0, G, 'in_out_sine'),
        (26, SIDE_POSE, 'in_out_sine'),
        (36, SIDE_POSE, 'in_out_sine'),
        (60, G, 'in_out_sine'),
    ]),
    'back-turn': (60, 0.9, [
        (0, G, 'in_out_sine'),
        (28, BACK_POSE, 'in_out_sine'),
        (34, BACK_POSE, 'in_out_sine'),
        (60, G, 'in_out_sine'),
    ]),
    'floor-touch': (60, 0.85, [
        (0, G, 'in_out_sine'),
        (28, FLOOR_TOUCH_POSE, 'in_out_sine'),
        (34, FLOOR_TOUCH_POSE, 'in_out_sine'),
        (60, G, 'in_out_sine'),
    ]),
}

# ===========================================================================
# R4 EXPANDED VOCABULARY (+20 NAMED HUMAN MOTIFS -> 28 TOTAL DANCE MOTIFS)
# ===========================================================================

# 9. ARM-WAVE (Jazz Funk Tutorial - The Arm Wave: right -> chest -> left)
ARM_WAVE_R = pose(
    _hips_offset=(-0.05, 0.0, -0.03),
    Hips=(2, 8, -6),
    Spine=(0, -4, 3),
    Head=(-2, 5, -4),
    RightShoulder=(0, -12, 0),
    RightArm=(-12, -60, 8),
    RightForeArm=(-14, -18, 30),
    RightHand=(0, -14, 14),
    LeftArm=(-10, 34, -10),
    LeftForeArm=(-8, 10, -24),
    RightUpLeg=(-16, -6, -4), RightLeg=(32, 0, 0), RightFoot=(-16, 0, 0),
)
ARM_WAVE_L = pose(
    _hips_offset=(0.05, 0.0, -0.03),
    Hips=(2, -8, 6),
    Spine=(0, 4, -3),
    Head=(-2, -5, 4),
    LeftShoulder=(0, 12, 0),
    LeftArm=(-12, 60, -8),
    LeftForeArm=(-14, 18, -30),
    LeftHand=(0, 14, -14),
    RightArm=(-10, -34, 10),
    RightForeArm=(-8, -10, 24),
    LeftUpLeg=(-16, 6, 4), LeftLeg=(32, 0, 0), LeftFoot=(-16, 0, 0),
)

# 10. FACE-FRAME (Jazz Funk Tutorial - The Frame Pose)
FACE_FRAME_POSE = pose(
    _hips_offset=(0.07, -0.015, -0.045),
    Hips=(3, -12, 8),
    Spine=(-2, 6, -4),
    Spine2=(-3, 4, -4),
    Neck=(-2, -4, 4),
    Head=(-4, -9, 6),
    LeftShoulder=(0, 8, -4), RightShoulder=(0, -8, 4),
    LeftArm=(-30, 56, -20), LeftForeArm=(-16, 14, -64), LeftHand=(0, 12, -14),
    RightArm=(-30, -56, 20), RightForeArm=(-16, -14, 64), RightHand=(0, -12, 14),
    LeftUpLeg=(-18, 8, 5), LeftLeg=(36, 0, 0), LeftFoot=(-18, 0, 0),
    RightUpLeg=(-10, -14, -8), RightLeg=(18, 0, 0), RightFoot=(12, 0, 0), RightToeBase=(-10, 0, 0),
)

# 11. CAMERA-POINT (Just Dance "Uptown Funk" - "Don't Believe Me, Just Watch" Point)
CAMERA_POINT_POSE = pose(
    _hips_offset=(-0.07, -0.025, -0.045),
    Hips=(3, 12, -14),
    Spine=(-2, -6, 8),
    Spine2=(-3, -4, 8),
    Neck=(-2, 3, -6),
    Head=(-4, 7, -10),
    RightShoulder=(0, -8, 6),
    RightArm=(-52, -18, 12), RightForeArm=(-10, -6, 14), RightHand=(0, -8, 8),
    LeftArm=(8, 22, -18), LeftForeArm=(-12, 10, -56), LeftHand=(0, 8, -12),
    RightUpLeg=(-20, -8, -4), RightLeg=(38, 0, 0), RightFoot=(-18, 0, 0),
    LeftUpLeg=(-8, 14, 8), LeftLeg=(16, 0, 0), LeftFoot=(12, 0, 0), LeftToeBase=(-10, 0, 0),
)

# 12. STOP-HAND (Just Dance "Wannabe" - "Stop Right Now" Hand)
STOP_HAND_POSE = pose(
    _hips_offset=(0.08, -0.02, -0.045),
    Hips=(3, -12, 14),
    Spine=(-2, 6, -8),
    Spine2=(-3, 4, -8),
    Neck=(-2, -3, 6),
    Head=(-3, -8, 10),
    LeftArm=(-52, 18, -10), LeftForeArm=(-8, 6, -12), LeftHand=(0, 18, -8),
    RightArm=(6, -24, 18), RightForeArm=(-14, -10, 56), RightHand=(0, -8, 10),
    LeftUpLeg=(-20, 8, 4), LeftLeg=(38, 0, 0), LeftFoot=(-18, 0, 0),
    RightUpLeg=(-10, -14, -8), RightLeg=(20, 0, 0), RightFoot=(12, 0, 0),
)

# 13. HAIR-WHIP (Jazz Funk Tutorial - Controlled Hair Whip + Freeze)
HAIR_WHIP_PREP = pose(
    _hips_offset=(0.04, 0.0, -0.04),
    Hips=(4, -6, 8),
    Spine=(3, 4, -4),
    Neck=(2, 3, 5),
    Head=(4, 5, 9),
    LeftArm=(-12, 34, -12), RightArm=(-12, -34, 12),
    LeftUpLeg=(-16, 6, 4), LeftLeg=(32, 0, 0), LeftFoot=(-16, 0, 0),
    RightUpLeg=(-16, -6, -4), RightLeg=(32, 0, 0), RightFoot=(-16, 0, 0),
)
HAIR_WHIP_FREEZE = pose(
    _hips_offset=(-0.08, -0.015, -0.045),
    Hips=(-3, 14, -14),
    Spine=(-4, -8, 8),
    Spine2=(-4, -5, 8),
    Neck=(-3, -4, -6),
    Head=(-6, -8, -10),
    LeftArm=(-16, 64, -12), LeftForeArm=(-10, 14, -22),
    RightArm=(8, -26, 18), RightForeArm=(-14, -10, 58),
    RightUpLeg=(-20, -8, -4), RightLeg=(38, 0, 0), RightFoot=(-18, 0, 0),
    LeftUpLeg=(-8, 16, 8), LeftLeg=(16, 0, 0), LeftFoot=(12, 0, 0),
)

# 14. BODY-ROLL (Just Dance "Can't Stop the Feeling!" - Top-to-Bottom Body Roll)
BODY_ROLL_CHEST = pose(
    _hips_offset=(0.0, -0.025, -0.02),
    Hips=(8, 0, 0),
    Spine=(-10, 0, 0),
    Spine1=(-10, 0, 0),
    Spine2=(-8, 0, 0),
    Neck=(-4, 0, 0),
    Head=(-8, 4, -3),
    LeftArm=(8, 36, -14), LeftForeArm=(-12, 12, -34),
    RightArm=(8, -36, 14), RightForeArm=(-12, -12, 34),
    LeftUpLeg=(-14, 6, 4), LeftLeg=(28, 0, 0), LeftFoot=(-14, 0, 0),
    RightUpLeg=(-14, -6, -4), RightLeg=(28, 0, 0), RightFoot=(-14, 0, 0),
)
BODY_ROLL_LOW = pose(
    _hips_offset=(0.0, 0.03, -0.085),
    Hips=(-12, 0, 0),
    Spine=(10, 0, 0),
    Spine1=(8, 0, 0),
    Spine2=(6, 0, 0),
    Neck=(2, 0, 0),
    Head=(-6, -4, 3),
    LeftArm=(-18, 46, -12), LeftForeArm=(-12, 14, -28),
    RightArm=(-18, -46, 12), RightForeArm=(-12, -14, 28),
    LeftUpLeg=(-32, 8, 4), LeftLeg=(60, 0, 0), LeftFoot=(-28, 0, 0),
    RightUpLeg=(-32, -8, -4), RightLeg=(60, 0, 0), RightFoot=(-28, 0, 0),
)

# 15. SHOULDER-SHIMMY (Just Dance "Uptown Funk" - "Hot Damn" Shoulder Pop)
SHIMMY_A = pose(
    _hips_offset=(0.04, -0.01, -0.045),
    Hips=(3, -8, 6),
    Spine=(0, 4, -4),
    Spine2=(-2, 4, -10),
    Head=(-2, -6, 6),
    LeftShoulder=(0, 10, -7), RightShoulder=(0, -5, 7),
    LeftArm=(-14, 44, -18), LeftForeArm=(-14, 14, -44),
    RightArm=(-10, -34, 14), RightForeArm=(-12, -12, 38),
    LeftUpLeg=(-18, 6, 4), LeftLeg=(36, 0, 0), LeftFoot=(-18, 0, 0),
    RightUpLeg=(-16, -8, -4), RightLeg=(32, 0, 0), RightFoot=(-16, 0, 0),
)
SHIMMY_B = pose(
    _hips_offset=(-0.04, -0.01, -0.045),
    Hips=(3, 8, -6),
    Spine=(0, -4, 4),
    Spine2=(-2, -4, 10),
    Head=(-2, 6, -6),
    LeftShoulder=(0, 5, 7), RightShoulder=(0, -10, -7),
    LeftArm=(-10, 34, -14), LeftForeArm=(-12, 12, -38),
    RightArm=(-14, -44, 18), RightForeArm=(-14, -14, 44),
    LeftUpLeg=(-16, 8, 4), LeftLeg=(32, 0, 0), LeftFoot=(-16, 0, 0),
    RightUpLeg=(-18, -6, -4), RightLeg=(36, 0, 0), RightFoot=(-18, 0, 0),
)

# 16. HIP-CIRCLE (Jazz Funk Tutorial - 360 Hip Circle)
HIP_CIRC_R = pose(
    _hips_offset=(-0.08, -0.02, -0.045),
    Hips=(-6, 14, -12),
    Spine=(4, -8, 6), Spine2=(-2, -4, 4),
    Head=(-2, 6, -5),
    LeftArm=(-10, 42, -12), LeftForeArm=(-10, 14, -26),
    RightArm=(-10, -42, 12), RightForeArm=(-10, -14, 26),
    RightUpLeg=(-18, -8, -4), RightLeg=(36, 0, 0), RightFoot=(-18, 0, 0),
    LeftUpLeg=(-16, 12, 6), LeftLeg=(30, 0, 0), LeftFoot=(-14, 0, 0),
)
HIP_CIRC_BACK = pose(
    _hips_offset=(0.0, 0.045, -0.06),
    Hips=(14, 0, 0),
    Spine=(-8, 0, 0), Spine2=(4, 0, 0),
    Head=(-4, 0, 0),
    LeftArm=(-12, 48, -12), RightArm=(-12, -48, 12),
    LeftUpLeg=(-24, 8, 4), LeftLeg=(46, 0, 0), LeftFoot=(-22, 0, 0),
    RightUpLeg=(-24, -8, -4), RightLeg=(46, 0, 0), RightFoot=(-22, 0, 0),
)
HIP_CIRC_L = pose(
    _hips_offset=(0.08, -0.02, -0.045),
    Hips=(-6, -14, 12),
    Spine=(4, 8, -6), Spine2=(-2, 4, -4),
    Head=(-2, -6, 5),
    LeftArm=(-10, 42, -12), LeftForeArm=(-10, 14, -26),
    RightArm=(-10, -42, 12), RightForeArm=(-10, -14, 26),
    LeftUpLeg=(-18, 8, 4), LeftLeg=(36, 0, 0), LeftFoot=(-18, 0, 0),
    RightUpLeg=(-16, -12, -6), RightLeg=(30, 0, 0), RightFoot=(-14, 0, 0),
)

# 17. STEP-TOUCH-LEFT (Pop-Jazz Footwork Tutorial - Step-Touch Left)
STEP_LEFT_POSE = pose(
    _hips_offset=(0.095, -0.01, -0.045),
    Hips=(3, -14, 10),
    Spine=(-1, 7, -5), Spine1=(-1, 5, -4), Spine2=(-2, 4, -3),
    Neck=(1, -3, 3), Head=(2, -8, 6),
    LeftArm=(-14, 62, -14), LeftForeArm=(-10, 14, -22), LeftHand=(0, 10, -14),
    RightArm=(6, -22, 16), RightForeArm=(-12, -10, 52), RightHand=(0, -6, 10),
    LeftUpLeg=(-18, 8, 5), LeftLeg=(36, 0, 0), LeftFoot=(-18, -4, 0),
    RightUpLeg=(-6, -16, -8), RightLeg=(14, 0, 0), RightFoot=(14, 6, 0), RightToeBase=(-12, 0, 0),
)

# 18. GRAPEVINE (Pop-Jazz Footwork Tutorial - Lateral Step + Behind Cross)
GRAPEVINE_CROSS = pose(
    _hips_offset=(-0.10, 0.01, -0.05),
    Hips=(4, 12, -18),
    Spine=(-2, -6, 10), Spine2=(-3, -4, 8),
    Head=(-2, 7, -10),
    LeftArm=(-16, 56, -12), LeftForeArm=(-10, 14, -24),
    RightArm=(-16, -56, 12), RightForeArm=(-10, -14, 24),
    # Right leg planted, left leg crosses stylishly behind
    RightUpLeg=(-18, -6, -4), RightLeg=(36, 0, 0), RightFoot=(-18, 0, 0),
    LeftUpLeg=(12, -14, -10), LeftLeg=(34, 0, 0), LeftFoot=(12, 0, 0),
)

# 19. CHASSE-SLIDE (Pop-Jazz Footwork Tutorial - Gliding Side Chasse)
CHASSE_GLIDE = pose(
    _hips_offset=(0.11, -0.015, 0.025),
    Hips=(-4, -12, 8),
    Spine=(-4, 6, -4), Spine2=(-5, 4, -4),
    Head=(-6, -7, 6),
    LeftArm=(-14, 62, -10), LeftForeArm=(-8, 12, -16), LeftHand=(0, 10, -10),
    RightArm=(-14, -58, 10), RightForeArm=(-8, -12, 18), RightHand=(0, -10, 10),
    LeftUpLeg=(-20, 16, 8), LeftLeg=(28, 0, 0), LeftFoot=(8, 0, 0),
    RightUpLeg=(-8, -10, -4), RightLeg=(22, 0, 0), RightFoot=(10, 0, 0),
)

# 20. KICK-BALL-CHANGE (Pop-Jazz Footwork Tutorial - Low Jazz Kick + Weight Shift)
KICK_PEAK = pose(
    _hips_offset=(0.05, 0.01, -0.03),
    Hips=(-6, -10, 10),
    Spine=(-4, 6, -6), Spine2=(-4, 4, -4),
    Head=(-4, -7, 6),
    LeftArm=(-14, 64, -12), LeftForeArm=(-10, 14, -20),
    RightArm=(-24, -48, 16), RightForeArm=(-14, -12, 34),
    # Left leg planted; right leg kicks low-forward with pointed toe
    LeftUpLeg=(-16, 6, 4), LeftLeg=(32, 0, 0), LeftFoot=(-16, 0, 0),
    RightUpLeg=(-40, -6, -4), RightLeg=(16, 0, 0), RightFoot=(18, 0, 0), RightToeBase=(-12, 0, 0),
)

# 21. STAGE-MARCH (Pop-Jazz Footwork Tutorial - High-Knee Staged March)
MARCH_STEP = pose(
    _hips_offset=(-0.03, -0.02, -0.02),
    Hips=(-4, 8, -8),
    Spine=(-4, -4, 6), Spine2=(-4, -4, 6),
    Head=(-5, 6, -6),
    RightArm=(-38, -52, 16), RightForeArm=(-14, -10, 48),
    LeftArm=(16, 30, -12), LeftForeArm=(-12, 10, -44),
    # Left knee lifted parallel; right leg strong support
    LeftUpLeg=(-48, 6, 4), LeftLeg=(68, 0, 0), LeftFoot=(14, 0, 0),
    RightUpLeg=(-12, -4, -3), RightLeg=(24, 0, 0), RightFoot=(-12, 0, 0),
)

# 22. SUNSHINE-REACH (Just Dance "Can't Stop the Feeling!" - Pocket Tap -> Radiate Up)
SUNSHINE_LOW = pose(
    _hips_offset=(0.04, -0.01, -0.065),
    Hips=(8, -8, 6),
    Spine=(6, 4, -4),
    Head=(4, -6, 6),
    LeftArm=(-12, 28, -14), LeftForeArm=(-14, 8, -36),
    RightArm=(-12, -28, 14), RightForeArm=(-14, -8, 36),
    LeftUpLeg=(-26, 8, 4), LeftLeg=(50, 0, 0), LeftFoot=(-24, 0, 0),
    RightUpLeg=(-24, -8, -4), RightLeg=(46, 0, 0), RightFoot=(-22, 0, 0),
)
SUNSHINE_HIGH = pose(
    _hips_offset=(-0.03, -0.015, 0.02),
    Hips=(-6, 8, -6),
    Spine=(-6, -4, 4), Spine2=(-6, -4, 4),
    Neck=(-4, 3, -3), Head=(-10, 6, -5),
    LeftArm=(-16, 60, -10), LeftForeArm=(-8, 10, -14), LeftHand=(0, 12, -10),
    RightArm=(-16, -60, 10), RightForeArm=(-8, -10, 14), RightHand=(0, -12, 10),
    LeftUpLeg=(-8, 6, 4), LeftLeg=(16, 0, 0), LeftFoot=(-8, 0, 0),
    RightUpLeg=(-8, -6, -4), RightLeg=(16, 0, 0), RightFoot=(-8, 0, 0),
)

# 23. PIVOT-TURN (Pop-Jazz Footwork Tutorial - Step Forward + Smooth Pivot with Spotting)
PIVOT_POSE = pose(
    _hips_offset=(0.04, -0.04, -0.04),
    Hips=(2, -8, 58),
    Spine=(-2, 5, -8), Spine2=(-4, 4, -10),
    Neck=(-2, -3, -14), Head=(-3, -6, -24),
    LeftArm=(-18, 58, -12), LeftForeArm=(-10, 12, -24),
    RightArm=(-14, -46, 16), RightForeArm=(-12, -12, 34),
    RightUpLeg=(-22, -6, -4), RightLeg=(38, 0, 0), RightFoot=(-16, 0, 0),
    LeftUpLeg=(8, 8, 4), LeftLeg=(20, 0, 0), LeftFoot=(10, 0, 0),
)

# 24. SPIN-POSE (Just Dance "Shake It Off" Gold Move - Wide Arm Arc + Turn Freeze)
SPIN_POSE_PEAK = pose(
    _hips_offset=(-0.06, -0.02, -0.04),
    Hips=(-4, 10, -56),
    Spine=(-4, -6, 10), Spine2=(-6, -4, 12),
    Neck=(-3, 4, 14), Head=(-6, 8, 22),
    LeftArm=(-18, 60, -12), LeftForeArm=(-8, 12, -18), LeftHand=(0, 12, -12),
    RightArm=(-20, -58, 14), RightForeArm=(-10, -14, 24), RightHand=(0, -12, 12),
    RightUpLeg=(-20, -8, -5), RightLeg=(36, 0, 0), RightFoot=(-16, 0, 0),
    LeftUpLeg=(-8, 16, 8), LeftLeg=(16, 0, 0), LeftFoot=(14, 0, 0),
)

# 25. KNEE-DROP (Stage Trio Blueprint - Low Lunge Level Change + Sky Arm)
KNEE_DROP_POSE = pose(
    _hips_offset=(-0.04, -0.02, -0.175),
    Hips=(12, 8, -10),
    Spine=(-4, -4, 6), Spine2=(-6, -4, 6),
    Neck=(-4, 3, -4), Head=(-10, 6, -6),
    RightArm=(-16, -64, 10), RightForeArm=(-8, -10, 16), RightHand=(0, -10, 10),
    LeftArm=(6, 28, -16), LeftForeArm=(-12, 10, -48),
    LeftUpLeg=(-48, 8, 5), LeftLeg=(82, 0, 0), LeftFoot=(-34, 0, 0),
    RightUpLeg=(-36, -10, -6), RightLeg=(84, 0, 0), RightFoot=(-34, 0, 0),
)

# 26. PLIE-RELEVE (Pop-Jazz Stage Section 4 - Deep Plie -> Triumphant V Rise)
PLIE_DEEP = pose(
    _hips_offset=(0.0, -0.01, -0.105),
    Hips=(10, 0, 0), Spine=(6, 0, 0), Head=(4, 0, 0),
    LeftArm=(-20, 34, -18), LeftForeArm=(-14, 10, -42),
    RightArm=(-20, -34, 18), RightForeArm=(-14, -10, 42),
    LeftUpLeg=(-34, 10, 5), LeftLeg=(62, 0, 0), LeftFoot=(-28, 0, 0),
    RightUpLeg=(-34, -10, -5), RightLeg=(62, 0, 0), RightFoot=(-28, 0, 0),
)
RELEVE_V = pose(
    _hips_offset=(0.0, -0.015, 0.03),
    Hips=(-6, 0, 0), Spine=(-6, 0, 0), Spine2=(-6, 0, 0),
    Neck=(-4, 0, 0), Head=(-10, 0, 0),
    LeftArm=(-14, 62, -8), LeftForeArm=(-6, 10, -12), LeftHand=(0, 10, -8),
    RightArm=(-14, -62, 8), RightForeArm=(-6, -10, 12), RightHand=(0, -10, 8),
    LeftUpLeg=(-6, 6, 3), LeftLeg=(12, 0, 0), LeftFoot=(12, 0, 0),
    RightUpLeg=(-6, -6, -3), RightLeg=(12, 0, 0), RightFoot=(12, 0, 0),
)

# 27. STAR-FREEZE (Just Dance "Final Freeze" c8 - Pop-Star Pose & Hold)
STAR_FREEZE_POSE = pose(
    _hips_offset=(-0.08, 0.01, -0.045),
    Hips=(-4, 14, -14),
    Spine=(-4, -8, 8), Spine2=(-6, -5, 8),
    Neck=(-4, 4, -6), Head=(-9, 9, -8),
    LeftArm=(-16, 62, -10), LeftForeArm=(-8, 10, -14), LeftHand=(0, 12, -10),
    RightArm=(8, -22, 18), RightForeArm=(-14, -10, 58), RightHand=(0, -8, 12),
    RightUpLeg=(-18, -8, -4), RightLeg=(36, 0, 0), RightFoot=(-18, 0, 0),
    LeftUpLeg=(-14, 16, 8), LeftLeg=(18, 0, 0), LeftFoot=(16, 0, 0), LeftToeBase=(-14, 0, 0),
)

# 28. SWIMMER-ARMS (Just Dance "Shake It Off" - Free-Style Alternating Arm Arcs)
SWIMMER_A = pose(
    _hips_offset=(0.05, -0.01, -0.04),
    Hips=(2, -10, 10), Spine=(0, 5, -6), Spine2=(-3, 4, -6),
    Head=(-3, -6, 6),
    LeftArm=(-22, 54, -12), LeftForeArm=(-12, 14, -22),
    RightArm=(8, -28, 14), RightForeArm=(-12, -12, 32),
    LeftUpLeg=(-18, 8, 4), LeftLeg=(36, 0, 0), LeftFoot=(-18, 0, 0),
    RightUpLeg=(-14, -8, -4), RightLeg=(28, 0, 0), RightFoot=(-14, 0, 0),
)
SWIMMER_B = pose(
    _hips_offset=(-0.05, -0.01, -0.04),
    Hips=(2, 10, -10), Spine=(0, -5, 6), Spine2=(-3, -4, 6),
    Head=(-3, 6, -6),
    RightArm=(-22, -54, 12), RightForeArm=(-12, -14, 22),
    LeftArm=(8, 28, -14), LeftForeArm=(-12, 12, -32),
    RightUpLeg=(-18, -8, -4), RightLeg=(36, 0, 0), RightFoot=(-18, 0, 0),
    LeftUpLeg=(-14, 8, 4), LeftLeg=(28, 0, 0), LeftFoot=(-14, 0, 0),
)

CLIPS.update({
    'arm-wave': (60, 1.0, [(0, G, 'in_out_sine'), (20, ARM_WAVE_R, 'in_out_sine'), (40, ARM_WAVE_L, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'face-frame': (60, 0.9, [(0, G, 'in_out_sine'), (26, FACE_FRAME_POSE, 'in_out_sine'), (36, FACE_FRAME_POSE, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'camera-point': (60, 0.9, [(0, G, 'in_out_sine'), (26, CAMERA_POINT_POSE, 'in_out_sine'), (36, CAMERA_POINT_POSE, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'stop-hand': (60, 0.9, [(0, G, 'in_out_sine'), (26, STOP_HAND_POSE, 'in_out_sine'), (36, STOP_HAND_POSE, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'hair-whip': (60, 0.9, [(0, G, 'in_out_sine'), (14, HAIR_WHIP_PREP, 'in_out_sine'), (30, HAIR_WHIP_FREEZE, 'in_out_sine'), (38, HAIR_WHIP_FREEZE, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'body-roll': (60, 1.0, [(0, G, 'in_out_sine'), (18, BODY_ROLL_CHEST, 'in_out_sine'), (36, BODY_ROLL_LOW, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'shoulder-shimmy': (60, 0.9, [(0, G, 'in_out_sine'), (20, SHIMMY_A, 'in_out_sine'), (40, SHIMMY_B, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'hip-circle': (60, 1.0, [(0, G, 'in_out_sine'), (16, HIP_CIRC_R, 'in_out_sine'), (30, HIP_CIRC_BACK, 'in_out_sine'), (44, HIP_CIRC_L, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'step-touch-left': (60, 1.0, [(0, G, 'in_out_sine'), (26, STEP_LEFT_POSE, 'in_out_sine'), (36, STEP_LEFT_POSE, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'grapevine': (60, 0.9, [(0, G, 'in_out_sine'), (26, GRAPEVINE_CROSS, 'in_out_sine'), (36, GRAPEVINE_CROSS, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'chasse-slide': (60, 0.9, [(0, G, 'in_out_sine'), (26, CHASSE_GLIDE, 'in_out_sine'), (36, CHASSE_GLIDE, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'kick-ball-change': (60, 0.9, [(0, G, 'in_out_sine'), (26, KICK_PEAK, 'in_out_sine'), (36, KICK_PEAK, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'stage-march': (60, 0.9, [(0, G, 'in_out_sine'), (26, MARCH_STEP, 'in_out_sine'), (36, MARCH_STEP, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'sunshine-reach': (60, 0.9, [(0, G, 'in_out_sine'), (16, SUNSHINE_LOW, 'in_out_sine'), (34, SUNSHINE_HIGH, 'in_out_sine'), (38, SUNSHINE_HIGH, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'pivot-turn': (60, 0.9, [(0, G, 'in_out_sine'), (28, PIVOT_POSE, 'in_out_sine'), (36, PIVOT_POSE, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'spin-pose': (60, 0.9, [(0, G, 'in_out_sine'), (28, SPIN_POSE_PEAK, 'in_out_sine'), (36, SPIN_POSE_PEAK, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'knee-drop': (60, 0.85, [(0, G, 'in_out_sine'), (28, KNEE_DROP_POSE, 'in_out_sine'), (34, KNEE_DROP_POSE, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'plie-releve': (60, 0.9, [(0, G, 'in_out_sine'), (20, PLIE_DEEP, 'in_out_sine'), (40, RELEVE_V, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'star-freeze': (60, 0.9, [(0, G, 'in_out_sine'), (26, STAR_FREEZE_POSE, 'in_out_sine'), (36, STAR_FREEZE_POSE, 'in_out_sine'), (60, G, 'in_out_sine')]),
    'swimmer-arms': (60, 1.0, [(0, G, 'in_out_sine'), (20, SWIMMER_A, 'in_out_sine'), (40, SWIMMER_B, 'in_out_sine'), (60, G, 'in_out_sine')]),
})

# ===========================================================================
# R6 FULL-BODY 8-BEAT PHRASES (240 frames = 4.0s each)
# Inspired by Just Dance 2014 "Timber" (Pitbull ft. Ke$ha) + Stage Choreography.
# Every phrase combines continuous full-body weight transfer, large arm arcs,
# lively head/neck acting, and smooth transitions without resetting to neutral.
# ===========================================================================

# Signature Timber poses (big arm trajectories + expressive head + traveling legs)
LASSO_R_UP = pose(
    _hips_offset=(-0.09, -0.02, -0.04),
    Hips=(2, 13, -14), Spine=(-2, -6, 8), Spine2=(-4, -4, 8),
    Neck=(-3, 4, -8), Head=(-6, 10, -14),
    RightShoulder=(0, -12, 6), RightArm=(-38, -86, 16), RightForeArm=(-18, -14, 34), RightHand=(0, -14, 16),
    LeftArm=(8, 26, -18), LeftForeArm=(-14, 10, -56), LeftHand=(0, 8, -12),
    RightUpLeg=(-22, -10, -5), RightLeg=(40, 0, 0), RightFoot=(-18, 0, 0),
    LeftUpLeg=(-8, 16, 8), LeftLeg=(16, 0, 0), LeftFoot=(14, 0, 0),
)
LASSO_R_CIRCLE = pose(
    _hips_offset=(-0.03, -0.03, -0.02),
    Hips=(-3, 6, -6), Spine=(-3, -3, 4), Spine2=(-4, -2, 4),
    Neck=(-2, -3, 6), Head=(-4, -8, 12),
    RightShoulder=(0, -10, -6), RightArm=(-18, -94, -8), RightForeArm=(-22, -18, 48), RightHand=(0, -16, -12),
    LeftArm=(-10, 44, -14), LeftForeArm=(-12, 12, -34),
    LeftUpLeg=(-18, 8, 4), LeftLeg=(34, 0, 0), LeftFoot=(-16, 0, 0),
    RightUpLeg=(-12, -12, -6), RightLeg=(24, 0, 0), RightFoot=(10, 0, 0),
)
LASSO_L_UP = pose(
    _hips_offset=(0.09, -0.02, -0.04),
    Hips=(2, -13, 14), Spine=(-2, 6, -8), Spine2=(-4, 4, -8),
    Neck=(-3, -4, 8), Head=(-6, -10, 14),
    LeftShoulder=(0, 12, -6), LeftArm=(-38, 86, -16), LeftForeArm=(-18, 14, -34), LeftHand=(0, 14, -16),
    RightArm=(8, -26, 18), RightForeArm=(-14, -10, 56), RightHand=(0, -8, 12),
    LeftUpLeg=(-22, 10, 5), LeftLeg=(40, 0, 0), LeftFoot=(-18, 0, 0),
    RightUpLeg=(-8, -16, -8), RightLeg=(16, 0, 0), RightFoot=(14, 0, 0),
)
LASSO_L_CIRCLE = pose(
    _hips_offset=(0.03, -0.03, -0.02),
    Hips=(-3, -6, 6), Spine=(-3, 3, -4), Spine2=(-4, 2, -4),
    Neck=(-2, 3, -6), Head=(-4, 8, -12),
    LeftShoulder=(0, 10, 6), LeftArm=(-18, 94, 8), LeftForeArm=(-22, 18, -48), LeftHand=(0, 16, 12),
    RightArm=(-10, -44, 14), RightForeArm=(-12, -12, 34),
    RightUpLeg=(-18, -8, -4), RightLeg=(34, 0, 0), RightFoot=(-16, 0, 0),
    LeftUpLeg=(-12, 12, 6), LeftLeg=(24, 0, 0), LeftFoot=(10, 0, 0),
)
TIMBER_CHOP_HIGH = pose(
    _hips_offset=(0.06, -0.02, 0.01),
    Hips=(-4, -10, 14), Spine=(-5, 6, -8), Spine2=(-6, 4, -8),
    Neck=(-4, -4, 8), Head=(-8, -10, 14),
    LeftArm=(-28, 86, -12), LeftForeArm=(-10, 10, -18),
    RightArm=(-34, -72, 18), RightForeArm=(-12, -12, 26),
    LeftUpLeg=(-14, 8, 4), LeftLeg=(28, 0, 0), LeftFoot=(-14, 0, 0),
    RightUpLeg=(-10, -10, -5), RightLeg=(20, 0, 0), RightFoot=(-10, 0, 0),
)
TIMBER_CHOP_DOWN = pose(
    _hips_offset=(-0.09, -0.03, -0.085),
    Hips=(10, 14, -18), Spine=(8, -8, 10), Spine2=(4, -6, 10),
    Neck=(-4, 5, -8), Head=(-4, 12, -14),
    LeftArm=(-52, 24, -28), LeftForeArm=(-10, 8, -24),
    RightArm=(-48, -32, 22), RightForeArm=(-10, -8, 22),
    RightUpLeg=(-34, -10, -6), RightLeg=(64, 0, 0), RightFoot=(-30, 0, 0),
    LeftUpLeg=(-20, 14, 8), LeftLeg=(38, 0, 0), LeftFoot=(-18, 0, 0),
)
HEAD_SNAP_R = pose(
    _hips_offset=(0.06, -0.01, -0.045),
    Hips=(3, -12, 8), Spine=(0, 6, -4), Spine2=(-2, 4, -4),
    Neck=(-2, -6, -10), Head=(-4, -14, -18),
    LeftArm=(-18, 54, -16), LeftForeArm=(-14, 14, -44),
    RightArm=(-18, -54, 16), RightForeArm=(-14, -14, 44),
    LeftUpLeg=(-20, 8, 4), LeftLeg=(38, 0, 0), LeftFoot=(-18, 0, 0),
    RightUpLeg=(-14, -10, -5), RightLeg=(26, 0, 0), RightFoot=(-12, 0, 0),
)
HEAD_SNAP_L = pose(
    _hips_offset=(-0.06, -0.01, -0.045),
    Hips=(3, 12, -8), Spine=(0, -6, 4), Spine2=(-2, -4, 4),
    Neck=(-2, 6, 10), Head=(-4, 14, 18),
    LeftArm=(-18, 54, -16), LeftForeArm=(-14, 14, -44),
    RightArm=(-18, -54, 16), RightForeArm=(-14, -14, 44),
    RightUpLeg=(-20, -8, -4), RightLeg=(38, 0, 0), RightFoot=(-18, 0, 0),
    LeftUpLeg=(-14, 10, 5), LeftLeg=(26, 0, 0), LeftFoot=(-12, 0, 0),
)
BIG_ARMS_OPEN = pose(
    _hips_offset=(0.0, -0.02, 0.015),
    Hips=(-5, 0, 0), Spine=(-5, 0, 0), Spine2=(-6, 0, 0),
    Neck=(-4, 0, 0), Head=(-9, 5, -4),
    LeftShoulder=(0, 12, -4), RightShoulder=(0, -12, 4),
    LeftArm=(-16, 84, -8), LeftForeArm=(-8, 10, -14), LeftHand=(0, 12, -10),
    RightArm=(-16, -84, 8), RightForeArm=(-8, -10, 14), RightHand=(0, -12, 10),
    LeftUpLeg=(-10, 8, 4), LeftLeg=(20, 0, 0), LeftFoot=(-10, 0, 0),
    RightUpLeg=(-10, -8, -4), RightLeg=(20, 0, 0), RightFoot=(-10, 0, 0),
)

CLIPS.update({
    # 1. Harmonica Intro: wide traveling groove + sweeping arms + lively head
    'phrase-timber-intro': (240, 1.0, [
        (0, G, 'in_out_sine'),
        (36, SWAY_ACCENT, 'in_out_sine'),
        (76, STEP_LEFT_POSE, 'in_out_sine'),
        (118, BIG_ARMS_OPEN, 'in_out_sine'),
        (158, ROLL_LEFT, 'in_out_sine'),
        (198, STAR_FREEZE_POSE, 'in_out_sine'),
        (216, STAR_FREEZE_POSE, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 2. SIGNATURE CHORUS A (Timber Traveling Lasso): big overhead lasso + head snaps + body roll
    'phrase-timber-lasso-travel': (240, 1.0, [
        (0, G, 'in_out_sine'),
        (34, LASSO_R_UP, 'in_out_sine'),
        (68, LASSO_R_CIRCLE, 'in_out_sine'),
        (102, LASSO_R_UP, 'in_out_sine'),
        (138, HEAD_SNAP_R, 'in_out_sine'),
        (172, HEAD_SNAP_L, 'in_out_sine'),
        (206, BODY_ROLL_LOW, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 3. SIGNATURE CHORUS B (Timber Chop + Gold Move): jump -> timber chop -> shimmy -> diagonal freeze
    'phrase-timber-chop-chorus': (240, 0.9, [
        (0, G, 'in_out_sine'),
        (30, JUMP_PLIE, 'in_out_sine'),
        (60, TIMBER_CHOP_HIGH, 'in_out_sine'),
        (96, TIMBER_CHOP_DOWN, 'in_out_sine'),
        (112, TIMBER_CHOP_DOWN, 'in_out_sine'),
        (146, SHIMMY_A, 'in_out_sine'),
        (176, SHIMMY_B, 'in_out_sine'),
        (208, STAR_FREEZE_POSE, 'in_out_sine'),
        (220, STAR_FREEZE_POSE, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 4. Verse Grapevine + Arm Wave + Face Frame + Side Profile
    'phrase-verse-grapevine-wave': (240, 0.95, [
        (0, G, 'in_out_sine'),
        (36, GRAPEVINE_CROSS, 'in_out_sine'),
        (74, ARM_WAVE_R, 'in_out_sine'),
        (112, ARM_WAVE_L, 'in_out_sine'),
        (150, FACE_FRAME_POSE, 'in_out_sine'),
        (194, SIDE_POSE, 'in_out_sine'),
        (210, SIDE_POSE, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 5. Verse Heel Swagger (Pitbull Verse): kick/heel digs + diagonal punches + camera point
    'phrase-verse-heel-swagger': (240, 0.95, [
        (0, G, 'in_out_sine'),
        (36, KICK_PEAK, 'in_out_sine'),
        (74, SWAY_ACCENT, 'in_out_sine'),
        (114, STOP_HAND_POSE, 'in_out_sine'),
        (154, STEP_LEFT_POSE, 'in_out_sine'),
        (196, CAMERA_POINT_POSE, 'in_out_sine'),
        (214, CAMERA_POINT_POSE, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 6. Verse Chasse Glide + Frame + Snap
    'phrase-verse-chasse-frame': (240, 0.95, [
        (0, G, 'in_out_sine'),
        (36, CHASSE_GLIDE, 'in_out_sine'),
        (76, FACE_FRAME_POSE, 'in_out_sine'),
        (116, SWAY_ACCENT, 'in_out_sine'),
        (156, CLAP_OPEN, 'in_out_sine'),
        (196, SNAP_POSE, 'in_out_sine'),
        (214, SNAP_HOLD, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 7. Pre-Chorus Pivot Build: pivot turn + spotting + vertical body roll + wide open
    'phrase-prechorus-pivot-build': (240, 0.9, [
        (0, G, 'in_out_sine'),
        (40, PIVOT_POSE, 'in_out_sine'),
        (60, PIVOT_POSE, 'in_out_sine'),
        (100, BODY_ROLL_CHEST, 'in_out_sine'),
        (138, BODY_ROLL_LOW, 'in_out_sine'),
        (182, BIG_ARMS_OPEN, 'in_out_sine'),
        (206, BIG_ARMS_OPEN, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 8. Pre-Chorus Ripple March: staged march advancing + hair whip + V rise
    'phrase-prechorus-ripple-march': (240, 0.9, [
        (0, G, 'in_out_sine'),
        (36, MARCH_STEP, 'in_out_sine'),
        (74, SWAY_ACCENT, 'in_out_sine'),
        (112, HAIR_WHIP_PREP, 'in_out_sine'),
        (148, HAIR_WHIP_FREEZE, 'in_out_sine'),
        (192, RELEVE_V, 'in_out_sine'),
        (212, RELEVE_V, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 9. Chorus Party Bounce: playful jump + clap + swimmer arms + star freeze
    'phrase-chorus-party-bounce': (240, 0.9, [
        (0, G, 'in_out_sine'),
        (28, JUMP_PLIE, 'in_out_sine'),
        (56, JUMP_PEAK, 'in_out_sine'),
        (86, JUMP_LAND, 'in_out_sine'),
        (124, CLAP_HIT, 'in_out_sine'),
        (160, SWIMMER_A, 'in_out_sine'),
        (196, SWIMMER_B, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 10. Chorus Mirrored Lasso Return: left overhead lasso + turn + big open pose
    'phrase-chorus-lasso-return': (240, 0.95, [
        (0, G, 'in_out_sine'),
        (34, LASSO_L_UP, 'in_out_sine'),
        (68, LASSO_L_CIRCLE, 'in_out_sine'),
        (102, LASSO_L_UP, 'in_out_sine'),
        (146, BACK_POSE, 'in_out_sine'),
        (164, BACK_POSE, 'in_out_sine'),
        (202, BIG_ARMS_OPEN, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 11. Verse 2 Smooth Circles: hip circle + arm wave + over-shoulder stop hand
    'phrase-verse2-smooth-circles': (240, 1.0, [
        (0, G, 'in_out_sine'),
        (34, HIP_CIRC_R, 'in_out_sine'),
        (68, HIP_CIRC_BACK, 'in_out_sine'),
        (102, HIP_CIRC_L, 'in_out_sine'),
        (142, ARM_WAVE_R, 'in_out_sine'),
        (182, STOP_HAND_POSE, 'in_out_sine'),
        (206, STOP_HAND_POSE, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 12. Bridge Level Drop: knee drop -> theatrical floor touch -> wave up -> releve V
    'phrase-bridge-level-drop': (240, 0.85, [
        (0, G, 'in_out_sine'),
        (42, KNEE_DROP_POSE, 'in_out_sine'),
        (96, FLOOR_TOUCH_POSE, 'in_out_sine'),
        (124, FLOOR_TOUCH_POSE, 'in_out_sine'),
        (168, BODY_ROLL_CHEST, 'in_out_sine'),
        (204, RELEVE_V, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 13. Bridge Kick & Spin: jazz kick -> head snap -> spin pose -> freeze
    'phrase-bridge-kick-spin': (240, 0.9, [
        (0, G, 'in_out_sine'),
        (38, KICK_PEAK, 'in_out_sine'),
        (76, HEAD_SNAP_L, 'in_out_sine'),
        (114, HEAD_SNAP_R, 'in_out_sine'),
        (158, SPIN_POSE_PEAK, 'in_out_sine'),
        (178, SPIN_POSE_PEAK, 'in_out_sine'),
        (208, STAR_FREEZE_POSE, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
    # 14. Finale Showstopper: sunshine reach -> timber chop -> big arms -> grand star freeze
    'phrase-finale-showstopper': (240, 0.9, [
        (0, G, 'in_out_sine'),
        (34, SUNSHINE_LOW, 'in_out_sine'),
        (72, SUNSHINE_HIGH, 'in_out_sine'),
        (112, TIMBER_CHOP_DOWN, 'in_out_sine'),
        (150, SPIN_POSE_PEAK, 'in_out_sine'),
        (184, BIG_ARMS_OPEN, 'in_out_sine'),
        (216, STAR_FREEZE_POSE, 'in_out_sine'),
        (240, G, 'in_out_sine'),
    ]),
})

for _name, _peak in [
    ('spin', SPIN), ('sit', SIT), ('back', ERR_BACK),
    ('march', MARCH), ('idea', IDEA), ('dive', DIVE),
    ('shoe', SHOE), ('confused', CONFUSED), ('cat', CAT),
]:
    CLIPS['error-' + _name] = (30, 0.65, [
        (0, G, 'quint'),
        (11, _peak, 'out_cubic'),
        (20, _peak, 'in_out_sine'),
        (26, CROUCH_RECOVER if _name == 'sit' else G, 'quint'),
        (30, G, 'quint'),
    ])


# ---------------------------------------------------------------------------
# Authoring-only IK for exact hand/foot contact frames
# ---------------------------------------------------------------------------

def solve_ik_targets(arm, targets):
    constraints = []
    targets_objects = []
    for side, position in targets.items():
        target = bpy.data.objects.new('AuthoringIKTarget', None)
        bpy.context.scene.collection.objects.link(target)
        target.location = arm.matrix_world @ Vector(position)
        bone_name = side if side.endswith('Foot') else side + 'Hand'
        bone = arm.pose.bones['mixamorig:' + bone_name]
        constraint = bone.constraints.new('IK')
        constraint.target = target
        constraint.chain_count = 3
        constraint.use_tail = False
        constraints.append((bone, constraint))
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


def apply_contact_ik(name, arm, frame):
    if name == 'floor-touch' or name == 'phrase-bridge-level-drop':
        targets = {}
        if (name == 'floor-touch' and 28 <= frame <= 40) or (name == 'phrase-bridge-level-drop' and 94 <= frame <= 126):
            targets.update({'Left': (0.15, -0.22, 0.025), 'Right': (-0.15, -0.22, 0.025)})
        if name == 'floor-touch' or (84 <= frame <= 136):
            for side in ('Left', 'Right'):
                foot = arm.pose.bones['mixamorig:' + side + 'Foot']
                pos = foot.head.copy()
                pos.z = foot.bone.head_local.z
                targets[side + 'Foot'] = pos
            solve_ik_targets(arm, targets)
            for side in ('Left', 'Right'):
                foot = arm.pose.bones['mixamorig:' + side + 'Foot']
                flat = foot.bone.matrix_local.copy()
                flat.translation = targets[side + 'Foot']
                foot.matrix = flat
            bpy.context.view_layer.update()
    elif name == 'clap' and 28 <= frame <= 44:
        solve_ik_targets(arm, {'Left': (-0.045, -0.23, 0.56), 'Right': (-0.075, -0.23, 0.56)})
    elif name == 'error-cat' and 10 <= frame <= 20:
        solve_ik_targets(arm, {'Left': (0.12, -0.06, 0.83), 'Right': (-0.08, -0.06, 0.83)})
    elif name == 'error-confused' and 10 <= frame <= 20:
        solve_ik_targets(arm, {'Left': (0.02, -0.03, 0.83)})


def export(name, end, lag_scale, keyframes):
    # Enforce biomechanical human limits BEFORE exporting FBX
    validate_human_limits(name, end, keyframes, lag_scale)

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

    sample_frames = set(range(0, end + 1, 2))
    sample_frames.add(end)
    for kf_frame, _, _ in keyframes:
        sample_frames.add(kf_frame)
    for frame in sorted(sample_frames):
        scene.frame_set(frame)
        spec = evaluate_pose_at_frame(keyframes, frame, end, lag_scale=lag_scale)
        apply_pose(arm, spec)
        bpy.context.view_layer.update()
        apply_contact_ik(name, arm, frame)
        keyframe_all(arm, frame)

    ensure_quaternion_continuity(action)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=str(OUTPUT / (name + '.fbx')),
        use_selection=True,
        object_types={'ARMATURE'},
        add_leaf_bones=False,
        primary_bone_axis='Y',
        secondary_bone_axis='X',
        armature_nodetype='NULL',
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1,
        bake_anim_simplify_factor=0,
        axis_forward='-Z',
        axis_up='Y',
        apply_scale_options='FBX_SCALE_ALL',
    )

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
    camera.data.ortho_scale = 1.25
    scene.camera = camera
    light = bpy.data.objects.new('QA Light', bpy.data.lights.new('QA Light', 'SUN'))
    scene.collection.objects.link(light)
    light.rotation_euler = Euler((0.5, -0.3, 0.3))
    light.data.energy = 3
    scene.render.filepath = str(ARGS.previews / (name + '.png'))
    bpy.ops.render.render(write_still=True)
    print('DANCE_CLIP_OK', name, end / 60, flush=True)


if __name__ == '__main__':
    for name, (end, lag_scale, keyframes) in CLIPS.items():
        if ARGS.clip and name != ARGS.clip:
            continue
        if ARGS.only_r4 and name not in R4_NEW_MOTIFS:
            continue
        if ARGS.only_r6 and name not in R6_PHRASE_NAMES:
            continue
        export(name, end, lag_scale, keyframes)
