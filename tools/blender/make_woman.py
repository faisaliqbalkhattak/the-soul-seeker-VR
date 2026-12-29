"""Shapes the CC0 Quaternius mannequin into a woman of cut crystal: same skeleton and facets as the Husk, with long hair and a dress.
Run: blender --background --python tools/blender/make_woman.py
Writes Assets/_Project/Art/Generated/Woman.fbx and a preview picture in tools/blender/out/previews."""
import bpy, os, random, math
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SOURCE = os.path.join(ROOT, "Assets", "_Project", "Art", "Quaternius", "UAL1.fbx")
TARGET = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Woman.fbx")
PREVIEW = os.path.join(ROOT, "tools", "blender", "out", "previews", "Woman.png")
TRIANGLES = 2200
random.seed(9)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SOURCE, use_anim=False)
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.polygons))
for o in list(bpy.data.objects):
    if o not in (rig, body): bpy.data.objects.remove(o)
if rig.animation_data: rig.animation_data_clear()
bpy.context.view_layer.update()
W = body.matrix_world.copy(); WI = W.inverted()
bone = {b.name: rig.matrix_world @ b.head_local for b in rig.data.bones}
tail = {b.name: rig.matrix_world @ b.tail_local for b in rig.data.bones}
pts = [W @ v.co for v in body.data.vertices]; low = min(p.z for p in pts); high = max(p.z for p in pts); H = high - low
foot = bone["DEF-foot.L"]; toe = bone["DEF-toe.L"]; front = -1.0 if toe.y < foot.y else 1.0      # the side the toes point to
middle = bone["DEF-spine.002"].y

def smooth(keys, h):
    if h <= keys[0][0]: return keys[0][1]
    for (a, x), (b, y) in zip(keys, keys[1:]):
        if h <= b: t = (h - a) / (b - a); t = t * t * (3 - 2 * t); return x + (y - x) * t
    return keys[-1][1]
# width and depth of the trunk by height: slim waist, wider hips, narrow ribs
WIDE = [(.44, 1.05), (.52, 1.16), (.575, .96), (.63, .68), (.70, .82), (.80, .84), (.86, .80)]
DEEP = [(.44, 1.0), (.52, 1.08), (.60, .86), (.66, .80), (.74, .86), (.86, .80)]
ARM = ("DEF-shoulder", "DEF-upper_arm", "DEF-forearm", "DEF-hand", "DEF-thumb", "DEF-f_", "DEF-palm", "DEF-index", "DEF-middle", "DEF-ring", "DEF-pinky"); SHOULDER = .026 * H / 1.8

groups = {g.index: g.name for g in body.vertex_groups}
def share(v, *names): return sum(g.weight for g in v.groups if any(groups[g.group].startswith(n) for n in names))
def slim(p, a, b, f):
    d = b - a; t = max(0, min(1, (p - a).dot(d) / d.length_squared)); c = a + d * t; return c + (p - c) * f
for v, p in zip(body.data.vertices, pts):
    h = (p.z - low) / H; q = p.copy(); arm = min(1, share(v, *ARM)); leg = min(1, share(v, "DEF-thigh", "DEF-shin")); head = min(1, share(v, "DEF-head", "DEF-neck"))
    trunk = max(0, 1 - arm - leg - head)
    t = Vector((p.x * smooth(WIDE, h), middle + (p.y - middle) * smooth(DEEP, h), p.z))
    if h > .69 and h < .80 and (p.y - middle) * front > 0:                 # a gentle fuller chest
        t.y += front * .030 * H / 1.8 * math.sin((h - .69) / .11 * math.pi) * max(0, 1 - (abs(p.x) / (.15 * H / 1.8)) ** 2)
    q += (t - p) * trunk
    side = ".L" if p.x * bone["DEF-upper_arm.L"].x > 0 else ".R"
    if arm > 0:
        n = max(("DEF-upper_arm", "DEF-forearm", "DEF-hand", "DEF-shoulder"), key=lambda k: share(v, k)); a = bone[n + side]; b = tail[n + side]
        r = slim(p, a, b, .78 if n != "DEF-hand" else .9); r.x -= math.copysign(SHOULDER, p.x); q += (r - p) * arm
    if leg > 0:
        n = "DEF-thigh" if share(v, "DEF-thigh") >= share(v, "DEF-shin") else "DEF-shin"; r = slim(p, bone[n + side], tail[n + side], .92 if n == "DEF-thigh" else .82); q += (r - p) * leg
    if head > 0:
        c = bone["DEF-head"]; r = Vector((c.x + (p.x - c.x) * (.88 if h > .87 else .74), c.y + (p.y - c.y) * (.92 if h > .87 else .78), p.z)); q += (r - p) * head
    feet = min(1, share(v, "DEF-foot", "DEF-toe"))
    if feet > 0:
        c = bone["DEF-foot" + side]; q += (Vector((c.x + (p.x - c.x) * .74, c.y + (p.y - c.y) * .80, low + (p.z - low) * .92)) - p) * feet
    v.co = WI @ q

# the arm bones follow the narrower shoulders
bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode="EDIT"); RI = rig.matrix_world.inverted()
moves = {}
for b in rig.data.edit_bones:
    if b.name.startswith(ARM) and not b.name.startswith("DEF-shoulder"):
        s = math.copysign(SHOULDER, (rig.matrix_world @ b.head).x); moves[b.name] = (RI @ (rig.matrix_world @ b.head - Vector((s, 0, 0))), RI @ (rig.matrix_world @ b.tail - Vector((s, 0, 0))))
for n, (a, b) in moves.items(): e = rig.data.edit_bones[n]; e.use_connect = False; e.head = a; e.tail = b
bpy.ops.object.mode_set(mode="OBJECT")

bpy.context.view_layer.objects.active = body; bpy.ops.object.select_all(action="DESELECT"); body.select_set(True)
body.data.calc_loop_triangles(); mod = body.modifiers.new("Facets", "DECIMATE"); mod.ratio = TRIANGLES / len(body.data.loop_triangles); mod.use_collapse_triangulate = True
while body.modifiers[0] != mod: bpy.ops.object.modifier_move_up(modifier=mod.name)
bpy.ops.object.modifier_apply(modifier=mod.name)
size = max(body.dimensions) / max(body.scale); normals = [v.normal.copy() for v in body.data.vertices]
for v, n in zip(body.data.vertices, normals): v.co += n * size * random.uniform(-.0025, .003)

def part(name, rings, weight, closed_top=False, closed_bottom=False):
    """Rings of world points, joined with triangles whose diagonals alternate, so every facet catches the light differently."""
    n = len(rings[0]); verts = [WI @ p for r in rings for p in r]; faces = []
    for k in range(len(rings) - 1):
        for i in range(n):
            a, b, c, d = k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i
            faces += [(a, b, c), (a, c, d)] if (i + k) % 2 else [(a, b, d), (b, c, d)]
    if closed_top: faces += [tuple(range(n - 1, -1, -1))]
    if closed_bottom: faces += [tuple((len(rings) - 1) * n + i for i in range(n))]
    m = bpy.data.meshes.new(name); m.from_pydata(verts, [], faces); o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); o.matrix_world = W
    for v in m.vertices:
        for g, w in weight(W @ v.co).items(): (o.vertex_groups.get(g) or o.vertex_groups.new(name=g)).add([v.index], w, "REPLACE")
    import bmesh
    bm = bmesh.new(); bm.from_mesh(m); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(m); bm.free(); return o
def ring(z, rx, ry, y=0., n=14, jag=0., rough=.04):
    out = []
    for i in range(n):
        a = (i + .5) * 2 * math.pi / n; f = 1 + random.uniform(-rough, rough); out.append(Vector((math.sin(a) * rx * f, middle + y - math.cos(a) * ry * f, low + z * H - (jag * H if i % 2 else 0))))
    return out
left = 1 if bone["DEF-thigh.L"].x > 0 else -1
def dress(p):
    h = (p.z - low) / H; k = max(0, min(1, (.54 - h) / .2)) * .85; s = max(0, min(1, .5 + left * p.x / (.16 * H / 1.8)))
    if k < .02: return {"DEF-hips": 1}
    a, b = ("DEF-thigh.L", s) if s >= .5 else ("DEF-thigh.R", 1 - s); return {"DEF-hips": 1 - k * b, a: k * b}
u = H / 1.8
skirt = part("Dress", [ring(.615, .118 * u, .098 * u), ring(.55, .175 * u, .135 * u), ring(.47, .215 * u, .175 * u), ring(.36, .25 * u, .215 * u), ring(.235, .285 * u, .25 * u, jag=.035)], dress)

top = high; hc = bone["DEF-head"]; skull = [W @ v.co for v in body.data.vertices if (W @ v.co).z > low + .875 * H]
sx = max(abs(p.x) for p in skull); fy = max(front * (p.y - hc.y) for p in skull); by = max(-front * (p.y - hc.y) for p in skull); cy = hc.y + front * (fy - by) / 2; sy = (fy + by) / 2
def strand(z, wide, back, depth, n=11, jag=0.):
    """A half ring open at the face: it runs from one temple round the back of the head to the other."""
    out = []
    for i in range(n):
        a = math.radians(-118 + 236 * i / (n - 1)); f = 1 + random.uniform(-.04, .04); out.append(Vector((math.sin(a) * wide * f, cy - front * (math.cos(a) * depth * f + back), low + z * H - (jag * H if i % 2 else 0))))
    return out
def hair_weight(p):
    h = (p.z - low) / H; k = max(0, min(1, (.86 - h) / .10)); return {"DEF-head": 1 - k, "DEF-spine.003": k} if k > .01 else {"DEF-head": 1}
shell = [strand(1.012, sx * .45, 0, sy * .5), strand(.99, sx * .98, 0, sy * .95), strand(.95, sx * 1.2, .004 * u, sy * 1.14), strand(.90, sx * 1.22, .012 * u, sy * 1.16), strand(.85, sx * 1.15, .03 * u, sy * 1.12), strand(.79, sx * 1.12, .055 * u, sy * .98), strand(.72, sx * .98, .066 * u, sy * .86), strand(.655, sx * .7, .072 * u, sy * .72, jag=.03)]
inner = [[p + Vector(((-p.x) * .14, front * .012 * u, 0)) for p in r] for r in shell]
hair = part("Hair", [o + i[::-1] for o, i in zip(shell, inner)], hair_weight, True, True)
cap = part("Crown of hair", [[Vector((math.sin(a) * sx * r, cy - front * sy * .04 - front * math.cos(a) * sy * r, low + z * H)) for a in [k * math.pi / 5 for k in range(10)]] for z, r in ((1.02, .28), (1.004, .84), (.978, 1.06), (.955, 1.02))], lambda p: {"DEF-head": 1}, True, True)

bpy.ops.object.select_all(action="DESELECT")
for o in (skirt, hair, cap): o.data.materials.append(bpy.data.materials.get("Cloth") or bpy.data.materials.new("Cloth"))
body.data.materials.clear(); body.data.materials.append(bpy.data.materials.new("Body")); body.data.materials.append(bpy.data.materials["Cloth"])
groups = {g.index: g.name for g in body.vertex_groups}
for f in body.data.polygons:                                               # the bodice, with a pointed neckline
    c = W @ f.center; h = (c.z - low) / H; arms = sum(share(body.data.vertices[i], *ARM[1:]) for i in f.vertices) / len(f.vertices)
    line = .80 - (.055 * max(0, 1 - abs(c.x) / (.09 * u)) if (c.y - middle) * front > 0 else 0)
    f.material_index = 1 if .55 < h < line and arms < .5 else 0
for o in (skirt, hair, cap, body): o.select_set(True)
bpy.context.view_layer.objects.active = body; bpy.ops.object.join(); body.name = "Woman"
for p in body.data.polygons: p.use_smooth = False
bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=2); bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
body.data.calc_loop_triangles(); print("WOMAN triangles", len(body.data.loop_triangles), "materials", [m.name for m in body.data.materials], "unweighted", sum(1 for v in body.data.vertices if not v.groups))
rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=TARGET, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE", apply_scale_options="FBX_SCALE_UNITS")

for m, c in zip(body.data.materials, ((.95, .32, .52, 1), (.72, .06, .25, 1))):
    m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Base Color"].default_value = c; b.inputs["Roughness"].default_value = .35
s = bpy.context.scene; mid = Vector((0, middle, low + H * .5)); cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.collection.objects.link(cam); s.camera = cam; cam.data.type = "ORTHO"; cam.data.ortho_scale = H * 1.1
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3; bpy.context.collection.objects.link(sun)
world = bpy.data.worlds.new("w"); world.use_nodes = True; world.node_tree.nodes["Background"].inputs[0].default_value = (.5, .54, .6, 1); s.world = world
s.render.resolution_x, s.render.resolution_y = 520, 640
for engine in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "CYCLES"):
    try: s.render.engine = engine; break
    except TypeError: pass
for name, a in (("front", 0), ("quarter", 40), ("side", 90), ("back", 180)):
    r = math.radians(a); d = Vector((math.sin(r), front * math.cos(r), .06)); cam.location = mid + d * H * 3; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler(); sun.rotation_euler = (math.radians(50), 0, cam.rotation_euler.z + math.radians(35))
    s.render.filepath = PREVIEW.replace(".png", "_" + name + ".png"); bpy.ops.render.render(write_still=True)
