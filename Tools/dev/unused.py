"""Finds models and pictures that nothing in the game refers to. Usage: unused.py [write]
Works from the code: a model counts as used when its name appears in the code or the data; a picture when a used model carries its material
or the code names it. 'write' puts the unused ones into the exclude list of the export, so that they stay in the project but not in the game."""
import json, re, struct, sys
from pathlib import Path

root = Path(__file__).resolve().parents[2]
game, assets = root / 'Game', root / 'Game/Assets'
text = '\n'.join(p.read_text(encoding='utf-8') for p in list((game / 'Code').rglob('*.cs')) + list((root / 'Sim').rglob('*.cs')) + list((game / 'Data').rglob('*.json')) + list((root / 'Data').rglob('*.json') if (root / 'Data').exists() else []) if 'obj' not in p.parts and 'showcase' not in p.name and '/Dev/' not in p.as_posix())
words = set(re.findall(r'[A-Za-z0-9_\-]+', text))

def materials(glb):
    with open(glb, 'rb') as f:
        f.read(12); n, _ = struct.unpack('<II', f.read(8)); j = json.loads(f.read(n))
    return {m.get('name', '') for m in j.get('materials', [])}

used, unused_models, mats = [], [], set()
for g in sorted((assets / 'Models').rglob('*.glb')):
    stem = g.stem
    # Names put together in the code, such as Trim_1 or Tree{n}, count when their fixed part is there.
    parts = {stem, re.sub(r'\d+$', '', stem), re.sub(r'_\d+$', '_', stem), stem.split('_')[0]}
    if parts & words or any(p + '_' in text or f'/{p}{{' in text for p in parts): used.append(g); mats |= materials(g)
    else: unused_models.append(g)

unused = []
for j in sorted((assets / 'Textures/Props').glob('*.json')):
    if 'P_' + j.stem in mats or 'P_' + j.stem in words or j.stem in words: continue
    d = json.loads(j.read_text())
    unused.append((j.stem, [assets / 'Textures/Props' / d[k] for k in ('Diff', 'Nor', 'Arm') if d.get(k)] + [j]))
keep = {f for j in (assets / 'Textures/Props').glob('*.json') if j.stem not in {u[0] for u in unused} for k, f in json.loads(j.read_text()).items() if isinstance(f, str)}
files = [f for _, fs in unused for f in fs if f.name not in keep]
named = {f for _, fs in unused for f in fs} | {assets / 'Textures/Props' / k for k in keep}
files += [p for p in (assets / 'Textures/Props').iterdir() if p.suffix in ('.jpg', '.png') and p not in named]
for folder in ('Pbr', 'Screens', 'Photos'):
    for p in sorted((assets / 'Textures' / folder).iterdir()):
        if p.suffix not in ('.jpg', '.png'): continue
        base = re.sub(r'_(diff|nor|rough)$', '', p.stem)
        if base in words or p.stem in words or re.sub(r'\d+$', '', p.stem) in text or p.stem.lower() in {m.lower() for m in mats} or p.stem.startswith('keys_') or any(m.startswith('Screen_') and m[7:] == p.stem for m in mats): continue
        files.append(p)
print(f'{len(used)} models used, {len(unused_models)} not:'); print('  ' + ', '.join(p.relative_to(assets).as_posix() for p in unused_models))
size = 0
for f in sorted(set(files)):
    i = f.parent / (f.name + '.import'); kb = 0
    if i.exists() and (m := re.search(r'path(?:\.\w+)?="res://(.+?)"', i.read_text())): p = game / m.group(1); kb = p.stat().st_size / 1024 if p.exists() else 0
    size += kb; print(f'  {kb / 1024:6.1f} MB  {f.relative_to(assets).as_posix()}')
print(f'{size / 1024:.0f} MB of pictures without use')
if 'write' in sys.argv:
    cfg = game / 'export_presets.cfg'; s = cfg.read_text(encoding='utf-8')
    out = ','.join(sorted(f.relative_to(game).as_posix() for f in set(files) | set(unused_models)))
    old = re.search(r'exclude_filter="([^"]*)"', s).group(1)
    fixed = [e for e in old.split(',') if e and not e.startswith('Assets/')]
    cfg.write_text(s.replace(f'exclude_filter="{old}"', 'exclude_filter="' + ','.join(fixed + [out]) + '"'), encoding='utf-8', newline='\n'); print('written to', cfg)
