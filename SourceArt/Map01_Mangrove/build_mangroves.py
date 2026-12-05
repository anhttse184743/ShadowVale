"""Build the three Map 1 mangroves in Blender and export Unity FBX meshes."""
from math import cos, pi, sin, sqrt
from pathlib import Path
from random import Random
from struct import pack
from zlib import compress, crc32

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
SOURCE = Path(__file__).parent
LEAF_AREA_SCALE = sqrt(1.15)
EXPORT = ROOT / "Assets/_Project/Art/Environment/Map01_Mangrove"
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

PALETTE = [
    ("Bark", (.16, .104, .066)), ("Dark roots", (.079, .057, .040)),
    ("Young stem", (.27, .25, .077)), ("Deep leaves", (.065, .164, .058)),
    ("Mid leaves", (.125, .265, .068)), ("New leaves", (.23, .38, .087)),
    ("Fruit", (.25, .105, .049)),
]
def write_palette():
    def srgb(c):
        return round(255 * (1.055*c**(1/2.4)-.055))

    def chunk(tag, data):
        return pack(">I", len(data)) + tag + data + pack(">I", crc32(tag + data))

    colors = [bytes(map(srgb, color)) * 8 for _, color in PALETTE + [PALETTE[-1]]]
    pixels = (bytes([0]) + b"".join(colors)) * 8
    png = bytes.fromhex("89504e470d0a1a0a")
    png += chunk(b"IHDR", pack(">IIBBBBB", 64, 8, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", compress(pixels)) + chunk(b"IEND", b"")
    (EXPORT / "MangrovePalette.png").write_bytes(png)


write_palette()
materials = []
for name, color in PALETTE:
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1)
    materials.append(material)


class Plant:
    def __init__(self, seed):
        self.rng = Random(seed)
        self.vertices, self.faces, self.slots = [], [], []

    def face(self, indices, slot):
        self.faces.append(indices)
        self.slots.append(slot)

    def tube(self, points, radii, slot, sides=6):
        start = len(self.vertices)
        points = list(map(Vector, points))
        for i, (p, radius) in enumerate(zip(points, radii)):
            direction = (points[min(i + 1, len(points)-1)] - points[max(0, i-1)]).normalized()
            guide = Vector((1, 0, 0)) if abs(direction.x) < .85 else Vector((0, 0, 1))
            u = direction.cross(guide).normalized()
            v = direction.cross(u)
            for side in range(sides):
                angle = side * 2*pi/sides
                self.vertices.append(p + radius*(u*cos(angle) + v*sin(angle)))
            if i:
                for j in range(sides):
                    a = start+(i-1)*sides+j
                    b = start+(i-1)*sides+(j+1)%sides
                    self.face((a, b, b+sides, a+sides), slot)
        self.face(tuple(range(start+sides-1, start-1, -1)), slot)
        end = len(self.vertices)-sides
        self.face(tuple(range(end, end+sides)), slot)

    def blade(self, origin, tip, width, slot, twist=0):
        origin, tip = Vector(origin), Vector(tip)
        direction = tip-origin
        across = direction.cross(Vector((0, 0, 1))).normalized()
        up = across.cross(direction).normalized()
        across = across*cos(twist) + up*sin(twist)
        mid = origin+direction*.51
        k = len(self.vertices)
        # Uniform scaling about the blade center changes its area without moving
        # the branch, root, or sampled leaf position in the crown.
        leaf = (origin, mid-across*width, tip, mid+across*width, mid+up*width*.21)
        self.vertices.extend(mid + (point-mid)*LEAF_AREA_SCALE for point in leaf)
        for a, b in ((0,1),(1,2),(2,3),(3,0)):
            self.face((k+a,k+b,k+4), slot)

    def foliage(self, center, spread, count):
        rng = self.rng
        for _ in range(count):
            a = rng.uniform(0, 2*pi)
            r = spread*rng.random()**.5
            x, y, z = center
            p = Vector((x+r*cos(a), y+r*sin(a), z+rng.uniform(-.52,.52)*spread))
            d = rng.uniform(0, 2*pi)
            length = rng.uniform(.26,.56)*spread
            self.blade(p, p+Vector((cos(d)*length,sin(d)*length,rng.uniform(-.24,.24)*spread)),
                       length*rng.uniform(.20,.34), rng.choices((3,4,5),(4,6,2))[0], rng.uniform(-.85,.85))

    def finish(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        palette_uv = mesh.uv_layers.new(name="Palette")
        mesh.materials.append(materials[0])
        for poly, slot in zip(mesh.polygons, self.slots):
            for i in poly.loop_indices:
                palette_uv.data[i].uv = ((slot+.5)/8, .5)
            poly.use_smooth = slot in (0, 1, 2)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.export_scene.fbx(filepath=str(EXPORT / (name+".fbx")), use_selection=True,
                                 axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
                                 bake_space_transform=True, apply_scale_options="FBX_SCALE_UNITS")
        for material in materials[1:]:
            mesh.materials.append(material)
        for poly, slot in zip(mesh.polygons, self.slots):
            poly.material_index = slot
        return obj


def tree(seed, sonneratia, detail):
    p = Plant(seed)
    rng = p.rng
    height = 6.4 if sonneratia else 8.2
    p.tube([(0,0,-.30), (0,0,.7), (.13,.04,height*.49), (-.19,.06,height*.83),
            (.08,.17,height)], [.28,.24,.17,.09,.023], 0, 9)
    if sonneratia:
        for i in range(37 if detail else 12):
            a = i*2.39996
            r = rng.uniform(.64,2.35)
            x, y = r*cos(a), r*sin(a)
            h = rng.uniform(.19,.58)
            p.tube([(x,y,-.23),(x,y,h*.6),(x+.04,y,h)], [h*.12,h*.075,.012], 1, 4)
    else:
        for i in range(10 if detail else 7):
            a = i*2*pi/(10 if detail else 7)+rng.uniform(-.15,.15)
            r, h = rng.uniform(1.23,2.28), rng.uniform(.91,2.13)
            x, y = r*cos(a), r*sin(a)
            p.tube([(0,0,h),(x*.33,y*.33,h*.69),(x*.72,y*.72,h*.29),(x,y,-.37)],
                   [.123,.092,.058,.021], 1)
            if detail:
                p.tube([(x*.37,y*.37,h*.57),(x*.69-y*.25,y*.69+x*.25,h*.22),
                        (x*.93-y*.32,y*.93+x*.32,-.28)], [.060,.041,.014], 1, 5)
    crowns = []
    for i in range(9):
        a = i*2.39996
        z = height*(.44+.045*i)
        reach = rng.uniform(1.02,1.52)*(1.35 if sonneratia else 1)
        x, y = cos(a)*reach, sin(a)*reach
        tip = (x,y,z+rng.uniform(.95,1.57))
        p.tube([(0,0,z),(x*.47,y*.47,z+.42),tip], [.096,.058,.014], 0)
        crowns.append((tip, rng.uniform(.91,1.24)*(1.26 if sonneratia else 1)))
    crowns.append(((.08,.17,height), 1.09))
    for center, spread in crowns:
        p.foliage(center, spread, 79 if detail else 21)
    return p


def palm(seed, detail):
    p = Plant(seed)
    rng = p.rng
    count = 10 if detail else 8
    for i in range(count):
        a = i*2*pi/count+rng.uniform(-.25,.25)
        direction = Vector((cos(a),sin(a),0))
        across = Vector((-sin(a),cos(a),0))
        reach, height = rng.uniform(1.65,2.68), rng.uniform(1.75,3.18)

        def rib(t):
            return direction*(.13+reach*t**1.48)+Vector((0,0,.06+height*(sin(2.10*t))))

        p.tube([rib(t/8) for t in range(9)], [.075*(1-t/9)**1.4+.006 for t in range(9)], 2, 5)
        pairs = 17 if detail else 9
        for j in range(pairs):
            t = .21+.76*j/pairs
            pos = rib(t)
            length = (.65*sin(pi*(t-.09))+.10)*rng.uniform(.81,1.14)
            for sign in (-1,1):
                p.blade(pos, pos+(across*sign + direction*.66 + Vector((0,0,-.29)))*length,
                        length*.14, rng.choice((3,4,4,5)), sign*.43)
    for i in range(8):
        a = i*2.39996
        x, y = .24*cos(a), .24*sin(a)
        p.tube([(x*.7,y*.7,-.25),(x,y,.38),(x*1.44,y*1.44,.73)], [.11,.095,.044], 1)
    return p


def distant():
    p = Plant(71)
    p.tube([(0,0,-.15),(.06,0,3.7),(-.08,0,6.5)], [.26,.17,.06], 0, 5)
    for a in range(4):
        angle = a*pi/2
        x, y = cos(angle), sin(angle)
        p.tube([(0,0,1.1),(x*.7,y*.7,.48),(x*1.36,y*1.36,-.21)], [.09,.06,.02], 1, 4)
    for i, (x, y, z, radius) in enumerate(((0,0,7,1.8),(-1.23,.3,6.3,1.52),(.51,-1,6.25,1.6),(.9,1.1,6.52,1.46))):
        p.tube([(x,y,z-.64),(x,y,z),(x,y,z+.73)], [.28,radius,.17], 3+i%3, 7)
    return p


objects = []
for name, builder in (("Duoc", lambda d: tree(71, False, d)),
                      ("Ban", lambda d: tree(87, True, d)), ("DuaNuoc", lambda d: palm(33, d))):
    for detail, suffix in ((True, ""), (False, "_LOD")):
        obj = builder(detail).finish(name+suffix)
        obj.location.x = len(objects)*6
        obj.hide_set(not detail)
        objects.append(obj)
horizon = distant().finish("Duoc_Horizon")
horizon.location.x = len(objects)*6
horizon.hide_set(True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "Mangroves.blend"))

