"""
LostZone 마네킹 모델을 만든다. 블렌더에서 실행한다:
  blender --background --factory-startup --python Tools/Blender/make_mannequin.py -- <출력 폴더> [미리보기.png]

- 키 1.8m, T포즈, 유니티 휴머노이드 뼈 이름(Hips, Spine, Chest, Neck, Head, LeftUpperArm ...).
- 몸은 관절 구슬로 이어진 목각 마네킹 모양. 부위마다 한 뼈에 100% 묶여 있어 뼈를 돌리면 그 부위가 통째로 돈다.
- 결과: <출력 폴더>/Mannequin.fbx, <출력 폴더>/Mannequin.blend
  (fbx는 Assets/Art/Models/Characters/Mannequin, blend는 ArtSource/Models/Characters/Mannequin으로 옮긴다)
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(argv[0] if argv else ".")
PREVIEW = argv[1] if len(argv) > 1 else None
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# ---------- 뼈대 (블렌더 좌표: z 위, 캐릭터는 -y를 본다) ----------
B = {
    "Hips": ((0, 0, 0.98), (0, 0, 1.08), None),
    "Spine": ((0, 0, 1.08), (0, 0, 1.24), "Hips"),
    "Chest": ((0, 0, 1.24), (0, 0, 1.46), "Spine"),
    "Neck": ((0, 0, 1.50), (0, 0, 1.58), "Chest"),
    "Head": ((0, 0, 1.58), (0, 0, 1.80), "Neck"),
}
for side, sx in (("Left", 1), ("Right", -1)):
    B[side + "Shoulder"] = ((0.03 * sx, 0, 1.44), (0.16 * sx, 0, 1.44), "Chest")
    B[side + "UpperArm"] = ((0.18 * sx, 0, 1.44), (0.46 * sx, 0, 1.44), side + "Shoulder")
    B[side + "LowerArm"] = ((0.46 * sx, 0, 1.44), (0.72 * sx, 0, 1.44), side + "UpperArm")
    B[side + "Hand"] = ((0.72 * sx, 0, 1.44), (0.88 * sx, 0, 1.44), side + "LowerArm")
    B[side + "UpperLeg"] = ((0.10 * sx, 0, 0.94), (0.10 * sx, 0, 0.52), "Hips")
    B[side + "LowerLeg"] = ((0.10 * sx, 0, 0.52), (0.10 * sx, 0, 0.09), side + "UpperLeg")
    B[side + "Foot"] = ((0.10 * sx, 0, 0.09), (0.10 * sx, -0.10, 0.03), side + "LowerLeg")
    B[side + "Toes"] = ((0.10 * sx, -0.10, 0.03), (0.10 * sx, -0.17, 0.03), side + "Foot")

arm_data = bpy.data.armatures.new("MannequinRig")
rig = bpy.data.objects.new("Mannequin", arm_data)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
for name, (head, tail, parent) in B.items():
    e = arm_data.edit_bones.new(name)
    e.head, e.tail = Vector(head), Vector(tail)
    e.roll = 0
for name, (head, tail, parent) in B.items():
    if parent:
        e = arm_data.edit_bones[name]
        e.parent = arm_data.edit_bones[parent]
        e.use_connect = (Vector(arm_data.edit_bones[parent].tail) - e.head).length < 1e-4
bpy.ops.object.mode_set(mode="OBJECT")

# ---------- 몸 ----------
parts = []


def finish(bm, name, bone, smooth=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    vg = ob.vertex_groups.new(name=bone)
    vg.add(list(range(len(me.vertices))), 1.0, "REPLACE")
    parts.append(ob)
    return ob


def ellipsoid(name, bone, center, size, segs=24, rings=14):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(center), verts=bm.verts)
    return finish(bm, name, bone)


def segment(name, bone, a, b, r1, r2, segs=20, inset=0.0):
    """a에서 b로 가는 둥근 원뿔대(양끝 반구 없음). inset만큼 양끝을 줄여 관절 구슬이 보이게 한다."""
    a, b = Vector(a), Vector(b)
    d = b - a
    length = d.length
    a2, b2 = a + d.normalized() * inset, b - d.normalized() * inset
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=(b2 - a2).length)
    # create_cone은 z축 가운데 기준. a2->b2 방향으로 돌리고 옮긴다.
    rot = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation((a2 + b2) / 2) @ rot, verts=bm.verts)
    # 끝을 살짝 둥글게
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if not e.is_manifold or len(e.link_faces) == 2 and abs(e.calc_face_angle(0)) > 0.6],
                    offset=min(r1, r2) * 0.35, segments=3, affect="EDGES", profile=0.5)
    return finish(bm, name, bone)


def joint(name, bone, c, r):
    return ellipsoid(name, bone, c, (r, r, r), segs=16, rings=10)


def foot(name, bone, sx):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector((0.09, 0.24, 0.07)), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector((0.10 * sx, -0.06, 0.035)), verts=bm.verts)
    # 발끝을 좁고 낮게
    for v in bm.verts:
        if v.co.y < -0.1:
            v.co.x = 0.10 * sx + (v.co.x - 0.10 * sx) * 0.8
            if v.co.z > 0.04:
                v.co.z -= 0.025
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.018, segments=3, affect="EDGES", profile=0.5)
    return finish(bm, name, bone)


def hand(name, bone, sx):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector((0.15, 0.035, 0.09)), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector((0.805 * sx, 0, 1.44)), verts=bm.verts)
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.015, segments=3, affect="EDGES", profile=0.5)
    ob = finish(bm, name, bone)
    # 엄지
    thumb = segment(name + "Thumb", bone, (0.75 * sx, -0.035, 1.43), (0.82 * sx, -0.06, 1.42), 0.016, 0.013, segs=10)
    return ob


# 머리와 몸통
ellipsoid("Head", "Head", (0, -0.005, 1.685), (0.085, 0.10, 0.115))
segment("Neck", "Neck", (0, 0, 1.49), (0, 0, 1.60), 0.040, 0.036)
ellipsoid("Chest", "Chest", (0, 0, 1.36), (0.16, 0.11, 0.15))
segment("Waist", "Spine", (0, 0, 1.10), (0, 0, 1.26), 0.10, 0.12)
ellipsoid("Pelvis", "Hips", (0, 0, 1.00), (0.15, 0.105, 0.10))
joint("WaistJoint", "Spine", (0, 0, 1.09), 0.085)
for side, sx in (("Left", 1), ("Right", -1)):
    joint(side + "ShoulderJoint", side + "UpperArm", (0.18 * sx, 0, 1.44), 0.055)
    segment(side + "UpperArm", side + "UpperArm", (0.18 * sx, 0, 1.44), (0.46 * sx, 0, 1.44), 0.045, 0.036, inset=0.04)
    joint(side + "Elbow", side + "LowerArm", (0.46 * sx, 0, 1.44), 0.036)
    segment(side + "LowerArm", side + "LowerArm", (0.46 * sx, 0, 1.44), (0.72 * sx, 0, 1.44), 0.034, 0.026, inset=0.03)
    joint(side + "Wrist", side + "Hand", (0.72 * sx, 0, 1.44), 0.026)
    hand(side + "Hand", side + "Hand", sx)
    joint(side + "HipJoint", side + "UpperLeg", (0.10 * sx, 0, 0.93), 0.075)
    segment(side + "UpperLeg", side + "UpperLeg", (0.10 * sx, 0, 0.93), (0.10 * sx, 0, 0.52), 0.07, 0.05, inset=0.05)
    joint(side + "Knee", side + "LowerLeg", (0.10 * sx, 0, 0.52), 0.05)
    segment(side + "LowerLeg", side + "LowerLeg", (0.10 * sx, 0, 0.52), (0.10 * sx, 0, 0.10), 0.048, 0.032, inset=0.04)
    joint(side + "Ankle", side + "Foot", (0.10 * sx, 0, 0.09), 0.034)
    foot(side + "Foot", side + "Foot", sx)

# 한 메시로 합치고 뼈대에 묶는다
bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
body = bpy.context.active_object
body.name = "MannequinBody"
body.data.name = "MannequinBody"
bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40)) if hasattr(bpy.ops.object, "shade_smooth_by_angle") else None

mat = bpy.data.materials.new("Mannequin")
mat.use_nodes = True
bsdf = mat.node_tree.nodes.get("Principled BSDF")
bsdf.inputs["Base Color"].default_value = (0.78, 0.70, 0.60, 1)  # 나무색
bsdf.inputs["Roughness"].default_value = 0.55
body.data.materials.append(mat)

body.parent = rig
mod = body.modifiers.new("Armature", "ARMATURE")
mod.object = rig

# ---------- 저장과 내보내기 ----------
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "Mannequin.blend"))
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(
    filepath=os.path.join(OUT, "Mannequin.fbx"),
    use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    add_leaf_bones=False, use_armature_deform_only=True, bake_anim=False,
    mesh_smooth_type="FACE", path_mode="STRIP",
)
print("MANNEQUIN verts", len(body.data.vertices), "bones", len(arm_data.bones))

# ---------- 미리보기 ----------
if PREVIEW:
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    scene.collection.objects.link(cam)
    cam.location = (1.9, -3.4, 1.35)
    cam.rotation_euler = (Vector((0, 0, 0.95)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 45
    scene.camera = cam
    for loc, energy in (((2, -2, 3), 600), ((-3, -1, 2), 250), ((0, 3, 3), 300)):
        l = bpy.data.objects.new("L", bpy.data.lights.new("L", "AREA"))
        l.data.energy = energy; l.data.size = 2
        l.location = loc
        l.rotation_euler = (Vector((0, 0, 1)) - l.location).to_track_quat("-Z", "Y").to_euler()
        scene.collection.objects.link(l)
    world = bpy.data.worlds.new("W"); world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.09, 0.10, 0.12, 1)
    scene.world = world
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 900, 1000
    scene.render.filepath = os.path.abspath(PREVIEW)
    # 포즈를 조금 줘서 관절이 도는지 보인다
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="POSE")
    pb = rig.pose.bones
    pb["LeftUpperArm"].rotation_mode = "XYZ"; pb["LeftUpperArm"].rotation_euler = (0, 0, math.radians(-55))
    pb["RightUpperArm"].rotation_mode = "XYZ"; pb["RightUpperArm"].rotation_euler = (0, 0, math.radians(60))
    pb["RightLowerArm"].rotation_mode = "XYZ"; pb["RightLowerArm"].rotation_euler = (0, 0, math.radians(70))
    pb["LeftUpperLeg"].rotation_mode = "XYZ"; pb["LeftUpperLeg"].rotation_euler = (math.radians(-20), 0, 0)
    pb["LeftLowerLeg"].rotation_mode = "XYZ"; pb["LeftLowerLeg"].rotation_euler = (math.radians(30), 0, 0)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.render.render(write_still=True)
    print("PREVIEW", PREVIEW)
