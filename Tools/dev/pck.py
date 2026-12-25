"""Lists what takes up the space in the exported game. Usage: pck.py [FILE] [N]"""
import collections, re, struct, sys
from pathlib import Path

path = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[2] / 'Build/PC Shop Simulator/PC Shop Simulator.pck'; top = int(sys.argv[2]) if len(sys.argv) > 2 else 30
with open(path, 'rb') as f:
    magic, version, *_ = struct.unpack('<4s4I', f.read(20)); flags, base = struct.unpack('<IQ', f.read(12))
    if version >= 3: f.seek(struct.unpack('<Q', f.read(8))[0])
    else: f.read(64)
    files = []
    for _ in range(struct.unpack('<I', f.read(4))[0]):
        n = struct.unpack('<I', f.read(4))[0]; name = f.read(n).rstrip(b'\0').decode(); _, size = struct.unpack('<QQ', f.read(16)); f.read(20); files.append((name, size))
print(magic.decode(), version, len(files), 'files', f'{sum(s for _, s in files) / 1048576:.0f} MB')
kinds = collections.Counter(); names = collections.Counter()
for n, s in files:
    kinds[re.sub(r'^.*?((\.[a-z0-9]+){1,2})$', r'\1', re.sub(r'-[0-9a-f]{32}', '', n))] += s
    names[re.sub(r'-[0-9a-f]{32}.*', '', n.split('/')[-1])] += s
print('  '.join(f'{k} {v / 1048576:.0f}' for k, v in kinds.most_common(12)))
for k, v in names.most_common(top): print(f'{v / 1048576:7.1f} MB  {k}')
