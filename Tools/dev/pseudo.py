"""Makes a language that nobody speaks, for finding texts that do not come from the language table: every text stands between ‹ and ›, has accents, and is a third longer.
Usage: pseudo.py, then start the game with --language=zz (play.sh with ARGS="--language=zz --words=FILE"). Words outside of the brackets were written into the code; what does not fit is too tight for a translation."""
import json, os, re, sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from texts import flat, write
ROOT = Path(__file__).resolve().parents[2]
ODD = str.maketrans('aeiouyAEIOUYcnCN', 'áéíóúýÁÉÍÓÚÝçñÇÑ')

def odd(text):
    # Values such as {0} and {0|day|days} stay as they are, apart from the words in them.
    parts = re.split(r'(\{[^{}]*\})', text)
    for i, p in enumerate(parts):
        if i % 2 == 0: parts[i] = p.translate(ODD)
        elif '|' in p: a, *forms = p[1:-1].split('|'); parts[i] = '{' + '|'.join([a, *(f.translate(ODD) for f in forms)]) + '}'
    letters = sum(c.isalpha() for c in re.sub(r'\{[^{}]*\}', '', text))
    return '‹' + ''.join(parts) + '~' * round(letters / 4) + '›'

data = ROOT / 'Game/Data'
all = dict(flat(json.loads((data / 'text/en.json').read_text('utf8'))))
for p in json.loads((data / 'products.json').read_text('utf8')): all['product.' + p['Id']] = p['Tagline']
for f in json.loads((data / 'furniture.json').read_text('utf8')): all |= {f'furniture.{f["Id"]}.name': f['Name'], f'furniture.{f["Id"]}.in-text': f['Name'].lower(), f'furniture.{f["Id"]}.text': f['Text']}
to = Path(os.environ['APPDATA']) / 'PC Shop Simulator/test/languages'
to.mkdir(parents=True, exist_ok=True)
write(to / 'zz.json', {k: odd(v) if v.strip() else v for k, v in all.items()})
print(to / 'zz.json', len(all), 'texts')
