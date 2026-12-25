"""Adds texts to a language file. texts.py add FLAT.json [LANG]: FLAT holds "group.id": "text" pairs.
The language files are nested by the points of the ids and sorted, so that translators find related texts together."""
import json, sys
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]

def flat(d, at=''):
    for k, v in d.items():
        if isinstance(v, dict): yield from flat(v, at + k + '.')
        else: yield at + k, v

def key(k): return (0, int(k), '') if k.isdigit() else (1, 0, k.lower())

def nested(pairs):
    out = {}
    for k, v in pairs.items():
        *groups, last = k.split('.')
        at = out
        for g in groups:
            at = at.setdefault(g, {})
            if not isinstance(at, dict): raise SystemExit(f'{k}: {g} is a text and a group')
        if isinstance(at.get(last), dict): raise SystemExit(f'{k} is a text and a group')
        at[last] = v
    return out

def ordered(d): return {k: ordered(v) if isinstance(v, dict) else v for k, v in sorted(d.items(), key=lambda x: key(x[0]))}

def write(path, pairs): path.write_text(json.dumps(ordered(nested(pairs)), ensure_ascii=False, indent=1) + '\n', encoding='utf8', newline='\n')

if __name__ == '__main__':
    lang = sys.argv[3] if len(sys.argv) > 3 else 'en'
    path = ROOT / 'Game/Data/text' / f'{lang}.json'
    old = dict(flat(json.loads(path.read_text('utf8')))) if path.exists() else {}
    new = json.loads(Path(sys.argv[2]).read_text('utf8'))
    for k, v in new.items():
        if k in old and old[k] != v: print('changed', k, ':', old[k], '->', v)
    before = len(old); old.update(new)
    write(path, old); print(f'{before} -> {len(old)} texts')
