# The night key art in 3D: the tower at night under the Philosopher's Stone, each storey a biome, unfinished
# with its pieces coming in, rifts round the summit, the sigil door at its foot, no bottom. Run (regen.sh does):
#   Blender -b -P scene.py -- <work_dir> <scale 0..1> [wide,tall,itch | door | probe]
# <work_dir> must hold the door textures doortex.py writes. Each shot writes <name>.png and <name>.json (where
# the Stone, the door and the rifts land) for post.py and compose.py. CLEAN=0 keeps the dust trails, debris
# and cinders the approved card drops.
import bpy, bmesh, math, random, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = argv[0]
SCALE = float(argv[1]) if len(argv) > 1 else 1.0
random.seed(11)
TAU = 2 * math.pi

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
    try:
        scene.render.engine = eng
        break
    except TypeError:
        pass
ee = scene.eevee
ee.taa_render_samples = 64
for attr, val in (("use_raytracing", True), ("use_shadows", True), ("use_gtao", True)):
    if hasattr(ee, attr):
        setattr(ee, attr, val)
scene.view_settings.view_transform = "Khronos PBR Neutral"
scene.view_settings.exposure = 0.1
try:
    scene.view_settings.look = "None"
except TypeError:
    pass


def nodes_on(idb):
    try:
        idb.use_nodes = True
    except Exception:
        pass


def mat(name, base, rough=0.5, metal=0.0, emit=None, strength=0.0, sss=0.0, marble=False):
    m = bpy.data.materials.new(name)
    nodes_on(m)
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*base, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit:
        b.inputs["Emission Color"].default_value = (*emit, 1)
        b.inputs["Emission Strength"].default_value = strength
    if sss:
        b.inputs["Subsurface Weight"].default_value = sss
    if marble:
        tc = nt.nodes.new("ShaderNodeTexCoord")
        nz = nt.nodes.new("ShaderNodeTexNoise")
        nz.inputs["Scale"].default_value = 0.35
        nz.inputs["Detail"].default_value = 8
        nz.inputs["Distortion"].default_value = 1.2
        ramp = nt.nodes.new("ShaderNodeValToRGB")
        e = ramp.color_ramp.elements
        e[0].position, e[0].color = 0.42, (0.80, 0.77, 0.72, 1)
        e[1].position, e[1].color = 0.62, (*base, 1)
        nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
        nt.links.new(nz.outputs["Fac"], ramp.inputs["Fac"])
        nt.links.new(ramp.outputs["Color"], b.inputs["Base Color"])
    return m


MARBLE = mat("marble", (0.95, 0.93, 0.89), rough=0.42, sss=0.08, marble=True)
MARBLE_SHADE = mat("marble_shade", (0.86, 0.84, 0.82), rough=0.5, marble=True)
GOLD = mat("gold", (1.0, 0.74, 0.34), rough=0.22, metal=1.0)
GLOW = mat("glow", (1.0, 0.9, 0.7), emit=(1.0, 0.86, 0.6), strength=7.0)
WINDOW = mat("window", (1.0, 0.9, 0.7), emit=(1.0, 0.82, 0.55), strength=3.0)
DOOR = mat("door", (1.0, 0.95, 0.85), emit=(1.0, 0.93, 0.8), strength=9.0)
CLOUD = mat("cloud", (1.0, 0.98, 0.96), rough=1.0, sss=0.5)
SUN = mat("sun", (1, 1, 1), emit=(1.0, 0.93, 0.78), strength=4.0)


def link(ob, parent=None):
    scene.collection.objects.link(ob)
    if parent:
        ob.parent = parent
    return ob


def sector(name, r0, r1, h, a0=0.0, a1=TAU, segs=160, z=0.0, material=MARBLE, parent=None):
    full = abs(a1 - a0) >= TAU - 1e-6
    n = segs if full else max(6, int(segs * abs(a1 - a0) / TAU))
    count = n if full else n + 1
    bm = bmesh.new()
    rings = []
    for r, zz in ((r1, 0.0), (r1, h), (r0, h), (r0, 0.0)):
        rings.append([bm.verts.new((r * math.cos(a0 + (a1 - a0) * i / n),
                                    r * math.sin(a0 + (a1 - a0) * i / n), zz)) for i in range(count)])
    for k in range(4):
        A, B = rings[k], rings[(k + 1) % 4]
        for i in range(n):
            j = (i + 1) % count if full else i + 1
            bm.faces.new((A[i], A[j], B[j], B[i]))
    if not full:
        bm.faces.new([rings[k][0] for k in range(4)])
        bm.faces.new([rings[k][count - 1] for k in range(4)][::-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(material)
    ob = link(bpy.data.objects.new(name, me), parent)
    ob.location.z = z
    return ob


def box_mesh(name, sx, sy, sz, material):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= sx; v.co.y *= sy; v.co.z *= sz
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    me.materials.append(material)
    return me


def cyl_mesh(name, r, h, material, segs=20):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segs, radius1=r, radius2=r, depth=h)
    for v in bm.verts:
        v.co.z += h / 2
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    for p in me.polygons:
        p.use_smooth = len(p.vertices) == 4
    me.materials.append(material)
    return me


def obj(name, data, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), parent=None):
    ob = link(bpy.data.objects.new(name, data), parent)
    ob.location = loc
    ob.rotation_euler = rot
    ob.scale = scale
    return ob


def colonnade(tag, r, z, h, a0, a1, parent, col_r, door=False):
    n = max(6, int(abs(a1 - a0) * r / 1.25))
    full = abs(a1 - a0) >= TAU - 1e-6
    me = cyl_mesh(tag + "_col", col_r, h, MARBLE)
    base = box_mesh(tag + "_base", col_r * 2.6, col_r * 2.6, 0.18, MARBLE_SHADE)
    for i in range(n if full else n + 1):
        a = a0 + (a1 - a0) * i / n
        if door and abs(((a + math.pi / 2) + math.pi) % TAU - math.pi) < 0.2:
            continue
        x, y = r * math.cos(a), r * math.sin(a)
        obj(tag + "_c", me, (x, y, z), parent=parent)
        obj(tag + "_b", base, (x, y, z + 0.09), (0, 0, a), parent=parent)
        obj(tag + "_k", base, (x, y, z + h - 0.09), (0, 0, a), parent=parent)


def tier(i, r, h, z, a0=0.0, a1=TAU, parent=None, door=False):
    """One storey: slab, gold band, colonnade around a windowed core, entablature, gold lip."""
    t = f"t{i}"
    slab = 0.55
    top = 0.7
    sector(t + "_slab", r * 0.2, r * 1.04, slab, a0, a1, z=z, material=MARBLE_SHADE, parent=parent)
    sector(t + "_band", r * 1.02, r * 1.065, 0.16, a0, a1, z=z + slab - 0.24, material=GOLD, parent=parent)
    ch = h - slab - top
    sector(t + "_core", r * 0.2, r * 0.76, ch, a0, a1, z=z + slab, material=MARBLE, parent=parent)
    colonnade(t, r * 0.92, z + slab, ch, a0, a1, parent, max(0.13, 0.2 * r / 9.5), door)
    sector(t + "_ent", r * 0.2, r * 1.0, top, a0, a1, z=z + h - top, material=MARBLE, parent=parent)
    sector(t + "_lip", r * 0.99, r * 1.025, 0.12, a0, a1, z=z + h - 0.06, material=GOLD, parent=parent)
    # lit arched windows in the core, between the columns
    win = box_mesh(t + "_win", 0.12, max(0.32, 0.5 * r / 9.5), ch * 0.55, WINDOW)
    n = max(5, int(abs(a1 - a0) * r * 0.76 / 2.6))
    full = abs(a1 - a0) >= TAU - 1e-6
    for k in range(n if full else n - 1):
        a = a0 + (a1 - a0) * (k + 0.5) / n
        if door and abs(((a + math.pi / 2) + math.pi) % TAU - math.pi) < 0.45:
            continue
        rr = r * 0.76
        obj(t + "_w", win, (rr * math.cos(a), rr * math.sin(a), z + slab + ch * 0.42), (0, 0, a), parent=parent)


def empty(name, loc=(0, 0, 0), rot=(0, 0, 0)):
    e = bpy.data.objects.new(name, None)
    link(e)
    e.location = loc
    e.rotation_euler = rot
    return e



# =================================================================================================
# The wide tower: storeys the tower has bled into, the cloud line round its middle, no bottom.
# =================================================================================================
def nt_clear(m):
    nodes_on(m)
    nt = m.node_tree
    for n in list(nt.nodes):
        if n.type not in ("OUTPUT_MATERIAL",):
            nt.nodes.remove(n)
    return nt, [n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"][0]


def surf_mat(name, wall, top=None, top_k=0.55, rough=0.85, scale=0.25, var=0.18, bricks=None, cracks=None, strata=False):
    """A wall colour broken by noise, a second colour on faces that look up (moss, snow, salt),
    optional brick courses and optional glowing cracks."""
    m = bpy.data.materials.new(name)
    nt, out = nt_clear(m)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = rough
    nt.links.new(bsdf.outputs[0], out.inputs["Surface"])
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = scale
    nz.inputs["Detail"].default_value = 8
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.3
    ramp.color_ramp.elements[0].color = tuple(c * (1 - var) for c in wall) + (1,)
    ramp.color_ramp.elements[1].position = 0.7
    ramp.color_ramp.elements[1].color = tuple(min(1, c * (1 + var * 0.5)) for c in wall) + (1,)
    nt.links.new(nz.outputs["Fac"], ramp.inputs["Fac"])
    col = ramp.outputs["Color"]
    if bricks:
        br = nt.nodes.new("ShaderNodeTexBrick")
        br.inputs["Scale"].default_value = bricks
        br.inputs["Mortar Size"].default_value = 0.015
        br.inputs["Color1"].default_value = (1, 1, 1, 1)
        br.inputs["Color2"].default_value = (0.82, 0.82, 0.82, 1)
        br.inputs["Mortar"].default_value = (0.45, 0.45, 0.45, 1)
        nt.links.new(tc.outputs["Object"], br.inputs["Vector"])
        mm = nt.nodes.new("ShaderNodeMix"); mm.data_type = "RGBA"; mm.blend_type = "MULTIPLY"
        mm.inputs["Factor"].default_value = 1.0
        nt.links.new(col, mm.inputs["A"]); nt.links.new(br.outputs["Color"], mm.inputs["B"])
        col = mm.outputs["Result"]
    if strata:
        wv = nt.nodes.new("ShaderNodeTexWave")
        wv.wave_type = "BANDS"; wv.bands_direction = "Z"
        wv.inputs["Scale"].default_value = 0.35
        wv.inputs["Distortion"].default_value = 3.0
        wv.inputs["Detail"].default_value = 4
        nt.links.new(tc.outputs["Object"], wv.inputs["Vector"])
        wr = nt.nodes.new("ShaderNodeMapRange")
        wr.inputs["To Min"].default_value = 0.78; wr.inputs["To Max"].default_value = 1.08
        nt.links.new(wv.outputs["Fac"], wr.inputs["Value"])
        mb = nt.nodes.new("ShaderNodeMix"); mb.data_type = "RGBA"; mb.blend_type = "MULTIPLY"
        mb.inputs["Factor"].default_value = 1.0
        nt.links.new(col, mb.inputs["A"])
        cmb = nt.nodes.new("ShaderNodeCombineColor")
        for ch in ("Red", "Green", "Blue"):
            nt.links.new(wr.outputs["Result"], cmb.inputs[ch])
        nt.links.new(cmb.outputs[0], mb.inputs["B"])
        col = mb.outputs["Result"]
        ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
        ao.inputs["Distance"].default_value = 2.5
        aor = nt.nodes.new("ShaderNodeMapRange")
        aor.inputs["To Min"].default_value = 0.15; aor.inputs["To Max"].default_value = 1.0
        nt.links.new(ao.outputs["AO"], aor.inputs["Value"])
        ma = nt.nodes.new("ShaderNodeMix"); ma.data_type = "RGBA"; ma.blend_type = "MULTIPLY"
        ma.inputs["Factor"].default_value = 1.0
        nt.links.new(col, ma.inputs["A"])
        cma = nt.nodes.new("ShaderNodeCombineColor")
        for ch in ("Red", "Green", "Blue"):
            nt.links.new(aor.outputs["Result"], cma.inputs[ch])
        nt.links.new(cma.outputs[0], ma.inputs["B"])
        col = ma.outputs["Result"]
    if top:
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        nt.links.new(geo.outputs["Normal"], sep.inputs[0])
        n2 = nt.nodes.new("ShaderNodeTexNoise"); n2.inputs["Scale"].default_value = 0.6
        nt.links.new(tc.outputs["Object"], n2.inputs["Vector"])
        add = nt.nodes.new("ShaderNodeMath"); add.operation = "ADD"
        nt.links.new(sep.outputs["Z"], add.inputs[0])
        sub = nt.nodes.new("ShaderNodeMath"); sub.operation = "MULTIPLY_ADD"
        nt.links.new(n2.outputs["Fac"], sub.inputs[0]); sub.inputs[1].default_value = 0.5; sub.inputs[2].default_value = -0.25
        nt.links.new(sub.outputs[0], add.inputs[1])
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.inputs["From Min"].default_value = top_k
        mr.inputs["From Max"].default_value = top_k + 0.12
        nt.links.new(add.outputs[0], mr.inputs["Value"])
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"
        nt.links.new(mr.outputs["Result"], mx.inputs["Factor"])
        nt.links.new(col, mx.inputs["A"])
        mx.inputs["B"].default_value = (*top, 1)
        col = mx.outputs["Result"]
    nt.links.new(col, bsdf.inputs["Base Color"])
    if cracks:
        vo = nt.nodes.new("ShaderNodeTexVoronoi"); vo.feature = "DISTANCE_TO_EDGE"
        vo.inputs["Scale"].default_value = 0.6
        nt.links.new(tc.outputs["Object"], vo.inputs["Vector"])
        cr = nt.nodes.new("ShaderNodeMapRange")
        cr.inputs["From Min"].default_value = 0.0; cr.inputs["From Max"].default_value = 0.03
        cr.inputs["To Min"].default_value = cracks; cr.inputs["To Max"].default_value = 0.0
        nt.links.new(vo.outputs["Distance"], cr.inputs["Value"])
        bsdf.inputs["Emission Color"].default_value = (1.0, 0.08, 0.03, 1)
        nt.links.new(cr.outputs["Result"], bsdf.inputs["Emission Strength"])
    return m


STRATA = None
JOINTS = None
def strata_space():
    """An empty squashing texture space so Voronoi cells lie as flat slabs: rock strata."""
    global STRATA
    if STRATA is None:
        STRATA = bpy.data.objects.new("strata", None)
        scene.collection.objects.link(STRATA)
        STRATA.scale = (4.0, 4.0, 1.0)
    return STRATA

def drum(name, r, h, z, material, disp=0.0, dscale=6.0, segs=192, nz=20, nr=14, rot=0.0, off=(0, 0), rock=False):
    """A storey: a cylinder with a ringed top cap, rough-displaced for rock."""
    if rock:
        segs, nz, nr = 480, max(nz, int(h * 8)), 18
    bm = bmesh.new()
    rings = []
    for k in range(nz + 1):
        zz = h * k / nz
        rings.append([bm.verts.new((r * math.cos(TAU * i / segs), r * math.sin(TAU * i / segs), zz)) for i in range(segs)])
    for k in range(nr - 1, 0, -1):
        rr = r * k / nr
        rings.append([bm.verts.new((rr * math.cos(TAU * i / segs), rr * math.sin(TAU * i / segs), h)) for i in range(segs)])
    for k in range(len(rings) - 1):
        A, B = rings[k], rings[k + 1]
        for i in range(segs):
            j = (i + 1) % segs
            bm.faces.new((A[i], A[j], B[j], B[i]))
    c = bm.verts.new((0, 0, h))
    last = rings[-1]
    for i in range(segs):
        bm.faces.new((last[i], last[(i + 1) % segs], c))
    bm.faces.new(rings[0][::-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    me.materials.append(material)
    if rock:
        me.materials.append(TOWER_STONE)
    for p in me.polygons:
        p.use_smooth = disp > 0 and not rock
    ob = link(bpy.data.objects.new(name, me))
    ob.location = (off[0], off[1], z)
    ob.rotation_euler.z = rot
    if rock:
        from mathutils import noise as mnoise
        vg = ob.vertex_groups.new(name="rock")
        seed = Vector((random.uniform(0, 100), random.uniform(0, 100), 0))
        wts = []
        for v in me.vertices:
            p_ = v.co + Vector((off[0], off[1], z)) + seed
            mval = mnoise.noise(Vector((p_.x * 0.07, p_.y * 0.07, p_.z * 0.16)))
            side = v.co.z < h - 0.6 and v.co.z > 0.4 and v.co.xy.length > r * 0.98
            wv = 1.0 if not side else max(0.0, min(1.0, (0.12 - mval) / 0.08))
            wts.append(wv)
            vg.add([v.index], wv, "REPLACE")
        for poly in me.polygons:
            if all(wts[i] < 0.5 for i in poly.vertices):
                poly.material_index = 1
        # lit windows where the masonry shows
        placed_w = 0
        for _ in range(900):
            a_ = random.uniform(0, TAU); zz_ = random.uniform(1.2, h - 2.0)
            p_ = Vector((r * math.cos(a_ + rot), r * math.sin(a_ + rot), zz_)) + Vector((off[0], off[1], z)) + seed
            if mnoise.noise(Vector((p_.x * 0.07, p_.y * 0.07, p_.z * 0.16))) > 0.3 and placed_w < 16:
                ar = a_ + rot
                obj("rwin", winme, (off[0] + (r + 0.05) * math.cos(ar), off[1] + (r + 0.05) * math.sin(ar), z + zz_), (0, 0, ar), (1.3, 1.3, 1.2))
                placed_w += 1
        def vor(tag, scale, w1, w2, inten, coords_ob=None):
            t = bpy.data.textures.new(name + tag, type="VORONOI")
            t.noise_scale = scale
            t.weight_1, t.weight_2 = w1, w2
            t.noise_intensity = inten
            t.distance_metric = "DISTANCE"
            return t
        # the overall outline: buttresses and bays
        t0 = bpy.data.textures.new(name + "_o", type="CLOUDS"); t0.noise_scale = 12.0
        m0 = ob.modifiers.new("outline", "DISPLACE"); m0.texture = t0; m0.texture_coords = "GLOBAL"
        m0.strength = disp * 1.8; m0.mid_level = 0.45; m0.vertex_group = "rock"
        # strata: slab-shaped cells, their seams cut in
        m1 = ob.modifiers.new("strata", "DISPLACE")
        m1.texture = vor("_s", 2.6, 1.0, 0.0, 1.0)
        m1.texture_coords = "OBJECT"; m1.texture_coords_object = strata_space()
        m1.strength = disp * 0.8; m1.mid_level = 0.35; m1.vertex_group = "rock"
        # granite jointing: tall cells, deep cracks between them
        global JOINTS
        if JOINTS is None:
            JOINTS = bpy.data.objects.new("joints", None); scene.collection.objects.link(JOINTS)
            JOINTS.scale = (1.0, 1.0, 3.5)
        m2 = ob.modifiers.new("joints", "DISPLACE")
        m2.texture = vor("_f", 2.6, -1.0, 1.0, 6.0)
        m2.texture_coords = "OBJECT"; m2.texture_coords_object = JOINTS
        m2.strength = disp * 0.45; m2.mid_level = 0.6; m2.vertex_group = "rock"
        # chips across the faces
        m3 = ob.modifiers.new("chips", "DISPLACE")
        m3.texture = vor("_c", 0.8, -1.0, 1.0, 3.0)
        m3.texture_coords = "GLOBAL"
        m3.strength = 0.0; m3.vertex_group = "rock"
        return ob
    if disp > 0:
        tex = bpy.data.textures.new(name + "_t", type="CLOUDS")
        tex.noise_scale = dscale
        tex.noise_depth = 5
        tex.noise_type = "HARD_NOISE"
        md = ob.modifiers.new("d", "DISPLACE")
        md.texture = tex
        md.texture_coords = "GLOBAL"
        md.strength = disp
        md.mid_level = 0.5
        t2 = bpy.data.textures.new(name + "_t2", type="CLOUDS")
        t2.noise_scale = 14.0
        m2 = ob.modifiers.new("d2", "DISPLACE")
        m2.texture = t2
        m2.texture_coords = "GLOBAL"
        m2.strength = disp * 2.2
        m2.mid_level = 0.5
    return ob


def at_ring(r, a, z):
    return (r * math.cos(a), r * math.sin(a), z)


# materials
TOWER_STONE = surf_mat("tower_stone", (0.30, 0.29, 0.32), bricks=0.35, rough=0.8)
MOSS_ROCK = surf_mat("moss_rock", (0.44, 0.43, 0.42), top=(0.20, 0.36, 0.13), top_k=0.72, strata=True, var=0.3)
SALT = surf_mat("salt", (0.90, 0.86, 0.78), top=(0.97, 0.96, 0.93), top_k=0.5, rough=0.6, var=0.08)
CAVE_ROCK = surf_mat("cave_rock", (0.47, 0.40, 0.34), top=(0.58, 0.52, 0.44), top_k=0.7, strata=True, var=0.3)
SNOW_ROCK = surf_mat("snow_rock", (0.36, 0.37, 0.42), top=(0.96, 0.97, 1.0), top_k=0.66, rough=0.7, strata=True, var=0.3)
RUIN = surf_mat("ruin", (0.92, 0.90, 0.86), top=(0.3, 0.5, 0.2), top_k=0.75, rough=0.5, var=0.1, bricks=0.5)
NIGREDO = surf_mat("nigredo", (0.08, 0.07, 0.08), rough=0.6, cracks=6.0, var=0.3)
VOID = mat("void", (0.01, 0.01, 0.02), rough=1.0)
WATER = mat("water", (0.04, 0.20, 0.26), rough=0.03)
_w = WATER.node_tree
_wb = _w.nodes["Principled BSDF"]
_wn = _w.nodes.new("ShaderNodeTexNoise"); _wn.inputs["Scale"].default_value = 1.2; _wn.inputs["Detail"].default_value = 6
_wbump = _w.nodes.new("ShaderNodeBump"); _wbump.inputs["Strength"].default_value = 0.25
_w.links.new(_wn.outputs["Fac"], _wbump.inputs["Height"]); _w.links.new(_wbump.outputs["Normal"], _wb.inputs["Normal"])
_lw = _w.nodes.new("ShaderNodeLayerWeight"); _lw.inputs["Blend"].default_value = 0.3
_wm = _w.nodes.new("ShaderNodeMix"); _wm.data_type = "RGBA"
_wm.inputs["A"].default_value = (0.03, 0.16, 0.22, 1); _wm.inputs["B"].default_value = (0.20, 0.45, 0.55, 1)
_w.links.new(_lw.outputs["Facing"], _wm.inputs["Factor"]); _w.links.new(_wm.outputs["Result"], _wb.inputs["Base Color"])
FALLS = mat("falls", (0.92, 0.96, 1.0), rough=0.3, emit=(0.85, 0.93, 1.0), strength=0.25)
_f = FALLS.node_tree
_fg = _f.nodes.new("ShaderNodeTexCoord"); _fs = _f.nodes.new("ShaderNodeSeparateXYZ")
_f.links.new(_fg.outputs["Generated"], _fs.inputs[0])
_fr = _f.nodes.new("ShaderNodeValToRGB")
_fr.color_ramp.elements[0].color = (0.45, 0.66, 0.82, 1); _fr.color_ramp.elements[1].color = (0.97, 0.99, 1.0, 1)
_fr.color_ramp.elements[0].position = 0.3
_f.links.new(_fs.outputs["Z"], _fr.inputs["Fac"]); _f.links.new(_fr.outputs["Color"], _f.nodes["Principled BSDF"].inputs["Base Color"])
_fn = FALLS.node_tree
_tc = _fn.nodes.new("ShaderNodeTexCoord"); _mp = _fn.nodes.new("ShaderNodeMapping")
_mp.inputs["Scale"].default_value = (5.0, 5.0, 0.12)
_nz = _fn.nodes.new("ShaderNodeTexNoise"); _nz.inputs["Scale"].default_value = 2.0; _nz.inputs["Detail"].default_value = 6
_fn.links.new(_tc.outputs["Object"], _mp.inputs["Vector"]); _fn.links.new(_mp.outputs["Vector"], _nz.inputs["Vector"])
_rp = _fn.nodes.new("ShaderNodeMapRange"); _rp.inputs["From Min"].default_value = 0.42; _rp.inputs["From Max"].default_value = 0.62
_fn.links.new(_nz.outputs["Fac"], _rp.inputs["Value"])
_gz = _fn.nodes.new("ShaderNodeSeparateXYZ"); _fn.links.new(_tc.outputs["Generated"], _gz.inputs[0])
_fd = _fn.nodes.new("ShaderNodeMath"); _fd.operation = "MULTIPLY"
_fn.links.new(_rp.outputs["Result"], _fd.inputs[0]); _fn.links.new(_gz.outputs["Z"], _fd.inputs[1])
_fn.links.new(_fd.outputs[0], _fn.nodes["Principled BSDF"].inputs["Alpha"])
LEAF = surf_mat("leaf", (0.16, 0.34, 0.13), rough=0.8, var=0.3, scale=1.5)
PINE = surf_mat("pine", (0.10, 0.24, 0.16), top=(0.95, 0.96, 1.0), top_k=0.5, var=0.2)
BARK = mat("bark", (0.22, 0.15, 0.1), rough=0.9)
CRYSTAL = mat("crystal", (0.6, 0.02, 0.02), rough=0.1, emit=(1.0, 0.06, 0.03), strength=3.0)
SALTX = mat("saltx", (0.97, 0.97, 0.96), rough=0.25, sss=0.2)

WIN = mat("win", (1.0, 0.85, 0.6), emit=(1.0, 0.78, 0.5), strength=5.0)
winme = box_mesh("win", 0.5, 0.5, 1.6, WIN)
# =================================================================================================
# The original key art, rebuilt in 3D: the tower rearranging itself under the Stone's red light at
# night, rifts torn about its summit, blocks still to be laid, the sigil door at its foot.
# =================================================================================================
scene.view_settings.exposure = 0.0
def stone_mat(name, light, dark, mortar, moss=None):
    """Old ashlar: courses wrapped round the wall (cylindrical, so joints run level), each block its
    own tone, mortar sunk in, faces pitted, grime run down from the ledges, cracks, wear in patches."""
    m = bpy.data.materials.new(name)
    nt, out = nt_clear(m)
    N = nt.nodes.new; L = nt.links.new
    bsdf = N("ShaderNodeBsdfPrincipled"); bsdf.inputs["Roughness"].default_value = 0.92
    L(bsdf.outputs[0], out.inputs["Surface"])
    tc = N("ShaderNodeTexCoord")
    sp = N("ShaderNodeSeparateXYZ"); L(tc.outputs["Object"], sp.inputs[0])
    at = N("ShaderNodeMath"); at.operation = "ARCTAN2"; L(sp.outputs["Y"], at.inputs[0]); L(sp.outputs["X"], at.inputs[1])
    rad = N("ShaderNodeVectorMath"); rad.operation = "LENGTH"
    cxy = N("ShaderNodeCombineXYZ"); L(sp.outputs["X"], cxy.inputs["X"]); L(sp.outputs["Y"], cxy.inputs["Y"])
    L(cxy.outputs[0], rad.inputs[0])
    u = N("ShaderNodeMath"); u.operation = "MULTIPLY"; L(at.outputs[0], u.inputs[0]); L(rad.outputs["Value"], u.inputs[1])
    uv = N("ShaderNodeCombineXYZ"); L(u.outputs[0], uv.inputs["X"]); L(sp.outputs["Z"], uv.inputs["Y"])
    # wobble the joints a touch so the courses are laid by hand
    wob = N("ShaderNodeTexNoise"); wob.inputs["Scale"].default_value = 0.6
    L(uv.outputs[0], wob.inputs["Vector"])
    wobs = N("ShaderNodeVectorMath"); wobs.operation = "MULTIPLY_ADD"
    L(wob.outputs["Color"], wobs.inputs[0]); wobs.inputs[1].default_value = (0.18, 0.07, 0)
    L(uv.outputs[0], wobs.inputs[2])
    br = N("ShaderNodeTexBrick")
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = 1.9
    br.inputs["Row Height"].default_value = 0.8
    br.inputs["Mortar Size"].default_value = 0.045
    br.inputs["Mortar Smooth"].default_value = 0.6
    br.inputs["Color1"].default_value = (*light, 1)
    br.inputs["Color2"].default_value = (*dark, 1)
    br.inputs["Mortar"].default_value = (*mortar, 1)
    br.offset = 0.45; br.squash = 1.0; br.inputs["Bias"].default_value = 0.0
    L(wobs.outputs[0], br.inputs["Vector"])
    col = br.outputs["Color"]
    # pitting and wear across each face
    pit = N("ShaderNodeTexNoise"); pit.inputs["Scale"].default_value = 9.0; pit.inputs["Detail"].default_value = 10
    L(uv.outputs[0], pit.inputs["Vector"])
    pr = N("ShaderNodeMapRange"); pr.inputs["To Min"].default_value = 0.6; pr.inputs["To Max"].default_value = 1.18
    L(pit.outputs["Fac"], pr.inputs["Value"])
    def mul(c, f):
        mm = N("ShaderNodeMix"); mm.data_type = "RGBA"; mm.blend_type = "MULTIPLY"; mm.inputs["Factor"].default_value = 1.0
        L(c, mm.inputs["A"])
        cc = N("ShaderNodeCombineColor")
        for ch in ("Red", "Green", "Blue"):
            L(f, cc.inputs[ch])
        L(cc.outputs[0], mm.inputs["B"])
        return mm.outputs["Result"]
    col = mul(col, pr.outputs["Result"])
    # weathered patches, darker
    wp = N("ShaderNodeTexNoise"); wp.inputs["Scale"].default_value = 0.18; wp.inputs["Detail"].default_value = 4
    L(uv.outputs[0], wp.inputs["Vector"])
    wr = N("ShaderNodeMapRange"); wr.inputs["From Min"].default_value = 0.4; wr.inputs["From Max"].default_value = 0.7
    wr.inputs["To Min"].default_value = 1.05; wr.inputs["To Max"].default_value = 0.42
    L(wp.outputs["Fac"], wr.inputs["Value"])
    col = mul(col, wr.outputs["Result"])
    # grime: streaks run down from the top of the wall
    st = N("ShaderNodeMapping"); st.inputs["Scale"].default_value = (2.5, 0.08, 1)
    L(uv.outputs[0], st.inputs["Vector"])
    stn = N("ShaderNodeTexNoise"); stn.inputs["Scale"].default_value = 1.6; stn.inputs["Detail"].default_value = 3
    L(st.outputs["Vector"], stn.inputs["Vector"])
    sr = N("ShaderNodeMapRange"); sr.inputs["From Min"].default_value = 0.45; sr.inputs["From Max"].default_value = 0.75
    sr.inputs["To Min"].default_value = 1.0; sr.inputs["To Max"].default_value = 0.38
    L(stn.outputs["Fac"], sr.inputs["Value"])
    col = mul(col, sr.outputs["Result"])
    # cracks, few and fine
    vo = N("ShaderNodeTexVoronoi"); vo.feature = "DISTANCE_TO_EDGE"; vo.inputs["Scale"].default_value = 0.35
    vd = N("ShaderNodeTexNoise"); vd.inputs["Scale"].default_value = 1.2
    L(uv.outputs[0], vd.inputs["Vector"])
    vmix = N("ShaderNodeVectorMath"); vmix.operation = "MULTIPLY_ADD"
    L(vd.outputs["Color"], vmix.inputs[0]); vmix.inputs[1].default_value = (0.6, 0.6, 0.6); L(uv.outputs[0], vmix.inputs[2])
    L(vmix.outputs[0], vo.inputs["Vector"])
    cr = N("ShaderNodeMapRange"); cr.inputs["From Min"].default_value = 0.0; cr.inputs["From Max"].default_value = 0.025
    cr.inputs["To Min"].default_value = 0.25; cr.inputs["To Max"].default_value = 1.0
    L(vo.outputs["Distance"], cr.inputs["Value"])
    cm = N("ShaderNodeTexNoise"); cm.inputs["Scale"].default_value = 0.25
    L(uv.outputs[0], cm.inputs["Vector"])
    cmr = N("ShaderNodeMapRange"); cmr.inputs["From Min"].default_value = 0.55; cmr.inputs["From Max"].default_value = 0.6
    L(cm.outputs["Fac"], cmr.inputs["Value"])
    crk = N("ShaderNodeMix"); crk.data_type = "FLOAT"
    L(cmr.outputs["Result"], crk.inputs["Factor"]); crk.inputs["A"].default_value = 1.0
    L(cr.outputs["Result"], crk.inputs["B"])
    col = mul(col, crk.outputs["Result"])
    if moss:      # moss creeping into the joints
        mm2 = N("ShaderNodeMix"); mm2.data_type = "RGBA"
        mk = N("ShaderNodeMath"); mk.operation = "MULTIPLY"
        L(br.outputs["Fac"], mk.inputs[0])
        mn = N("ShaderNodeTexNoise"); mn.inputs["Scale"].default_value = 0.5; L(uv.outputs[0], mn.inputs["Vector"])
        mnr = N("ShaderNodeMapRange"); mnr.inputs["From Min"].default_value = 0.5; mnr.inputs["From Max"].default_value = 0.65
        L(mn.outputs["Fac"], mnr.inputs["Value"]); L(mnr.outputs["Result"], mk.inputs[1])
        L(mk.outputs[0], mm2.inputs["Factor"]); L(col, mm2.inputs["A"]); mm2.inputs["B"].default_value = (*moss, 1)
        col = mm2.outputs["Result"]
    L(col, bsdf.inputs["Base Color"])
    # relief: blocks proud of sunken mortar, pitted faces, cracks cut in
    inv = N("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0; L(br.outputs["Fac"], inv.inputs[1])
    hsum = N("ShaderNodeMath"); hsum.operation = "MULTIPLY_ADD"
    L(pit.outputs["Fac"], hsum.inputs[0]); hsum.inputs[1].default_value = 0.35; L(inv.outputs[0], hsum.inputs[2])
    hcr = N("ShaderNodeMath"); hcr.operation = "MULTIPLY"; L(hsum.outputs[0], hcr.inputs[0]); L(crk.outputs["Result"], hcr.inputs[1])
    bump = N("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.85; bump.inputs["Distance"].default_value = 0.12
    L(hcr.outputs[0], bump.inputs["Height"]); L(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m
SANDSTONE = stone_mat("sandstone", (0.52, 0.38, 0.30), (0.27, 0.19, 0.16), (0.17, 0.13, 0.11), moss=(0.12, 0.22, 0.07))
DARKSTONE = stone_mat("darkstone", (0.30, 0.29, 0.31), (0.13, 0.13, 0.15), (0.09, 0.09, 0.10), moss=(0.08, 0.14, 0.06))
RUBBLE = SANDSTONE
# the places the tower has bled into, one storey each, from the cloud line up
FORESTSTONE = stone_mat("foreststone", (0.30, 0.33, 0.26), (0.15, 0.17, 0.13), (0.07, 0.09, 0.06), moss=(0.10, 0.22, 0.06))
SALTSTONE = stone_mat("saltstone", (0.86, 0.80, 0.74), (0.70, 0.58, 0.56), (0.55, 0.50, 0.47))
CAVESTONE = CAVE_ROCK
SNOWSTONE = stone_mat("snowstone", (0.40, 0.41, 0.46), (0.22, 0.23, 0.27), (0.12, 0.12, 0.14))
RUINSTONE = stone_mat("ruinstone", (0.78, 0.76, 0.72), (0.56, 0.54, 0.51), (0.36, 0.35, 0.33), moss=(0.16, 0.28, 0.10))
NIGREDOSTONE = NIGREDO
BIOMES = ("forest", "salt", "caves", "snow", "ruin", "tower", "nigredo")
BIOME_MAT = (FORESTSTONE, SALTSTONE, CAVESTONE, SNOWSTONE, RUINSTONE, DARKSTONE, NIGREDOSTONE)
SNOWM = mat("snowm", (0.92, 0.94, 1.0), rough=0.6, sss=0.15)
SALTCAP = mat("saltcap", (0.97, 0.96, 0.93), rough=0.5)
WINLIT = mat("winlit", (1.0, 0.8, 0.55), emit=(1.0, 0.62, 0.35), strength=5.0)
MOSS = surf_mat("moss", (0.18, 0.32, 0.08), rough=0.9, var=0.35, scale=2.0)
SLIT = mat("slit", (0.02, 0.015, 0.02), rough=1.0)
GHOST = mat("ghost", (1, 1, 1), emit=(0.95, 0.97, 1.0), strength=4.0)
DEBRIS = mat("debris", (0.07, 0.04, 0.05), rough=0.9)
EMBER_M = mat("ember_m", (1, 0.3, 0.15), emit=(1.0, 0.32, 0.12), strength=7.0)
RIFT_C = mat("rift_c", (0.2, 0.9, 1.0), emit=(0.24, 0.9, 1.0), strength=6.0)
RIFT_W = mat("rift_w", (1, 1, 1), emit=(0.9, 1.0, 1.0), strength=9.0)
RIFT_D = mat("rift_d", (0.05, 0.02, 0.09), emit=(0.10, 0.04, 0.18), strength=1.0)
DOOR = bpy.data.materials["door"]
MARBLE_SHADE = DARKSTONE

ROCKY = {}
def drumring(name, r, h, z, m, off=(0, 0), rot=0.0, tilt=(0, 0), slits=True, moss=True, a0=0.0, a1=TAU, winmat=None, capmat=None, rocky=False):
    g = empty(name, (off[0], off[1], 0), (tilt[0], tilt[1], rot))
    sector(name + "_wall", r * 0.25, r, h, a0, a1, z=z, material=m, parent=g, segs=160)
    sector(name + "_cap", r * 0.25, r * 0.99, 0.25, a0, a1, z=z + h - 0.25, material=m, parent=g, segs=160)
    full = abs(a1 - a0) >= TAU - 1e-6
    # the crown: a course of separate blocks along the edge - uneven, some gone, some slipping off
    span = abs(a1 - a0)
    nb = max(3, int(span * r / 1.9))
    for k in range(nb):
        a = a0 + (a1 - a0) * (k + 0.5) / nb
        if random.random() < 0.13:
            continue
        hb = random.uniform(0.38, 0.62)
        ln = span * r / nb * random.uniform(0.86, 0.97)
        rr = r * 1.015
        rot_ = (random.uniform(-0.04, 0.04), random.uniform(-0.04, 0.04), a + random.uniform(-0.04, 0.04))
        zz = z + h - 0.25 + hb / 2 - 0.12
        if random.random() < 0.07:      # slipping over the edge
            rr += random.uniform(0.3, 0.6); zz -= random.uniform(0.15, 0.4)
            rot_ = (random.uniform(-0.3, 0.3), random.uniform(0.2, 0.6), a)
        obj("crown", box_mesh("crown", 0.9, ln, hb, m), (rr * math.cos(a), rr * math.sin(a), zz), rot_, parent=g)
        if capmat:
            obj("crowncap", box_mesh("crowncap", 1.0, ln * 1.02, 0.16, capmat), (rr * math.cos(a), rr * math.sin(a), zz + hb / 2 + 0.06), rot_, parent=g)
    # blocks fallen out of the wall (dark holes) and blocks pushed out of line
    hole = box_mesh("hole", 0.04, 1.75, 0.72, SLIT)
    for k in range(int(span * r * 0.16)):
        a = random.uniform(min(a0, a1) + 0.05, max(a0, a1) - 0.05)
        zz = z + 0.4 + 0.8 * random.randint(0, max(0, int((h - 1.2) / 0.8)))
        if slits and abs(zz - (z + h * 0.45)) < h * 0.28:
            continue        # never beside the windows, where holes and slits read as letters
        if random.random() < 0.35:
            sx_, sz_ = random.uniform(0.45, 1.0), random.uniform(0.5, 1.0)
            obj("hole", hole, ((r + 0.005) * math.cos(a), (r + 0.005) * math.sin(a), zz - (1 - sz_) * 0.3), (0, 0, a), (1, sx_, sz_), parent=g)
        else:
            obj("loose", box_mesh("loose", 0.5, 1.8, 0.74, m), ((r + random.uniform(0.02, 0.14)) * math.cos(a), (r + random.uniform(0.02, 0.14)) * math.sin(a), zz),
                (random.uniform(-0.05, 0.05), random.uniform(-0.05, 0.05), a + random.uniform(-0.06, 0.06)), parent=g)
    if rocky and "boulder" in ROCKY:
        lo, hi = min(a0, a1), max(a0, a1)
        for k in range(int((hi - lo) * r * 1.3)):
            a = random.uniform(lo + 0.03, hi - 0.03)
            s_ = random.uniform(0.6, 1.7)
            obj("boulder", ROCKY["boulder"], ((r - s_ * 0.12) * math.cos(a), (r - s_ * 0.12) * math.sin(a), z + random.uniform(0.5, h - 0.5)),
                (random.uniform(0, 3), random.uniform(0, 3), random.uniform(0, 3)), (s_, s_ * 0.8, s_ * 0.9), parent=g)
        for k in range(int((hi - lo) * r * 0.25)):
            a = random.uniform(lo + 0.08, hi - 0.08)
            s_ = random.uniform(0.9, 1.8)
            obj("mouth", ROCKY["mouth"], ((r - s_ * 0.15) * math.cos(a), (r - s_ * 0.15) * math.sin(a), z + random.uniform(1.4, h - 1.4)),
                (0, 0, a), (s_ * 0.5, s_, s_ * 1.25), parent=g)
    # rubble fallen on the ledge
    for k in range(int(span * r * 0.35)):
        a = random.uniform(a0, a1)
        s_ = random.uniform(0.15, 0.45)
        obj("rubble", box_mesh("rubble", 1, 1, 0.7, m), ((r * random.uniform(0.86, 0.98)) * math.cos(a), (r * random.uniform(0.86, 0.98)) * math.sin(a), z + h + s_ * 0.3),
            (random.uniform(0, 1), random.uniform(0, 1), random.uniform(0, TAU)), (s_, s_, s_), parent=g)
    if slits:
        sl = box_mesh(name + "_s", 0.3, 0.55, h * 0.4, winmat or SLIT)
        n = int(abs(a1 - a0) * r / 1.6)
        for k in range(n if full else n - 1):
            a = a0 + (a1 - a0) * (k + 0.5) / n
            obj("slit", sl, ((r + 0.02) * math.cos(a), (r + 0.02) * math.sin(a), z + h * 0.45), (0, 0, a), parent=g)
    if moss:   # moss drapes hanging off the lip
        dm = box_mesh(name + "_m", 0.15, 0.22, 1.0, MOSS)
        for k in range(int(abs(a1 - a0) * r / 0.35)):
            a = random.uniform(a0, a1)
            if math.sin(a * 3.0 + r) < -0.2 or random.random() < 0.3:
                continue
            ln_ = random.uniform(0.3, 2.2) * (0.5 + 0.5 * math.sin(a * 7.0))
            obj("drape", dm, ((r * 1.04 + 0.05) * math.cos(a), (r * 1.04 + 0.05) * math.sin(a), z + h - ln_ / 2), (0, 0, a), (1, 1, ln_), parent=g)
    return g

# the ground storey: dark fortress stone, windows, the door
BASE_R, BASE_H = 16.0, 13.0
drumring("base", BASE_R, BASE_H, 0.0, DARKSTONE, moss=False)
tops = {"salt": (0.0, BASE_R, BASE_H, (0, 0))}
# storeys rising, each turned and slid a little against the last - the tower rearranging itself
z = BASE_H
r = 14.0
lay = []
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1)
ROCKY["boulder"] = bpy.context.active_object.data; bpy.data.objects.remove(bpy.context.active_object)
ROCKY["boulder"].materials.append(CAVE_ROCK)
bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=10, radius=1)
ROCKY["mouth"] = bpy.context.active_object.data; bpy.data.objects.remove(bpy.context.active_object)
ROCKY["mouth"].materials.append(SLIT)
# the tower is unfinished: from the middle up each storey lacks a section, more toward the top,
# turned to face the viewer (angles from the front, -90 degrees)
FRONT = -math.pi / 2
GAPS = {0: (1.15, 0.17), 1: (-0.95, 0.19), 2: (0.35, 0.2), 3: (-1.6, 0.2), 4: (1.45, 0.21), 5: (-0.45, 0.22), 6: (0.85, 0.22)}
def gap_arc(i):
    if i not in GAPS:
        return None
    c, frac = GAPS[i]
    span = frac * TAU
    return FRONT + c - span / 2, FRONT + c + span / 2
def in_gap(i, a, pad=0.05):
    g_ = gap_arc(i)
    if not g_:
        return False
    d_ = ((a - (g_[0] + g_[1]) / 2) + math.pi) % TAU - math.pi
    return abs(d_) < (g_[1] - g_[0]) / 2 + pad
STOREY_TILT = []
for i in range(7):
    h = 4.6 * (0.94 ** i)
    off = ((-0.9, 0.0), (0.7, 0.3), (0.0, 0.0), (-0.6, 0.2), (0.9, 0.0), (0.0, 0.0), (0.3, 0.0))[i]
    tilt = (0, math.radians((0, -2.0, 1.5, 0, -2.5, 1.0, 0)[i]))
    g_ = gap_arc(i)
    if g_:
        drumring(f"t{i}", r, h, z, BIOME_MAT[i], off=off, tilt=tilt, moss=BIOMES[i] in ("forest", "ruin"), a0=g_[1], a1=g_[0] + TAU,
                 slits=BIOMES[i] not in ("caves",), winmat=WINLIT if BIOMES[i] == "tower" else None,
                 capmat={"snow": SNOWM, "salt": SALTCAP}.get(BIOMES[i]))
    else:
        drumring(f"t{i}", r, h, z, BIOME_MAT[i], off=off, rot=random.uniform(0, TAU), tilt=tilt, moss=BIOMES[i] in ("forest", "ruin"),
                 capmat={"snow": SNOWM, "salt": SALTCAP}.get(BIOMES[i]))
    lay.append((z, r, h, off))
    STOREY_TILT.append(tilt)
    z += h + (0.6 if i in (2, 4) else 0.0)
    r *= 0.84
top_z = z
# the shrine at the summit and the Stone above it
drumring("shrine", 1.8, 2.4, top_z, SANDSTONE, moss=False, slits=False, a0=FRONT + 0.9, a1=FRONT - 0.9 + TAU)
stone_z = top_z + 5.5
STONE = bpy.data.materials.new("stone_e")
snt, sout = nt_clear(STONE)
lw_ = snt.nodes.new("ShaderNodeLayerWeight"); lw_.inputs["Blend"].default_value = 0.45
mixc = snt.nodes.new("ShaderNodeMix"); mixc.data_type = "RGBA"
mixc.inputs["A"].default_value = (1.0, 0.25, 0.12, 1)
mixc.inputs["B"].default_value = (0.45, 0.0, 0.03, 1)
snt.links.new(lw_.outputs["Facing"], mixc.inputs["Factor"])
em = snt.nodes.new("ShaderNodeEmission"); em.inputs["Strength"].default_value = 4.0
snt.links.new(mixc.outputs["Result"], em.inputs["Color"])
snt.links.new(em.outputs[0], sout.inputs["Surface"])
bm = bmesh.new()
gem = [(0, 0, 1.5), (0.75, 0.1, 0.25), (0.45, 0.62, -0.2), (-0.38, 0.6, 0.1), (-0.78, -0.05, 0.3),
       (-0.4, -0.62, -0.15), (0.42, -0.6, 0.05), (0, 0, -1.1)]
vs = [bm.verts.new(v) for v in gem]
ring = vs[1:7]
for i in range(6):
    bm.faces.new((vs[0], ring[i], ring[(i + 1) % 6]))
    bm.faces.new((vs[7], ring[(i + 1) % 6], ring[i]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("stone"); bm.to_mesh(me); bm.free(); me.materials.append(STONE)
obj("stone", me, (0, 0, stone_z), (0.15, 0.1, 0.4), (1.6, 1.6, 1.6))
bpy.ops.object.light_add(type="POINT", location=(0, -4.0, stone_z))
red = bpy.context.active_object
red.data.energy = 42000
red.data.color = (1.0, 0.12, 0.06)
red.data.shadow_soft_size = 1.5
red.data.volume_factor = 0.12

# the missing sections: most on their way in, lifted on cold light, a ghost outline in each slot
RIDE = mat("ride", (0.3, 0.9, 1.0), emit=(0.24, 0.9, 1.0), strength=6.0)
dust = box_mesh("dust", 1, 1, 1, RIDE)
dash = box_mesh("dash", 1, 1, 1, GHOST)
def ghost_sector(name, r0, h0, z0, a0, a1, off, tilt):
    """The slot's outline, dashed: its top and bottom edges round the face, and its two ends."""
    g = empty(name, (off[0], off[1], 0), (tilt[0], tilt[1], 0))
    rr = r0 * 1.015
    L = (a1 - a0) * rr
    n = max(3, int(L / 0.6))
    for zz in (z0 + 0.05, z0 + h0 - 0.05):
        for q in range(n):
            a = a0 + (a1 - a0) * (q + 0.5) / n
            obj("dash", dash, (rr * math.cos(a), rr * math.sin(a), zz), (0, 0, a + math.pi / 2), (L / n * 0.55, 0.07, 0.07), parent=g)
    m = max(2, int(h0 / 0.6))
    for a in (a0, a1):
        for q in range(m):
            obj("dash", dash, (rr * math.cos(a), rr * math.sin(a), z0 + h0 * (q + 0.5) / m), (0, 0, a), (0.07, 0.07, h0 / m * 0.55), parent=g)
INCOMING = []
for i, (c, frac) in GAPS.items():
    z0, r0, h0, off = lay[i]
    a0, a1 = gap_arc(i)
    n = 2 if i in (1, 3, 5) else 1
    for k in range(n):
        p0 = a0 + (a1 - a0) * k / n + 0.02
        p1 = a0 + (a1 - a0) * (k + 1) / n - 0.02
        ghost_sector(f"slot{i}_{k}", r0, h0, z0, p0, p1, off, STOREY_TILT[i])
        if (i, k) in ((3, 1), (4, 0)):
            continue          # these still wait, only their outline there
        mid = (p0 + p1) / 2
        d = r0 * random.uniform(0.35, 0.55)
        up = random.uniform(0.8, 2.8)
        dx, dy = math.cos(mid) * d, math.sin(mid) * d
        g = drumring(f"in{i}_{k}", r0, h0, z0, BIOME_MAT[i], off=(off[0] + dx, off[1] + dy), slits=BIOMES[i] != "caves",
                     capmat={"snow": SNOWM, "salt": SALTCAP}.get(BIOMES[i]),
                     winmat=WINLIT if BIOMES[i] == "tower" else None,
                     moss=False, a0=p0, a1=p1)
        g.location.z = up
        # a small turn about the piece's own middle reads as tumbling in
        piv = Vector((off[0] + dx + r0 * 0.9 * math.cos(mid), off[1] + dy + r0 * 0.9 * math.sin(mid), z0 + up + h0 / 2))
        INCOMING.append((piv, mid, i, k, g, p0, p1))
        bpy.ops.object.light_add(type="POINT", location=(piv.x, piv.y, piv.z - h0 * 0.7))
        l_ = bpy.context.active_object
        l_.data.energy = 220; l_.data.color = (0.3, 0.85, 1.0); l_.data.volume_factor = 0.0; l_.data.shadow_soft_size = 1.5
        # the dust it leaves along its way in
        for q in range(18):
            t = (q + 1) / 18
            back = Vector((math.cos(mid), math.sin(mid), 0.25)) * (t * (6.0 + r0 * 0.35))
            sz = 0.22 * (1 - t) + 0.04
            pp = piv + back + Vector((random.gauss(0, 0.25), random.gauss(0, 0.25), random.gauss(0, 0.25) - h0 * 0.4))
            obj("dust", dust, tuple(pp), (random.uniform(0, 1), random.uniform(0, 1), random.uniform(0, 1)), (sz, sz, sz))
def jag_mesh(name, m, seed_):
    """A broken rock: an icosahedron knocked about, flat-shaded so its facets read sharp."""
    rnd = random.Random(seed_)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
    for v in bm.verts:
        v.co *= rnd.uniform(0.6, 1.25)
        v.co.z *= rnd.uniform(0.7, 1.1)
    me_ = bpy.data.meshes.new(name); bm.to_mesh(me_); bm.free()
    for p_ in me_.polygons: p_.use_smooth = False
    me_.materials.append(m)
    return me_
CAVE_DARK = stone_mat("cave_dark", (0.16, 0.14, 0.13), (0.08, 0.07, 0.07), (0.04, 0.04, 0.04))
JAGS = [jag_mesh(f"jag{q}", CAVE_ROCK, 300 + q) for q in range(6)]
JAGS_D = [jag_mesh(f"jagd{q}", CAVE_DARK, 400 + q) for q in range(4)]
def cave_mouth(g, wall, r0, z0, am, w=2.4, hgt=3.1, depth=3.4, end_face=None):
    """An arched opening cut back into a wall: the arch, jagged teeth round its rim, broken rock on its
    floor and stepping back into the dark, stalactites from its roof, a faint cold light at the back."""
    ca, sa = math.cos(am), math.sin(am)
    if end_face is None:      # on the curved outer wall, facing out
        out_ = Vector((ca, sa, 0)); side = Vector((-sa, ca, 0)); base = out_ * r0
    else:                     # on the cut end of a section, at this radius, facing back along the arc
        base = Vector((ca, sa, 0)) * end_face
        out_ = Vector((sa, -ca, 0)); side = Vector((ca, sa, 0))
    def P(u, v, d):           # u across the mouth, v up from its sill, d into the wall
        return base - out_ * d + side * u + Vector((0, 0, z0 + 0.35 + v))
    prof = [(-w / 2, 0.0), (w / 2, 0.0)]
    for q in range(1, 12):
        t = q / 12 * math.pi
        prof.insert(-1, (0, 0))
    prof = [(-w / 2, 0.0)] + [(-w / 2, hgt - w / 2)] + [(-(w / 2) * math.cos(q / 12 * math.pi), hgt - w / 2 + (w / 2) * math.sin(q / 12 * math.pi)) for q in range(1, 12)] + [(w / 2, hgt - w / 2), (w / 2, 0.0)]
    rj = random.Random(77)
    prof = [(u + rj.uniform(-0.12, 0.12), v + rj.uniform(-0.1, 0.1)) for (u, v) in prof]
    bm = bmesh.new()
    front = [bm.verts.new(P(u, v, -1.0)) for (u, v) in prof]
    back = [bm.verts.new(P(u * 0.7, v * 0.8, depth)) for (u, v) in prof]
    bm.faces.new(front[::-1]); bm.faces.new(back)
    n_ = len(prof)
    for q in range(n_):
        bm.faces.new((front[q], front[(q + 1) % n_], back[(q + 1) % n_], back[q]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me_ = bpy.data.meshes.new("cutter"); bm.to_mesh(me_); bm.free(); me_.materials.append(CAVE_DARK)
    cut = obj("cave_cutter", me_, parent=g)
    cut.hide_render = True; cut.display_type = "WIRE"
    md = wall.modifiers.new("cave", "BOOLEAN")
    md.operation = "DIFFERENCE"; md.object = cut; md.solver = "EXACT"
    try: md.material_mode = "TRANSFER"
    except Exception: pass
    # clear the wall dressing that would sit across the mouth
    for ob in list(g.children):
        if ob.name.split(".")[0] in ("slit", "hole", "loose", "drape") and ob.location.xy.length > r0 * 0.8:
            d_ = ((math.atan2(ob.location.y, ob.location.x) - am) + math.pi) % TAU - math.pi
            if abs(d_) < (w / 2 + 0.6) / r0:
                bpy.data.objects.remove(ob)
    # jagged teeth round the rim
    for q in range(1, len(prof) - 1):
        u, v = prof[q]
        if rj.random() < 0.35:
            continue
        s_ = rj.uniform(0.18, 0.42)
        obj("tooth", rj.choice(JAGS), tuple(P(u * 0.96, v * 0.97, rj.uniform(0.05, 0.4))),
            (rj.uniform(0, 3), rj.uniform(0, 3), rj.uniform(0, 3)), (s_, s_ * 0.8, s_ * 1.2), parent=g)
    # broken rock on the sill and stepping back into the dark, smaller and darker as it goes
    for q in range(14):
        d = rj.uniform(0.2, depth - 0.3)
        t = d / depth
        s_ = rj.uniform(0.28, 0.7) * (1 - 0.45 * t)
        u = rj.uniform(-w * 0.42, w * 0.42) * (1 - 0.3 * t)
        obj("caverock", rj.choice(JAGS if t < 0.45 else JAGS_D), tuple(P(u, s_ * 0.45, d)),
            (rj.uniform(0, 3), rj.uniform(0, 3), rj.uniform(0, 3)), (s_, s_ * 0.9, s_ * 0.8), parent=g)
    for q in range(5):    # teeth along the walls of the passage
        d = rj.uniform(0.6, depth - 0.6); sd = rj.choice((-1, 1))
        s_ = rj.uniform(0.25, 0.45)
        obj("cavewall", rj.choice(JAGS_D), tuple(P(sd * w * 0.38 * (1 - 0.3 * d / depth), rj.uniform(0.6, hgt * 0.6), d)),
            (rj.uniform(0, 3), rj.uniform(0, 3), rj.uniform(0, 3)), (s_ * 0.6, s_, s_ * 1.3), parent=g)
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=5, radius1=1, radius2=0.02, depth=1)
    for v_ in bm.verts: v_.co.z -= 0.5
    sm = bpy.data.meshes.new("cstal"); bm.to_mesh(sm); bm.free(); sm.materials.append(CAVE_ROCK)
    for q in range(7):    # stalactites from the roof
        d = rj.uniform(0.3, depth - 0.8); u = rj.uniform(-w * 0.3, w * 0.3)
        roof = hgt - w / 2 + math.sqrt(max(0.0, (w / 2) ** 2 - u * u)) * 0.85
        obj("cstal", sm, tuple(P(u, roof * (1 - 0.15 * d / depth), d)), scale=(0.1, 0.1, rj.uniform(0.35, 0.9)), parent=g)
    bpy.ops.object.light_add(type="POINT", location=(0, 0, 0))
    gl = bpy.context.active_object
    gl.parent = g; gl.location = P(0, hgt * 0.4, depth - 0.25)
    gl.data.energy = 320; gl.data.color = (0.45, 0.65, 1.0); gl.data.volume_factor = 0.0; gl.data.shadow_soft_size = 0.4
for (pv, md_, ii, kk, gg, a0_, a1_) in INCOMING:
    if (ii, kk) == (0, 0):
        z0, r0, h0, off = lay[0]
        wall = [c for c in gg.children if c.name.startswith(f"in{ii}_{kk}_wall")][0]
        cave_mouth(gg, wall, r0, z0, a0_, w=3.0, hgt=3.6, depth=4.6, end_face=r0 * 0.7)

# single blocks flying in to the shrine, each with its slot
for k in range(8):
    a = FRONT + random.uniform(-1.5, 1.5)
    li = k % 7
    z0_, r0_, h0_, off_ = lay[li]
    nx_ = lay[li + 1][1] if li + 1 < len(lay) else 2.0
    rr_ = (nx_ + r0_) / 2
    slot = Vector((off_[0] + rr_ * math.cos(a), off_[1] + rr_ * math.sin(a), z0_ + h0_ + 0.4))
    gb = obj("gslot", box_mesh("gslot", 1.1, 0.7, 0.7, GHOST), tuple(slot), (0, 0, a + math.pi / 2))
    gb.modifiers.new("wf", "WIREFRAME").thickness = 0.05
    out = Vector((math.cos(a), math.sin(a), 0.5)) * random.uniform(3.0, 6.5)
    pp = slot + out
    obj("blk_in", box_mesh("blk_in", 1.1, 0.7, 0.7, SANDSTONE), tuple(pp), (random.uniform(-0.4, 0.4), random.uniform(-0.4, 0.4), a + math.pi / 2 + random.uniform(-0.5, 0.5)))
    for q in range(10):
        t = (q + 1) / 10
        sz = 0.14 * (1 - t) + 0.03
        obj("dust", dust, tuple(pp + out.normalized() * t * 5 + Vector((random.gauss(0, 0.15), random.gauss(0, 0.15), -0.3))), scale=(sz, sz, sz))

# blocks still to be laid: ghost outlines, white
for (zz_i, a, ln_) in ((6, -1.75, 3.2), (4, -1.3, 2.2), (2, -1.9, 2.0)):
    z0, r0, h0, off = lay[zz_i] if zz_i < len(lay) else lay[-1]
    gb = obj("ghost", box_mesh("ghostb", ln_, 1.0, 0.9, GHOST), (off[0] + (r0 + 0.6) * math.cos(a), off[1] + (r0 + 0.6) * math.sin(a), z0 + h0 * 0.5), (0, 0, a + math.pi / 2))
    wf = gb.modifiers.new("wf", "WIREFRAME"); wf.thickness = 0.07
gt = obj("ghost_top", box_mesh("ghostt", 4.2, 1.0, 0.8, GHOST), (0, -2.6, top_z + 3.4))
gt.modifiers.new("wf", "WIREFRAME").thickness = 0.07

# loose storeys floating either side
for k, (a0, span, rr, zz, px, py, tilt) in enumerate((
        (math.radians(150), math.radians(60), 9.0, lay[2][0] + 1.0, -9.0, 4.0, 8),
        (math.radians(-20), math.radians(40), 7.0, lay[4][0] + 3.0, 8.5, 2.0, -10))):
    drumring(f"frag{k}", rr, 3.0, zz, SANDSTONE, off=(px, py), tilt=(math.radians(tilt * 0.5), math.radians(tilt)), a0=a0, a1=a0 + span)

# the sigil door
# --- the sigil door, large, in the Salt storey's face, at the head of a causeway across the lake -------
def img_mat(name, col_path, emi_path, strength):
    m = bpy.data.materials.new(name)
    nodes_on(m)
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = 0.65
    tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = bpy.data.images.load(col_path)
    te = nt.nodes.new("ShaderNodeTexImage"); te.image = bpy.data.images.load(emi_path)
    nt.links.new(tc.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(te.outputs["Color"], b.inputs["Emission Color"])
    b.inputs["Emission Strength"].default_value = strength
    return m
SLATE = mat("slate", (0.17, 0.18, 0.21), rough=0.7)
LINTEL = mat("lintel", (0.29, 0.30, 0.34), rough=0.6)
EMBER = mat("ember", (1, 0.3, 0.2), emit=(1.0, 0.29, 0.18), strength=6.0)
CAM_WIDE = (0.0, -82.0, 3.0)
door_a = math.atan2(CAM_WIDE[1], CAM_WIDE[0])
dg = empty("door_g", (0, 0, 0), (0, 0, door_a + math.pi / 2))
zs, rs, _, _ = tops["salt"]
R = rs
dh, dw = 7.5, 3.75
gap = dw * 0.16
lw = (dw - gap) / 2
fr = 0.45
dz = zs + 0.25
fy = -R - 3.0
def P(ob):
    ob.parent = dg
    return ob
for side in (-1, 1):
    P(obj("jamb", box_mesh("jamb", fr, 3.8, dh + fr, SLATE), (side * (dw + fr) / 2, fy + 1.8, dz + (dh + fr) / 2)))
    P(obj("pilaster", box_mesh("pilaster", 0.9, 4.0, dh + 1.2, DARKSTONE), (side * (dw / 2 + fr + 0.6), fy + 1.9, dz + (dh + 1.2) / 2)))
P(obj("head", box_mesh("head", dw + 2 * fr, 3.8, fr, SLATE), (0, fy + 1.8, dz + dh + fr / 2)))
P(obj("lintel", box_mesh("lintel", dw + 4.2, 4.3, 0.8, LINTEL), (0, fy + 1.6, dz + dh + 1.6)))
P(obj("lintel_red", box_mesh("lintel_red", dw + 4.2, 0.04, 0.1, EMBER), (0, fy - 0.57, dz + dh + 1.35)))
bpy.ops.mesh.primitive_cone_add(vertices=3, radius1=(dw + 4.6) / 2 * 1.155, depth=2.9, location=(0, 0, 0))
ped = bpy.context.active_object
ped.data.materials.append(DARKSTONE)
ped.rotation_euler = (math.pi / 2, math.pi / 2, 0)
ped.scale = (0.42, 1, 1)
ped.location = (0, fy + 0.9, dz + dh + 2.6)
P(ped)
P(obj("opening", box_mesh("opening", dw, 0.05, dh, DOOR), (0, fy + 2.7, dz + dh / 2)))
DOOR.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 30.0
here = OUT.rstrip("/") + "/"
for side in (-1, 1):
    tag = "L" if side < 0 else "R"
    m = img_mat("leaf" + tag, here + f"door_col_lit_{tag}.png", here + f"door_emi_lit_{tag}.png", 7.0)
    hinge = P(empty("hinge" + tag, (side * dw / 2, fy - 0.02, dz)))
    hinge.rotation_euler.z = side * math.radians(-36)
    LT = 0.6      # a leaf's thickness: a slab of stone, not a sheet
    obj("leaf" + tag, box_mesh("leafbox" + tag, lw, LT, dh, SLATE), (-side * lw / 2, 0.02 + LT / 2, dh / 2), parent=hinge)
    # a raised border round the face and rails between the four marks
    bw, bd = 0.16, 0.12
    for (sx_, sz_, x_, z_) in ((lw, bw, -side * lw / 2, bw / 2), (lw, bw, -side * lw / 2, dh - bw / 2),
                               (bw, dh, -side * (bw / 2), dh / 2), (bw, dh, -side * (lw - bw / 2), dh / 2)):
        obj("rail", box_mesh("rail", sx_, bd, sz_, LINTEL), (x_, 0.02 - bd / 2, z_), parent=hinge)
    for q in (1, 2, 3):
        obj("rail", box_mesh("rail", lw, bd * 0.7, bw * 0.6, LINTEL), (-side * lw / 2, 0.02 - bd * 0.35, dh * q / 4), parent=hinge)
    # the inner edge catching the white light
    EDGE = bpy.data.materials.get("edge_lit") or mat("edge_lit", (0.8, 0.84, 0.95), emit=(0.75, 0.8, 0.95), strength=1.2)
    obj("edge", box_mesh("edge", 0.05, LT * 0.96, dh * 0.99, EDGE), (-side * (lw + 0.02), 0.02 + LT / 2, dh / 2), parent=hinge)
    # iron studs down the hinge edge
    for q in range(6):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=0.09, location=(0, 0, 0))
        st = bpy.context.active_object; st.data.materials.append(LINTEL)
        st.parent = hinge; st.location = (-side * 0.3, -0.12, dh * (q + 0.5) / 6)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(-side * lw / 2, 0.015, dh / 2), rotation=(math.radians(90), 0, 0))
    face = bpy.context.active_object
    face.scale = (lw, dh, 1)
    face.location.y = 0.0
    face.data.materials.append(m)
    face.parent = hinge
bpy.ops.object.light_add(type="AREA", location=(0, fy - 1.0, dz + dh * 0.9), rotation=(math.radians(-120), 0, 0))
spill = P(bpy.context.active_object)
spill.data.energy = 2500
spill.data.size = dw
spill.data.color = (1.0, 0.97, 0.92)
# the white light inside, so the leaves' inner edges and the jambs catch it
bpy.ops.object.light_add(type="POINT", location=(0, fy + 2.2, dz + dh * 0.55))
inner = P(bpy.context.active_object)
inner.data.energy = 1500; inner.data.color = (1.0, 0.98, 0.94); inner.data.shadow_soft_size = 0.8
inner.data.volume_factor = 0.0
# steps and a causeway out over the drowned terrace to the lip
for k in range(4):
    P(obj("step", box_mesh(f"step{k}", dw + 5 - k * 0.8, 0.9, 0.25, MARBLE_SHADE), (0, fy - 0.5 - (3 - k) * 0.9, dz - 0.125 - (3 - k) * 0.12 + 0.0)))
# rifts torn about the summit: jagged seams, cyan rim, white edge, the dark beyond
def rift(cx, cz, ln, ang, wd, depth=6.0):
    ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    n = 26
    bend = random.uniform(-1, 1) * ln * 0.08
    axis = []
    for k in range(n + 1):
        t = k / n - 0.5
        off_ = bend * math.sin(math.pi * (t + 0.5)) + random.uniform(-1, 1) * ln * 0.012
        axis.append((cx + ca * t * ln - sa * off_, cz + sa * t * ln + ca * off_))
    for scale, jit, m, dy in ((1.8, 0.35, RIFT_C, 0.0), (1.0, 0.45, RIFT_W, -0.05), (0.7, 0.5, RIFT_D, -0.1)):
        L, R_ = [], []
        for k, (ax, az) in enumerate(axis):
            t = k / n
            hw = wd * scale * math.sin(math.pi * t) ** 1.3 * random.uniform(1 - jit, 1 + jit)
            L.append((ax - sa * hw, az + ca * hw)); R_.append((ax + sa * hw, az - ca * hw))
        pts = L + R_[::-1]
        bm = bmesh.new()
        vv = [bm.verts.new((x_, -depth + dy, z_)) for x_, z_ in pts]
        bm.faces.new(vv)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        me = bpy.data.meshes.new("rift"); bm.to_mesh(me); bm.free(); me.materials.append(m)
        link(bpy.data.objects.new("rift", me))
    bpy.ops.object.light_add(type="POINT", location=(cx, -depth - 3, cz))
    l_ = bpy.context.active_object
    l_.data.energy = 6000; l_.data.color = (0.3, 0.85, 1.0); l_.data.volume_factor = 0.0
    RIFTS.append((cx, -depth, cz))
    RIFT_AXES.append((cx, -depth, cz, ln, ang, wd))
RIFTS = []
RIFT_AXES = []
rift(-17, stone_z - 2, 16, -28, 0.8, depth=10)
rift(18, stone_z - 4, 18, 26, 0.9, depth=8)
rift(21, lay[2][0] + 2, 9, -72, 0.45, depth=6)

# debris lifting off the top, red-edged, and embers rising
for k in range(40):
    a = random.uniform(0, TAU); d = random.uniform(3, 22)
    s = random.uniform(0.3, 1.0)
    p_ = (d * math.cos(a) * 1.3, d * math.sin(a) * 0.5, top_z - 4 + random.uniform(-4, 16))
    obj("deb", box_mesh("deb", 1, 1, 0.7, DEBRIS), p_, (random.uniform(0, 1), random.uniform(0, 1), random.uniform(0, TAU)), (s, s, s))
    obj("debr", box_mesh("debr", 1.02, 1.02, 0.12, EMBER_M), (p_[0], p_[1], p_[2] + s * 0.32), (0, 0, 0), (s, s, s))
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1)
emb = bpy.context.active_object.data; bpy.data.objects.remove(bpy.context.active_object); emb.materials.append(EMBER_M)
# rift particles: shards of the cold light, rising off the Stone, and hanging about the rifts
RP_V = mat("rp_v", (0.5, 0.3, 1.0), emit=(0.48, 0.22, 1.0), strength=5.0)
def shard(name, m):
    bm = bmesh.new()
    pts = [(0, 0, 1.0), (0.32, 0.05, -0.35), (-0.28, 0.1, -0.45), (0.02, -0.3, -0.2)]
    v = [bm.verts.new(p_) for p_ in pts]
    for f in ((0, 1, 2), (0, 2, 3), (0, 3, 1), (1, 3, 2)):
        bm.faces.new([v[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me_ = bpy.data.meshes.new(name); bm.to_mesh(me_); bm.free(); me_.materials.append(m)
    return me_
SHARDS = (shard("rs_c", RIFT_C), shard("rs_w", RIFT_W), shard("rs_v", RP_V))
def pick():
    q = random.random()
    return SHARDS[0] if q < 0.55 else (SHARDS[1] if q < 0.8 else SHARDS[2])
# off the Stone: a column that fans out as it climbs
for k in range(170):
    t = random.random() ** 0.85
    zz = stone_z + 1.2 + t * 30
    spread = 0.5 + t * 9
    s = (0.42 - 0.28 * t) * random.uniform(0.6, 1.3)
    obj("rp", pick(), (random.gauss(0, spread * 0.55), random.gauss(0, spread * 0.3) - 1.0, zz),
        (random.uniform(-0.5, 0.5), random.uniform(-0.5, 0.5), random.uniform(0, TAU)), (s, s, s * random.uniform(1.2, 2.2)))
# about each rift: along its seam, drifting off it, thickest at the middle of the tear
for (cx, cy, cz, ln, ang, wd) in RIFT_AXES:
    ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    for k in range(int(ln * 6)):
        t = random.uniform(-0.5, 0.5)
        if random.random() > math.cos(t * math.pi) ** 0.6:
            continue
        drift = abs(random.gauss(0, wd * 3.5)) * random.choice((-1, 1))
        x_ = cx + ca * t * ln - sa * drift
        z_ = cz + sa * t * ln + ca * drift + random.uniform(0, 1.5)
        s = random.uniform(0.12, 0.38) * (1 - min(1, abs(drift) / (wd * 9)) * 0.6)
        obj("rp", pick(), (x_, cy - random.uniform(0.2, 1.5), z_),
            (random.uniform(-0.6, 0.6), random.uniform(-0.6, 0.6), random.uniform(0, TAU)), (s, s, s * random.uniform(1.2, 2.0)))

# --- foliage: ivy on the walls, bushes and small trees on the ledges, long vines -------------------
from mathutils import noise as mnoise
LEAF_N = surf_mat("leaf_n", (0.10, 0.22, 0.08), rough=0.85, var=0.4, scale=1.5)
IVY_N = surf_mat("ivy_n", (0.08, 0.18, 0.06), rough=0.9, var=0.45, scale=3.0)
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1)
leafb = bpy.context.active_object.data; bpy.data.objects.remove(bpy.context.active_object)
leafb.materials.append(LEAF_N)
for p_ in leafb.polygons: p_.use_smooth = True
ivyb = leafb.copy(); ivyb.materials[0] = IVY_N
trunk_n = cyl_mesh("trunk_n", 0.12, 1.6, BARK, 6)
vine = box_mesh("vine", 0.06, 0.06, 1.0, IVY_N)
def bush(x, y, zz, s):
    for k in range(random.randint(3, 6)):
        obj("bush", leafb, (x + random.gauss(0, 0.4 * s), y + random.gauss(0, 0.4 * s), zz + random.uniform(0.1, 0.6) * s),
            scale=(s * random.uniform(0.4, 0.7),) * 2 + (s * random.uniform(0.3, 0.5),))
def small_tree(x, y, zz, s):
    obj("trunk", trunk_n, (x, y, zz), scale=(s, s, s))
    for k in range(4):
        obj("crown", leafb, (x + random.gauss(0, 0.35 * s), y + random.gauss(0, 0.35 * s), zz + (1.5 + random.uniform(0, 0.8)) * s),
            scale=(s * random.uniform(0.5, 0.8),) * 2 + (s * random.uniform(0.45, 0.7),))
def ledge(i, r_in, r_out, th, m, dz=0.0):
    z0, r0, h0, off = lay[i]
    g_ = gap_arc(i)
    a0_, a1_ = (g_[1], g_[0] + TAU) if g_ else (0.0, TAU)
    g = empty(f"ledge{i}", (off[0], off[1], 0), (STOREY_TILT[i][0], STOREY_TILT[i][1], 0))
    return sector(f"ledge{i}", r_in, r_out, th, a0_, a1_, z=z0 + h0 + dz, material=m, parent=g, segs=160)
def ivy_and_vines(i, ivy_n, vine_n, seed):
    z0, r0, h0, off = lay[i]
    for k in range(ivy_n):
        a = random.uniform(0, TAU); zz = random.uniform(0.3, h0 - 0.3)
        if in_gap(i, a) or mnoise.noise(Vector((math.cos(a) * 2 + seed, math.sin(a) * 2, zz * 0.35))) < 0.12:
            continue
        s_ = random.uniform(0.18, 0.4)
        obj("ivy", ivyb, (off[0] + (r0 + 0.05) * math.cos(a), off[1] + (r0 + 0.05) * math.sin(a), z0 + zz), (0, 0, a), (s_ * 0.5, s_, s_))
    for k in range(vine_n):
        a = random.uniform(0, TAU)
        if in_gap(i, a):
            continue
        ln_ = random.uniform(1.5, h0 * 1.6)
        obj("vine", vine, (off[0] + (r0 * 1.05) * math.cos(a), off[1] + (r0 * 1.05) * math.sin(a), z0 + h0 - ln_ / 2), (0, random.uniform(-0.05, 0.05), a), (1, 1, ln_))
        for q in range(int(ln_ / 0.5)):
            if random.random() < 0.6:
                obj("vleaf", ivyb, (off[0] + (r0 * 1.06) * math.cos(a) + random.gauss(0, 0.08), off[1] + (r0 * 1.06) * math.sin(a), z0 + h0 - q * 0.5),
                    (0, 0, a), (0.07, 0.16, 0.13))
def on_ledge(i, n, fn, pad=0.15):
    z0, r0, h0, off = lay[i]
    nxt = lay[i + 1][1] if i + 1 < len(lay) else 1.5
    for k in range(n):
        a = random.uniform(0, TAU); rr = random.uniform(max(nxt + 0.4, r0 * 0.78), r0 * 0.95)
        if in_gap(i, a, pad):
            continue
        fn(off[0] + rr * math.cos(a), off[1] + rr * math.sin(a), z0 + h0, a)
hexm = cyl_mesh("hexm", 0.5, 1.0, SALTX, 6)
bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=1, radius2=0, depth=1)
for v in bm.verts: v.co.z += 0.5
pine_n = bpy.data.meshes.new("pine_n"); bm.to_mesh(pine_n); bm.free(); pine_n.materials.append(PINE)
bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=7, radius1=1, radius2=0.04, depth=1)
for v in bm.verts: v.co.z += 0.5
crag_n = bpy.data.meshes.new("crag_n"); bm.to_mesh(crag_n); bm.free(); crag_n.materials.append(SNOW_ROCK)
bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=1, radius2=0.02, depth=1)
for v in bm.verts: v.co.z -= 0.5
stal = bpy.data.meshes.new("stal"); bm.to_mesh(stal); bm.free(); stal.materials.append(CAVE_ROCK)
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1)
boulder = bpy.context.active_object.data; bpy.data.objects.remove(bpy.context.active_object); boulder.materials.append(CAVE_ROCK)
bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=10, radius=1)
mouth = bpy.context.active_object.data; bpy.data.objects.remove(bpy.context.active_object); mouth.materials.append(SLIT)
bm = bmesh.new()
for f_ in ((0, 1, 2), (0, 2, 3), (0, 3, 4), (0, 4, 1), (5, 2, 1), (5, 3, 2), (5, 4, 3), (5, 1, 4)):
    pass
pts = [(0, 0, 1), (0.3, 0, 0), (0, 0.3, 0), (-0.3, 0, 0), (0, -0.3, 0), (0, 0, -0.3)]
vv = [bm.verts.new(p_) for p_ in pts]
for f_ in ((0, 1, 2), (0, 2, 3), (0, 3, 4), (0, 4, 1), (5, 2, 1), (5, 3, 2), (5, 4, 3), (5, 1, 4)):
    bm.faces.new([vv[q] for q in f_])
xtal = bpy.data.meshes.new("xtal_n"); bm.to_mesh(xtal); bm.free(); xtal.materials.append(CRYSTAL)
REED = mat("reed", (0.16, 0.26, 0.08), rough=0.8)
ICE = mat("ice", (0.8, 0.9, 1.0), rough=0.15, emit=(0.5, 0.65, 0.9), strength=0.25)
CINDER = mat("cinder", (0.2, 0.02, 0.02), emit=(0.8, 0.08, 0.03), strength=2.0)
for i, (z0, r0, h0, off) in enumerate(lay):
    nxt = lay[i + 1][1] if i + 1 < len(lay) else 1.5
    b = BIOMES[i]
    seed = random.uniform(0, 50)
    if b == "forest":       # the Drowned Forest: a lake held in by the crown, trees, reeds, ivy
        ledge(i, nxt * 0.98, r0 * 0.985, 0.1, WATER, 0.05)
        ivy_and_vines(i, int(r0 * 34), int(r0 * 2.6), seed)
        on_ledge(i, int(r0 * 1.6), lambda x, y, zz, a: (small_tree if random.random() < 0.5 else bush)(x, y, zz, random.uniform(0.7, 1.3)))
        def reeds(x, y, zz, a):
            for q in range(random.randint(4, 8)):
                hh = random.uniform(0.6, 1.4)
                obj("reed", box_mesh("reed", 0.04, 0.04, hh, REED), (x + random.gauss(0, 0.3), y + random.gauss(0, 0.3), zz + hh / 2),
                    (random.uniform(-0.2, 0.2), random.uniform(-0.2, 0.2), 0))
        on_ledge(i, int(r0 * 1.2), reeds)
    elif b == "salt":       # the Salt Flats: a white crust, crystals
        ledge(i, nxt * 0.98, r0 * 0.985, 0.08, SALTX, 0.0)
        def crystals(x, y, zz, a):
            for q in range(random.randint(3, 7)):
                s_ = random.uniform(0.25, 0.7)
                obj("saltx", hexm, (x + random.gauss(0, 0.5), y + random.gauss(0, 0.5), zz),
                    (random.uniform(-0.4, 0.4), random.uniform(-0.4, 0.4), 0), (s_, s_, s_ * random.uniform(1.2, 3.0)))
        on_ledge(i, int(r0 * 1.4), crystals)
    elif b == "caves":      # the Caves: mouths in the rock, boulders bulging, stalactites under the ledge
        for k in range(16):
            a = random.uniform(0, TAU)
            if in_gap(i, a, 0.2):
                continue
            s_ = random.uniform(1.0, 2.0)
            obj("mouth", mouth, (off[0] + (r0 - s_ * 0.2) * math.cos(a), off[1] + (r0 - s_ * 0.2) * math.sin(a), z0 + random.uniform(1.2, h0 - 1.2)),
                (0, 0, a), (s_ * 0.45, s_, s_ * 1.25))
        for k in range(int(r0 * 4)):
            a = random.uniform(0, TAU)
            if in_gap(i, a):
                continue
            s_ = random.uniform(0.7, 1.9)
            obj("boulder", boulder, (off[0] + (r0 - s_ * 0.1) * math.cos(a), off[1] + (r0 - s_ * 0.1) * math.sin(a), z0 + random.uniform(0.4, h0 - 0.4)),
                (random.uniform(0, 3), random.uniform(0, 3), random.uniform(0, 3)), (s_, s_ * 0.8, s_ * 0.9))
        for k in range(int(r0 * 5)):
            a = random.uniform(0, TAU)
            if in_gap(i, a):
                continue
            ln_ = random.uniform(0.8, 2.6)
            obj("stal", stal, (off[0] + (r0 * 1.03) * math.cos(a), off[1] + (r0 * 1.03) * math.sin(a), z0 + h0 - 0.3), scale=(0.12, 0.12, ln_))
    elif b == "snow":       # the Snowy Peaks: snow on the ledge and crown, pines, crags
        ledge(i, nxt * 0.98, r0 * 0.985, 0.16, SNOWM, 0.0)
        def pine(x, y, zz, a):
            s_ = random.uniform(0.5, 0.9)
            for q in range(3):
                obj("pine", pine_n, (x, y, zz + q * 1.0 * s_), scale=(1.1 * s_ * (1 - q * 0.25),) * 2 + (1.7 * s_,))
        on_ledge(i, int(r0 * 1.8), pine)
        def crag(x, y, zz, a):
            s_ = random.uniform(0.8, 1.6)
            obj("crag", crag_n, (x, y, zz - 0.2), (random.uniform(-0.15, 0.15), random.uniform(-0.15, 0.15), random.uniform(0, TAU)), (s_, s_ * 0.8, s_ * 2.2))
        on_ledge(i, int(r0 * 0.6), crag)
        ice_m = bpy.data.meshes.new("icicle"); bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=5, radius1=1, radius2=0.02, depth=1)
        for v in bm.verts: v.co.z -= 0.5
        bm.to_mesh(ice_m); bm.free(); ice_m.materials.append(ICE)
        for k in range(int(r0 * 7)):
            a = random.uniform(0, TAU)
            if in_gap(i, a):
                continue
            obj("icicle", ice_m, (off[0] + (r0 * 1.03) * math.cos(a), off[1] + (r0 * 1.03) * math.sin(a), z0 + h0 - 0.3), scale=(0.08, 0.08, random.uniform(0.4, 1.4)))
    elif b == "ruin":       # the Sky Ruin: a pale colonnade round the ledge, some columns broken, ivy
        g = empty(f"ruin_g{i}", (off[0], off[1], 0), (STOREY_TILT[i][0], STOREY_TILT[i][1], 0))
        g_ = gap_arc(i)
        colonnade(f"ruin{i}", r0 * 0.9, z0 + h0, 2.6, g_[1] + 0.05, g_[0] + TAU - 0.05, g, 0.16)
        for ob in list(g.children):
            if ob.name.startswith(f"ruin{i}_c") and random.random() < 0.3:
                ob.scale.z = random.uniform(0.25, 0.7)
        ivy_and_vines(i, int(r0 * 18), int(r0 * 1.6), seed)
    elif b == "nigredo":    # the Nigredo: red crystals, shards of the Stone, grown out of the black stone, and cinders
        for k in range(40):
            a = random.uniform(0, TAU)
            if in_gap(i, a):
                continue
            top_ = random.random() < 0.5
            rr = random.uniform(0.5, r0 - 0.4) if top_ else r0 - 0.05
            zz = z0 + h0 if top_ else z0 + random.uniform(0.4, h0 - 0.4)
            s_ = random.uniform(0.5, 1.3)
            tl = random.uniform(-0.4, 0.4) if top_ else math.pi / 2 - random.uniform(0.2, 0.6)
            obj("xtal", xtal, (off[0] + rr * math.cos(a), off[1] + rr * math.sin(a), zz), (0, tl, a), (s_, s_, s_ * random.uniform(1.5, 2.4)))
        for k in range(70):
            s_ = random.uniform(0.05, 0.14)
            obj("cinder", box_mesh("cinder", 1, 1, 0.3, CINDER), (random.gauss(0, r0 * 1.2), random.gauss(0, r0 * 0.7), z0 + random.uniform(0, h0 + 8)),
                (random.uniform(0, 3), random.uniform(0, 3), random.uniform(0, 3)), (s_, s_, s_))

# --- water: falls from several storeys' lips, down past the cloud line --------------------------
FALLS_N = mat("falls_n", (0.75, 0.85, 1.0), rough=0.3, emit=(0.55, 0.7, 0.95), strength=0.45)
_f = FALLS_N.node_tree
_fg = _f.nodes.new("ShaderNodeTexCoord"); _fs = _f.nodes.new("ShaderNodeSeparateXYZ")
_f.links.new(_fg.outputs["Generated"], _fs.inputs[0])
_fr = _f.nodes.new("ShaderNodeValToRGB")
_fr.color_ramp.elements[0].color = (0.12, 0.22, 0.45, 1); _fr.color_ramp.elements[1].color = (0.92, 0.96, 1.0, 1)
_fr.color_ramp.elements[0].position = 0.15
_f.links.new(_fs.outputs["Z"], _fr.inputs["Fac"]); _f.links.new(_fr.outputs["Color"], _f.nodes["Principled BSDF"].inputs["Base Color"])
_f.links.new(_fr.outputs["Color"], _f.nodes["Principled BSDF"].inputs["Emission Color"])
LIPS = []
door_face = math.atan2(CAM_WIDE[1], CAM_WIDE[0])
# every wall a fall runs down: the storeys from its source to the bottom, the ground storey, then off
# the landing's edge and down past the clouds
def walls_below(si):
    out = [(lay[j][0], lay[j][0] + lay[j][2], lay[j][1], lay[j][3], j) for j in range(si, -1, -1)]
    out.append((0.0, BASE_H, BASE_R, (0, 0), None))
    out.append((-75.0, -0.6, BASE_R + 5.0, (0, 0), None))
    return out
for fi, (si, a_off, wdt) in enumerate(((0, -0.62, 1.4), (0, 0.3, 1.2), (3, 0.45, 0.9), (4, -1.25, 0.9))):
    z0, r0, h0, off = lay[si]
    a = door_face + a_off
    n = int(wdt * 5)
    for q in range(n):
        aa = a + (q / n - 0.5) * wdt / r0
        wq = random.uniform(0.05, 0.16)
        if random.random() < 0.25:
            continue
        for (zlo, zhi, rr0, off2, j) in walls_below(si):
            if j is not None and in_gap(j, aa):
                continue
            rr = rr0 * 1.05 + 0.25 + random.uniform(-0.05, 0.15)
            ln_ = zhi - zlo + random.uniform(-0.3, 0.2)
            obj(f"strand_f{fi}", box_mesh("strand", wq, 0.06, ln_, FALLS_N),
                (off2[0] + rr * math.cos(aa), off2[1] + rr * math.sin(aa), zhi - ln_ / 2), (0, 0, aa + math.pi / 2))
    LIPS.append((off[0] + (r0 * 1.05 + 0.3) * math.cos(a), off[1] + (r0 * 1.05 + 0.3) * math.sin(a), z0 + h0))

# --- the landing the door opens on, and the tower going on down without end ----------------------
sector("landing", BASE_R * 0.9, BASE_R + 5.0, 0.7, z=-0.6, material=DARKSTONE)
for k in range(40):
    a = random.uniform(0, TAU)
    if abs(((a - door_face) + math.pi) % TAU - math.pi) < 0.35:
        continue
    rr = random.uniform(BASE_R + 0.6, BASE_R + 4.4)
    bush(rr * math.cos(a), rr * math.sin(a), 0.1, random.uniform(0.7, 1.2))
WIN_N = mat("win_n", (1.0, 0.8, 0.55), emit=(1.0, 0.62, 0.35), strength=6.0)
winn = box_mesh("winn", 0.45, 0.45, 1.4, WIN_N)
zb, rb = -0.6, BASE_R + 3.2
for k in range(12):
    hb = 9.0
    zb -= hb
    sector(f"deep{k}", rb * 0.5, rb, hb, z=zb, material=DARKSTONE, segs=160)
    sector(f"deep_lip{k}", rb * 0.9, rb + 0.6, 0.7, z=zb + hb - 0.7, material=DARKSTONE, segs=160)
    for w_ in range(int(rb * 0.8)):
        a = random.uniform(0, TAU)
        if random.random() < 0.5:
            obj("win", winn, ((rb + 0.04) * math.cos(a), (rb + 0.04) * math.sin(a), zb + random.uniform(1.5, hb - 2.5)), (0, 0, a))
    rb += 0.12

# --- clouds: cumulus, each a pile of volume puffs ------------------------------------------------------
CLOUDV = bpy.data.materials.new("cumulus")
vt, vout = nt_clear(CLOUDV)
tc = vt.nodes.new("ShaderNodeTexCoord")
ln = vt.nodes.new("ShaderNodeVectorMath"); ln.operation = "LENGTH"
vt.links.new(tc.outputs["Object"], ln.inputs[0])
fall = vt.nodes.new("ShaderNodeMapRange")
fall.inputs["From Min"].default_value = 0.35; fall.inputs["From Max"].default_value = 1.0
fall.inputs["To Min"].default_value = 1.0; fall.inputs["To Max"].default_value = 0.0
vt.links.new(ln.outputs["Value"], fall.inputs["Value"])
geo = vt.nodes.new("ShaderNodeNewGeometry")
nz = vt.nodes.new("ShaderNodeTexNoise")
nz.inputs["Scale"].default_value = 0.18; nz.inputs["Detail"].default_value = 8; nz.inputs["Roughness"].default_value = 0.6
vt.links.new(geo.outputs["Position"], nz.inputs["Vector"])
sub = vt.nodes.new("ShaderNodeMath"); sub.operation = "MULTIPLY_ADD"
sub.inputs[1].default_value = 1.3; sub.inputs[2].default_value = -0.62
vt.links.new(nz.outputs["Fac"], sub.inputs[0])
add = vt.nodes.new("ShaderNodeMath"); add.operation = "ADD"; add.use_clamp = True
vt.links.new(fall.outputs["Result"], add.inputs[0]); vt.links.new(sub.outputs[0], add.inputs[1])
sharp = vt.nodes.new("ShaderNodeMapRange")
sharp.inputs["From Min"].default_value = 0.25; sharp.inputs["From Max"].default_value = 0.45
sharp.inputs["To Min"].default_value = 0.0; sharp.inputs["To Max"].default_value = 1.2
vt.links.new(add.outputs[0], sharp.inputs["Value"])
vol = vt.nodes.new("ShaderNodeVolumePrincipled")
vol.inputs["Color"].default_value = (1.0, 0.98, 0.97, 1)
vol.inputs["Anisotropy"].default_value = 0.35
vt.links.new(sharp.outputs["Result"], vol.inputs["Density"])
glw = vt.nodes.new("ShaderNodeMath"); glw.operation = "MULTIPLY"; glw.inputs[1].default_value = 0.5
vt.links.new(sharp.outputs["Result"], glw.inputs[0])
vol.inputs["Emission Color"].default_value = (0.92, 0.93, 1.0, 1)
vt.links.new(glw.outputs[0], vol.inputs["Emission Strength"])
vt.links.new(vol.outputs[0], vout.inputs["Volume"])
bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1)
puff = bpy.context.active_object.data; bpy.data.objects.remove(bpy.context.active_object)
puff.materials.append(CLOUDV)
def cumulus(cx, cy, cz, size, tall=1.0):
    """A flat-bottomed heap: wide puffs at the base, smaller piled on top."""
    n = random.randint(6, 10)
    for k in range(n):
        t = k / n
        s_ = size * (1.0 - 0.55 * t) * random.uniform(0.75, 1.1)
        ox = random.gauss(0, size * (1.1 - 0.7 * t))
        oy = random.gauss(0, size * 0.5)
        oz = t * size * 1.3 * tall
        obj("puff", puff, (cx + ox, cy + oy, cz + oz + s_ * 0.35), scale=(s_ * 1.15, s_, s_ * 0.85))

door_a = door_face
# night clouds: dim, lit from within a little, warmer where the Stone reaches
vol.inputs["Color"].default_value = (0.85, 0.72, 0.78, 1)
vol.inputs["Emission Color"].default_value = (0.42, 0.1, 0.13, 1)
glw.inputs[1].default_value = 0.18
random.seed(4242)       # the clouds keep their own draw, so changes above never move them
CAMP = Vector((0, -86, 5))
_cum = cumulus
def cumulus(cx, cy, cz, size, tall=1.0):
    if (Vector((cx, cy, cz)) - CAMP).length < size * 3.2 + 6:
        return
    _cum(cx, cy, cz, size, tall)
placed = 0
while placed < 30:      # the band round the tower at the cloud line
    a = random.uniform(0, TAU); d = random.uniform(BASE_R + 6, 55)
    if abs(((a - door_face) + math.pi) % TAU - math.pi) < 0.55:
        continue
    cumulus(d * math.cos(a), d * math.sin(a), random.uniform(-14, -8), random.uniform(3.5, 6.0), random.uniform(0.6, 1.0))
    placed += 1
for k in range(16):     # the bank across the bottom of the frame
    x_ = random.uniform(-70, 70)
    if abs(x_) < 12 and random.random() < 0.6:
        continue        # a gap where the tower goes on down
    cumulus(x_, random.uniform(-55, -35), random.uniform(-26, -20), random.uniform(5, 8), random.uniform(0.6, 0.9))
for k in range(18):     # far heaps
    a = random.uniform(0, TAU); d = random.uniform(80, 260)
    if abs(((a - door_face) + math.pi) % TAU - math.pi) < 0.3 and d < 150:
        continue
    cumulus(d * math.cos(a), d * math.sin(a), random.uniform(-30, 0), random.uniform(9, 18), random.uniform(0.8, 1.3))
for fi, lip in enumerate(LIPS):
    for q in range(2):
        obj(f"spray_f{fi}", puff, (lip[0] + random.gauss(0, 0.4), lip[1] + random.gauss(0, 0.4), lip[2] - 0.8 - q * 1.4), scale=(0.9 + q * 0.4,) * 3)
# a low bank across the foot of the tower, in front of the storeys going down, its tops kept under the ring
CLOUDB = CLOUDV.copy()
for n_ in CLOUDB.node_tree.nodes:
    if n_.type == "MATH" and n_.operation == "MULTIPLY" and abs(n_.inputs[1].default_value - 0.18) < 1e-6:
        n_.inputs[1].default_value = 0.42
    if n_.type == "PRINCIPLED_VOLUME":
        n_.inputs["Emission Color"].default_value = (0.55, 0.2, 0.24, 1)
_puff_far = puff
puff = puff.copy(); puff.materials[0] = CLOUDB
for k in range(15):
    u_ = random.uniform(-36, 36)      # same draw as before, squeezed to the left so the right side stays open
    cumulus(-40 + (u_ + 36) / 72 * 38, random.uniform(-42, -28), random.uniform(-13.0, -11.0), random.uniform(4.6, 6.0), random.uniform(0.55, 0.75))
puff = _puff_far
# dark crimson haze below, the endless storeys fade into it
HAZE = bpy.data.materials.new("deephaze")
ht, hout = nt_clear(HAZE)
hv = ht.nodes.new("ShaderNodeVolumePrincipled")
hv.inputs["Color"].default_value = (0.5, 0.2, 0.25, 1)
hv.inputs["Density"].default_value = 0.014
hv.inputs["Emission Color"].default_value = (0.35, 0.07, 0.09, 1)
hv.inputs["Emission Strength"].default_value = 0.006
ht.links.new(hv.outputs[0], hout.inputs["Volume"])
bpy.ops.mesh.primitive_cube_add(size=2, location=(0, 0, -160))
hz = bpy.context.active_object; hz.scale = (450, 450, 150); hz.data.materials.append(HAZE)
for attr, val in (("volumetric_start", 1.0), ("volumetric_end", 600.0), ("volumetric_tile_size", "2"),
                  ("volumetric_samples", 128), ("use_volumetric_shadows", True)):
    if hasattr(ee, attr):
        try: setattr(ee, attr, val)
        except Exception: pass

# the night: crimson low, near black above, a faint red sun-less light
w = bpy.data.worlds.new("night")
scene.world = w
nodes_on(w)
nt = w.node_tree
bg = nt.nodes["Background"]
tc = nt.nodes.new("ShaderNodeTexCoord"); sep = nt.nodes.new("ShaderNodeSeparateXYZ")
ramp = nt.nodes.new("ShaderNodeValToRGB")
nt.links.new(tc.outputs["Generated"], sep.inputs[0])
mr_ = nt.nodes.new("ShaderNodeMapRange"); mr_.inputs["From Min"].default_value = -1.0
nt.links.new(sep.outputs["Z"], mr_.inputs["Value"]); nt.links.new(mr_.outputs["Result"], ramp.inputs["Fac"])
nt.links.new(ramp.outputs["Color"], bg.inputs["Color"])
cr = ramp.color_ramp
cr.elements[0].position, cr.elements[0].color = 0.1, (0.05, 0.012, 0.02, 1)
cr.elements[1].position, cr.elements[1].color = 0.8, (0.018, 0.008, 0.012, 1)
_e = cr.elements.new(0.5); _e.color = (0.10, 0.025, 0.025, 1)
bg.inputs["Strength"].default_value = 1.0
bpy.ops.object.light_add(type="SUN", location=(0, 0, 50), rotation=(math.radians(70), 0, math.radians(30)))
moon = bpy.context.active_object
moon.data.energy = 0.25
moon.data.color = (0.7, 0.75, 1.0)
# a dim light from the viewer's side, so the tower's face reads out of the dark
bpy.ops.object.light_add(type="AREA", location=(-10, -70, 30))
front = bpy.context.active_object
front.data.shape = "DISK"; front.data.size = 40
front.data.energy = 24000
front.data.color = (0.82, 0.88, 1.0)
front.data.volume_factor = 0.15
d_ = Vector((0, 0, 14)) - front.location
front.rotation_euler = d_.to_track_quat("-Z", "Y").to_euler()

# CLEAN: only the rifts' shards and the Stone's column - no dust trails, debris or cinders. Removed at the
# end so every other random draw, and so the whole scene, stays exactly as it was.
import os
for ob in list(bpy.data.objects):
    if ob.name.split(".")[0] in ("strand_f1", "spray_f1"):
        bpy.data.objects.remove(ob)
if os.environ.get("CLEAN", "1") != "0":
    for ob in list(bpy.data.objects):
        if ob.name.split(".")[0] in ("dust", "deb", "debr", "cinder"):
            bpy.data.objects.remove(ob)
def camera(name, loc, target, lens, shift_x=0.0, shift_y=0.0):
    cd = bpy.data.cameras.new(name)
    cd.lens = lens; cd.shift_x = shift_x; cd.shift_y = shift_y; cd.clip_end = 3000
    c = obj(name, cd, loc)
    d = Vector(target) - Vector(loc)
    c.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    return c
# the store sizes, each framed for itself (sensor fit is the longer side, 36 mm)
ALL_SHOTS = {
    "wide": lambda: ("wide", camera("cam_wide", (0, -86, 5), (0, 0, 15), 24), 2560, 1440),
    "tall": lambda: ("tall", camera("cam_tall", (0, -86, 5), (0, 0, 17), 34), 1200, 1600),
    "itch": lambda: ("itch", camera("cam_itch", (0, -86, 5), (0, 0, 16), 29), 1260, 1000),
}
pick = argv[2].split(",") if len(argv) > 2 and argv[2] not in ("door", "probe") else list(ALL_SHOTS)
shots = tuple(ALL_SHOTS[n]() for n in pick if n in ALL_SHOTS)
if len(argv) > 2 and argv[2] == "door":
    shots = (("origdoor", camera("cam_od", (-7, -42, 4.5), (0, -17.6, 4.2), 50), 1000, 900),)
from bpy_extras.object_utils import world_to_camera_view
import json
for name, cam, wpx, hpx in shots:
    scene.camera = cam
    scene.render.resolution_x = wpx; scene.render.resolution_y = hpx
    scene.render.resolution_percentage = int(100 * SCALE)
    scene.render.filepath = f"{OUT}/{name}.png"
    bpy.context.view_layer.update()
    px = lambda p: (lambda v: [v.x * wpx * SCALE, (1 - v.y) * hpx * SCALE])(world_to_camera_view(scene, cam, Vector(p)))
    dpos = dg.matrix_world @ Vector((0, fy, dz + dh * 0.5))
    dtop = dg.matrix_world @ Vector((0, fy, dz + dh + 2.4))
    dbot = dg.matrix_world @ Vector((0, fy, dz - 0.6))
    fpx = cam.data.lens / 36.0 * max(wpx, hpx) * SCALE       # focal length in pixels: glows scale with it
    json.dump({"stone": px((0, 0, stone_z)), "door": px(tuple(dpos)), "door_top": px(tuple(dtop)), "door_bot": px(tuple(dbot)), "fpx": fpx,
               "rifts": [px(p) for p in RIFTS], "scale": SCALE},
              open(f"{OUT}/{name}.json", "w"))
    if len(argv) > 2 and argv[2] == "probe":
        for (pv, md, ii, kk, gg, a0_, a1_) in INCOMING:
            print("PIECE", ii, kk, BIOMES[ii], [round(c) for c in px(tuple(pv))])
            if (ii, kk) == (0, 0):
                z0_, r0_, h0_, _o = lay[0]
                for q in range(11):
                    an = a0_ + (a1_ - a0_) * q / 10
                    wp = gg.matrix_world @ Vector((r0_ * math.cos(an), r0_ * math.sin(an), z0_ + 1.8))
                    print("ANG", round(an - a0_, 2), [round(c) for c in px(tuple(wp))])
        continue
    bpy.ops.render.render(write_still=True)
print("DONE")
