"""Build the Map 1 rooftop shelter with Blender.

Run with Blender --background --python build_command_roof.py
Add -- --preview path.png to render the model with a context mock-up.
"""
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector


HERE = Path(__file__).resolve().parent
ENV = HERE.parents[1] / "Assets/_Project/Art/Environment"
EXPORT = ENV / "CommandRoofOutpost"
MODEL = "CommandRoofOutpost"
RNG = random.Random(2517)


def material(name, base, texture=None, roughness=.87):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*base, 1)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    shader = nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*base, 1)
    shader.inputs["Roughness"].default_value = roughness
    if texture:
        image = nodes.new("ShaderNodeTexImage")
        image.image = bpy.data.images.load(str(ENV / texture), check_existing=True)
        mat.node_tree.links.new(image.outputs["Color"], shader.inputs["Base Color"])
        luminance = nodes.new("ShaderNodeRGBToBW")
        bump = nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = .31
        bump.inputs["Distance"].default_value = .04
        mat.node_tree.links.new(image.outputs["Color"], luminance.inputs["Color"])
        mat.node_tree.links.new(luminance.outputs[0], bump.inputs["Height"])
        mat.node_tree.links.new(bump.outputs[0], shader.inputs["Normal"])
    return mat


class Surface:
    def __init__(self, name, materials):
        self.name = name
        self.materials = materials
        self.vertices = []
        self.faces = []
        self.uv = []
        self.material_ids = []

    def face(self, vertices, uv, mat):
        start = len(self.vertices)
        self.vertices.extend(vertices)
        self.faces.append(tuple(range(start, len(self.vertices))))
        self.uv.extend(uv)
        self.material_ids.append(mat)

    def pole(self, start, end, radius, mat, tip=.9, sides=8):
        axis = Vector(end) - Vector(start)
        along = axis.normalized()
        across = along.cross(Vector((0, 1, 0)) if abs(along.y) < .9 else Vector((0, 0, 1))).normalized()
        normal = along.cross(across)
        radii = [radius * RNG.uniform(.85, 1.15) for _ in range(sides)]
        rings = []
        for t, taper in ((0, 1), (.5, (1 + tip) / 2), (1, tip)):
            center = Vector(start) + axis * t
            rings.append([center + radii[i] * taper * (across * math.cos(a) + normal * math.sin(a))
                          for i in range(sides) for a in [i * math.tau / sides]])
        v = axis.length / 1.6
        for level in range(2):
            for i in range(sides):
                j = (i + 1) % sides
                self.face([rings[level][i], rings[level][j], rings[level + 1][j], rings[level + 1][i]],
                          [(i / sides, level * v / 2), ((i + 1) / sides, level * v / 2),
                           ((i + 1) / sides, (level + 1) * v / 2), (i / sides, (level + 1) * v / 2)], mat)
        self.face(list(reversed(rings[0])), [(p.x, p.y) for p in rings[0]], mat)
        self.face(rings[-1], [(p.x, p.y) for p in rings[-1]], mat)

    def build(self):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        for mat in self.materials:
            mesh.materials.append(mat)
        uv = mesh.uv_layers.new(name="Surface")
        for i, point in enumerate(self.uv):
            uv.data[i].uv = point
        for poly, mat in zip(mesh.polygons, self.material_ids):
            poly.material_index = mat
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        return obj


def point(x, t, side, length, half_width, ridge, eave, z=0):
    y = side * (half_width * t + .04 * math.sin(x * 3.7 + side) * t)
    h = ridge - (ridge - eave) * t ** .88
    h += (.069 * (x / (length / 2)) ** 2 - .026 * math.cos(x * 1.7)) * (1 - t * .7)
    return (x, y, h + z)


def palm_roof(sheets, fringe, length, width, ridge, eave):
    for side in (-1, 1):
        rows, panels = 8, 39
        # A first continuous layer supports the coarse palm bundles above it.
        for span in range(22):
            x0 = (span / 22 - .5) * length
            x1 = ((span + 1) / 22 - .5) * length
            for course in range(6):
                t0, t1 = course * .169, (course + 1) * .169
                vertices = [point(x, t, side, length, width, ridge, eave, -.058)
                            for x, t in ((x0, t0), (x1, t0), (x1, t1), (x0, t1))]
                uv = [(x0 * .46, t0 * 2.1), (x1 * .46, t0 * 2.1),
                      (x1 * .46, t1 * 2.1), (x0 * .46, t1 * 2.1)]
                sheets.face(vertices if side == 1 else vertices[::-1], uv if side == 1 else uv[::-1], 0)
        for row in range(rows - 1, -1, -1):
            t0 = row / rows
            t1 = min(1.045, (row + 1.28) / rows)
            for panel in range(panels):
                x = (panel / panels - .5) * length
                step = length / panels
                x += RNG.uniform(-.032, .032)
                end = t1 + RNG.uniform(-.023, .022) * (.55 if row < rows - 1 else 1)
                lift = .02 + .015 * (rows - row) + RNG.uniform(0, .019)
                a = point(x, t0, side, length, width, ridge, eave, lift)
                b = point(x + step * 1.19, t0, side, length, width, ridge, eave, lift)
                c = point(x + step * RNG.uniform(.84, 1.23), end, side, length, width, ridge, eave, lift - .025)
                d = point(x + RNG.uniform(-.032, .035), end, side, length, width, ridge, eave, lift - .038)
                patch = math.sin(x * 1.46 + t0 * 4.8) + .48 * math.sin(x * 4.3 - t0 * 3.7)
                mat = 1 if patch > 1.07 else 2 if patch < -1.18 else 0
                if side == 1:
                    sheets.face([a, b, c, d], [(0, 0), (.49, 0), (.49, .79), (0, .79)], mat)
                else:
                    sheets.face([d, c, b, a], [(0, .79), (.49, .79), (.49, 0), (0, 0)], mat)

                for _ in range(5 if row == rows - 1 else 2):
                    px = x + step * RNG.random()
                    w = RNG.uniform(.018, .05)
                    bend = RNG.uniform(-.065, .058)
                    t = end + RNG.uniform(-.026, .025)
                    reach = RNG.uniform(.023, .085) * (1.25 if row == rows - 1 else .7)
                    base = point(px, t - .06, side, length, width, ridge, eave, lift + .011)
                    shoulder = point(px + bend * .4, t, side, length, width, ridge, eave, lift - .010)
                    tip = point(px + bend, t + reach, side, length, width, ridge, eave, lift - RNG.uniform(.025, .11))
                    fringe.face([base, (base[0] + w, base[1], base[2]),
                                 (shoulder[0] + w * .7, shoulder[1], shoulder[2]), shoulder],
                                [(.11, .15), (.24, .15), (.24, .59), (.11, .59)], mat)
                    fringe.face([shoulder, (shoulder[0] + w * .7, shoulder[1], shoulder[2]), tip],
                                [(.11, .59), (.24, .59), (.16, 1)], mat)

    for i in range(72):
        x = -length / 2 + length * i / 72
        step = length / 68
        crown = ridge + .185 + .027 * math.sin(x * 2.6)
        for side in (-1, 1):
            s = side * RNG.uniform(.25, .39)
            sheets.face([(x, 0, crown), (x + step, 0, crown - .011),
                         (x + step, s, crown - .19), (x - .025, s, crown - .18)],
                        [(0, 0), (.46, 0), (.46, .75), (0, .75)], 0 if i % 8 else 2)


def pole_floor():
    bark_root = "Map1_ArtRefresh_v1/Textures/"
    bark = material("MR_BarkBrown", (.21, .16, .112), bark_root + "bark_brown_02_diff_2k.jpg")
    nodes = bark.node_tree.nodes
    normal_texture = nodes.new("ShaderNodeTexImage")
    normal_texture.image = bpy.data.images.load(str(ENV / bark_root / "bark_brown_02_nor_gl_2k.png"), check_existing=True)
    normal_texture.image.colorspace_settings.name = "Non-Color"
    normals = nodes.new("ShaderNodeNormalMap")
    normals.inputs["Strength"].default_value = .68
    bark.node_tree.links.new(normal_texture.outputs["Color"], normals.inputs["Color"])
    bark.node_tree.links.new(normals.outputs[0], nodes.get("Principled BSDF").inputs["Normal"])
    endgrain = material("RG_EndgrainRepair", (.30, .207, .116),
                        "ResistanceGarrison_v2/Textures/RG_EndgrainRepair_BaseColor.png")
    floor = Surface("Fitted roundwood floor", [bark, endgrain])
    start = -4.93
    while start < 4.89:
        width = min(RNG.uniform(.138, .211), 4.93 - start)
        middle = start + width / 2
        front = -2.37 + RNG.uniform(-.048, .042)
        rear = 2.14 + RNG.uniform(-.025, .054)
        crown = RNG.uniform(.009, .021)
        phase = RNG.random()
        offsets = (front, front + 1.34, rear - 1.49, rear)
        rings = []
        for row, y in enumerate(offsets):
            offset = math.sin(phase * 20 + row) * .008
            rings.append([(middle + offset + width * .497 * math.cos(t * math.tau / 12), y,
                           crown - .043 + .043 * math.sin(t * math.tau / 12))
                          for t in range(12)])
        for row in range(len(rings) - 1):
            for t in range(12):
                nxt = (t + 1) % 12
                v0 = (offsets[row] - front) / 1.65 + phase
                v1 = (offsets[row + 1] - front) / 1.65 + phase
                floor.face([rings[row][t], rings[row + 1][t], rings[row + 1][nxt], rings[row][nxt]],
                           [(t / 12, v0), (t / 12, v1), ((t + 1) / 12, v1), ((t + 1) / 12, v0)], 0)
        for i, face in enumerate((rings[0], rings[-1][::-1])):
            floor.face(face, [(.5 + (x - middle) * 4 + (phase - .5) * .19, .5 + z * 5 + i * .09)
                              for x, _, z in face], 1)
        start += width + RNG.uniform(.001, .006)
    return floor.build()


def model():
    materials = "ResistancePalmRoof_Demo/Textures/"
    timber = material("RG_WeatheredTimber", (.13, .083, .044),
                      "ResistanceGarrison_v2/Textures/RG_WeatheredTimber_BaseColor.png")
    bamboo = material("RG_RoofBamboo", (.19, .12, .056), materials + "RG_RoofBamboo_BaseColor.png")
    palm = [material("RG_" + name, color, materials + "RG_" + name + "_BaseColor.png")
            for name, color in [("PalmOld", (.21, .13, .07)), ("PalmDry", (.32, .22, .11)),
                                ("PalmRepair", (.24, .16, .08))]]
    structure = Surface("Posts, bamboo rafters and woven screens", [timber, bamboo])
    roof = Surface("Overlapping palm thatch", palm)
    fringe = Surface("Loose palm tips", palm)
    for x in (-4.7, -1.55, 1.55, 4.7):
        for y in (-2.08, 2.08):
            post = (x + RNG.uniform(-.085, .085), y + RNG.uniform(-.07, .07), 2.25)
            structure.pole((x, y, -.07), post, .103, 0, tip=.73)
            structure.pole((x, y, 1.52), (x + (.58 if x < 0 else -.58), y, 2.17), .043, 0, sides=6)
            for k in range(4):
                structure.pole((x-.112, y-.113, 2.08 + .022*k), (x+.113, y-.113, 2.085 + .022*k), .011, 1, sides=5)
        structure.pole((x, 0, 3.47), (x, -2.9, 2.02), .062, 1, sides=7)
        structure.pole((x, 0, 3.47), (x, 2.9, 2.02), .062, 1, sides=7)
        structure.pole((x, -2.2, 2.16), (x, 2.2, 2.16), .067, 0, sides=7)
    structure.pole((-5.2, 0, 3.47), (5.2, 0, 3.51), .097, 0)
    for y in (-2.1, 2.1):
        structure.pole((-5.11, y, 2.19), (5.09, y, 2.21), .083, 0)
    for i in range(1, 19):
        x = -5.24 + i * .55
        for side in (-1, 1):
            structure.pole((x, 0, 3.43), (x, side * 2.9, 2.03), .032, 1, sides=6)
    # Rear screen and a partial end screen leave a shaded, open front under the eaves.
    for a, b in [((-4.72, 2.12), (4.68, 2.12)), ((-4.66, -.37), (-4.66, 2.12))]:
        length = math.dist(a, b)
        count = round(length / .12)
        for i in range(count + 1):
            t = i / count
            x, y = (a[k] + (b[k] - a[k]) * t for k in range(2))
            structure.pole((x, y, RNG.uniform(.18, .27)), (x, y, RNG.uniform(1.6, 1.72)),
                           RNG.uniform(.026, .044), i % 5 != 0, sides=5)
        for z in (.24, .95, 1.66):
            structure.pole((*a, z), (*b, z), .044, 0, sides=7)
    palm_roof(roof, fringe, 10.9, 2.99, 3.5, 1.96)
    return [structure.build(), roof.build(), fringe.build(), pole_floor()]


def preview(filepath):
    soil = material("Preview wet earth", (.071, .057, .032))
    timber = bpy.data.materials["RG_WeatheredTimber"]
    # Context geometry is made after exporting and saving the standalone source model.
    context = Surface("Illustrative roof bank and opening", [soil, timber])
    context.face([(-32,-7,-.14),(32,-7,-.14),(32,30,-.14),(-32,30,-.14)],
                 [(0,0),(1,0),(1,1),(0,1)], 0)
    context.face([(-8,-7,-1.93),(8,-7,-1.93),(8,-7,-.14),(-8,-7,-.14)],
                 [(0,0),(1,0),(1,1),(0,1)], 0)
    for x in (-4, -1.45):
        context.pole((x, -7.05, -1.93),(x, -7.05, -.12),.13,1)
    context.pole((-4,-7.05,-.26),(-1.45,-7.05,-.26),.18,1)
    context.build()
    bpy.ops.mesh.primitive_plane_add(size=95, location=(0, 0, -1.96))
    bpy.context.object.data.materials.append(soil)
    for i in range(38):
        x, y = RNG.uniform(-17, 17), RNG.uniform(4.1, 25)
        trees = Surface("Mangrove backdrop", [timber])
        trees.pole((x,y,-.17),(x + RNG.uniform(-1,1),y + .8,RNG.uniform(8,13)),RNG.uniform(.12,.25),0,tip=.63)
        if i % 2 == 0:
            trees.pole((x,y,.73),(x+RNG.uniform(-1.1,1.1),y-.6,-.17),.096,0,tip=.45)
        trees.build()
    bpy.ops.object.camera_add(location=(10.8,-17.4,6.5))
    cam = bpy.context.object
    cam.rotation_euler = (Vector((0,-.85,1.28)) - cam.location).to_track_quat("-Z","Y").to_euler()
    cam.data.lens = 41
    scene = bpy.context.scene
    scene.camera = cam
    bpy.ops.object.light_add(type="AREA", location=(-5,-5,10))
    light = bpy.context.object
    light.rotation_euler = (Vector((0,0,1)) - light.location).to_track_quat("-Z","Y").to_euler()
    light.data.energy = 1900
    light.data.shape = "DISK"
    light.data.size = 7.5
    bpy.ops.object.light_add(type="SUN", rotation=(.39, -.59, -.92))
    bpy.context.object.data.energy = 1.65
    bpy.context.object.data.angle = .20
    bpy.context.object.data.color = (1,.88,.68)
    scene.world = bpy.data.worlds.new("Mangrove daylight")
    scene.world.use_nodes = True
    sky = scene.world.node_tree.nodes.get("Background")
    sky.inputs["Color"].default_value = (.36,.43,.39,1)
    sky.inputs["Strength"].default_value = .52
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 22
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1180
    scene.render.resolution_y = 770
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(filepath)
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.preferences.filepaths.save_version = 0
    objects = model()
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    EXPORT.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(EXPORT / (MODEL + ".fbx")), use_selection=True,
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_anim=False)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / (MODEL + ".blend")), compress=True)
    if "--preview" in sys.argv:
        preview(Path(sys.argv[sys.argv.index("--preview") + 1]).resolve())


if __name__ == "__main__":
    main()
