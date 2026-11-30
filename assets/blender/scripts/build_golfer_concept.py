# Builds the original LDK golfer concept (v1) in Blender 5.2 and saves a .blend.
# Look follows design/LDK_APPROVED_DIRECTION.png: white cap, red polo, navy shorts,
# white shoes, white golf glove on the lead (left) hand. Real size: about 1.75 m.
# Z up, character faces -Y. Original work: built only from primitives in this script, no
# third-party meshes, textures, scans or motion data (see design/ART_PROVENANCE.md).
# Run with Blender 5.2 LTS:  blender -b --python build_golfer_concept.py -- out.blend
# or with the official bpy 5.2.3 wheel:  python -I build_golfer_concept.py -- out.blend
import bpy, bmesh, math, sys
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
col = bpy.data.collections.new('LDK_Golfer_Concept_v1')
scene.collection.children.link(col)

# ---------------------------------------------------------------- materials
def toon_mat(name, rgb, shadow=0.42, rim=0.0):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    nt = m.node_tree if m.node_tree else None
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    toon = nt.nodes.new('ShaderNodeBsdfToon'); toon.component = 'DIFFUSE'
    toon.inputs['Size'].default_value = 0.62; toon.inputs['Smooth'].default_value = 0.04
    toon.inputs['Color'].default_value = (*rgb, 1)
    emit = nt.nodes.new('ShaderNodeEmission')
    emit.inputs['Color'].default_value = (*rgb, 1); emit.inputs['Strength'].default_value = shadow
    add = nt.nodes.new('ShaderNodeAddShader')
    nt.links.new(toon.outputs[0], add.inputs[0]); nt.links.new(emit.outputs[0], add.inputs[1])
    if rim > 0:
        # soft rim highlight, anime style
        lw = nt.nodes.new('ShaderNodeLayerWeight'); lw.inputs['Blend'].default_value = 0.18
        ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.interpolation = 'CONSTANT'
        ramp.color_ramp.elements[0].position = 0.0; ramp.color_ramp.elements[0].color = (0, 0, 0, 1)
        ramp.color_ramp.elements[1].position = 0.86; ramp.color_ramp.elements[1].color = (1, 1, 1, 1)
        nt.links.new(lw.outputs['Facing'], ramp.inputs[0])
        e2 = nt.nodes.new('ShaderNodeEmission'); e2.inputs['Color'].default_value = (1, 1, 1, 1)
        mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = rim
        nt.links.new(ramp.outputs[0], mul.inputs[0]); nt.links.new(mul.outputs[0], e2.inputs['Strength'])
        add2 = nt.nodes.new('ShaderNodeAddShader')
        nt.links.new(add.outputs[0], add2.inputs[0]); nt.links.new(e2.outputs[0], add2.inputs[1])
        nt.links.new(add2.outputs[0], out.inputs[0])
    else:
        nt.links.new(add.outputs[0], out.inputs[0])
    return m

def flat_mat(name, rgb, strength=1.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree
    for n in list(nt.nodes): nt.nodes.remove(n)
    out = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission')
    e.inputs['Color'].default_value = (*rgb, 1); e.inputs['Strength'].default_value = strength
    nt.links.new(e.outputs[0], out.inputs[0]); m.diffuse_color = (*rgb, 1)
    return m

def srgb(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)

M = {
    'skin': toon_mat('LDK_Skin', srgb('#EDB58F'), 0.45, 0.25),
    'polo': toon_mat('LDK_Polo_Red', srgb('#D92B2B'), 0.40, 0.2),
    'polo_trim': toon_mat('LDK_Polo_Trim', srgb('#F4F1EA'), 0.45),
    'shorts': toon_mat('LDK_Shorts_Navy', srgb('#26324D'), 0.45, 0.15),
    'cap': toon_mat('LDK_Cap_White', srgb('#F5F4F0'), 0.50, 0.15),
    'cap_brim_under': toon_mat('LDK_Cap_Under', srgb('#2B3A55'), 0.45),
    'shoe': toon_mat('LDK_Shoe_White', srgb('#F7F7F5'), 0.50, 0.15),
    'sole': toon_mat('LDK_Shoe_Sole', srgb('#8E98A3'), 0.45),
    'shoe_accent': toon_mat('LDK_Shoe_Accent', srgb('#D92B2B'), 0.40),
    'sock': toon_mat('LDK_Sock_White', srgb('#FBFBF8'), 0.50),
    'glove': toon_mat('LDK_Glove_White', srgb('#FAFAF7'), 0.50, 0.15),
    'hair': toon_mat('LDK_Hair_Brown', srgb('#5B3A24'), 0.40, 0.2),
    'brow': toon_mat('LDK_Brow', srgb('#3F2716'), 0.55),
    'eye_white': flat_mat('LDK_Eye_White', srgb('#FFFFFF'), 0.95),
    'iris': flat_mat('LDK_Eye_Iris', srgb('#4A2F1C'), 1.0),
    'pupil': flat_mat('LDK_Eye_Pupil', srgb('#120C08'), 1.0),
    'spec': flat_mat('LDK_Eye_Highlight', srgb('#FFFFFF'), 1.2),
    'mouth': toon_mat('LDK_Mouth', srgb('#8A3B2E'), 0.6),
    'blush': flat_mat('LDK_Blush', srgb('#F29C8A'), 0.9),
    'button': toon_mat('LDK_Button', srgb('#F4F1EA'), 0.5),
}

def new_obj(name, me):
    ob = bpy.data.objects.new(name, me); col.objects.link(ob); return ob

def set_mat(ob, key):
    ob.data.materials.clear(); ob.data.materials.append(M[key])

def smooth(ob):
    for p in ob.data.polygons: p.use_smooth = True

def add_subsurf(ob, levels=2):
    md = ob.modifiers.new('Subsurf', 'SUBSURF'); md.levels = levels; md.render_levels = levels
    return md

def apply_all(ob):
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.view_layer.objects: o.select_set(o == ob)
    for md in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=md.name)

def uv_sphere(name, radius, seg=32, rings=16, loc=(0, 0, 0), scale=(1, 1, 1), mat=None):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=radius)
    for v in bm.verts: v.co = Vector((v.co.x * scale[0], v.co.y * scale[1], v.co.z * scale[2])) + Vector(loc)
    bm.to_mesh(me); bm.free(); ob = new_obj(name, me); smooth(ob)
    if mat: set_mat(ob, mat)
    return ob

def rounded_box(name, size, loc, bevel=0.3, mat=None, levels=2):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    bm.to_mesh(me); bm.free(); ob = new_obj(name, me); ob.location = loc
    bv = ob.modifiers.new('Bevel', 'BEVEL'); bv.width = min(size) * bevel; bv.segments = 3
    add_subsurf(ob, levels); smooth(ob)
    if mat: set_mat(ob, mat)
    return ob

def capsule(name, a, b, r0, r1=None, mat=None, seg=16):
    """Tapered capsule from point a to point b."""
    r1 = r0 if r1 is None else r1
    a, b = Vector(a), Vector(b); d = b - a; L = d.length
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    rings = 10
    verts_rings = []
    for i in range(rings + 1):
        t = i / rings
        # hemispherical ends
        if t < 0.2:
            ang = (0.2 - t) / 0.2 * math.pi / 2; z = -r0 * math.sin(ang); rr = r0 * math.cos(ang)
        elif t > 0.8:
            ang = (t - 0.8) / 0.2 * math.pi / 2; z = L + r1 * math.sin(ang); rr = r1 * math.cos(ang)
        else:
            u = (t - 0.2) / 0.6; z = u * L; rr = r0 + (r1 - r0) * u
        ring = [bm.verts.new((rr * math.cos(2 * math.pi * k / seg), rr * math.sin(2 * math.pi * k / seg), z)) for k in range(seg)]
        verts_rings.append(ring)
    for i in range(rings):
        for k in range(seg):
            bm.faces.new((verts_rings[i][k], verts_rings[i][(k + 1) % seg], verts_rings[i + 1][(k + 1) % seg], verts_rings[i + 1][k]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    rot = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    for v in bm.verts: v.co = (rot @ v.co) + a
    bm.normal_update(); bm.to_mesh(me); bm.free()
    ob = new_obj(name, me); smooth(ob)
    if mat: set_mat(ob, mat)
    return ob

# ---------------------------------------------------------------- body (skin modifier)
J = {
    'pelvis': ((0, 0, 0.865), (0.158, 0.112)),
    'waist': ((0, 0.003, 0.995), (0.142, 0.102)),
    'chest': ((0, 0.0, 1.150), (0.168, 0.118)),
    'uchest': ((0, 0.004, 1.262), (0.158, 0.106)),
    'neck0': ((0, 0.012, 1.330), (0.060, 0.058)),
    'neck1': ((0, 0.010, 1.410), (0.054, 0.054)),
}
for s, sx in (('L', 1), ('R', -1)):
    J['sho' + s] = ((0.182 * sx, 0.004, 1.282), (0.076, 0.076))
    J['bic' + s] = ((0.250 * sx, 0.010, 1.190), (0.068, 0.068))
    J['elb' + s] = ((0.312 * sx, 0.014, 1.088), (0.058, 0.058))
    J['fore' + s] = ((0.352 * sx, 0.008, 1.030), (0.060, 0.056))
    J['wri' + s] = ((0.423 * sx, -0.004, 0.922), (0.047, 0.043))
    J['hip' + s] = ((0.094 * sx, 0.0, 0.830), (0.100, 0.100))
    J['kne' + s] = ((0.108 * sx, -0.004, 0.465), (0.079, 0.081))
    J['calf' + s] = ((0.110 * sx, 0.012, 0.350), (0.084, 0.090))
    J['ank' + s] = ((0.114 * sx, 0.010, 0.112), (0.060, 0.060))
EDGES = [('pelvis', 'waist'), ('waist', 'chest'), ('chest', 'uchest'), ('uchest', 'neck0'), ('neck0', 'neck1')]
for s in 'LR':
    EDGES += [('uchest', 'sho' + s), ('sho' + s, 'bic' + s), ('bic' + s, 'elb' + s), ('elb' + s, 'fore' + s),
              ('fore' + s, 'wri' + s), ('pelvis', 'hip' + s), ('hip' + s, 'kne' + s), ('kne' + s, 'calf' + s),
              ('calf' + s, 'ank' + s)]
names = list(J.keys())
me = bpy.data.meshes.new('LDK_Golfer_Body')
me.from_pydata([J[n][0] for n in names], [(names.index(a), names.index(b)) for a, b in EDGES], [])
body = new_obj('LDK_Golfer_Body', me)
sk = body.modifiers.new('Skin', 'SKIN'); sk.branch_smoothing = 0.6; sk.use_smooth_shade = True
for i, n in enumerate(names):
    body.data.skin_vertices[0].data[i].radius = J[n][1]
    body.data.skin_vertices[0].data[i].use_root = (n == 'pelvis')
add_subsurf(body, 2)
apply_all(body)
set_mat(body, 'skin'); smooth(body)

# bone segments for labelling vertices
SEG = {}
def seg(name, a, b): SEG[name] = (Vector(J[a][0]), Vector(J[b][0]))
seg('torso_lo', 'pelvis', 'waist'); seg('torso_mid', 'waist', 'chest'); seg('torso_hi', 'chest', 'uchest')
seg('neck', 'uchest', 'neck1')
for s in 'LR':
    seg('uarm' + s, 'sho' + s, 'elb' + s); seg('farm' + s, 'elb' + s, 'wri' + s)
    seg('thigh' + s, 'hip' + s, 'kne' + s); seg('shin' + s, 'kne' + s, 'ank' + s)
    seg('hipc' + s, 'pelvis', 'hip' + s); seg('shoc' + s, 'uchest', 'sho' + s)

def nearest(co):
    best = None
    for k, (a, b) in SEG.items():
        d = b - a; t = max(0.0, min(1.0, (co - a).dot(d) / d.length_squared))
        dist = (a + d * t - co).length
        if best is None or dist < best[0]: best = (dist, k, t)
    return best[1], best[2]

def garment_from_body(name, keep, push, thick, mat, cuts, flare=None):
    me2 = body.data.copy(); me2.name = name
    ob = new_obj(name, me2)
    bm = bmesh.new(); bm.from_mesh(me2); bm.verts.ensure_lookup_table()
    kill = [v for v in bm.verts if not keep(v.co, *nearest(v.co))]
    bmesh.ops.delete(bm, geom=kill, context='VERTS')
    # straight hems: boundary verts are projected onto the cut plane for their body part
    for v in bm.verts:
        if any(e.is_boundary for e in v.link_edges):
            part, t = nearest(v.co)
            for test, c, n in cuts:
                if test(part, v.co):
                    c = Vector(c(part)) if callable(c) else Vector(c); n = Vector(n(part)) if callable(n) else Vector(n)
                    v.co -= n * (v.co - c).dot(n)
                    break
    bm.normal_update()
    for v in bm.verts:
        extra = flare(v.co) if flare else 0.0
        v.co += v.normal * (push + extra)
    bm.to_mesh(me2); bm.free()
    so = ob.modifiers.new('Solidify', 'SOLIDIFY'); so.thickness = thick; so.offset = 1.0; so.use_even_offset = False
    add_subsurf(ob, 1)
    set_mat(ob, mat); smooth(ob)
    return ob

POLO_HEM = 0.790
POLO_NECK = 1.335
def polo_keep(co, part, t):
    if part.startswith('torso') or part.startswith('shoc') or part.startswith('hipc'): return co.z > POLO_HEM
    if part.startswith('uarm'): return t < 0.52
    if part == 'neck': return co.z < POLO_NECK
    return False
def arm_c(part, t=0.52):
    a, b = SEG[part]; return a + (b - a) * t
def arm_n(part):
    a, b = SEG[part]; return (b - a).normalized()
polo = garment_from_body('LDK_Golfer_Polo', polo_keep, 0.013, 0.008, 'polo', [
    (lambda p, co: p.startswith('uarm'), lambda p: arm_c(p, 0.52), arm_n),
    (lambda p, co: co.z > 1.15, (0, 0, POLO_NECK), (0, 0, 1)),   # neck opening
    (lambda p, co: True, (0, 0, POLO_HEM), (0, 0, -1)),          # hem
], flare=lambda co: 0.026 * max(0.0, min(1.0, (0.95 - co.z) / 0.16)) if co.z < 0.95 else 0.0)

def shorts_keep(co, part, t):
    if part.startswith('torso_lo') or part.startswith('hipc'): return co.z < 0.93
    if part.startswith('thigh'): return t < 0.62
    return False
shorts = garment_from_body('LDK_Golfer_Shorts', shorts_keep, 0.011, 0.008, 'shorts', [
    (lambda p, co: p.startswith('thigh') and co.z < 0.78, lambda p: arm_c(p, 0.62), arm_n),  # leg hems
    (lambda p, co: True, (0, 0, 0.93), (0, 0, 1)),
], flare=lambda co: 0.012 if co.z < 0.70 else -0.008 * max(0.0, min(1.0, (co.z - 0.74) / 0.06)))

# sleeve cuffs and shorts hems: thin rounded rings give the cartoon hem lines
def ring_at(name, part, t, radius_scale, tube, mat):
    a, b = SEG[part]; c = a + (b - a) * t; d = (b - a).normalized()
    # estimate local radius from body verts near that cross-section
    rs = [ (v.co - c - d * (v.co - c).dot(d)).length for v in body.data.vertices if abs((v.co - c).dot(d)) < 0.01 and nearest(v.co)[0] == part ]
    r = (sum(rs) / len(rs) if rs else 0.05) * radius_scale
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=False, segments=32, radius1=r, radius2=r, depth=tube)
    rot = Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4()
    for v in bm.verts: v.co = rot @ v.co + c
    bm.to_mesh(me); bm.free(); ob = new_obj(name, me)
    so = ob.modifiers.new('Solidify', 'SOLIDIFY'); so.thickness = 0.007; so.offset = 1
    bv = ob.modifiers.new('Bevel', 'BEVEL'); bv.width = 0.003; bv.segments = 2
    set_mat(ob, mat); smooth(ob); return ob
for s in 'LR':
    ring_at('LDK_Polo_Cuff_' + s, 'uarm' + s, 0.505, 1.36, 0.020, 'polo_trim')
    ring_at('LDK_Sock_' + s, 'shin' + s, 0.86, 1.20, 0.055, 'sock')

# polo collar: a band that follows the polo's neck opening, two pointed front flaps and a placket
from mathutils.bvhtree import BVHTree
bmc = bmesh.new(); bmc.from_mesh(polo.data)
hole = [(math.atan2(v.co.y - 0.012, v.co.x), math.hypot(v.co.x, v.co.y - 0.012)) for v in bmc.verts
        if v.co.z > 1.15 and any(e.is_boundary for e in v.link_edges) and not nearest(v.co)[0].startswith('uarm')]
bmc.free()
neck_r = [math.hypot(v.co.x, v.co.y - 0.012) for v in body.data.vertices
          if abs(v.co.z - (POLO_NECK + 0.036)) < 0.006 and math.hypot(v.co.x, v.co.y - 0.012) < 0.11]
r_top = (max(neck_r) if neck_r else 0.065) + 0.012
N = 48
def hole_r(th):
    near = [r for a, r in hole if abs((a - th + math.pi) % (2 * math.pi) - math.pi) < math.radians(12)]
    return (max(near) if near else 0.08) + 0.012
rl = [hole_r(2 * math.pi * k / N) for k in range(N)]
for _ in range(3):
    rl = [(rl[k - 1] + 2 * rl[k] + rl[(k + 1) % N]) / 4 for k in range(N)]
print('collar radii', round(min(rl), 4), round(max(rl), 4), round(r_top, 4))
me = bpy.data.meshes.new('LDK_Polo_Collar_Band'); bm = bmesh.new()
lo, hi = [], []
for k in range(N):
    th = 2 * math.pi * k / N; c, sn = math.cos(th), math.sin(th)
    lo.append(bm.verts.new((rl[k] * c, 0.012 + rl[k] * sn, POLO_NECK - 0.006)))
    hi.append(bm.verts.new((r_top * c, 0.012 + r_top * sn, POLO_NECK + 0.030 + 0.012 * max(0.0, sn))))  # back stands taller
for k in range(N):
    bm.faces.new((lo[k], lo[(k + 1) % N], hi[(k + 1) % N], hi[k]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.to_mesh(me); bm.free(); collar = new_obj('LDK_Polo_Collar_Band', me)
so = collar.modifiers.new('Solidify', 'SOLIDIFY'); so.thickness = 0.008; so.offset = 0
add_subsurf(collar, 1)
set_mat(collar, 'polo'); smooth(collar)
# flaps, placket and buttons sit on the evaluated polo surface (ray cast from the front)
dg = bpy.context.evaluated_depsgraph_get()
polo_tree = BVHTree.FromObject(polo, dg)
def polo_point(x, z):
    loc, nrm, idx, d = polo_tree.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))
    return loc, nrm
for s in (1, -1):
    p, n = polo_point(0.040 * s, POLO_NECK - 0.040)
    flap = rounded_box('LDK_Polo_Collar_Flap', (0.046, 0.010, 0.078), p + n * 0.006, 0.30, 'polo', 2)
    flap.rotation_euler = (math.radians(-14), math.radians(-34 * s), 0)
p, n = polo_point(0, 1.236)
placket = rounded_box('LDK_Polo_Placket', (0.034, 0.008, 0.088), p + n * 0.003, 0.3, 'polo', 1)
placket.rotation_euler = Vector((0, -1, 0)).rotation_difference(n).to_euler()
for i, z in enumerate((1.258, 1.218)):
    p, n = polo_point(0, z)
    uv_sphere('LDK_Polo_Button_%d' % i, 0.0068, 12, 8, p + n * 0.008, (1, 0.5, 1), 'polo_trim')

# ---------------------------------------------------------------- head
HR = 0.150
HC = Vector((0, 0.008, 1.560))
head = uv_sphere('LDK_Golfer_Head', HR, 48, 28, (0, 0, 0), (1.0, 1.0, 1.06), 'skin')
bm = bmesh.new(); bm.from_mesh(head.data)
for v in bm.verts:
    z = v.co.z
    if z < 0:  # softer jaw, round cartoon chin
        k = 1.0 - 0.24 * (min(1.0, -z / 0.16) ** 1.8)
        v.co.x *= k; v.co.y = v.co.y * (0.94 + 0.06 * k) - 0.010 * min(1.0, -z / 0.16)
    if v.co.y > 0.02:  # flatter back of head
        v.co.y = 0.02 + (v.co.y - 0.02) * 0.93
    v.co += HC
bm.to_mesh(head.data); bm.free()
for s in (1, -1):
    ear = uv_sphere('LDK_Golfer_Ear', 0.034, 16, 10, (0.148 * s, 0.022, HC.z - 0.012), (0.42, 0.80, 1.22), 'skin')
nose = uv_sphere('LDK_Golfer_Nose', 0.0150, 16, 10, (0, -HR - 0.002, HC.z - 0.048), (1.0, 0.75, 0.85), 'skin')

# friendly, slightly anime eyes: tall ovals with a big iris and two highlights
def face_point(x, z, inset=0.004):
    """Point on the face surface (ray from front along +Y)."""
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(head.data); tree = BVHTree.FromBMesh(bm); bm.free()
    loc, nrm, idx, dist = tree.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))
    return loc + Vector((0, inset, 0)), nrm
for s in (1, -1):
    p, n = face_point(0.055 * s, HC.z - 0.014, 0.003)
    q = Vector((0, -1, 0)).rotation_difference(n)
    def place(ob, offset):
        ob.rotation_mode = 'QUATERNION'; ob.rotation_quaternion = q
        ob.location = p + q @ Vector(offset)
    w = uv_sphere('LDK_Eye_White', 0.036, 24, 14, (0, 0, 0), (0.78, 0.30, 1.18), 'eye_white'); place(w, (0, 0, 0))
    ir = uv_sphere('LDK_Eye_Iris', 0.0250, 24, 14, (0, 0, 0), (0.82, 0.30, 1.10), 'iris'); place(ir, (0.0015 * s, -0.0040, -0.004))
    pu = uv_sphere('LDK_Eye_Pupil', 0.0122, 16, 10, (0, 0, 0), (0.82, 0.30, 1.10), 'pupil'); place(pu, (0.0015 * s, -0.0066, -0.004))
    h1 = uv_sphere('LDK_Eye_Highlight', 0.0072, 12, 8, (0, 0, 0), (1, 0.4, 1), 'spec'); place(h1, (0.008, -0.0085, 0.010))
    h2 = uv_sphere('LDK_Eye_Highlight2', 0.0030, 12, 8, (0, 0, 0), (1, 0.4, 1), 'spec'); place(h2, (-0.007, -0.0085, -0.013))
    # brow: a short thick arc
    b0, _ = face_point(0.028 * s, HC.z + 0.044); b1, _ = face_point(0.082 * s, HC.z + 0.040)
    capsule('LDK_Brow', b0 + Vector((0, -0.005, 0)), b1 + Vector((0, -0.004, 0)), 0.0075, 0.0055, 'brow', 10)
    bl, _ = face_point(0.086 * s, HC.z - 0.058)
    uv_sphere('LDK_Blush', 0.018, 16, 10, bl + Vector((0, -0.001, 0)), (1.0, 0.25, 0.50), 'blush')
# smile: an arc of small capsules
pts = []
for i in range(7):
    u = (i / 6) * 2 - 1
    x = 0.026 * u; z = HC.z - 0.088 + 0.010 * (u * u)
    pt, _ = face_point(x, z, -0.001); pts.append(pt)
for i in range(6):
    capsule('LDK_Mouth', pts[i], pts[i + 1], 0.0036, 0.0036, 'mouth', 8)

# hair: a cap of brown under the hat, cut away at the face, with sideburns and a nape
hair = uv_sphere('LDK_Golfer_Hair', HR * 1.045, 72, 44, (0, 0, 0), (1.0, 1.03, 0.96), 'hair')
bm = bmesh.new(); bm.from_mesh(hair.data)
kill = []
for v in bm.verts:
    v.co += HC + Vector((0, 0.006, 0.004))
    rel = v.co - HC
    front = rel.y < -0.035
    nape = -0.072 - 0.040 * max(0.0, 1 - (rel.x / 0.12) ** 2) if rel.y > 0.02 else -0.085  # soft curved nape line
    if (front and rel.z < 0.080) or rel.z < nape or (rel.z < -0.01 and abs(rel.x) < 0.075 and rel.y < 0.0):
        kill.append(v)
    elif rel.z < -0.035 and rel.y < 0.05 and abs(rel.x) > 0.07:
        kill.append(v)  # below the sideburns, around the ears
    elif (v.co - Vector((math.copysign(0.148, rel.x), 0.022, HC.z - 0.012))).length < 0.050:
        kill.append(v)  # keep the ears visible
bmesh.ops.delete(bm, geom=kill, context='VERTS')
bm.to_mesh(hair.data); bm.free()
so = hair.modifiers.new('Solidify', 'SOLIDIFY'); so.thickness = 0.008; so.offset = 1
add_subsurf(hair, 1)
# a few chunky tufts in front of the ears and at the nape
for s in (1, -1):
    capsule('LDK_Hair_Sideburn', (0.132 * s, -0.030, HC.z + 0.050), (0.140 * s, -0.020, HC.z - 0.025), 0.019, 0.010, 'hair', 12)

# ---------------------------------------------------------------- cap
CAPC = HC + Vector((0, 0.006, 0.040))
CAPR = HR * 1.10
CAP_TILT = Matrix.Translation(CAPC) @ Matrix.Rotation(math.radians(-8), 4, 'X') @ Matrix.Translation(-CAPC)
crown = uv_sphere('LDK_Cap_Crown', CAPR, 40, 22, (0, 0, 0), (1.0, 1.07, 0.84), 'cap')
bm = bmesh.new(); bm.from_mesh(crown.data)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.004], context='VERTS')
for v in bm.verts:
    v.co.z = max(v.co.z, 0.0)
    v.co = CAP_TILT @ (v.co + CAPC)
bm.to_mesh(crown.data); bm.free()
so = crown.modifiers.new('Solidify', 'SOLIDIFY'); so.thickness = 0.006; so.offset = 1
add_subsurf(crown, 1)
# brim: a curved, rounded half disc in front
me = bpy.data.meshes.new('LDK_Cap_Brim'); bm = bmesh.new()
rows, cols = 8, 24
grid = []
for i in range(rows + 1):
    r = i / rows
    row = []
    for j in range(cols + 1):
        a = math.pi * (0.14 + 0.72 * j / cols)
        R0 = CAPR * 0.99
        R = R0 + 0.120 * r * math.sin(a) ** 0.7
        x = math.cos(a) * R0 * (1 + 0.50 * r * math.sin(a) ** 0.7)
        y = -math.sin(a) * R * 1.06
        z = -0.030 * (r ** 1.5) - 0.060 * (math.cos(a) ** 2) * r
        row.append(bm.verts.new((x, y, z)))
    grid.append(row)
for i in range(rows):
    for j in range(cols):
        bm.faces.new((grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j]))
for v in bm.verts:
    v.co = CAP_TILT @ (v.co + CAPC + Vector((0, 0.004, 0.0)))
bm.to_mesh(me); bm.free()
brim = new_obj('LDK_Cap_Brim', me)
so = brim.modifiers.new('Solidify', 'SOLIDIFY'); so.thickness = 0.008; so.offset = 0; so.material_offset = 1; so.material_offset_rim = 0
add_subsurf(brim, 2); smooth(brim)
brim.data.materials.append(M['cap']); brim.data.materials.append(M['cap_brim_under'])
uv_sphere('LDK_Cap_Button', 0.014, 16, 8, CAP_TILT @ (CAPC + Vector((0, 0.0, CAPR * 0.84))), (1, 1, 0.55), 'cap')

# ---------------------------------------------------------------- hands
def make_hand(side, mat):
    s = 1 if side == 'L' else -1
    wri = Vector(J['wri' + side][0]); elb = Vector(J['elb' + side][0])
    fwd = (wri - elb).normalized()          # along the forearm
    out = Vector((s, 0, 0))
    side_ax = Vector((0, -1, 0))            # thumb toward the front
    up = fwd.cross(side_ax).normalized()
    side_ax = up.cross(fwd).normalized()
    def P(a, b, c): return wri + fwd * a + side_ax * b + up * c
    parts = []
    palm = rounded_box('LDK_Hand_Palm_' + side, (0.050, 0.098, 0.100), (0, 0, 0), 0.45, mat, 2)
    m = Matrix((up, side_ax, fwd)).transposed().to_4x4(); m.translation = P(0.060, 0.0, 0.0)
    palm.matrix_world = m; parts.append(palm)
    # four fingers, relaxed and slightly curled toward the palm, chunky cartoon style
    for i, b in enumerate((0.033, 0.011, -0.011, -0.032)):
        L = 0.060 - 0.008 * abs(i - 1.3)
        a0 = P(0.104, b, 0.004); a1 = P(0.104 + L * 0.70, b, 0.016)
        parts.append(capsule('LDK_Hand_Finger_%s%d' % (side, i), a0, a1, 0.0135, 0.0120, mat, 12))
    parts.append(capsule('LDK_Hand_Thumb_' + side, P(0.045, 0.040, 0.010), P(0.090, 0.058, 0.020), 0.0155, 0.0125, mat, 12))
    return parts
make_hand('L', 'glove')   # lead hand wears the golf glove
make_hand('R', 'skin')

# ---------------------------------------------------------------- shoes
for side, s in (('L', 1), ('R', -1)):
    a = Vector(J['ank' + side][0])
    shoe = rounded_box('LDK_Shoe_' + side, (0.128, 0.310, 0.100), (a.x + 0.008 * s, a.y - 0.062, 0.072), 0.45, 'shoe', 2)
    shoe.rotation_euler = (0, 0, math.radians(-6 * s))
    sole = rounded_box('LDK_Shoe_Sole_' + side, (0.134, 0.318, 0.032), (a.x + 0.008 * s, a.y - 0.062, 0.020), 0.45, 'sole', 2)
    sole.rotation_euler = shoe.rotation_euler
    stripe = rounded_box('LDK_Shoe_Stripe_' + side, (0.008, 0.140, 0.026), (a.x + 0.008 * s + 0.063 * s, a.y - 0.050, 0.072), 0.4, 'shoe_accent', 1)
    stripe.rotation_euler = (0, math.radians(8 * s), math.radians(-6 * s))
    tongue = rounded_box('LDK_Shoe_Tongue_' + side, (0.070, 0.095, 0.034), (a.x + 0.008 * s, a.y - 0.045, 0.122), 0.4, 'shoe', 1)
    tongue.rotation_euler = (math.radians(28), 0, math.radians(-6 * s))

# ---------------------------------------------------------------- tidy
root = bpy.data.objects.new('LDK_Golfer_Root', None); col.objects.link(root)
for ob in col.objects:
    if ob is not root: ob.parent = root
tris = 0
dg = bpy.context.evaluated_depsgraph_get()
for ob in col.objects:
    if ob.type == 'MESH':
        ev = ob.evaluated_get(dg); m2 = ev.to_mesh()
        tris += sum(len(p.vertices) - 2 for p in m2.polygons); ev.to_mesh_clear()
print('TRIANGLES (concept, evaluated):', tris)
bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True)
print('saved', OUT)
