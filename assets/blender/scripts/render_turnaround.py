# Renders an orthographic turnaround of the golfer concept with toon shading + outlines (Cycles CPU + Freestyle).
# blender -b --python render_turnaround.py -- in.blend outdir [width=900] [samples=24] [views=front,three_quarter,side,back]
#                                            [ortho_scale=2.05] [target_z=0.90] [file_suffix]
# Concept sheet used: width 720, samples 20; face close-ups: ortho 0.72, target_z 1.38, suffix _close.
import bpy, sys, math, os
from mathutils import Vector
argv = sys.argv[sys.argv.index('--') + 1:]
BLEND, OUTDIR, RES = argv[0], argv[1], int(argv[2]) if len(argv) > 2 else 900
SAMPLES = int(argv[3]) if len(argv) > 3 else 24
VIEWS = argv[4].split(',') if len(argv) > 4 else ['front', 'three_quarter', 'side', 'back']
ORTHO = float(argv[5]) if len(argv) > 5 else 2.05
TZ = float(argv[6]) if len(argv) > 6 else 0.90
SUFFIX = argv[7] if len(argv) > 7 else ''
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = SAMPLES
sc.cycles.use_denoising = True
sc.render.film_transparent = True
sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
sc.render.resolution_x = RES; sc.render.resolution_y = int(RES * 1.35)
sc.render.use_freestyle = True; sc.render.line_thickness_mode = 'ABSOLUTE'; sc.render.line_thickness = max(1.2, RES / 520)
fs = sc.view_layers[0].freestyle_settings
ls = fs.linesets[0] if len(fs.linesets) else fs.linesets.new('Lines')
ls.select_by_visibility = True; ls.select_by_edge_types = True
ls.select_silhouette = True; ls.select_border = True; ls.select_crease = False; ls.select_contour = True
ls.linestyle = ls.linestyle or bpy.data.linestyles.new('LDK_Line')
ls.linestyle.color = (0.10, 0.07, 0.06); ls.linestyle.thickness = max(1.2, RES / 520)
world = bpy.data.worlds.new('W'); sc.world = world; world.use_nodes = True
bg = world.node_tree.nodes['Background']; bg.inputs[0].default_value = (0.55, 0.60, 0.70, 1); bg.inputs[1].default_value = 0.35
sun = bpy.data.objects.new('Key', bpy.data.lights.new('Key', 'SUN')); sc.collection.objects.link(sun)
sun.data.energy = 3.2; sun.data.angle = math.radians(3)
cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = ORTHO
target = Vector((0, 0, TZ))
angles = {'front': 0, 'three_quarter': 35, 'side': 90, 'back': 180}
os.makedirs(OUTDIR, exist_ok=True)
for v in VIEWS:
    a = math.radians(angles[v])
    d = Vector((math.sin(a), -math.cos(a), 0.0))
    cam.location = target + d * 6 + Vector((0, 0, 0.0))
    cam.rotation_euler = (math.radians(90), 0, a)
    # light follows the camera so every view reads the same: key from upper camera-left
    la = a - math.radians(40)
    sun.rotation_euler = (math.radians(50), 0, la + math.radians(180) * 0 )
    sun.rotation_euler = (math.radians(45), 0, la)
    sc.render.filepath = os.path.join(OUTDIR, 'golfer_%s%s.png' % (v, SUFFIX))
    bpy.ops.render.render(write_still=True)
    print('rendered', v)
