"""Render the two item icon masters (1024 px, transparent) from the project's own double-barreled models.

Blender 4.5.10:  PYTHONHASHSEED=0 blender --background --factory-startup --python render_item_icons.py -- <output folder>

Pose and light follow the released pistol and musket icons: grip low left, muzzles high right, a warm key light and a dark
outline. The camera looks down a little so that both barrels are seen. No pixels of another icon are used.
"""
import math
import sys
from pathlib import Path

import bpy
import numpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
import generate_double_barreled_firearms as model  # noqa: E402

OUT = Path(sys.argv[sys.argv.index("--") + 1])
SIZE = 1024
# Per gun: direction to the camera, angle of the barrels in the picture, outline width in pixels.
VIEWS = {"double-barreled-pistol": ((-0.80, 0.52, 0.12), 43, 9), "double-barreled-musket": ((-0.80, 0.56, 0.05), 45, 8)}


def grow(alpha, radius):
    """The silhouette widened by a disc."""
    result = alpha.copy()
    for dy in range(-radius, radius + 1):
        reach = int(math.sqrt(radius * radius - dy * dy))
        for dx in range(-reach, reach + 1):
            result = numpy.maximum(result, numpy.roll(alpha, (dy, dx), (0, 1)))
    return result


def light(scene, name, direction, energy, colour, size):
    lamp = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN"))
    scene.collection.objects.link(lamp)
    lamp.data.energy, lamp.data.color, lamp.data.angle = energy, colour, size
    lamp.rotation_euler = Vector(direction).to_track_quat("Z", "Y").to_euler()


def render(gun):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    obj = model.build(gun)
    for slot in obj.material_slots:
        shader = slot.material.node_tree.nodes["Principled BSDF"]
        if slot.material.name in ("steel", "brass"):
            shader.inputs["Metallic"].default_value = 0.55
            shader.inputs["Roughness"].default_value = 0.30
    direction, angle, outline = VIEWS[gun["key"]]
    z = Vector(direction).normalized()
    along = (Vector((0, 0, 1)) - z * z.z).normalized()          # the barrels as the camera sees them
    across = z.cross(along)
    turn = math.radians(angle)
    x = along * math.cos(turn) - across * math.sin(turn)
    y = z.cross(x)
    corners = [obj.matrix_world @ v.co for v in obj.data.vertices]
    us, vs = [c.dot(x) for c in corners], [c.dot(y) for c in corners]
    span = max(max(us) - min(us), max(vs) - min(vs))
    centre = x * (max(us) + min(us)) / 2 + y * (max(vs) + min(vs)) / 2
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    scene.collection.objects.link(camera)
    camera.matrix_world = Matrix.Translation(centre + z * 3) @ Matrix((x, y, z)).transposed().to_4x4()
    camera.data.type, camera.data.ortho_scale = "ORTHO", span * 1.07
    scene.camera = camera
    light(scene, "key", z * 0.7 + y * 0.9 - x * 0.5, 4.6, (1.0, 0.93, 0.82), 0.12)
    light(scene, "rim", -z * 0.3 + y * 0.4 + x * 0.9, 2.2, (0.75, 0.85, 1.0), 0.3)
    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.20, 0.21, 0.24, 1)
    scene.render.engine = "CYCLES"
    scene.cycles.device, scene.cycles.samples, scene.cycles.seed, scene.cycles.use_denoising = "CPU", 96, 0, False
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.view_settings.view_transform, scene.view_settings.look = "Standard", "None"
    scene.render.image_settings.color_mode = "RGBA"
    path = OUT / (gun["key"] + ".png")
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(str(path))
    image.alpha_mode = "STRAIGHT"
    image.colorspace_settings.name = "Non-Color"
    buffer = numpy.empty(SIZE * SIZE * 4, dtype=numpy.float32)
    image.pixels.foreach_get(buffer)
    pixels = buffer.reshape(SIZE, SIZE, 4)
    alpha = pixels[:, :, 3:4]
    colour = numpy.clip((pixels[:, :, :3] - 0.5) * 1.18 + 0.5, 0, 1)
    edge = grow(pixels[:, :, 3], outline)[:, :, None]
    ink = numpy.array([0.075, 0.050, 0.040], dtype=numpy.float32)
    final = numpy.dstack([colour * alpha + ink * (1 - alpha), edge])
    image.pixels.foreach_set(final.astype(numpy.float32).ravel())
    image.filepath_raw, image.file_format = str(path), "PNG"
    image.save()


OUT.mkdir(parents=True, exist_ok=True)
for each in (model.PISTOL, model.MUSKET):
    render(each)
