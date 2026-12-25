"""Texts in the language file that nothing in the game uses. spare.py lists them, 'spare.py cut' takes them out of every language file.
A text counts as used when the code or the tables name its id, or build ids from its first part ($"role.{x}")."""
import json, re, sys
from pathlib import Path
from texts import ROOT, flat, write

files = sorted((ROOT / 'Game/Data/text').glob('*.json'))
code = '\n'.join(p.read_text(encoding='utf8') for d in ('Game/Code', 'Sim') for p in (ROOT / d).rglob('*.cs') if 'obj' not in p.parts and 'bin' not in p.parts)
data = '\n'.join(p.read_text(encoding='utf8') for p in (ROOT / 'Game/Data').glob('*.json') if p.name != 'showcase.json')
named = set(re.findall(r'"([A-Za-z0-9\-_]+(?:\.[A-Za-z0-9\-_]+)+)"', code + data))
begun = {m for m in re.findall(r'\$@?"([a-z0-9\-]+\.[^"{ ]*)\{', code)}
english = dict(flat(json.loads((ROOT / 'Game/Data/text/en.json').read_text('utf8'))))
spare = [k for k in english if k not in named and not any(k.startswith(b) for b in begun)]
print(f'{len(english)} texts, {len(spare)} of them unused'); [print(f'  {k} = {english[k][:110]}') for k in spare]
if 'cut' in sys.argv and spare:
    for f in files: write(f, {k: v for k, v in flat(json.loads(f.read_text('utf8'))) if k not in spare})
    print(f'taken out of {len(files)} file(s)')
