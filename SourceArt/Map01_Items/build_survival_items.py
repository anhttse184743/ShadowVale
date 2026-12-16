"""Model vật phẩm sinh tồn cho ShadowVale: lương khô, bi đông (rỗng / mặn / ngọt), bó rau dại và bụi rau dại.

Chạy bằng Blender ở chế độ nền, từ thư mục gốc của repo:
    blender -b --factory-startup -P SourceArt/Map01_Items/build_survival_items.py
    blender -b --factory-startup -P SourceArt/Map01_Items/build_survival_items.py -- --no-render

Ra:
    out/Item_<id>.fbx              vật phẩm (gốc ở giữa đáy, đơn vị mét, như Item_*.fbx trong Map01Items/Meshes)
    out/Forage_wild_greens_<A-C>.fbx   bụi rau dại để hái ngoài map (gốc ở gốc bụi)
    renders/<tên>.png              ảnh 4 góc: trước, cạnh phải, trên, 3/4
    renders/compare_*.png          đặt cạnh Item_medkit_small và Item_herb để so tỉ lệ
    renders/report.txt             số tam giác, kích thước, kết quả soi mesh
    SurvivalItems.blend

Vật liệu: tên trùng FieldCamp (Weathered olive canvas, Hemp rope, Aged paper) thì Unity dùng lại vật liệu FieldCamp;
các tên còn lại thêm vào Map01ItemModelsBuilder.Own ở GĐ2 với đúng màu tuyến tính trong MATS bên dưới.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(HERE, "out")
RENDERS = os.path.join(HERE, "renders")
BLEND = os.path.join(HERE, "SurvivalItems.blend")
REF_DIR = os.path.join(REPO, "Assets", "_Project", "Art", "Environment", "Map01Items", "Meshes")
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
RENDER = "--no-render" not in ARGS
TRI_BUDGET = 1500
Z = Vector((0, 0, 1))

# name: linear colour (as Blender / Map01ItemModelsBuilder.Own take it), roughness, metallic, two-sided
MATS = {
    # FieldCamp materials, reused by name in Unity (their sRGB colours, converted to linear, for the preview)
    "Weathered olive canvas": (.147, .155, .055, .95, 0, False),
    "Hemp rope": (.214, .171, .078, .95, 0, False),
    "Aged paper": (.54, .45, .21, .94, 0, False),
    # already in Map01ItemModelsBuilder.Own
    "Steel": (.55, .55, .56, .35, 1, False),
    "Blued steel": (.07, .075, .085, .35, .85, False),
    "Ink": (.12, .18, .30, .8, 0, False),
    # new, for Own in GĐ2
    "Oiled paper": (.30, .17, .045, .4, 0, False),
    "Scuffed aluminium": (.42, .42, .40, .55, .9, False),
    "Cap cloth grey": (.16, .16, .15, .95, 0, False),
    "Cap cloth salt white": (.78, .76, .70, .95, 0, False),
    "Cap cloth fresh blue": (.04, .13, .36, .9, 0, False),
    "Greens leaf": (.05, .17, .035, .6, 0, True),
    "Greens stem": (.17, .30, .08, .7, 0, False),
    "Bamboo strip": (.40, .30, .13, .7, 0, False),
    "Greens flower": (.80, .66, .78, .8, 0, True),
}


# ---------------------------------------------------------------- materials

def node_tree(idblock):
    try:
        if not idblock.use_nodes:
            idblock.use_nodes = True
    except (AttributeError, TypeError):
        pass
    return idblock.node_tree


def material(name):
    m = bpy.data.materials.get(name)
    if m:
        return m
    r, g, b, rough, metal, two = MATS[name]
    m = bpy.data.materials.new(name)
    nt = node_tree(m)
    bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if bsdf is None:
        nt.nodes.clear()
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(bsdf.outputs[0], out.inputs[0])
    bsdf.inputs["Base Color"].default_value = (r, g, b, 1)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    m.diffuse_color = (r, g, b, 1)
    m.roughness = rough
    m.metallic = metal
    m.use_backface_culling = not two
    return m


# ---------------------------------------------------------------- geometry primitives
# Every primitive returns (verts, faces) with faces wound so their normals point out of the solid.

class Part:
    """One piece of a model: a closed solid or an open sheet (leaf, petal), with the parts it may touch."""

    def __init__(self, name, mat, vf, kind="solid", touches=(), normal=None):
        self.name, self.mat, self.kind = name, mat, kind
        self.verts = [Vector(v) for v in vf[0]]
        self.faces = [tuple(f) for f in vf[1]]
        self.touches = set(touches)
        self.normal = normal  # sheets: the side their faces should face


def lathe(rings, segs, phase=0.0, cx=0.0, cy=0.0):
    """Rings (rx, ry, z) from start to end; rx == 0 is a pole. Outward normals when the outer wall runs up."""
    verts, rows = [], []
    for rx, ry, z in rings:
        if rx <= 0:
            rows.append([len(verts)])
            verts.append(Vector((cx, cy, z)))
            continue
        row = []
        for k in range(segs):
            a = phase + 2 * math.pi * k / segs
            row.append(len(verts))
            verts.append(Vector((cx + rx * math.cos(a), cy + ry * math.sin(a), z)))
        rows.append(row)
    faces = []
    for A, B in zip(rows, rows[1:]):
        for k in range(segs):
            k1 = (k + 1) % segs
            if len(A) == 1:
                faces.append((A[0], B[k1], B[k]))
            elif len(B) == 1:
                faces.append((A[k], A[k1], B[0]))
            else:
                faces.append((A[k], A[k1], B[k1], B[k]))
    if len(rows[0]) > 1:
        faces.append(tuple(reversed(rows[0])))
    if len(rows[-1]) > 1:
        faces.append(tuple(rows[-1]))
    return verts, faces


def tube(path, radius, sides=4, closed=False, caps=True, hint=None, section=None, phase=0.0):
    """Sweep a section (CCW in the N,B plane; a polygon of `sides` by default) along a path."""
    pts = [Vector(p) for p in path]
    n = len(pts)
    T = []
    for i in range(n):
        if closed:
            t = pts[(i + 1) % n] - pts[i - 1]
        elif i == 0:
            t = pts[1] - pts[0]
        elif i == n - 1:
            t = pts[-1] - pts[-2]
        else:
            t = (pts[i + 1] - pts[i]).normalized() + (pts[i] - pts[i - 1]).normalized()
        T.append(t.normalized())
    N = []
    for i in range(n):
        if hint is not None:
            v = Vector(hint) - Vector(hint).dot(T[i]) * T[i]
        elif i == 0:
            ref = Z if abs(T[0].dot(Z)) < 0.9 else Vector((1, 0, 0))
            v = ref - ref.dot(T[0]) * T[0]
        else:
            v = T[i - 1].rotation_difference(T[i]) @ N[-1]
            v = v - v.dot(T[i]) * T[i]
        N.append(v.normalized())
    if section is None:
        section = [(radius * math.cos(phase + 2 * math.pi * k / sides), radius * math.sin(phase + 2 * math.pi * k / sides))
                   for k in range(sides)]
    m = len(section)
    verts, rows = [], []
    for i in range(n):
        B = T[i].cross(N[i])
        rows.append(list(range(len(verts), len(verts) + m)))
        verts += [pts[i] + N[i] * s + B * t for s, t in section]
    faces = []
    for i in range(n if closed else n - 1):
        A, Bn = rows[i], rows[(i + 1) % n]
        for k in range(m):
            k1 = (k + 1) % m
            faces.append((A[k], A[k1], Bn[k1], Bn[k]))
    if caps and not closed:
        faces.append(tuple(reversed(rows[0])))
        faces.append(tuple(rows[-1]))
    return verts, faces


def prism(poly, origin, U, V, thickness):
    """A flat plate: 2D polygon (CCW in U,V) at origin, extruded `thickness` along U x V."""
    U, V, O = Vector(U), Vector(V), Vector(origin)
    W = U.cross(V).normalized()
    bot = [O + U * a + V * b for a, b in poly]
    top = [p + W * thickness for p in bot]
    n = len(poly)
    verts = bot + top
    faces = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
    faces += [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)]
    return verts, faces


def box(x0, x1, y0, y1, z0, z1):
    return prism([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], (0, 0, z0), (1, 0, 0), (0, 1, 0), z1 - z0)


def bevel_box(L, W, H, bevel, segments=2):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * L, v.co.y * W, v.co.z * H + H / 2))
    bmesh.ops.bevel(bm, geom=bm.edges[:] + bm.verts[:], offset=bevel, offset_type='OFFSET', segments=segments,
                    profile=0.5, affect='EDGES', clamp_overlap=True)
    bm.normal_update()
    verts = [v.co.copy() for v in bm.verts]
    faces = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    return verts, faces


def blob(center, rx, ry, rz, subdivisions=1):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdivisions, radius=1.0)
    c = Vector(center)
    verts = [c + Vector((v.co.x * rx, v.co.y * ry, v.co.z * rz)) for v in bm.verts]
    faces = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    return verts, faces


def rounded_rect(hw, hh, rad, arc=2, top=None):
    """CCW loop around (0,0): half sizes, corner radius; `top` = a values for extra points on top/bottom runs."""
    corners = [((hw - rad, -hh + rad), -90), ((hw - rad, hh - rad), 0), ((-hw + rad, hh - rad), 90), ((-hw + rad, -hh + rad), 180)]
    pts = []
    for ci, ((cx, cy), a0) in enumerate(corners):
        for k in range(arc + 1):
            a = math.radians(a0 + 90 * k / arc)
            pts.append((cx + rad * math.cos(a), cy + rad * math.sin(a)))
        if top and ci == 1:      # top run, right to left
            pts += [(a, hh) for a in sorted(top, reverse=True)]
        if top and ci == 3:      # bottom run, left to right
            pts += [(a, -hh) for a in sorted(top)]
    return pts


def leaf(base, u, v, L, W, fold=0.3, droop=0.12, lobes=True, ground=None):
    """An arrow-shaped (water-spinach) leaf blade, 8 triangles, faces toward u x v; creased on its midrib."""
    u, v = Vector(u).normalized(), Vector(v).normalized()
    n = u.cross(v).normalized()
    back = -0.10 * L if lobes else 0.05 * L
    lw = 0.42 if lobes else 0.30
    outline = [(0, 0), (back, -lw * W), (0.22 * L, -0.5 * W), (0.62 * L, -0.30 * W), (L, 0),
               (0.62 * L, 0.30 * W), (0.22 * L, 0.5 * W), (back, lw * W)]
    pts2 = [(0.45 * L, 0)] + outline
    verts = []
    for a, b in pts2:
        lift = fold * abs(b) - droop * L * (a / L) ** 2
        p = Vector(base) + u * a + v * b + n * lift
        if ground is not None and p.z < ground:
            p.z = ground
        verts.append(p)
    faces = [(0, 1 + i, 1 + (i + 1) % 8) for i in range(8)]
    return (verts, faces), n


def trumpet(base, axis, length, rim, segs=6):
    """A water-spinach flower: an open funnel (sheet), pole at the base."""
    axis = Vector(axis).normalized()
    ref = Z if abs(axis.dot(Z)) < 0.9 else Vector((1, 0, 0))
    a = (ref - ref.dot(axis) * axis).normalized()
    b = axis.cross(a)
    c = Vector(base)
    verts = [c]
    for dist, r in ((0.45 * length, 0.18 * rim), (length, rim)):
        for k in range(segs):
            t = 2 * math.pi * k / segs
            verts.append(c + axis * dist + (a * math.cos(t) + b * math.sin(t)) * r)
    faces = [(0, 1 + k, 1 + (k + 1) % segs) for k in range(segs)]
    faces += [(1 + k, 1 + (k + 1) % segs, 1 + segs + (k + 1) % segs, 1 + segs + k) for k in range(segs)]
    return verts, faces


def catmull(points, per=4):
    pts = [Vector(p) for p in points]
    P = [pts[0]] + pts + [pts[-1]]
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        for k in range(per):
            t = k / per
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t
                              + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t))
    out.append(pts[-1])
    return out


def path_length(pts):
    return sum((b - a).length for a, b in zip(pts, pts[1:]))


def along(pts, s):
    """Point and tangent at distance s along a polyline."""
    acc = 0.0
    for a, b in zip(pts, pts[1:]):
        d = (b - a).length
        if d > 0 and acc + d >= s:
            return a.lerp(b, (s - acc) / d), (b - a).normalized()
        acc += d
    return pts[-1].copy(), (pts[-1] - pts[-2]).normalized()


# ---------------------------------------------------------------- overlap test

def bvh(verts, faces):
    return BVHTree.FromPolygons([tuple(v) for v in verts], faces, all_triangles=False, epsilon=0.0)


class Space:
    """Geometry placed so far, to keep new pieces from cutting through it."""

    def __init__(self):
        self.verts, self.faces, self.owner, self._tree = [], [], [], None

    def add(self, part):
        off = len(self.verts)
        self.verts += part.verts
        self.faces += [tuple(i + off for i in f) for f in part.faces]
        self.owner += [part.name] * len(part.faces)
        self._tree = None

    def hits(self, verts, faces, allowed):
        if not self.faces:
            return set()
        if self._tree is None:
            self._tree = bvh(self.verts, self.faces)
        return {self.owner[j] for _, j in bvh(verts, faces).overlap(self._tree)} - set(allowed)


# ---------------------------------------------------------------- items

def build_ration():
    """Lương khô: a pressed block wrapped in oiled paper, end folds, a stamped label, tied with hemp twine."""
    L, W, H, bev = 0.140, 0.092, 0.040, 0.007
    P = [Part("block", "Oiled paper", bevel_box(L, W, H, bev, 2))]
    half = W / 2 - bev - 0.001
    for sgn in (1, -1):
        U, V = (0, sgn, 0), (0, 0, 1)
        lo = [(-half, bev + 0.001), (half, bev + 0.001), (0, H * 0.62)]
        hi = [(half, H - bev - 0.001), (-half, H - bev - 0.001), (0, H * 0.30)]
        P.append(Part(f"fold_lo{sgn:+d}", "Oiled paper", prism(lo, (sgn * (L / 2 + 0.0001), 0, 0), U, V, 0.0003)))
        P.append(Part(f"fold_hi{sgn:+d}", "Oiled paper", prism(hi, (sgn * (L / 2 + 0.00045), 0, 0), U, V, 0.0003)))
    # a stamped paper label, beside the long twine
    P.append(Part("label", "Aged paper", box(-0.058, -0.012, 0.0065, 0.0365, H + 0.0001, H + 0.0004)))
    P.append(Part("stamp1", "Ink", box(-0.053, -0.017, 0.0235, 0.0285, H + 0.00043, H + 0.00058)))
    P.append(Part("stamp2", "Ink", box(-0.049, -0.025, 0.0130, 0.0165, H + 0.00043, H + 0.00058)))

    r, xa = 0.0011, 0.028
    clear = r + 0.0001
    # corners: chords round the two-facet bevel run parallel to its facets, `clear` off them
    rad = bev + clear / math.cos(math.radians(22.5))
    # twine A goes round the short way at x = xa, tight on the paper
    rimA = rounded_rect(W / 2 - bev + rad, H / 2 - bev + rad, rad, arc=2)
    loopA = [Vector((xa, a, H / 2 + b)) for a, b in rimA]
    P.append(Part("twine_a", "Hemp rope", tube(loopA, r, sides=5, closed=True, hint=(1, 0, 0)), touches={"knot"}))
    # twine B goes round the long way at y = 0: over the end folds, and over A where they cross
    samples = [-0.04, -0.01, 0.012, xa - 0.0045, xa - 0.002, xa, xa + 0.002, xa + 0.0045, 0.048]
    bump, fold = 2 * r + 0.0003, 0.0008
    hh = H / 2 - bev + rad
    loopB = []
    for a, b in rounded_rect(L / 2 - bev + rad, hh, rad, arc=2, top=samples):
        lift = bump * math.exp(-((a - xa) / 0.0035) ** 2) if abs(abs(b) - hh) < 1e-9 else 0.0
        out = fold * min(1.0, max(0.0, (abs(a) - (L / 2 - bev)) / rad))
        loopB.append(Vector((a + math.copysign(out, a), 0, H / 2 + b + math.copysign(lift, b))))
    P.append(Part("twine_b", "Hemp rope", tube(loopB, r, sides=5, closed=True, hint=(0, 1, 0)), touches={"knot", "twine_a"}))
    knot = Vector((xa, 0, H + 0.0030))
    P.append(Part("knot", "Hemp rope", blob(knot, 0.0042, 0.0042, 0.0024)))
    for i, (dy, dx) in enumerate(((0.010, 0.022), (-0.016, 0.017))):
        # each loose end leaves the knot clear of both loops
        start = knot + Vector((0.0022, math.copysign(0.0029, dy), -0.0003))
        end = [start, Vector((xa + dx * 0.45, dy * 0.55, H + 0.0016)), Vector((xa + dx, dy, H + 0.0013))]
        P.append(Part(f"twine_end{i}", "Hemp rope", tube(end, r, sides=5), touches={"knot"}))
    return P


def build_flask(cloth):
    """Bi đông: an oval aluminium canteen in an olive canvas cover; the screw cap wears a coloured cloth
    (grey empty, white salt water, blue fresh water) tied on with a cord and a tag, and is chained to the neck."""
    S = 16
    body = [(0.066, 0.0325, 0.004), (0.070, 0.035, 0.150),   # its lower part is hidden in the cover
            (0.0685, 0.0345, 0.160), (0.0645, 0.0330, 0.170),
            (0.0575, 0.0305, 0.179), (0.0475, 0.0272, 0.186), (0.0350, 0.0235, 0.1915), (0.0235, 0.0195, 0.1950),
            (0.0150, 0.0150, 0.1975), (0.0150, 0.0150, 0.2080)]
    P = [Part("body", "Scuffed aluminium", lathe(body, S))]
    cover = [(0, 0, -0.0025), (0.058, 0.027, -0.0025), (0.0680, 0.0335, -0.0012), (0.0722, 0.0372, 0.0045),
             (0.0728, 0.0378, 0.0130), (0.0728, 0.0378, 0.1500), (0.0718, 0.0373, 0.1580), (0.0702, 0.0364, 0.1612),
             (0.0692, 0.0354, 0.1608), (0.0708, 0.0358, 0.1500), (0.0708, 0.0358, 0.0000), (0.0660, 0.0325, -0.0008),
             (0, 0, -0.0008)]
    P.append(Part("cover", "Weathered olive canvas", lathe(cover, S)))
    for sgn in (1, -1):
        x0, x1 = sorted((sgn * 0.0722, sgn * 0.0742))
        P.append(Part(f"cover_seam{sgn:+d}", "Weathered olive canvas", box(x0, x1, -0.0022, 0.0022, 0.013, 0.150), touches={"cover"}))
    P.append(Part("belt_loop", "Weathered olive canvas", box(-0.019, 0.019, 0.0362, 0.0394, 0.070, 0.125), touches={"cover"}))
    P.append(Part("cap", "Scuffed aluminium", lathe([(0, 0, 0.2085), (0.0172, 0.0172, 0.2085), (0.0192, 0.0192, 0.2093),
                                                     (0.0192, 0.0192, 0.2280), (0, 0, 0.2280)], S)))
    P.append(Part("cap_ear", "Scuffed aluminium", box(0.0186, 0.0230, -0.0020, 0.0020, 0.2088, 0.2110), touches={"cap"}))
    P.append(Part("cap_cloth", cloth, lathe([(0, 0, 0.2290), (0.0199, 0.0199, 0.2286), (0.0199, 0.0199, 0.2116),
                                              (0.0207, 0.0207, 0.2116), (0.0207, 0.0207, 0.2283), (0.0186, 0.0186, 0.2300),
                                              (0, 0, 0.2306)], S)))
    cord = [Vector((0.0213 * math.cos(t), 0.0213 * math.sin(t), 0.2140)) for t in (2 * math.pi * k / 12 for k in range(12))]
    P.append(Part("cap_cord", "Hemp rope", tube(cord, 0.0008, sides=3, closed=True, hint=Z), touches={"cap_cloth", "cap_tag"}))
    P.append(Part("cap_tag", cloth, prism([(-0.007, 0.1965), (0.007, 0.1965), (0.007, 0.2150), (-0.007, 0.2150)],
                                          (0, -0.0222, 0), (1, 0, 0), (0, 0, 1), 0.0006)))
    ring = [Vector((0.0168 * math.cos(t), 0.0168 * math.sin(t), 0.2025)) for t in (2 * math.pi * k / 12 for k in range(12))]
    P.append(Part("neck_ring", "Scuffed aluminium", tube(ring, 0.0007, sides=3, closed=True, hint=Z)))
    ear = math.radians(-55)                 # the ring's ear sits front-right, so the chain hangs in an easy arc
    U, V = (math.cos(ear), math.sin(ear), 0), (-math.sin(ear), math.cos(ear), 0)
    P.append(Part("ring_ear", "Scuffed aluminium", prism([(0.0172, -0.0016), (0.0202, -0.0016), (0.0202, 0.0016), (0.0172, 0.0016)],
                                                         (0, 0, 0.2019), U, V, 0.0012), touches={"neck_ring"}))

    # chain from the cap's ear, looping out over the shoulder, back to the ring's ear
    solid = Space()
    for p in P:
        solid.add(p)
    tree = bvh(solid.verts, solid.faces)
    ctrl = [(0.0222, 0, 0.2097), (0.0300, -0.0060, 0.2020), (0.0275, -0.0165, 0.1985), (0.0190, -0.0205, 0.2005),
            (0.0196 * math.cos(ear), 0.0196 * math.sin(ear), 0.2025)]
    path = catmull(ctrl, per=8)
    # joints where two links hook; link k runs from joint k to joint k+1, each one turned 90 degrees to the last
    pitch, b, wr, slack = 0.0048, 0.0019, 0.0004, 0.0002
    n = max(2, round(path_length(path) / pitch))
    joints = [along(path, path_length(path) * k / n)[0] for k in range(n + 1)]
    for _ in range(3):                      # keep the chain off the canteen
        for k in range(1, n):
            loc, _, _, dist = tree.find_nearest(joints[k])
            if loc is not None and dist < 0.0029:
                joints[k] = loc + (joints[k] - loc).normalized() * 0.0029
    Np = None
    for k in range(n):
        T = (joints[k + 1] - joints[k]).normalized()
        a = (joints[k + 1] - joints[k]).length / 2 + wr + slack / 2
        Np = (Z - Z.dot(T) * T).normalized() if Np is None else T.cross(Np).normalized()
        Wv = Np.cross(T)
        c = (joints[k] + joints[k + 1]) / 2
        loop = [c + T * s + Wv * t for s, t in ((a, -0.55 * b), (a, 0.55 * b), (0, b), (-a, 0.55 * b), (-a, -0.55 * b), (0, -b))]
        touch = set()
        if k == 0:
            touch |= {"cap_ear", "cap"}
        if k == n - 1:
            touch |= {"ring_ear", "neck_ring"}
        P.append(Part(f"link{k}", "Blued steel", tube(loop, wr, sides=3, closed=True, hint=Np), touches=touch))
    return P


def build_wild_greens():
    """Bó rau dại: a dozen water-spinach stems cut and tied with a bamboo strip, lying on its side."""
    rng = random.Random(11)
    r, zc, x_tie = 0.002, 0.0124, -0.075
    offs = [(0.0, 0.0)]
    offs += [(0.0048 * math.cos(math.radians(a)), 0.0048 * math.sin(math.radians(a))) for a in range(30, 360, 60)]
    offs += [(0.0094 * math.cos(math.radians(a)), 0.0094 * math.sin(math.radians(a))) for a in (0, 120, 180, 300)]
    xs = [None, -0.068, -0.030, 0.010, 0.050, None]
    fs = [1.0, 1.0, 1.55, 2.2, 2.9, 3.4]
    P, space = [], Space()
    stems = []
    for i, (oy, oz) in enumerate(offs):
        for attempt in range(20):
            x_cut = -0.152 - rng.uniform(0, 0.006)
            x_tip = 0.095 + rng.uniform(0, 0.05)
            jy, jz = rng.uniform(-0.003, 0.003), rng.uniform(-0.002, 0.002)
            pts = []
            for k, (x, f) in enumerate(zip(xs, fs)):
                x = x_cut if k == 0 else x_tip if k == len(xs) - 1 else x
                spread = max(0.0, (f - 1.0) / 2.4)
                y = oy * (1 + (f - 1) * 1.35) + jy * spread
                z = max(zc + oz * (1 + (f - 1) * 0.75) + jz * spread, r + 0.0003)
                pts.append(Vector((x, y, z)))
            part = Part(f"stem{i}", "Greens stem", tube(pts, r, sides=4))
            if not space.hits(part.verts, part.faces, ()):
                break
        else:
            raise RuntimeError(f"stem {i} would cut through the others")
        space.add(part)
        P.append(part)
        stems.append(pts)
    # the bamboo strip, outside every stem at the tie
    Rb = max(math.hypot(oy, oz) for oy, oz in offs) + r + 0.00045
    band = [Vector((x_tie, Rb * math.cos(t), zc + Rb * math.sin(t))) for t in (2 * math.pi * k / 12 for k in range(12))]
    strip = [(-0.003, -0.0004), (0.003, -0.0004), (0.003, 0.0004), (-0.003, 0.0004)]
    P.append(Part("strip", "Bamboo strip", tube(band, 0, closed=True, hint=(1, 0, 0), section=strip)))
    space.add(P[-1])
    for i, sgn in enumerate((1, -1)):
        tail = [Vector((x_tie, 0.0005 * sgn, zc + Rb)), Vector((x_tie - 0.004, 0.004 * sgn, zc + Rb + 0.009)),
                Vector((x_tie - 0.008, 0.007 * sgn, zc + Rb + 0.015))]
        part = Part(f"strip_tail{i}", "Bamboo strip", tube(tail, 0, hint=(1, 0, 0), section=strip),
                    touches={"strip", "strip_tail0", "strip_tail1"})
        hit = space.hits(part.verts, part.faces, part.touches)
        if hit:
            raise RuntimeError(f"strip tail cuts {hit}")
        P.append(part)
        space.add(part)
    # leaves along the upper half of each stem, alternating sides, the last one at the tip
    for i, pts in enumerate(stems):
        poly = catmull(pts, per=3)
        total = path_length(poly)
        side = 1 if rng.random() < 0.5 else -1
        for j, frac in enumerate((0.50, 0.63, 0.76, 0.88, 1.0)):
            node, T = along(poly, total * frac - (0.0 if frac < 1 else 0.001))
            for attempt in range(14):
                if frac < 1:
                    out = Vector((0, side, 0))
                    ang = math.radians(rng.uniform(25, 60))
                    u = T * math.cos(ang) + out * math.sin(ang)
                else:
                    u = T + Vector((0, rng.uniform(-0.3, 0.3), 0))
                u = (u + Vector((0, 0, rng.uniform(-0.05, 0.25)))).normalized()
                v = Z.cross(u).normalized()
                L = rng.uniform(0.045, 0.068) * (0.7 if frac == 1 else 1.0)
                vf, nrm = leaf(node + u * 0.003, u, v, L, L * 0.42, fold=0.3, droop=0.10, ground=0.0012)
                part = Part(f"leaf{i}_{j}", "Greens leaf", vf, kind="sheet", touches={f"stem{i}"}, normal=nrm)
                if not space.hits(part.verts, part.faces, part.touches):
                    P.append(part)
                    space.add(part)
                    break
                side = -side
            side = -side
    return P


BUSH_STYLES = {
    # stems, length range, elevation range (deg), sag, leaves per stem, petiole length, petiole pitch, flowers
    "A": dict(seed=21, stems=9, length=(0.20, 0.32), elev=(18, 62), sag=0.35, leaves=6, petiole=(0.025, 0.06),
              pitch=(35, 70), flowers=0, runners=False),
    "B": dict(seed=37, stems=6, length=(0.30, 0.42), elev=(2, 4), sag=0.0, leaves=9, petiole=(0.03, 0.06),
              pitch=(50, 78), flowers=0, runners=True, shoots=3),
    "C": dict(seed=53, stems=9, length=(0.22, 0.34), elev=(45, 76), sag=0.25, leaves=5, petiole=(0.02, 0.05),
              pitch=(30, 60), flowers=5, runners=False),
}


def build_bush(key):
    """Bụi rau dại: water spinach growing on a bank, stems from one crown, leaves on petioles."""
    st = BUSH_STYLES[key]
    rng = random.Random(st["seed"])
    r = 0.0026
    P, space = [], Space()
    crown = Part("crown", "Greens stem", blob((0, 0, 0.009), 0.022, 0.022, 0.009))
    P.append(crown)
    space.add(crown)
    specs = [("runner" if st["runners"] else "stem", st["length"], st["elev"]) for _ in range(st["stems"])]
    specs += [("shoot", (0.12, 0.18), (55, 72))] * st.get("shoots", 0)
    stems = []
    n = len(specs)
    for i, (kind, lr, er) in enumerate(specs):
        for attempt in range(30):
            th = 2 * math.pi * (i + rng.uniform(-0.3, 0.3)) / n + (0.5 if kind == "shoot" else 0.0)
            h = Vector((math.cos(th), math.sin(th), 0))
            side = Vector((-h.y, h.x, 0))
            L = rng.uniform(*lr)
            e = math.radians(rng.uniform(*er))
            wob = rng.uniform(-0.02, 0.02)
            rise = rng.uniform(0.06, 0.10)
            start = h * 0.010 + Vector((0, 0, 0.006))
            pts = [start]
            for k in range(1, 6):
                s = k / 5
                if kind == "runner":
                    z = r + 0.0002 + (rise * ((s - 0.68) / 0.32) ** 1.5 if s > 0.68 else 0.0)
                    p = start + h * (L * s) + side * (wob * math.sin(math.pi * s))
                    p.z = z
                else:
                    sag = st["sag"] if kind == "stem" else 0.1
                    p = start + h * (L * s * math.cos(e)) + side * (wob * math.sin(math.pi * s))
                    p.z = max(start.z + L * s * math.sin(e) - sag * L * s * s, r + 0.0002)
                pts.append(p)
            part = Part(f"stem{i}", "Greens stem", tube(pts, r, sides=4), touches={"crown"})
            if not space.hits(part.verts, part.faces, part.touches):
                break
        else:
            raise RuntimeError(f"bush {key}: stem {i} cuts the others")
        P.append(part)
        space.add(part)
        stems.append((kind, pts, h))
    # leaves: petiole + blade, placed so they cut through nothing but their own stem
    budget = TRI_BUDGET - sum(len(p.faces) * 2 for p in P) - st["flowers"] * 30
    leaf_tris = 8 + 8
    count = 0
    for i, (kind, pts, h) in enumerate(stems):
        poly = catmull(pts, per=3)
        total = path_length(poly)
        k_leaves = st["leaves"] if kind != "shoot" else 3
        fracs = [0.3 + 0.7 * (j + 1) / k_leaves for j in range(k_leaves)]
        sgn = 1 if rng.random() < 0.5 else -1
        for j, frac in enumerate(fracs):
            if (count + 1) * leaf_tris > budget:
                break
            node, T = along(poly, total * frac - 0.002)
            Th = Vector((T.x, T.y, 0)).normalized() if Vector((T.x, T.y, 0)).length > 1e-4 else h
            for attempt in range(16):
                yaw = math.radians(rng.uniform(35, 80)) * sgn
                hs = Vector((Th.x * math.cos(yaw) - Th.y * math.sin(yaw), Th.x * math.sin(yaw) + Th.y * math.cos(yaw), 0))
                phi = math.radians(rng.uniform(*st["pitch"]))
                pd = hs * math.cos(phi) + Z * math.sin(phi)
                lp = rng.uniform(*st["petiole"])
                tip = node + pd * lp
                if frac >= 0.999:
                    tip = node + (T + Z * 0.3).normalized() * 0.01
                pet = Part(f"petiole{i}_{j}", "Greens stem", tube([node, tip], 0.0011, sides=3),
                           touches={f"stem{i}", f"leaf{i}_{j}"})
                beta = math.radians(rng.uniform(5, 45))
                u = (hs * math.cos(beta) + Z * math.sin(beta)).normalized()
                v = Z.cross(u).normalized()
                L = rng.uniform(0.06, 0.10) * (0.75 if frac >= 0.999 else 1.0)
                vf, nrm = leaf(tip - u * 0.002, u, v, L, L * 0.42, fold=0.28, droop=0.14, ground=0.002)
                blade = Part(f"leaf{i}_{j}", "Greens leaf", vf, kind="sheet", touches={f"petiole{i}_{j}", f"stem{i}"},
                             normal=nrm)
                ok = not space.hits(pet.verts, pet.faces, pet.touches) and \
                    not space.hits(blade.verts, blade.faces, blade.touches)
                if ok:
                    P += [pet, blade]
                    space.add(pet)
                    space.add(blade)
                    count += 1
                    break
                sgn = -sgn
            sgn = -sgn
    # flowers on short stalks from upright stems
    placed = 0
    order = list(range(len(stems)))
    rng.shuffle(order)
    for i in order:
        if placed >= st["flowers"]:
            break
        kind, pts, h = stems[i]
        poly = catmull(pts, per=3)
        for attempt in range(16):
            node, T = along(poly, path_length(poly) * rng.uniform(0.55, 0.9))
            yaw = rng.uniform(0, 2 * math.pi)
            d = (Vector((math.cos(yaw), math.sin(yaw), 0)) * 0.5 + Z).normalized()
            top = node + d * rng.uniform(0.025, 0.04)
            stalk = Part(f"stalk{i}_{attempt}", "Greens stem", tube([node, top], 0.0009, sides=3),
                         touches={f"stem{i}", f"flower{i}_{attempt}"})
            fl = Part(f"flower{i}_{attempt}", "Greens flower", trumpet(top - d * 0.001, d, 0.026, 0.013), kind="sheet",
                      touches={stalk.name, f"stem{i}"})
            if not space.hits(stalk.verts, stalk.faces, stalk.touches) and \
                    not space.hits(fl.verts, fl.faces, fl.touches):
                P += [stalk, fl]
                space.add(stalk)
                space.add(fl)
                placed += 1
                break
    return P


# ---------------------------------------------------------------- checks

def check_part(p):
    """Problems in one piece: degenerate faces, doubled vertices, holes, flipped or inside-out faces."""
    issues = []
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in p.verts]
    for f in p.faces:
        bm.faces.new([vs[i] for i in f])
    bm.verts.index_update()
    bm.normal_update()
    if any(f.calc_area() < 1e-10 for f in bm.faces):
        issues.append("degenerate face")
    kd = KDTree(len(p.verts))
    for i, v in enumerate(p.verts):
        kd.insert(v, i)
    kd.balance()
    if any(len(kd.find_range(v, 1e-7)) > 1 for v in p.verts):
        issues.append("doubled vertex")
    if p.kind == "solid":
        if any(not e.is_manifold for e in bm.edges):
            issues.append("open edge")
        if any(e.is_manifold and not e.is_contiguous for e in bm.edges):
            issues.append("flipped face")
        vol = 0.0
        for f in bm.faces:
            c = [v.co for v in f.verts]
            for k in range(1, len(c) - 1):
                vol += c[0].dot(c[k].cross(c[k + 1])) / 6
        if vol <= 0:
            issues.append(f"inside out (volume {vol:.3g})")
    else:
        if any(len(e.link_faces) > 2 for e in bm.edges):
            issues.append("non-manifold sheet")
        if p.normal is not None and any(f.normal.dot(p.normal) <= 0 for f in bm.faces):
            issues.append("face turned away")
    bm.free()
    return issues


def check_model(parts):
    names = {p.name for p in parts}
    bad_parts = {p.name: check_part(p) for p in parts}
    bad_parts = {k: v for k, v in bad_parts.items() if v}
    allowed = {p.name: {p.name} | p.touches for p in parts}
    for p in parts:
        for t in p.touches:
            if t in allowed:
                allowed[t].add(p.name)
    space = Space()
    for p in parts:
        space.add(p)
    unexpected, contacts = set(), set()
    for p in parts:
        hit = space.hits(p.verts, p.faces, {p.name})
        for q in hit:
            pair = tuple(sorted((p.name, q)))
            (contacts if q in allowed[p.name] else unexpected).add(pair)
    missing = {t for p in parts for t in p.touches if t not in names}
    return bad_parts, sorted(unexpected), sorted(contacts), missing


# ---------------------------------------------------------------- scene objects and export

def make_model(name, parts, collection, center_xy=True):
    verts, faces, mat_idx, mats = [], [], [], []
    for p in parts:
        if p.mat not in mats:
            mats.append(p.mat)
        off = len(verts)
        verts += p.verts
        faces += [tuple(i + off for i in f) for f in p.faces]
        mat_idx += [mats.index(p.mat)] * len(p.faces)
    lo = Vector((min(v.x for v in verts), min(v.y for v in verts), min(v.z for v in verts)))
    hi = Vector((max(v.x for v in verts), max(v.y for v in verts), max(v.z for v in verts)))
    shift = Vector(((lo.x + hi.x) / 2 if center_xy else 0, (lo.y + hi.y) / 2 if center_xy else 0, lo.z))
    me = bpy.data.meshes.new(name + "_mesh")
    me.from_pydata([tuple(v - shift) for v in verts], [], faces)
    for m in mats:
        me.materials.append(material(m))
    me.polygons.foreach_set("material_index", mat_idx)
    corrected = me.validate(verbose=False)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    bm.to_mesh(me)
    bm.free()
    me.shade_smooth()
    me.set_sharp_from_angle(angle=math.radians(50))
    obj = bpy.data.objects.new("model", me)
    root = bpy.data.objects.new(name, None)
    root.empty_display_size = 0.05
    obj.parent = root
    collection.objects.link(root)
    collection.objects.link(obj)
    return root, obj, corrected, shift


def export_fbx(root, path):
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for c in root.children:
        c.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'}, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
                             add_leaf_bones=False, bake_space_transform=True, bake_anim=False, path_mode='STRIP')


def world_bounds(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


# ---------------------------------------------------------------- rendering

def setup_stage():
    scene = bpy.context.scene
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    scene.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in engines else 'BLENDER_EEVEE'
    try:
        scene.eevee.taa_render_samples = 48
    except AttributeError:
        pass
    scene.render.resolution_x = scene.render.resolution_y = 720
    scene.render.image_settings.file_format = 'PNG'
    scene.view_settings.view_transform = 'AgX'
    world = bpy.data.worlds.new("Stage")
    scene.world = world
    nt = node_tree(world)
    bg = next(n for n in nt.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (0.42, 0.45, 0.50, 1)
    bg.inputs[1].default_value = 0.7
    col = bpy.data.collections.new("Stage")
    scene.collection.children.link(col)
    # floor with a 5 cm grid, darker every 50 cm
    bpy.ops.mesh.primitive_plane_add(size=40)
    floor = bpy.context.active_object
    floor.name = "Floor"
    for c in floor.users_collection:
        c.objects.unlink(floor)
    col.objects.link(floor)
    fm = bpy.data.materials.new("Floor grid")
    nt = node_tree(fm)
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs["Roughness"].default_value = 0.9
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sep.inputs[0])

    def lines(cell, width):
        acc = None
        for axis in (0, 1):
            m1 = nt.nodes.new("ShaderNodeMath"); m1.operation = 'DIVIDE'; m1.inputs[1].default_value = cell
            nt.links.new(sep.outputs[axis], m1.inputs[0])
            fr = nt.nodes.new("ShaderNodeMath"); fr.operation = 'FRACT'
            nt.links.new(m1.outputs[0], fr.inputs[0])
            lt = nt.nodes.new("ShaderNodeMath"); lt.operation = 'LESS_THAN'; lt.inputs[1].default_value = width / cell
            nt.links.new(fr.outputs[0], lt.inputs[0])
            if acc is None:
                acc = lt
            else:
                mx = nt.nodes.new("ShaderNodeMath"); mx.operation = 'MAXIMUM'
                nt.links.new(acc.outputs[0], mx.inputs[0]); nt.links.new(lt.outputs[0], mx.inputs[1])
                acc = mx
        return acc

    fine, coarse = lines(0.05, 0.0012), lines(0.5, 0.004)
    mix1 = nt.nodes.new("ShaderNodeMix"); mix1.data_type = 'RGBA'
    mix1.inputs[6].default_value = (0.36, 0.36, 0.35, 1); mix1.inputs[7].default_value = (0.24, 0.24, 0.24, 1)
    nt.links.new(fine.outputs[0], mix1.inputs[0])
    mix2 = nt.nodes.new("ShaderNodeMix"); mix2.data_type = 'RGBA'
    mix2.inputs[7].default_value = (0.10, 0.10, 0.10, 1)
    nt.links.new(mix1.outputs[2], mix2.inputs[6]); nt.links.new(coarse.outputs[0], mix2.inputs[0])
    nt.links.new(mix2.outputs[2], bsdf.inputs["Base Color"])
    floor.data.materials.append(fm)
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy = 3.2
    sun.data.angle = math.radians(6)
    sun.rotation_euler = (math.radians(48), math.radians(8), math.radians(-35))
    col.objects.link(sun)
    fill = bpy.data.objects.new("Fill", bpy.data.lights.new("Fill", 'SUN'))
    fill.data.energy = 0.8
    fill.data.use_shadow = False
    fill.rotation_euler = (math.radians(60), 0, math.radians(150))
    col.objects.link(fill)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.clip_start, cam.data.clip_end = 0.002, 100
    col.objects.link(cam)
    scene.camera = cam
    return cam


def aim(cam, view, lo, hi, margin=1.3):
    c = (lo + hi) / 2
    size = hi - lo
    cd = cam.data
    if view == "34":
        cd.type = 'PERSP'
        cd.lens = 50
        d = Vector((0.78, -1.0, 0.72)).normalized()
        radius = size.length / 2
        fov = 2 * math.atan(cd.sensor_width / (2 * cd.lens))
        dist = radius / math.sin(fov / 2) * 1.05
        cam.location = c + d * dist
        cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        return
    cd.type = 'ORTHO'
    D = max(size) * 4 + 1
    if view == "front":
        cam.location, cam.rotation_euler, extent = c + Vector((0, -D, 0)), (math.pi / 2, 0, 0), max(size.x, size.z)
    elif view == "side":
        cam.location, cam.rotation_euler, extent = c + Vector((D, 0, 0)), (math.pi / 2, 0, math.pi / 2), max(size.y, size.z)
    else:
        cam.location, cam.rotation_euler, extent = c + Vector((0, 0, D)), (0, 0, 0), max(size.x, size.y)
    cd.ortho_scale = extent * margin


def render(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def contact_sheet(paths, out, cols=2, gap=6):
    import numpy as np
    imgs = [bpy.data.images.load(p) for p in paths]
    w, h = imgs[0].size
    arrs = []
    for im in imgs:
        a = np.empty(w * h * 4, np.float32)
        im.pixels.foreach_get(a)
        arrs.append(a.reshape(h, w, 4))
    rows = math.ceil(len(arrs) / cols)
    W, H = cols * w + (cols + 1) * gap, rows * h + (rows + 1) * gap
    sheet = np.empty((H, W, 4), np.float32)
    sheet[:] = (0.1, 0.1, 0.1, 1)
    for i, a in enumerate(arrs):
        r, c = divmod(i, cols)
        y0 = H - (r + 1) * (h + gap)
        x0 = gap + c * (w + gap)
        sheet[y0:y0 + h, x0:x0 + w] = a
    img = bpy.data.images.new("sheet", W, H, alpha=False)
    img.pixels.foreach_set(sheet.ravel())
    img.filepath_raw = out
    img.file_format = 'PNG'
    img.save()
    for im in imgs + [img]:
        bpy.data.images.remove(im)
    for p in paths:
        os.remove(p)


def label(text, loc, size, collection):
    cu = bpy.data.curves.new("label_" + text, 'FONT')
    cu.body = text
    cu.size = size
    cu.align_x = 'CENTER'
    ob = bpy.data.objects.new("label_" + text, cu)
    ob.location = loc
    m = bpy.data.materials.get("Label ink") or bpy.data.materials.new("Label ink")
    m.diffuse_color = (0.02, 0.02, 0.02, 1)
    nt = node_tree(m)
    b = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b:
        b.inputs["Base Color"].default_value = (0.02, 0.02, 0.02, 1)
    cu.materials.append(m)
    collection.objects.link(ob)
    return ob


# ---------------------------------------------------------------- main

def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(RENDERS, exist_ok=True)
    scene = bpy.context.scene
    builds = [
        ("Item_ration_dry", build_ration, True),
        ("Item_water_flask", lambda: build_flask("Cap cloth grey"), True),
        ("Item_water_flask_salt", lambda: build_flask("Cap cloth salt white"), True),
        ("Item_water_flask_fresh", lambda: build_flask("Cap cloth fresh blue"), True),
        ("Item_wild_greens", build_wild_greens, True),
        ("Forage_wild_greens_A", lambda: build_bush("A"), False),
        ("Forage_wild_greens_B", lambda: build_bush("B"), False),
        ("Forage_wild_greens_C", lambda: build_bush("C"), False),
    ]
    report, models = [], []
    failed = False
    for name, fn, center in builds:
        parts = fn()
        bad, unexpected, contacts, missing = check_model(parts)
        col = bpy.data.collections.new(name)
        scene.collection.children.link(col)
        root, obj, corrected, _ = make_model(name, parts, col, center)
        tris = len(obj.data.polygons)
        lo, hi = world_bounds([obj])
        size = hi - lo
        export_fbx(root, os.path.join(OUT, name + ".fbx"))
        mats = [m.name for m in obj.data.materials]
        ok = not bad and not unexpected and not corrected and not missing and tris <= TRI_BUDGET
        failed |= not ok
        report.append(f"{name}: {tris} tris, {size.x * 100:.1f} x {size.y * 100:.1f} x {size.z * 100:.1f} cm (x,y,z), "
                      f"{len(parts)} parts, {'OK' if ok else 'PROBLEMS'}")
        report.append(f"    materials: {', '.join(mats)}")
        for k, v in bad.items():
            report.append(f"    part {k}: {', '.join(v)}")
        for a, b in unexpected:
            report.append(f"    UNEXPECTED overlap: {a} x {b}")
        if missing:
            report.append(f"    touches names that do not exist: {sorted(missing)}")
        if corrected:
            report.append("    mesh.validate() had to correct the mesh")
        report.append(f"    intended contacts ({len(contacts)}): " + ", ".join(f"{a}/{b}" for a, b in contacts[:40])
                      + (" ..." if len(contacts) > 40 else ""))
        models.append((name, root, obj, col))
    print("\n".join(report))

    # reference items for scale
    ref = bpy.data.collections.new("Reference items")
    scene.collection.children.link(ref)
    refs = []
    for name in ("Item_medkit_small", "Item_herb"):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(REF_DIR, name + ".fbx"))
        new = [o for o in bpy.data.objects if o not in before]
        for o in new:
            for c in o.users_collection:
                c.objects.unlink(o)
            ref.objects.link(o)
        refs.append((name, next(o for o in new if o.parent is None), [o for o in new if o.type == 'MESH']))

    if RENDER:
        cam = setup_stage()
        for c in [m[3] for m in models] + [ref]:
            c.hide_render = True
        for name, root, obj, col in models:
            col.hide_render = False
            lo, hi = world_bounds([obj])
            shots = []
            for view in ("front", "side", "top", "34"):
                aim(cam, view, lo, hi)
                shots.append(os.path.join(RENDERS, f"_{name}_{view}.png"))
                render(shots[-1])
            contact_sheet(shots, os.path.join(RENDERS, name + ".png"))
            col.hide_render = True
        # side by side with the medkit and the herb
        labels = bpy.data.collections.new("Labels")
        scene.collection.children.link(labels)
        row = [(n, r, meshes) for n, r, meshes in refs]
        row += [(n, r, [o]) for n, r, o, _ in models if n.startswith("Item_")]
        x = 0.0
        for n, r, objs in row:
            lo, hi = world_bounds(objs)
            r.location.x += x - lo.x
            r.location.y = 0
            bpy.context.view_layer.update()
            lo2, hi2 = world_bounds(objs)
            label(n.replace("Item_", ""), ((lo2.x + hi2.x) / 2, -0.17, 0.0005), 0.022, labels)
            x = hi2.x + 0.06
        for c in [ref] + [m[3] for m in models if m[0].startswith("Item_")]:
            c.hide_render = False
        bpy.context.view_layer.update()
        objs = [o for _, _, os_ in row for o in os_]
        lo, hi = world_bounds(objs)
        labels.hide_render = True
        aim(cam, "front", lo, hi, margin=1.08)
        scene.render.resolution_x, scene.render.resolution_y = 1800, 520
        cam.data.ortho_scale = (hi.x - lo.x) * 1.08
        render(os.path.join(RENDERS, "compare_items_front.png"))
        labels.hide_render = False
        # 3/4 with the forage bushes behind
        bx = lo.x
        for n, r, o, c in models:
            if n.startswith("Forage_"):
                blo, bhi = world_bounds([o])
                r.location = (bx - blo.x, 0.75, 0)
                bx += (bhi.x - blo.x) + 0.15
                c.hide_render = False
                bpy.context.view_layer.update()
                blo, bhi = world_bounds([o])
                label(n.replace("Forage_", ""), ((blo.x + bhi.x) / 2, blo.y - 0.04, 0.0005), 0.03, labels)
        bpy.context.view_layer.update()
        allobjs = objs + [o for n, _, o, _ in models if n.startswith("Forage_")]
        lo, hi = world_bounds(allobjs)
        scene.render.resolution_x, scene.render.resolution_y = 1800, 1100
        c = (lo + hi) / 2
        cam.data.type = 'PERSP'
        cam.data.lens = 40
        d = Vector((0.25, -1.0, 0.75)).normalized()
        half_fov = math.atan(cam.data.sensor_width / (2 * cam.data.lens))
        cam.location = c + d * ((hi.x - lo.x) / 2 / math.tan(half_fov) * 1.45)
        cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        render(os.path.join(RENDERS, "compare_items_34.png"))
        scene.render.resolution_x = scene.render.resolution_y = 720

    with open(os.path.join(RENDERS, "report.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(report) + "\n")
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    verify_exports()
    if failed:
        print("SOME MODELS HAVE PROBLEMS, see renders/report.txt")


def verify_exports():
    """Read the FBX files back the way they were written and confirm size, triangles and the root/mesh layout."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    lines = []
    for fn in sorted(os.listdir(OUT)):
        if not fn.endswith(".fbx"):
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, fn))
        meshes = [o for o in bpy.data.objects if o.type == 'MESH']
        lo, hi = world_bounds(meshes)
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        roots = [f"{o.name}({o.type}, rot {tuple(round(a, 3) for a in o.rotation_euler)})" for o in bpy.data.objects if o.parent is None]
        lines.append(f"{fn}: {tris} tris, size {tuple(round(v, 4) for v in hi - lo)}, min {tuple(round(v, 4) for v in lo)}, roots {roots}")
    print("\n".join(["FBX read back:"] + lines))
    with open(os.path.join(RENDERS, "report.txt"), "a", encoding="utf-8") as f:
        f.write("\nFBX read back:\n" + "\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
