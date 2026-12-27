import bpy
import os

MODEL_DIR = r'D:/VSProjects/OpenGL/Graphics_Game/model'
OUT_DIR = r'D:/VSProjects/OpenGL/Graphics_Game/blender'

for lv in ['Level_1', 'Level_2', 'Level_3']:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    obj_path = os.path.join(MODEL_DIR, lv + '.obj')
    before = set(bpy.data.objects)
    bpy.ops.wm.obj_import(
        filepath=obj_path,
        forward_axis='NEGATIVE_Z',
        up_axis='Y',
        use_split_objects=True,
    )
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH']
    mats = set(m.name for o in meshes for m in o.data.materials if m)
    images = set(i.name for i in bpy.data.images if i.source == 'FILE')
    out = os.path.join(OUT_DIR, lv + '_paper.blend')
    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f'{lv}: {len(meshes)} meshes, {len(mats)} materials, {len(images)} images -> {out}')
