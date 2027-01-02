"""Generate the project-owned Double-Barreled Pistol and Double-Barreled Musket.

Blender 4.5.10:  PYTHONHASHSEED=0 blender --background --factory-startup --python generate_double_barreled_firearms.py -- <output folder>

Frame, in metres: +Z to the muzzles, +Y up, the firing hand's grip at the origin. Grip, wrist and butt follow the hold of the
released Pistol and Musket, so the game's calibrated rigs fit without change; every surface here is modelled from scratch.
The output per gun is a mesh (JSON with base64 arrays, in Unity's left-handed frame) and a baked albedo.
"""
import base64
import hashlib
import json
import math
import struct
import sys
from pathlib import Path

import bpy
import numpy
from mathutils import Matrix, Vector

OUT = Path(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else Path(__file__).resolve().parent
RENDERS = Path(__file__).resolve().parent / "renders"
ATLAS = 1024
MATERIALS = ("wood", "steel", "brass", "flint")


class Builder:
    """Collects closed shells; each face remembers its material."""

    def __init__(self):
        self.points, self.faces, self.slots = [], [], []

    def shell(self, rings, material, cap=True, split=None):
        """Rings of equal length, in order. split: {ring index: material} changes the material from that ring on."""
        base, count, current = len(self.points), len(rings[0]), material
        for ring in rings:
            self.points.extend(ring)
        for index in range(len(rings) - 1):
            current = (split or {}).get(index, current)
            for side in range(count):
                a, b = base + index * count + side, base + index * count + (side + 1) % count
                self.face((a, b, b + count, a + count), current)
        if cap:
            self.face(tuple(base + side for side in reversed(range(count))), material)
            self.face(tuple(base + (len(rings) - 1) * count + side for side in range(count)), current)

    def face(self, indices, material):
        self.faces.append(indices)
        self.slots.append(MATERIALS.index(material))


def spline(values, steps):
    """Catmull-Rom through equal-length tuples; steps points per span."""
    out = []
    for index in range(len(values) - 1):
        p = [values[max(0, min(len(values) - 1, index + k))] for k in (-1, 0, 1, 2)]
        for step in range(steps):
            t = step / steps
            out.append(tuple(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
                             for a, b, c, d in zip(*p)))
    return out + [tuple(values[-1])]


def section(top, bottom, width, exponent=2.4, x=0.0, count=24):
    """A superellipse between two (z, y) points, half as wide as width in x."""
    top, bottom = Vector((0, top[1], top[0])), Vector((0, bottom[1], bottom[0]))
    centre, half = (top + bottom) / 2, (top - bottom) / 2
    ring = []
    for index in range(count):
        angle = 2 * math.pi * (index + 0.5) / count
        c, s = math.cos(angle), math.sin(angle)
        ring.append(centre + half * math.copysign(abs(s) ** (2 / exponent), s) +
                    Vector((x + width * math.copysign(abs(c) ** (2 / exponent), c), 0, 0)))
    return ring


def stock(builder, rows, steps, split=None):
    """rows: (top z, top y, bottom z, bottom y, half width, exponent)"""
    rows = spline(rows, steps)
    rings = [section(r[0:2], r[2:4], r[4], r[5]) for r in rows]
    builder.shell(rings, "wood", split={key * steps: value for key, value in (split or {}).items()})


def turned(builder, profile, material, x, y, count=20, flat=None):
    """A solid of revolution along z: (z, radius) pairs; flat: number of sides of an angular barrel."""
    count = flat or count
    offset = 0.5 if flat else 0.0
    rings = [[Vector((x + r * math.cos(2 * math.pi * (k + offset) / count), y + r * math.sin(2 * math.pi * (k + offset) / count), z))
              for k in range(count)] for z, r in profile]
    builder.shell(rings, material)


def ribbon(builder, path, material, x=0.0, steps=5, exponent=5.0, count=12):
    """A strip along (z, y): (z, y, half thickness, half width)."""
    path = spline(path, steps)
    rings = []
    for index, (z, y, thick, wide) in enumerate(path):
        before, after = path[max(0, index - 1)], path[min(len(path) - 1, index + 1)]
        along = Vector((after[0] - before[0], after[1] - before[1])).normalized()
        normal = Vector((-along.y, along.x))
        rings.append(section((z + normal.x * thick, y + normal.y * thick), (z - normal.x * thick, y - normal.y * thick), wide, exponent, x, count))
    builder.shell(rings, material)


def plate(builder, outline, material, x, depth, steps=4, bevel=0.0012):
    """A flat plate in the (z, y) plane from x outwards by depth (signed), with a bevelled face."""
    points = spline(list(outline) + [outline[0]], steps)[:-1]
    centre = (sum(p[0] for p in points) / len(points), sum(p[1] for p in points) / len(points))

    def ring(at, inset):
        out = []
        for z, y in points:
            away = Vector((z - centre[0], y - centre[1]))
            away = away * max(0.0, 1 - inset / max(away.length, 1e-6))
            out.append(Vector((at, centre[1] + away.y, centre[0] + away.x)))
        return out
    rings = [ring(x, 0), ring(x + depth * 0.7, 0), ring(x + depth, bevel)]
    builder.shell(rings if depth < 0 else rings[::-1], material)


def dome(builder, z, y, x, side, radius, material):
    rings = []
    for height, r in ((0.0, 1.0), (0.45, 0.9), (0.8, 0.6), (0.95, 0.2)):
        rings.append([Vector((x + side * height * radius * 0.7, y + r * radius * math.sin(2 * math.pi * k / 10), z + r * radius * math.cos(2 * math.pi * k / 10)))
                      for k in range(10)])
    builder.shell(rings if side < 0 else rings[::-1], material)


def barrels(builder, gun):
    """Two barrels with real bores, a rib between them, a bead and bands."""
    y, half, breech, mid, end = gun["bore_y"], gun["spacing"], gun["breech_z"], gun["round_z"], gun["muzzle_z"]
    thick, thin = gun["breech_r"], gun["muzzle_r"]
    for side in (-1, 1):
        x = side * half
        turned(builder, [(breech, thick), (mid - 0.004, thick * 0.96), (mid, thick * 0.9)], "steel", x, y, flat=8)
        turned(builder, [(mid - 0.001, thick * 0.97), (mid + 0.003, thick * 0.97), (mid + 0.005, thick * 0.84), (end - 0.020, thin),
                         (end - 0.016, thin * 1.02), (end - 0.011, thin * 1.16), (end - 0.003, thin * 1.16), (end, thin * 1.05),
                         (end, thin * 0.66), (end - 0.055, thin * 0.62)], "steel", x, y, count=24)
    top = y + thin * 0.55
    rib = [(breech + 0.004, top + 0.004, 0.0022, half * 0.40), (mid, top + 0.0025, 0.0020, half * 0.34), (end - 0.006, top, 0.0018, half * 0.30)]
    ribbon(builder, rib, "steel", steps=3)
    dome_z = end - 0.016
    ribbon(builder, [(dome_z - 0.005, top + 0.002, 0.0012, 0.0012), (dome_z, top + 0.0042, 0.0019, 0.0017), (dome_z + 0.005, top + 0.002, 0.0012, 0.0012)], "brass", steps=3)
    for z, wide in gun["bands"]:
        r = thin * 1.14
        rings = []
        for at, grow in ((z - wide, 0.0), (z - wide * 0.7, 0.0012), (z + wide * 0.7, 0.0012), (z + wide, 0.0)):
            rings.append(section((at, y + r + grow), (at, y - r * gun["band_drop"] - grow), half + r + grow, 3.2, count=28))
        builder.shell(rings, "brass")


def lock(builder, gun, side):
    """One flintlock: plate, screws, pan, cock with flint, frizzen and its spring."""
    dz, dy, k, x = gun["lock_z"], gun["lock_y"], gun["lock_scale"], side * gun["lock_x"]

    def at(z, y):
        return dz + z * k, dy + y * k
    outline = [at(*p) for p in ((-0.050, -0.002), (-0.040, 0.008), (-0.020, 0.011), (0.006, 0.0115), (0.030, 0.0115), (0.052, 0.006), (0.060, -0.001),
                                (0.050, -0.0075), (0.028, -0.0105), (0.000, -0.012), (-0.026, -0.011), (-0.043, -0.008))]
    plate(builder, outline, "steel", x, side * 0.0034 * k)
    face = x + side * 0.0034 * k
    for z, y, r in ((-0.036, -0.001, 0.0030), (0.046, -0.001, 0.0030), (-0.014, -0.0035, 0.0052)):
        z, y = at(z, y)
        dome(builder, z, y, face, side, r * k, "steel")
    cx = face + side * 0.0030 * k
    w = 0.0026 * k
    ribbon(builder, [(*at(-0.014, -0.006), 0.0045 * k, w), (*at(-0.016, 0.004), 0.0050 * k, w), (*at(-0.022, 0.014), 0.0036 * k, w),
                     (*at(-0.0245, 0.024), 0.0030 * k, w), (*at(-0.018, 0.033), 0.0030 * k, w), (*at(-0.007, 0.0345), 0.0026 * k, w * 1.5), (*at(0.001, 0.034), 0.0020 * k, w * 1.7)], "steel", cx)
    ribbon(builder, [(*at(-0.022, 0.032), 0.0026 * k, w), (*at(-0.027, 0.040), 0.0024 * k, w), (*at(-0.025, 0.048), 0.0020 * k, w), (*at(-0.029, 0.053), 0.0012 * k, w * 0.7)], "steel", cx)
    ribbon(builder, [(*at(-0.016, 0.0425), 0.0018 * k, w * 1.3), (*at(-0.006, 0.0425), 0.0018 * k, w * 1.6), (*at(0.001, 0.041), 0.0014 * k, w * 1.5)], "steel", cx)
    ribbon(builder, [(*at(-0.0105, 0.033), 0.0016 * k, w * 0.6), (*at(-0.0105, 0.0475), 0.0016 * k, w * 0.6), (*at(-0.0105, 0.050), 0.0026 * k, w * 0.9)], "steel", cx, steps=3)
    ribbon(builder, [(*at(-0.011, 0.0385), 0.0024 * k, w * 1.3), (*at(0.002, 0.0382), 0.0020 * k, w * 1.3), (*at(0.008, 0.0375), 0.0005 * k, w * 1.2)], "flint", cx, steps=3)
    ribbon(builder, [(*at(0.010, 0.0120), 0.0030 * k, w * 1.5), (*at(0.020, 0.0115), 0.0042 * k, w * 1.9), (*at(0.030, 0.0125), 0.0026 * k, w * 1.5)], "steel", cx, steps=4)
    ribbon(builder, [(*at(0.012, 0.0165), 0.0012 * k, w * 1.6), (*at(0.024, 0.0165), 0.0018 * k, w * 1.5), (*at(0.0285, 0.020), 0.0024 * k, w * 1.5), (*at(0.0265, 0.030), 0.0021 * k, w * 1.6),
                     (*at(0.0235, 0.040), 0.0016 * k, w * 1.6), (*at(0.0245, 0.0455), 0.0010 * k, w * 1.1)], "steel", cx)
    ribbon(builder, [(*at(0.030, 0.0135), 0.0012 * k, w), (*at(0.042, 0.0115), 0.0011 * k, w), (*at(0.052, 0.0065), 0.0010 * k, w)], "steel", cx, steps=3)


def furniture(builder, gun):
    ribbon(builder, gun["guard"], "brass", steps=5)
    for (z, y, drop), x in zip(gun["triggers"], (gun["trigger_x"], -gun["trigger_x"])):
        ribbon(builder, [(z, y, 0.0021, 0.0020), (z + 0.0006, y - drop * 0.4, 0.0018, 0.0020), (z + 0.0036, y - drop * 0.8, 0.0014, 0.0020), (z + 0.0066, y - drop, 0.0009, 0.0018)], "steel", x, steps=4)
    ribbon(builder, gun["tang"], "steel", steps=4)
    rod = gun["rod"]
    turned(builder, [(rod["from"], rod["r"]), (rod["to"] - 0.012, rod["r"])], "wood", 0.0, rod["y"], count=12)
    turned(builder, [(rod["to"] - 0.013, rod["r"] * 1.12), (rod["to"] - 0.006, rod["r"] * 1.15), (rod["to"] - 0.002, rod["r"] * 1.6), (rod["to"], rod["r"] * 1.5)], "brass", 0.0, rod["y"], count=14)
    for z in rod["pipes"]:
        turned(builder, [(z - 0.009, rod["r"] * 1.25), (z - 0.007, rod["r"] * 1.55), (z + 0.007, rod["r"] * 1.55), (z + 0.009, rod["r"] * 1.25)], "brass", 0.0, rod["y"], count=14)


PISTOL = {
    "key": "double-barreled-pistol", "bore_y": 0.0345, "spacing": 0.0128, "breech_z": 0.073, "round_z": 0.178, "muzzle_z": 0.376,
    "breech_r": 0.0146, "muzzle_r": 0.0112, "bands": ((0.335, 0.007),), "band_drop": 1.25,
    "stock": [(-0.058, -0.068, -0.014, -0.093, 0.016, 2.0), (-0.070, -0.058, -0.001, -0.089, 0.029, 2.1), (-0.071, -0.049, 0.004, -0.078, 0.031, 2.1), (-0.062, -0.037, 0.003, -0.064, 0.025, 2.2),
              (-0.045, -0.021, 0.003, -0.049, 0.0195, 2.3), (-0.022, -0.001, 0.008, -0.033, 0.0175, 2.3), (0.000, 0.0135, 0.019, -0.018, 0.0178, 2.4),
              (0.024, 0.0260, 0.036, -0.008, 0.0205, 2.5), (0.050, 0.0370, 0.056, -0.002, 0.0255, 2.7), (0.072, 0.0430, 0.076, 0.001, 0.0295, 3.0)],
    "stock_split": {0: "brass", 3: "wood"},
    "fore": [(0.0735, 0.0340, 0.0735, 0.0012, 0.0298, 3.6), (0.130, 0.0345, 0.130, 0.0015, 0.0300, 3.6), (0.190, 0.0335, 0.190, 0.0035, 0.0272, 3.4), (0.244, 0.0325, 0.244, 0.0045, 0.0262, 3.2),
             (0.262, 0.0320, 0.266, 0.0125, 0.0256, 3.0), (0.322, 0.0315, 0.322, 0.0140, 0.0250, 3.0), (0.329, 0.0300, 0.329, 0.0175, 0.0225, 2.6)],
    "fore_split": {5: "brass"},
    "lock_z": 0.083, "lock_y": 0.0185, "lock_scale": 1.0, "lock_x": 0.0283,
    "guard": [(0.022, -0.0155, 0.0010, 0.0035), (0.040, -0.0125, 0.0014, 0.0050), (0.056, -0.0165, 0.0016, 0.0046), (0.067, -0.0280, 0.0017, 0.0048), (0.083, -0.0400, 0.0017, 0.0056),
              (0.101, -0.0400, 0.0017, 0.0056), (0.113, -0.0290, 0.0017, 0.0048), (0.115, -0.0150, 0.0016, 0.0045), (0.113, -0.0020, 0.0016, 0.0048), (0.126, 0.0010, 0.0013, 0.0050), (0.148, 0.0020, 0.0008, 0.0030)],
    "triggers": ((0.080, 0.001, 0.027), (0.094, 0.001, 0.027)), "trigger_x": 0.0042,
    "tang": [(0.034, 0.0305, 0.0010, 0.0030), (0.050, 0.0378, 0.0012, 0.0048), (0.066, 0.0428, 0.0014, 0.0062), (0.076, 0.0445, 0.0016, 0.0070)],
    "rod": {"r": 0.0036, "y": 0.0100, "from": 0.240, "to": 0.368, "pipes": (0.282, 0.335)},
}
MUSKET = {
    "key": "double-barreled-musket", "bore_y": 0.0500, "spacing": 0.0140, "breech_z": 0.046, "round_z": 0.250, "muzzle_z": 0.960,
    "breech_r": 0.0162, "muzzle_r": 0.0120, "bands": ((0.405, 0.009), (0.640, 0.009)), "band_drop": 1.55,
    "stock": [(-0.2945, 0.0140, -0.2935, -0.0780, 0.0120, 2.4), (-0.2940, 0.0240, -0.2935, -0.0890, 0.0195, 2.6), (-0.2780, 0.0255, -0.2760, -0.0850, 0.0205, 2.6), (-0.2150, 0.0265, -0.2080, -0.0630, 0.0200, 2.5), (-0.1500, 0.0275, -0.1380, -0.0400, 0.0190, 2.4),
              (-0.1000, 0.0280, -0.0880, -0.0240, 0.0180, 2.4), (-0.0700, 0.0240, -0.0580, -0.0140, 0.0172, 2.3), (-0.0380, 0.0330, -0.0250, -0.0050, 0.0178, 2.3), (-0.0050, 0.0500, 0.0050, 0.0030, 0.0225, 2.5),
              (0.0250, 0.0620, 0.0300, 0.0080, 0.0290, 2.8), (0.0450, 0.0660, 0.0480, 0.0110, 0.0322, 3.0)],
    "stock_split": {0: "brass", 2: "wood"},
    "fore": [(0.0465, 0.0500, 0.0465, 0.0110, 0.0325, 3.6), (0.120, 0.0505, 0.120, 0.0140, 0.0328, 3.6), (0.190, 0.0495, 0.190, 0.0160, 0.0300, 3.3), (0.300, 0.0485, 0.300, 0.0180, 0.0288, 3.1),
             (0.450, 0.0475, 0.450, 0.0205, 0.0278, 3.0), (0.600, 0.0465, 0.600, 0.0230, 0.0272, 3.0), (0.655, 0.0460, 0.655, 0.0240, 0.0268, 3.0), (0.668, 0.0430, 0.668, 0.0290, 0.0240, 2.6)],
    "fore_split": {6: "brass"},
    "lock_z": 0.066, "lock_y": 0.0315, "lock_scale": 1.18, "lock_x": 0.0310,
    "guard": [(-0.046, -0.0105, 0.0010, 0.0040), (-0.020, -0.0075, 0.0015, 0.0060), (0.006, -0.0095, 0.0018, 0.0055), (0.018, -0.0210, 0.0019, 0.0055), (0.036, -0.0320, 0.0019, 0.0066),
              (0.060, -0.0320, 0.0019, 0.0066), (0.074, -0.0210, 0.0019, 0.0055), (0.076, -0.0060, 0.0018, 0.0052), (0.076, 0.0080, 0.0018, 0.0055), (0.095, 0.0125, 0.0014, 0.0058), (0.125, 0.0140, 0.0008, 0.0034)],
    "triggers": ((0.034, 0.010, 0.030), (0.052, 0.011, 0.030)), "trigger_x": 0.0046,
    "tang": [(-0.018, 0.0440, 0.0010, 0.0034), (0.005, 0.0555, 0.0013, 0.0056), (0.028, 0.0640, 0.0016, 0.0074), (0.048, 0.0675, 0.0018, 0.0082)],
    "rod": {"r": 0.0042, "y": 0.0325, "from": 0.600, "to": 0.945, "pipes": (0.700, 0.840)},
}


def build(gun):
    builder = Builder()
    stock(builder, gun["stock"], 5, gun["stock_split"])
    stock(builder, gun["fore"], 3, gun["fore_split"])
    barrels(builder, gun)
    for side in (-1, 1):
        lock(builder, gun, side)
    furniture(builder, gun)
    mesh = bpy.data.meshes.new(gun["key"])
    mesh.from_pydata(builder.points, [], builder.faces)
    for name in MATERIALS:
        mesh.materials.append(material(name))
    mesh.polygons.foreach_set("material_index", builder.slots)
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    obj = bpy.data.objects.new(gun["key"], mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY", ngon_method="BEAUTY")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.004, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    mesh.set_sharp_from_angle(angle=math.radians(38))
    return obj


def material(name):
    value = bpy.data.materials.get(name)
    if value:
        return value
    value = bpy.data.materials.new(name)
    value.use_nodes = True
    nodes, links = value.node_tree.nodes, value.node_tree.links
    shader = nodes["Principled BSDF"]
    where, mapping = nodes.new("ShaderNodeTexCoord"), nodes.new("ShaderNodeMapping")
    noise, fine, ramp, mix = nodes.new("ShaderNodeTexNoise"), nodes.new("ShaderNodeTexNoise"), nodes.new("ShaderNodeValToRGB"), nodes.new("ShaderNodeMath")
    links.new(where.outputs["Object"], mapping.inputs["Vector"])
    links.new(mapping.outputs["Vector"], noise.inputs["Vector"])
    links.new(where.outputs["Object"], fine.inputs["Vector"])
    stretch, scale, colours = {
        "wood": ((190, 190, 11), 260, ((0.25, (0.075, 0.026, 0.010)), (0.50, (0.190, 0.072, 0.026)), (0.75, (0.330, 0.145, 0.056)))),
        "steel": ((420, 420, 9), 520, ((0.25, (0.205, 0.212, 0.226)), (0.55, (0.262, 0.270, 0.286)), (0.80, (0.325, 0.333, 0.348)))),
        "brass": ((140, 140, 140), 420, ((0.25, (0.400, 0.220, 0.055)), (0.55, (0.480, 0.275, 0.072)), (0.80, (0.560, 0.335, 0.095)))),
        "flint": ((160, 160, 160), 420, ((0.25, (0.050, 0.045, 0.040)), (0.55, (0.100, 0.090, 0.080)), (0.80, (0.170, 0.155, 0.140))))}[name]
    mapping.inputs["Scale"].default_value = stretch
    noise.inputs["Scale"].default_value, noise.inputs["Detail"].default_value = 1.0, 5.0
    fine.inputs["Scale"].default_value, fine.inputs["Detail"].default_value = scale, 3.0
    mix.operation = "MULTIPLY_ADD"
    links.new(fine.outputs["Fac"], mix.inputs[0])
    mix.inputs[1].default_value, = (0.30,)
    links.new(noise.outputs["Fac"], mix.inputs[2])
    shift = nodes.new("ShaderNodeMath")
    shift.operation = "SUBTRACT"
    links.new(mix.outputs[0], shift.inputs[0])
    shift.inputs[1].default_value = 0.15
    links.new(shift.outputs[0], ramp.inputs["Fac"])
    while len(ramp.color_ramp.elements) < 3:
        ramp.color_ramp.elements.new(0.5)
    for element, (position, colour) in zip(ramp.color_ramp.elements, colours):
        element.position, element.color = position, (*colour, 1)
    links.new(ramp.outputs["Color"], shader.inputs["Base Color"])
    shader.inputs["Roughness"].default_value = {"wood": 0.45, "steel": 0.38, "brass": 0.34, "flint": 0.7}[name]
    shader.inputs["Metallic"].default_value = 0.0
    return value


def bake(obj, path):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device, scene.cycles.samples, scene.cycles.seed = "CPU", 48, 0
    scene.render.bake.margin = 6
    layers = {}
    for kind in ("colour", "ao"):
        image = bpy.data.images.new(obj.name + kind, ATLAS, ATLAS, float_buffer=True, alpha=False)
        for slot in obj.material_slots:
            nodes = slot.material.node_tree.nodes
            node = nodes.get("bake") or nodes.new("ShaderNodeTexImage")
            node.name, node.image = "bake", image
            nodes.active = node
        if kind == "colour":
            bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"})
        else:
            scene.world = scene.world or bpy.data.worlds.new("world")
            scene.world.light_settings.distance = 0.03
            bpy.ops.object.bake(type="AO")
        buffer = numpy.empty(ATLAS * ATLAS * 4, dtype=numpy.float32)
        image.pixels.foreach_get(buffer)
        layers[kind] = buffer.reshape(ATLAS, ATLAS, 4)[:, :, :3]
    shade = 0.30 + 0.70 * numpy.clip(layers["ao"], 0, 1) ** 1.2
    linear = numpy.clip(layers["colour"] * shade, 0, 1)
    srgb = numpy.where(linear <= 0.0031308, linear * 12.92, 1.055 * linear ** (1 / 2.4) - 0.055)
    final = bpy.data.images.new(obj.name + "albedo", ATLAS, ATLAS, alpha=False)
    final.colorspace_settings.name = "Non-Color"
    final.pixels.foreach_set(numpy.dstack([srgb, numpy.ones((ATLAS, ATLAS))]).astype(numpy.float32).ravel())
    final.filepath_raw, final.file_format = str(path), "PNG"
    final.save()
    return final


def export(obj, gun, path):
    """One vertex per distinct position, normal and coordinate; Unity's frame mirrors x, so the winding turns round."""
    mesh = obj.data
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers.active.data
    normals = [n.vector for n in mesh.corner_normals]
    found, rows, groups = {}, [], [[] for _ in MATERIALS]
    for triangle in mesh.loop_triangles:
        corners = []
        for loop in triangle.loops:
            p, n, t = mesh.vertices[mesh.loops[loop].vertex_index].co, normals[loop], uv[loop].uv
            key = tuple(round(v, 6) + 0.0 for v in (-p.x, p.y, p.z, -n.x, n.y, n.z, min(1, max(0, t.x)), min(1, max(0, t.y))))
            corners.append(found.setdefault(key, len(found)))
            if len(found) > len(rows):
                rows.append(key)
        if len(set(corners)) == 3:
            groups[triangle.material_index].append((corners[0], corners[2], corners[1]))
    flat = [i for group in groups for triangle in group for i in triangle]
    low = [round(min(r[a] for r in rows), 5) for a in range(3)]
    high = [round(max(r[a] for r in rows), 5) for a in range(3)]
    document = {
        "schemaVersion": 1, "model": gun["key"], "frame": "Unity: +Z muzzles, +Y up, firing grip at the origin; metres",
        "vertexCount": len(rows), "triangles": [len(group) for group in groups], "materials": list(MATERIALS), "boundsMinimum": low, "boundsMaximum": high,
        "muzzles": [[round(side * gun["spacing"], 5), gun["bore_y"], gun["muzzle_z"]] for side in (-1, 1)],
        "data": base64.b64encode(struct.pack("<%df" % (len(rows) * 8), *[v for r in rows for v in r]) + struct.pack("<%di" % len(flat), *flat)).decode("ascii"),
    }
    path.write_bytes((json.dumps(document, indent=1) + "\n").encode("utf-8"))
    return document


def preview(obj, image, gun):
    """Three views with the baked albedo, as the game's opaque material shows it."""
    scene = bpy.context.scene
    for slot in obj.material_slots:
        nodes, links = slot.material.node_tree.nodes, slot.material.node_tree.links
        nodes["bake"].image = image
        image.colorspace_settings.name = "sRGB"
        links.new(nodes["bake"].outputs["Color"], nodes["Principled BSDF"].inputs["Base Color"])
    scene.cycles.samples = 32
    scene.view_settings.view_transform = "Standard"
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.57, 0.60, 1)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    scene.collection.objects.link(sun)
    sun.data.energy, sun.data.angle = 3.0, 0.3
    sun.rotation_euler = Vector((-0.5, -1.0, 0.4)).to_track_quat("-Z", "Y").to_euler()
    low, high = Vector(obj.bound_box[0]), Vector(obj.bound_box[6])
    centre, span = (low + high) / 2, high.z - low.z
    for name, direction, up, part in (("side", (-1, 0, 0), (0, 1, 0), 1.0), ("top", (0, 1, 0), (-1, 0, 0), 1.0), ("three-quarter", (-0.75, 0.55, 0.55), (0, 1, 0), 0.9), ("lock", (-0.9, 0.35, 0.1), (0, 1, 0), 0.3)):
        camera = bpy.data.objects.new(name, bpy.data.cameras.new(name))
        scene.collection.objects.link(camera)
        z = Vector(direction).normalized()
        x = Vector(up).cross(z).normalized()
        y = z.cross(x)
        target = Vector((0, gun["lock_y"] + 0.01, gun["lock_z"])) if name == "lock" else centre
        camera.matrix_world = Matrix.Translation(target + z * 3) @ Matrix((x, y, z)).transposed().to_4x4()
        camera.data.type, camera.data.ortho_scale = "ORTHO", max(span * part, 0.18 if name == "lock" else 0) * 1.08
        scene.camera = camera
        scene.render.resolution_x, scene.render.resolution_y = 1200, 480
        scene.render.filepath = str(RENDERS / (gun["key"] + "-" + name + ".png"))
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(sun)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    OUT.mkdir(parents=True, exist_ok=True)
    RENDERS.mkdir(exist_ok=True)
    report = []
    for gun in (PISTOL, MUSKET):
        for other in list(bpy.data.objects):
            bpy.data.objects.remove(other)
        for old in list(bpy.data.materials):
            bpy.data.materials.remove(old)
        obj = build(gun)
        albedo, mesh = OUT / (gun["key"] + "-albedo.png"), OUT / (gun["key"] + "-model.json")
        document = export(obj, gun, mesh)
        image = bake(obj, albedo)
        preview(obj, image, gun)
        report.append({"model": gun["key"], "vertices": document["vertexCount"], "triangles": document["triangles"],
                       "boundsMinimum": document["boundsMinimum"], "boundsMaximum": document["boundsMaximum"],
                       "meshSha256": hashlib.sha256(mesh.read_bytes()).hexdigest(), "albedoSha256": hashlib.sha256(albedo.read_bytes()).hexdigest()})
    text = json.dumps({"blender": bpy.app.version_string, "generator": Path(__file__).name, "models": report}, indent=2) + "\n"
    (Path(__file__).resolve().parent / "build-report.json").write_bytes(text.encode("utf-8"))
    print(text)


if __name__ == "__main__":
    main()
