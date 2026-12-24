"""Turns the CC0 Quaternius mannequin into a low-polygon, faceted crystal body with the same skeleton.
Run: blender --background --python tools/blender/make_husk.py
Writes Assets/_Project/Art/Generated/Husk.fbx and a preview picture in tools/blender/out/previews."""
import bpy, os, random, math
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SOURCE = os.path.join(ROOT, "Assets", "_Project", "Art", "Quaternius", "UAL1.fbx")
TARGET = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Husk.fbx")
PREVIEW = os.path.join(ROOT, "tools", "blender", "out", "previews", "Husk.png")
TRIANGLES = 2200

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SOURCE, use_anim=False)
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.polygons))
for o in list(bpy.data.objects):
    if o not in (rig, body): bpy.data.objects.remove(o)
if rig.animation_data: rig.animation_data_clear()

bpy.context.view_layer.objects.active = body
bpy.ops.object.select_all(action="DESELECT"); body.select_set(True)
body.data.calc_loop_triangles(); before = len(body.data.loop_triangles)
mod = body.modifiers.new("Facets", "DECIMATE"); mod.ratio = TRIANGLES / before; mod.use_collapse_triangulate = True
while body.modifiers[0] != mod: bpy.ops.object.modifier_move_up(modifier=mod.name)
bpy.ops.object.modifier_apply(modifier=mod.name)

# Slightly uneven facets read as cut crystal instead of a smooth doll.
random.seed(4); size = max(body.dimensions) / max(body.scale)
normals = [v.normal.copy() for v in body.data.vertices]
for v, n in zip(body.data.vertices, normals): v.co += n * size * random.uniform(-.0035, .0045)
for p in body.data.polygons: p.use_smooth = False
bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=2)
bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
body.data.calc_loop_triangles(); print("HUSK triangles", before, "->", len(body.data.loop_triangles), "dimensions", tuple(round(d, 2) for d in body.dimensions), "bones", len(rig.data.bones))

rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=TARGET, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE", apply_scale_options="FBX_SCALE_UNITS")

# preview
mat = bpy.data.materials.new("red"); mat.use_nodes = True
b = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Base Color"].default_value = (.75, .02, .012, 1); b.inputs["Roughness"].default_value = .35
body.data.materials.clear(); body.data.materials.append(mat)
box = [body.matrix_world @ Vector(c) for c in body.bound_box]; mid = sum(box, Vector()) / 8; tall = max(c.z for c in box) - min(c.z for c in box)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.collection.objects.link(cam); bpy.context.scene.camera = cam
cam.location = mid + Vector((tall * .7, -tall * 1.7, tall * .15)); cam.rotation_euler = (mid - cam.location).to_track_quat("-Z", "Y").to_euler()
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 4; sun.rotation_euler = (math.radians(50), 0, math.radians(35)); bpy.context.collection.objects.link(sun)
world = bpy.data.worlds.new("w"); world.use_nodes = True; world.node_tree.nodes["Background"].inputs[0].default_value = (.7, .74, .8, 1); bpy.context.scene.world = world
s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = 560, 640; s.render.filepath = PREVIEW
for engine in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "CYCLES"):
    try: s.render.engine = engine; break
    except TypeError: pass
bpy.ops.render.render(write_still=True)
