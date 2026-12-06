"""Build the decorative Map 1 kitchen using Blender.

Run Blender in background mode with --python build_kitchen.py.
Pass -- --preview path.png for a close-up render.
"""
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE))
from build_command_roof import ENV, EXPORT, Surface, material

RNG = random.Random(1966)
MODEL = "CommandRoofKitchen"


def clay_texture():
    size = 512
    rng = np.random.default_rng(711)
    grain = np.zeros((size, size))
    for frequency, strength in ((5, .16), (17, .14), (51, .08), (137, .045), (512, .038)):
        samples = rng.random((frequency, frequency))
        coords = np.arange(size) * frequency / size
        lo = coords.astype(int)
        hi = (lo + 1) % frequency
        weight = coords - lo
        weight = weight * weight * (3 - 2 * weight)
        along = samples[:, lo] * (1 - weight) + samples[:, hi] * weight
        field = along[lo] * (1 - weight[:, None]) + along[hi] * weight[:, None]
        grain += (field - .5) * strength
    rings = .024 * np.sin(np.arange(size)[:, None] * .33 + grain * 4)
    flecks = np.where(rng.random((size, size)) > .982, .071, 0)
    values = np.clip(.69 + grain + rings - flecks, 0, 1)
    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = values[:, :, None]
    image = bpy.data.images.new("KitchenClay", width=size, height=size, alpha=False)
    image.pixels.foreach_set(rgba.ravel())
    image.filepath_raw = str(EXPORT / "KitchenClay.png")
    image.file_format = "PNG"
    image.save()
    return image


def ceramic(name, base, image, roughness):
    mat = material(name, base, roughness=roughness)
    tree = mat.node_tree
    texture = tree.nodes.new("ShaderNodeTexImage")
    texture.image = image
    tint = tree.nodes.new("ShaderNodeMixRGB")
    tint.blend_type = "MULTIPLY"
    tint.inputs[0].default_value = 1
    tint.inputs[2].default_value = (*base, 1)
    tree.links.new(texture.outputs["Color"], tint.inputs[1])
    shader = tree.nodes.get("Principled BSDF")
    tree.links.new(tint.outputs[0], shader.inputs["Base Color"])
    bump = tree.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = .24
    bump.inputs["Distance"].default_value = .016
    tree.links.new(texture.outputs["Color"], bump.inputs["Height"])
    tree.links.new(bump.outputs[0], shader.inputs["Normal"])
    return mat


def rings(surface, count, segments, vertex, materials):
    offset = len(surface.vertices)
    for row in range(count):
        surface.vertices.extend(vertex(row, col * math.tau / segments) for col in range(segments))
    for row in range(count - 1):
        for col in range(segments):
            a = offset + row * segments
            nxt = (col + 1) % segments
            surface.faces.append((a + col, a + nxt, a + segments + nxt, a + segments + col))
            u0, u1 = col / segments, (col + 1) / segments
            v0, v1 = row / (count - 1), (row + 1) / (count - 1)
            surface.uv.extend(((u0, v0), (u1, v0), (u1, v1), (u0, v1)))
            surface.material_ids.append(materials[row])


def lathe(surface, origin, contour, materials, segments=44, wobble=.014):
    x, y, z = origin

    def vertex(row, angle):
        radius, height = contour[row]
        ripple = 1 + wobble * (math.sin(angle * 3 + height * 6) + .36 * math.sin(angle * 7 - height * 4))
        return (x + radius * ripple * math.cos(angle), y + radius * ripple * math.sin(angle),
                z + height + wobble * radius * math.sin(angle * 4 + .9))

    rings(surface, len(contour), segments, vertex, materials)


def rounded_box(surface, center, size, mat, yaw=0):
    dx, dy, dz = [length * .5 for length in size]
    corner = min(dx, dy) * .38
    rim = ((-dx + corner, -dy), (dx - corner, -dy), (dx, -dy + corner), (dx, dy - corner),
           (dx - corner, dy), (-dx + corner, dy), (-dx, dy - corner), (-dx, -dy + corner))
    c, s = math.cos(yaw), math.sin(yaw)
    points = [[(center[0] + x * c - y * s, center[1] + x * s + y * c, center[2] + height)
               for x, y in rim] for height in (-dz, dz)]
    top_uv = [(x * 2, y * 2) for x, y in rim]
    surface.face(points[1], top_uv, mat)
    surface.face(points[0][::-1], top_uv[::-1], mat)
    for edge in range(8):
        nxt = (edge + 1) % 8
        surface.face((points[0][edge], points[0][nxt], points[1][nxt], points[1][edge]),
                     ((0, 0), (.4, 0), (.4, .12), (0, .12)), mat)


def stove(surface, wood):
    center = (-.60, -.18, .012)

    def profile(row, a):
        x, y, z = center
        rear = (1 + math.sin(a)) * .5
        slender = .88 + .17 * abs(math.sin(a)) ** 2
        height = .095 + .09 * rear ** 1.55
        level, radius = ((0, .03), (0, .87), (.14, .97), (.8, 1.01), (1, 1),
                         (1, .86), (.75, .84), (.28, .72), (.24, .23), (.24, .025))[row]
        shape = 1 + .024 * math.sin(5 * a) + .018 * math.cos(9 * a)
        return (x + math.cos(a) * .255 * radius * slender * shape,
                y + math.sin(a) * .416 * radius * shape, z + height * level)

    rings(surface, 10, 56, profile, [0, 0, 0, 0, 0, 2, 2, 2, 2])
    pot = (center[0], center[1] + .105, .274)
    for angle in (.42, 2.74, 4.72):
        x = pot[0] + .177 * math.cos(angle)
        y = pot[1] + .157 * math.sin(angle)
        lathe(surface, (x, y, .09), [(.077, 0), (.068, .07), (.050, .145), (.031, .188), (.006, .189)],
              [0, 0, 2, 0], segments=12, wobble=.13)
    for i in range(4):
        x = center[0] + (i - 1.5) * .071
        wood.pole((x, center[1] - RNG.uniform(.23, .36), .065),
                  (x + RNG.uniform(-.042, .042), center[1] + .08, .096),
                  RNG.uniform(.016, .032), 2 if i == 1 else 0, sides=6)
    for i in range(21):
        a = RNG.uniform(0, math.tau)
        r = RNG.uniform(.02, .16)
        size = RNG.uniform(.01, .029)
        x, y = pot[0] + math.cos(a) * r, center[1] - .05 + math.sin(a) * r
        rounded_box(surface, (x, y, .066), (size, size * .8, size * .49), 2, a)

    # A rounded, darkened earthenware pot with a seat for its domed lid.
    lathe(surface, pot, [(.004, 0), (.117, 0), (.150, .026), (.184, .058), (.201, .107),
                        (.198, .145), (.181, .179), (.173, .195), (.184, .199), (.184, .214),
                        (.168, .219), (.156, .202), (.177, .137), (.167, .068), (.112, .026), (.003, .023)],
          [2, 2, 2, 1, 1, 1, 1, 0, 0, 0, 1, 1, 1, 2, 2])
    lathe(surface, (pot[0] - .023, pot[1] + .009, pot[2] + .210),
          [(.005, .003), (.169, .003), (.183, .012), (.176, .024), (.124, .053), (.053, .073),
           (.024, .077), (.020, .089), (.033, .106), (.027, .119), (.004, .123)],
          [1, 1, 0, 1, 1, 1, 1, 0, 1, 1])


def dishware(surface, wood):
    x, y = (.37, .19)
    for i in range(5):
        rounded_box(wood, (x + RNG.uniform(-.017, .017), y + (i - 2) * .102, .456),
                    (1.18 + RNG.uniform(-.037, .037), .096, .046), i % 2, RNG.uniform(-.007, .007))
    for px in (-.46, .46):
        for py in (-.185, .185):
            wood.pole((x + px * 1.06, y + py * 1.08, .008), (x + px, y + py, .447), .036, 0)
        wood.pole((x + px, y - .21, .247), (x + px, y + .21, .247), .026, 0, sides=6)
    wood.pole((x - .48, y + .18, .253), (x + .48, y + .18, .253), .028, 0, sides=6)

    tray = (.13, .188, .485)
    radius = .175
    lathe(wood, tray, [(radius - .021, 0), (radius, .004), (radius + .008, .018),
                      (radius, .030), (radius - .015, .030), (radius - .020, .017)], [1] * 5, 36)
    for i in range(-10, 11):
        at = i * .015
        limit = math.sqrt((radius - .012) ** 2 - at ** 2)
        for side in (0, 1):
            u, v = ((at, -limit), (at, limit)) if side else ((-limit, at), (limit, at))
            wood.pole((tray[0] + u[0], tray[1] + u[1], tray[2] + .006 * side),
                      (tray[0] + v[0], tray[1] + v[1], tray[2] + .006 * side),
                      .0051, 1, sides=5)
    for cx, cy, cz in ((.04, .20, .504), (.23, .19, .504), (.40, .065, .479)):
        lathe(surface, (cx, cy, cz), [(.003, 0), (.039, 0), (.050, .013), (.072, .033),
                                      (.083, .064), (.078, .068), (.067, .060),
                                      (.056, .030), (.030, .009), (.003, .008)], [1, 1, 0, 0, 1, 1, 0, 0, 0], 30)
    for i in range(2):
        wood.pole((.10 - i * .013, .074, .516), (.28 - i * .013, .128, .548), .0041, 1, tip=.5, sides=6)

    # A small dull metal mug with a flattened wire handle.
    ca = (.659, .245, .478)
    lathe(surface, ca, [(.003, 0), (.060, 0), (.066, .010), (.064, .020),
                        (.069, .115), (.074, .124), (.074, .127), (.065, .128), (.061, .117),
                        (.056, .018), (.003, .015)], [3] * 10, 32)
    arch = [(ca[0] + .065 + .051 * math.sin(t * math.pi), ca[1] + .006,
             ca[2] + .028 + t * .081) for t in (0, .12, .26, .5, .74, .88, 1)]
    for a, b in zip(arch, arch[1:]):
        surface.pole(a, b, .006, 3, tip=1, sides=6)


def water_and_supply(surface, wood):
    jar = (.98, .72, .009)
    lathe(surface, jar, [(.006, 0), (.198, 0), (.228, .038), (.261, .121), (.277, .242),
                       (.258, .413), (.207, .526), (.157, .567), (.156, .589), (.175, .597),
                       (.173, .620), (.149, .620), (.134, .605), (.141, .568), (.207, .502),
                       (.232, .372), (.236, .110), (.187, .043), (.005, .043)],
          [1] * 8 + [0, 0, 0] + [1] * 7, segments=56)
    lathe(wood, (jar[0], jar[1], .624), [(.003, 0), (.168, 0), (.174, .008), (.165, .025),
                                       (.066, .031), (.024, .034), (.028, .056), (.006, .064)], [0] * 7)
    for z, r in ((.396, .264), (.406, .262), (.586, .159)):
        lathe(wood, (jar[0], jar[1], z), [(r - .002, 0), (r + .004, .003), (r + .005, .008),
                                        (r - .001, .011)], [1] * 3, segments=48)
    for level in range(3):
        for n in range(3 - level):
            start = (-1.12 + RNG.uniform(-.055, .035), .49 + n * .096, .056 + level * .073)
            end = (-.73 + RNG.uniform(-.025, .060), start[1] + RNG.uniform(-.025, .050), start[2] + .012)
            wood.pole(start, end, RNG.uniform(.035, .052), 0, sides=5)


def smooth(obj):
    for face in obj.data.polygons:
        face.use_smooth = True
    return obj


def build():
    image = clay_texture()
    clay = ceramic("Kitchen_Terracotta", (.53, .255, .126), image, .83)
    dark = ceramic("Kitchen_DarkClay", (.248, .135, .086), image, .67)
    soot = material("Kitchen_Ash", (.052, .042, .033), roughness=.97)
    tin = material("Kitchen_Tin", (.255, .287, .270), roughness=.55)
    tin.node_tree.nodes.get("Principled BSDF").inputs["Metallic"].default_value = .51
    timber = material("RG_WeatheredTimber", (.13, .083, .044),
                      "ResistanceGarrison_v2/Textures/RG_WeatheredTimber_BaseColor.png")
    bamboo = material("RG_RoofBamboo", (.25, .17, .066),
                      "ResistancePalmRoof_Demo/Textures/RG_RoofBamboo_BaseColor.png")
    cooking = Surface("Cà ràng, niêu đất và tro", [clay, dark, soot])
    dishes = Surface("Chén, ca và chum sành", [clay, dark, soot, tin])
    wood = Surface("Ghế kê, mâm tre, đũa và củi", [timber, bamboo, soot])
    stove(cooking, wood)
    dishware(dishes, wood)
    water_and_supply(dishes, wood)
    return [smooth(cooking.build()), smooth(dishes.build()), wood.build()]


def preview(output):
    ground = material("Preview compact earth", (.155, .112, .077))
    bpy.ops.mesh.primitive_plane_add(size=32, location=(0, 0, -.002))
    bpy.context.object.data.materials.append(ground)
    bpy.ops.object.camera_add(location=(1.92, -3.07, 1.76))
    camera = bpy.context.object
    camera.rotation_euler = (Vector((-.02, .03, .27)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.lens = 52
    scene = bpy.context.scene
    scene.camera = camera
    scene.world = bpy.data.worlds.new("Kitchen daylight")
    scene.world.use_nodes = True
    background = scene.world.node_tree.nodes.get("Background")
    background.inputs["Color"].default_value = (.49, .53, .49, 1)
    background.inputs["Strength"].default_value = .49
    for pos, power, size, color in (((-1.7, -2.2, 3.2), 385, 2.2, (1, .844, .69)),
                                    ((1.7, 1.9, 2.5), 190, 2.8, (.83, .94, 1))):
        bpy.ops.object.light_add(type="AREA", location=pos)
        light = bpy.context.object
        light.data.energy = power
        light.data.size = size
        light.data.color = color
        light.rotation_euler = (-light.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 22
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1160
    scene.render.resolution_y = 730
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(output)
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.preferences.filepaths.save_version = 0
    EXPORT.mkdir(parents=True, exist_ok=True)
    objects = build()
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=str(EXPORT / (MODEL + ".fbx")), use_selection=True,
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_anim=False)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / (MODEL + ".blend")), compress=True)
    if "--preview" in sys.argv:
        preview(Path(sys.argv[sys.argv.index("--preview") + 1]).resolve())


if __name__ == "__main__":
    main()
