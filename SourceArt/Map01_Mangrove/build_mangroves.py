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
    ("Bark", (.155, .122, .095)), ("Dark roots", (.079, .057, .040)),
    ("Young stem", (.27, .25, .077)), ("Deep leaves", (.065, .164, .058)),
    ("Mid leaves", (.125, .265, .068)), ("New leaves", (.23, .38, .087)),
    ("Broken wood", (.39,.245,.128)), ("Pale bark", (.211,.183,.148)),
]
def write_palette():
    """Eight strips, tiled along the branch. Pad horizontal seams for mipmaps."""
    import numpy as np
    rng = np.random.default_rng(917)
    y, x = np.mgrid[0:1024,0:256].astype(float)
    x, y = (x-16)/224, 1-y/1024

    def noise(nx, ny, u=x):
        grid = rng.uniform(-1,1,(ny,nx))
        a,b = u*nx, y*ny
        i,j = np.floor(a).astype(int),np.floor(b).astype(int)
        a,b = a-i,b-j
        a,b = a*a*(3-2*a),b*b*(3-2*b)
        def row(k):
            return grid[k%ny,i%nx]*(1-a)+grid[k%ny,(i+1)%nx]*a
        return row(j)*(1-b)+row(j+1)*b

    diffuse, normals = [], []
    for slot, (_, color) in enumerate(PALETTE):
        base = 255*(1.055*np.array(color)**(1/2.4)-.055)
        h = np.zeros_like(x)
        rgb = np.broadcast_to(base,(*x.shape,3)).copy()
        if slot in (0,1,2,7):
            warp = x+.023*noise(6,7)+.005*noise(16,34)
            coarse = noise(27,9,warp)
            fine = noise(97,48,warp)
            grit = noise(217,390)
            splits = np.clip((-.39-noise(66,13,warp)-.19*fine)*4,0,1)
            patches = noise(7,15)+.46*noise(21,54)+.23*noise(85,193)
            lichen = np.clip((patches-.35)*3.6,0,1)
            scale = [1,.76,.48,0,0,0,0,.65][slot]
            h = scale*(.39*coarse+.19*fine+.075*grit-.54*splits+.09*lichen)
            rgb *= (1+.55*h+.12*patches+.08*grit)[...,None]
            if slot != 2:
                rgb += lichen[...,None]*np.array((26,35,36))*(.45 if slot==1 else 1)
        elif slot == 6:
            radius = np.hypot(x-.48,y-.52)+.013*noise(8,9)
            h = .12*np.sin(radius*165)+.09*noise(95,127)
            rgb *= (1+h-.22*np.clip((radius-.40)*18,0,1))[...,None]
        normal = np.stack(((np.roll(h,1,1)-np.roll(h,-1,1))*1.25,
                           (np.roll(h,-1,0)-np.roll(h,1,0))*2.1,np.ones_like(x)),axis=2)
        normal /= np.linalg.norm(normal,axis=2)[...,None]
        diffuse.append(rgb)
        normals.append(127.5*(normal+1))

    def chunk(tag, data):
        return pack(">I",len(data))+tag+data+pack(">I",crc32(tag+data))
    for name, strips in (("MangrovePalette",diffuse),("MangroveRelief",normals)):
        pixels = np.clip(np.concatenate(strips,axis=1).round(),0,255).astype("uint8")
        png = bytes.fromhex("89504e470d0a1a0a")
        png += chunk(b"IHDR",pack(">IIBBBBB",2048,1024,8,2,0,0,0))
        png += chunk(b"IDAT",compress(b"".join(bytes(1)+row.tobytes() for row in pixels)))
        (EXPORT/(name+".png")).write_bytes(png+chunk(b"IEND",b""))


write_palette()
material = bpy.data.materials.new("Intertidal bark and foliage")
material.use_nodes = True
nodes, links = material.node_tree.nodes, material.node_tree.links
shader = nodes.get("Principled BSDF")
shader.inputs["Roughness"].default_value = .84
for name in ("MangrovePalette","MangroveRelief"):
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(str(EXPORT/(name+".png")))
    if name == "MangroveRelief":
        tex.image.colorspace_settings.name = "Non-Color"
        bump = nodes.new("ShaderNodeNormalMap")
        links.new(tex.outputs[0],bump.inputs["Color"])
        links.new(bump.outputs[0],shader.inputs["Normal"])
    else:
        links.new(tex.outputs[0],shader.inputs["Base Color"])
    tex.image.pack()


class Plant:
    def __init__(self, seed):
        self.rng = Random(seed)
        self.uv = {}
        self.standing = seed in (71,87,33)
        self.vertices, self.faces, self.slots = [], [], []

    def face(self, indices, slot):
        self.faces.append(indices)
        self.slots.append(slot)

    def tube(self, points, radii, slot, sides=6, broken=False):
        start = len(self.vertices)
        points = list(map(Vector, points))
        # Transport the cross section around bends without flips in the grain.
        u = None
        length = (start*.317)%1
        for i, (p, radius) in enumerate(zip(points, radii)):
            direction = (points[min(i+1,len(points)-1)]-points[max(0,i-1)]).normalized()
            # Keep the existing prop-root and frond envelopes at rescue posts.
            preserve = self.standing and slot in (1,2)
            if u is None or preserve:
                guide = Vector((1,0,0)) if abs(direction.x)<.85 else Vector((0,0,1))
                u = direction.cross(guide).normalized()
            else:
                u = (u-direction*u.dot(direction)).normalized()
            v = direction.cross(u)
            for j in range(sides):
                a = j*2*pi/sides
                r = radius if preserve else radius*(1+.046*sin(5*a+i*.43)+.031*cos(3*a-i*.37))
                chip = .34*radius*sin(j*12.1+j*j) if broken and i in (0,len(points)-1) else 0
                self.vertices.append(p+direction*chip+r*(u*cos(a)+v*sin(a)))
            if i:
                end = length+(p-points[i-1]).length/max(.85,14*max(radii))
                for j in range(sides):
                    a = start+(i-1)*sides+j
                    b = start+(i-1)*sides+(j+1)%sides
                    lo,hi = [(slot+.0625+.875*k/sides)/8 for k in (j,j+1)]
                    self.uv[len(self.faces)] = ((lo,length),(hi,length),(hi,end),(lo,end))
                    self.face((a,b,b+sides,a+sides),slot)
                length = end
        for offset,indices in ((start,range(sides-1,-1,-1)),(len(self.vertices)-sides,range(sides))):
            cap = 6 if broken else slot
            self.uv[len(self.faces)] = [((cap+.5+.42*cos(j*2*pi/sides))/8,
                                          .5+.48*sin(j*2*pi/sides)) for j in indices]
            self.face(tuple(offset+j for j in indices),cap)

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
        mesh.materials.append(material)
        for poly, slot in zip(mesh.polygons, self.slots):
            coords = self.uv.get(poly.index)
            for j,i in enumerate(poly.loop_indices):
                palette_uv.data[i].uv = coords[j] if coords else ((slot+.5)/8, .5)
            poly.use_smooth = slot in (0, 1, 2, 7)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.export_scene.fbx(filepath=str(EXPORT / (name+".fbx")), use_selection=True,
                                 axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
                                 bake_space_transform=True, apply_scale_options="FBX_SCALE_UNITS")
        return obj


def tree(seed, sonneratia, detail):
    p = Plant(seed)
    rng = p.rng
    height = 6.4 if sonneratia else 8.2
    p.tube([(0,0,-.30), (0,0,.7), (.13,.04,height*.49), (-.19,.06,height*.83),
            (.08,.17,height)], [.28,.24,.17,.09,.023], 7 if sonneratia else 0, 17 if detail else 9)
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
                p.tube([(x*.33,y*.33,h*.69),(x*.69-y*.25,y*.69+x*.25,h*.22),
                        (x*.93-y*.32,y*.93+x*.32,-.28)], [.060,.041,.014], 1, 5)
    crowns = []
    for i in range(9):
        a = i*2.39996
        z = height*(.44+.045*i)
        reach = rng.uniform(1.02,1.52)*(1.35 if sonneratia else 1)
        x, y = cos(a)*reach, sin(a)*reach
        tip = (x,y,z+rng.uniform(.95,1.57))
        t = max(0,(z/height-.49)/.34)
        p.tube([(.13-.32*t,.04+.02*t,z),(x*.47,y*.47,z+.42),tip],
               [.096,.058,.014], 7 if sonneratia else 0)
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


def root_mat(seed):
    p = Plant(seed)
    rng = p.rng
    for i in range(7):
        a = i*2.39996+rng.uniform(-.4,.4)
        reach = rng.uniform(1.85,3.28)
        turn = rng.uniform(-.45,.45)
        path = []
        for t,z in zip((0,.22,.42,.64,.82,1),(.32,.14,.05,.086,.012,-.09)):
            angle = a+turn*t+.12*sin(t*9+i)
            path.append(Vector((reach*t*cos(angle),reach*t*sin(angle),z*rng.uniform(.65,1.24))))
        p.tube(path,[.085,.074,.054,.044,.029,.009],1,6)
        for j in (2,3):
            tip = path[j]+Vector((cos(a+j*2.58),sin(a+j*2.58),-.16))
            p.tube([path[j],path[j].lerp(tip,.47)+Vector((.09,-.04,.062)),tip],[.037,.024,.008],1,5)
    return p


def fallen(seed):
    p = Plant(seed)
    rng = p.rng
    length = rng.uniform(4.4,6.8)
    path = [Vector(((i/8-.5)*length,.18*sin(i*.84+seed),.082+.035*sin(i*.75))) for i in range(9)]
    p.tube(path,[.178-i*.013 for i in range(9)],0,13,broken=True)
    for i in (1,3,5,6,7):
        stem = path[i]
        side = rng.choice((-1,1))
        span = rng.uniform(.45,1.35)
        elbow = stem+Vector((.32,side*span*.44,.105))
        tip = stem+Vector((rng.uniform(.45,1.19),side*span,-.074))
        p.tube([stem,elbow,tip],[.082,.047,.022],0,7,broken=True)
        p.tube([elbow,elbow+Vector((.39,side*.07,.035)),elbow+Vector((.77,-side*.17,-.18))],
               [.03,.023,.011],1,5,broken=True)
    return p


for i in range(3):
    root_mat(893+i).finish("RootMat"+str(i)).location = (i*8,-7,0)
    fallen(582+i).finish("Driftwood"+str(i)).location = (i*8,-12,0)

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

