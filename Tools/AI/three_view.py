# -*- coding: utf-8 -*-
"""Blender：导入 OBJ/GLB，渲染正/侧/顶三视图（白底，正交）。

用法：
  blender -b -P Tools/AI/three_view.py -- --in mesh.obj --out D:\path\views
"""
import bpy
import math
import os
import sys

argv = sys.argv
argv = argv[argv.index("--") + 1:] if "--" in argv else []
args = {}
for i in range(0, len(argv) - 1, 2):
    args[argv[i].lstrip("-")] = argv[i + 1]

src = args["in"]
out = args["out"]
os.makedirs(out, exist_ok=True)
RES = int(args.get("res", 640))

bpy.ops.wm.read_factory_settings(use_empty=True)

if src.lower().endswith(".glb") or src.lower().endswith(".gltf"):
    bpy.ops.import_scene.gltf(filepath=src)
else:
    bpy.ops.wm.obj_import(filepath=src)

objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
if not objs:
    raise SystemExit("no mesh imported")

# 合并包围盒
mins = [1e9] * 3
maxs = [-1e9] * 3
for o in objs:
    for corner in o.bound_box:
        w = o.matrix_world @ __import__("mathutils").Vector(corner)
        for k in range(3):
            mins[k] = min(mins[k], w[k])
            maxs[k] = max(maxs[k], w[k])
center = [(mins[k] + maxs[k]) / 2 for k in range(3)]
size = max(maxs[k] - mins[k] for k in range(3))
dist = size * 3.0

# 世界白底
world = bpy.data.worlds.new("W")
bpy.context.scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (1, 1, 1, 1)
bg.inputs[1].default_value = 1.4

# 太阳光
light = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
bpy.context.collection.objects.link(light)
light.data.energy = 3.0
light.rotation_euler = (math.radians(50), math.radians(10), math.radians(30))

cam_data = bpy.data.cameras.new("Cam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = size * 1.25
cam = bpy.data.objects.new("Cam", cam_data)
bpy.context.collection.objects.link(cam)
bpy.context.scene.camera = cam

scene = bpy.context.scene
scene.render.resolution_x = RES
scene.render.resolution_y = RES
scene.render.film_transparent = False
scene.render.image_settings.file_format = "PNG"
try:
    scene.render.engine = "BLENDER_EEVEE_NEXT"
except Exception:
    scene.render.engine = "BLENDER_EEVEE"

views = {
    "front": ((center[0], center[1] - dist, center[2]), (math.radians(90), 0, 0)),
    "side": ((center[0] + dist, center[1], center[2]), (math.radians(90), 0, math.radians(90))),
    "top": ((center[0], center[1], center[2] + dist), (0, 0, 0)),
}

for name, (loc, rot) in views.items():
    cam.location = loc
    cam.rotation_euler = rot
    scene.render.filepath = os.path.join(out, name + ".png")
    bpy.ops.render.render(write_still=True)

print("VIEWS_OK", out)
