import os, re, json

ROOT = r'D:/UnityProjects/AnUnfinishedScene/Assets'
PAPER = r'D:/UnityProjects/AnUnfinishedScene/Assets/Resources/prefabs/paper'
OUT = r'D:/VSProjects/OpenGL/Graphics_Game/blender/paper_mats.json'

g2p = {}
for dp, dn, fs in os.walk(ROOT):
    for f in fs:
        if f.endswith('.meta'):
            p = os.path.join(dp, f)
            try:
                t = open(p, encoding='utf-8', errors='replace').read()
            except Exception:
                continue
            m = re.search(r'^guid:\s*([0-9a-f]+)', t, re.M)
            if m:
                g2p[m.group(1)] = p[:-5]

rows = []
for dp, dn, fs in os.walk(PAPER):
    for f in fs:
        if not f.endswith('.mat'):
            continue
        p = os.path.join(dp, f)
        t = open(p, encoding='utf-8', errors='replace').read()
        m = re.search(r'- _poly:\s*\n\s*m_Texture:\s*\{fileID:\s*\d+,\s*guid:\s*([0-9a-f]+)', t)
        if not m:
            continue
        guid = m.group(1)
        sc = re.search(r'm_Scale:\s*\{x:\s*([\d.eE+-]+),\s*y:\s*([\d.eE+-]+)', t)
        off = re.search(r'm_Offset:\s*\{x:\s*([\d.eE+-]+),\s*y:\s*([\d.eE+-]+)', t)
        cut = re.search(r'- _Cutoff:\s*([\d.]+)', t)
        texpath = g2p.get(guid, 'MISSING')
        level = os.path.basename(os.path.dirname(p))
        rows.append({
            'level': level,
            'mat': os.path.basename(f)[:-4],
            'guid': guid,
            'scale': [float(sc.group(1)), float(sc.group(2))] if sc else [1, 1],
            'offset': [float(off.group(1)), float(off.group(2))] if off else [0, 0],
            'cutoff': float(cut.group(1)) if cut else 0.5,
            'texture': texpath,
        })

with open(OUT, 'w', encoding='utf-8') as fp:
    json.dump(rows, fp, ensure_ascii=False, indent=2)

print('mats with _poly:', len(rows))
print('unique textures:', len(set(r['guid'] for r in rows)))
for r in rows:
    print(r['level'], r['mat'], '|', os.path.basename(r['texture']), '| sc', r['scale'], 'off', r['offset'], 'cut', r['cutoff'])
