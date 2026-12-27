import os, json, shutil, math

BLENDER_DIR = r'D:/VSProjects/OpenGL/Graphics_Game/blender'
MODEL_DIR = r'D:/VSProjects/OpenGL/Graphics_Game/model'
TEX_DIR = os.path.join(MODEL_DIR, 'textures')
DUMP = os.path.join(BLENDER_DIR, 'paper_world_dump.txt')
MATS_JSON = os.path.join(BLENDER_DIR, 'paper_mats.json')
os.makedirs(TEX_DIR, exist_ok=True)

# (level, matName) -> texture path
mats = json.load(open(MATS_JSON, encoding='utf-8'))
mat_lookup = {}
cutoff_lookup = {}
uv_lookup = {}
for m in mats:
    lv = {'Level01_Sunlight': 'Level_1', 'Level02_Rain': 'Level_2', 'Level03_Duel': 'Level_3'}[m['level']]
    mat_lookup[(lv, m['mat'])] = m['texture']
    cutoff_lookup[(lv, m['mat'])] = m['cutoff']
    # Unity .mat 里的 _MainTex_ST：世界顶点dump中的 UV 是 0..1 局部 UV，
    # 真正的图集子区域必须靠 uv * scale + offset 烘焙。
    uv_lookup[(lv, m['mat'])] = (m['scale'], m['offset'])

# 解析 dump
levels = {}  # level -> list of meshes
cur_level = None
cur_mesh = None
for line in open(DUMP, encoding='utf-8'):
    parts = line.rstrip('\n').split('\t')
    tag = parts[0]
    if tag == 'LEVEL':
        cur_level = parts[1]
        levels[cur_level] = []
        cur_mesh = None
    elif tag == 'MESH':
        # MESH level goName matName sx sy ox oy cutoff vertCount triCount
        cur_mesh = {
            'name': parts[2], 'mat': parts[3],
            'scale': [float(parts[4]), float(parts[5])],
            'offset': [float(parts[6]), float(parts[7])],
            'cutoff': float(parts[8]),
            'nvert': int(parts[9]), 'ntri': int(parts[10]),
            'verts': [], 'tris': [],
        }
        levels[cur_level].append(cur_mesh)
    elif tag == 'V' and cur_mesh is not None:
        # V x y z nx ny nz u v
        cur_mesh['verts'].append(tuple(float(x) for x in parts[1:9]))
    elif tag == 'T' and cur_mesh is not None:
        cur_mesh['tris'].append(tuple(int(x) for x in parts[1:4]))

# Level_1 按 Unity prefab 拆成「一个皮影一个 obj」，其余关卡保持整关合并导出
SPLIT_LEVELS = {'Level_1'}
# world dump 中 Rod_1/Rod_2 与 Plank_Color/Stone_Color 名下的 Paper_Rod 坐标完全重复，
# 保留后者（归属明确）以保证每根杆只导出一次。
DUPLICATE_ROD_NAMES = {'Rod_1', 'Rod_2'}


def write_level(lv, meshes, obj_path, mtl_path, tex_prefix):
    obj_name = os.path.splitext(os.path.basename(obj_path))[0]
    mtl_name = os.path.splitext(os.path.basename(mtl_path))[0]
    obj = [f'# Paper level {lv}', f'mtllib {mtl_name}.mtl']
    mtl = [f'# Paper level {lv}']
    used_mats = {}
    vbase = 0

    for mi, mesh in enumerate(meshes):
        objname = f'{mesh["name"]}_{mi}'
        key = (lv, mesh['mat'])
        texpath = mat_lookup.get(key)
        # 唯一材质名 / 贴图名
        matname = f'{lv}_{mesh["mat"]}'
        matname = matname.replace(' ', '_').replace('(', '').replace(')', '')
        if matname not in used_mats:
            used_mats[matname] = True
            mtl.append(f'newmtl {matname}')
            mtl.append('Ka 1.000000 1.000000 1.000000')
            # Paper_Rod 是 URP Lit 无贴图材质，_BaseColor=(0.35,0.2,0.1) sRGB；
            # 着色器以线性 Kd 使用，这里预先做 sRGB->线性转换。
            if mesh['mat'] == 'Paper_Rod':
                mtl.append('Kd 0.100300 0.033104 0.010000')
            else:
                mtl.append('Kd 1.000000 1.000000 1.000000')
            mtl.append('Ks 0.000000 0.000000 0.000000')
            mtl.append('d 1.000000')
            # 使用 Unity .mat 中的真实 _Cutoff（world dump 中该字段固定为 0.5，
            # 例如 01_Courtyard_Wall 的 _Cutoff=0.321，用 0.5 会把整面墙裁掉）。
            if texpath and os.path.exists(texpath):
                mtl.append(f'cutoff {cutoff_lookup.get(key, mesh["cutoff"]):.6f}')
                texname = f'{matname}.png'
                dst = os.path.join(TEX_DIR, texname)
                if not os.path.exists(dst):
                    shutil.copy2(texpath, dst)
                mtl.append(f'map_Kd {tex_prefix}{texname}')
            else:
                print('WARN missing texture:', key, texpath)

        obj.append(f'o {objname}')
        obj.append(f'usemtl {matname}')
        for x, y, z, nx, ny, nz, u, v in mesh['verts']:
            obj.append(f'v {x:.6f} {y:.6f} {z:.6f}')
        for x, y, z, nx, ny, nz, u, v in mesh['verts']:
            obj.append(f'vn {nx:.6f} {ny:.6f} {nz:.6f}')
        # 烘焙图集 UV：uv * _MainTex_ST.xy + _MainTex_ST.zw
        # 世界顶点 dump 中的 UV 是 0..1 局部 UV，真实图集子区域来自 .mat 的 ST。
        (sx, sy), (ox, oy) = uv_lookup.get(key, ([1.0, 1.0], [0.0, 0.0]))
        for x, y, z, nx, ny, nz, u, v in mesh['verts']:
            obj.append(f'vt {ox + u * sx:.6f} {oy + v * sy:.6f}')
        # 双面：正反面各写一份，避免背面剔除导致纸片不可见
        # 注意：三角形索引是 mesh 内局部索引，必须加全局顶点偏移 vbase
        for a, b, c in mesh['tris']:
            ai, bi, ci = a + vbase + 1, b + vbase + 1, c + vbase + 1
            obj.append(f'f {ai}/{ai}/{ai} {bi}/{bi}/{bi} {ci}/{ci}/{ci}')
            obj.append(f'f {ci}/{ci}/{ci} {bi}/{bi}/{bi} {ai}/{ai}/{ai}')
        vbase += len(mesh['verts'])

    with open(obj_path, 'w', encoding='utf-8') as fp:
        fp.write('\n'.join(obj) + '\n')
    with open(mtl_path, 'w', encoding='utf-8') as fp:
        fp.write('\n'.join(mtl) + '\n')
    return f'{obj_name}: {len(meshes)} meshes, {sum(len(m["verts"]) for m in meshes)} verts, {sum(len(m["tris"]) for m in meshes)} tris, {len(used_mats)} materials'


# 生成每个关卡的 OBJ + MTL（保留合并版供程序渲染，Level_1 另按皮影拆出独立 obj）
report = []
for lv, meshes in levels.items():
    if lv in SPLIT_LEVELS:
        meshes = [m for m in meshes if m['name'] not in DUPLICATE_ROD_NAMES]
    report.append(write_level(
        lv, meshes,
        os.path.join(MODEL_DIR, f'{lv}.obj'),
        os.path.join(MODEL_DIR, f'{lv}.mtl'),
        'textures/',
    ))
    if lv in SPLIT_LEVELS:
        split_dir = os.path.join(MODEL_DIR, lv)
        os.makedirs(split_dir, exist_ok=True)
        groups = {}
        for m in meshes:
            groups.setdefault(m['name'], []).append(m)
        for name, group in groups.items():
            report.append('  ' + write_level(
                lv, group,
                os.path.join(split_dir, f'{name}.obj'),
                os.path.join(split_dir, f'{name}.mtl'),
                '../textures/',
            ))

print('\n'.join(report))
print('textures in model/textures:', len([f for f in os.listdir(TEX_DIR) if f.endswith('.png')]))
with open(os.path.join(BLENDER_DIR, 'paper_obj_report.txt'), 'w', encoding='utf-8') as fp:
    fp.write('\n'.join(report) + '\n')
