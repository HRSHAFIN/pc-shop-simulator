"""Reads a --gpu-profile log and prints one row per variation (pilot line 'say NAME') with the time of every render pass."""
import re, sys
from statistics import median

rows, name, now = [], 'start', None
for line in open(sys.argv[1], encoding='utf-8', errors='replace'):
    m = re.match(r'PILOT (\S+)\s*$', line)
    if m: name, now = m.group(1), None; continue
    if 'GPU PROFILE' in line:
        now = {'total': float(re.search(r'total ([\d.]+)ms', line).group(1))}
        if not rows or rows[-1][0] != name: rows.append((name, []))
        rows[-1][1].append(now); continue
    m = re.match(r'\s*-(.+?): ([\d.]+)ms', line)
    if m and now is not None: now[m.group(1)] = now.get(m.group(1), 0) + float(m.group(2))

short = {'Render Directional/SpotLight Shadows': 'shadows', 'Render Opaque Pass': 'opaque', 'Render 3D Transparent Pass': 'transp', 'Render Depth Pre-Pass': 'depth', 'Render Motion Pass': 'motion', 'Process SSAO': 'ssao', 'Process SSIL': 'ssil', 'Process SSR': 'ssr', 'Render Sky': 'sky', 'Copy Final Framebuffer (SSIL/SSR)': 'copy', 'Tonemap': 'tonemap', 'Glow': 'glow', 'SMAA': 'smaa', 'FSR2': 'fsr2', 'TAA': 'taa'}
cols = ['total'] + [k for k in short if any(k in p for _, ps in rows for p in ps)]
print(f"{'':22}" + ''.join(f"{short.get(c, c):>9}" for c in cols))
for name, ps in rows:
    ps = ps[1:] if len(ps) > 1 else ps          # the first one still holds the change
    print(f"{name:22}" + ''.join(f"{median([p.get(c, 0) for p in ps]):9.2f}" for c in cols))
