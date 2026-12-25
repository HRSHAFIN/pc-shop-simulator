"""Writes the tables of the design document from the tables of the game, so that they cannot differ. Usage: design.py
In the document everything between <!-- NAME --> and <!-- / --> is replaced by the table NAME below."""
import json, re
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]; DOC = ROOT / 'docs/02-Game-Design-Document.md'
def data(n): return json.loads((ROOT / f'Game/Data/{n}.json').read_text('utf8'))
P, F, E, S, T = data('products'), data('furniture'), data('economy'), data('staff'), data('suppliers')
X = data('text/en')

def taka(n):
    s = str(abs(n)); head, tail = s[:-3], s[-3:]
    while len(head) > 2: tail = head[-2:] + ',' + tail; head = head[:-2]
    return ('-' if n < 0 else '') + '৳' + (head + ',' if head else '') + tail
def text(i):
    at = X
    for k in i.split('.'): at = at[k]
    return at
def pct(x): return f'{x * 100:.1f}'.rstrip('0').rstrip('.') + ' %'
def days(a, b): return 'same day' if b == 0 else 'next day' if (a, b) == (1, 1) else f'{a} days' if a == b else f'{a} to {b} days'
def table(head, rows): return '\n'.join(['| ' + ' | '.join(head) + ' |', '|' + '---|' * len(head)] + ['| ' + ' | '.join(str(c) for c in r) + ' |' for r in rows])

def products():
    groups = [('CPU', 'cpu'), ('Graphics cards', 'gpu'), ('Boards', 'motherboard'), ('Memory', 'ram'), ('SSD', 'ssd'), ('Hard drives', 'hdd'), ('Power supplies', 'psu'), ('Cases', 'case'), ('Coolers', 'cooler'), ('Fans, paste', 'fan paste'),
        ('Monitors', 'monitor'), ('Keyboards, mice, pads', 'keyboard mouse mousepad'), ('Headsets, speakers', 'headset speaker'), ('Microphones, webcams', 'microphone webcam'), ('Controllers', 'controller'), ('Network', 'networking'), ('Battery backups', 'ups'),
        ('Cables, adapters, accessories', 'cable adapter accessory'), ('Chairs', 'chair'), ('Laptops, complete PCs', 'laptop desktop'), ('Laptop parts', 'mobile')]
    rows = []
    for name, ids in groups:
        g = [p for p in P if p['Category'] in ids.split()]; rows.append((name, len(g), f"{taka(min(p['Price'] for p in g))} to {taka(max(p['Price'] for p in g))}"))
    assert sum(r[1] for r in rows) == len(P), 'a category is missing in the table'
    later = sum(1 for p in P if p.get('Launch'))
    return f"{len(P)} products of {len({p['Brand'] for p in P})} invented brands in {len({p['Category'] for p in P})} categories. {later} of them appear later as **launches**.\n\n" + table(['Group', 'Products', 'Prices at the start'], rows)
def suppliers(): return table(['Supplier', 'Level', 'Time', 'Minimum, fee', 'Price of the market', 'Bad items', 'Bad cartons', 'Pays for them'],
    [(s['Name'] + (' (used)' if s.get('Used') else ''), s['Level'], days(s['DaysMin'], s['DaysMax']), f"{taka(s['MinOrder']) if s['MinOrder'] else 'none'}, {taka(s['Fee']) if s['Fee'] else 'none'}", pct(s['Price']), pct(s['Faulty']), pct(s['Careless']), pct(s['Pays'])) for s in T['Suppliers']])
def margins():
    w = T['Wholesale']; by = {}
    for k, v in w.items(): by.setdefault(v, []).append(text(f'category.{k}.in-text'))
    return table(['Share of the list price that a shop pays', 'Goods'], [(pct(v), ', '.join(n)) for v, n in sorted(by.items(), reverse=True)])
def conditions(): return table(['Condition', 'Cheaper than new', 'Warranty', 'People value it at'], [(text(f'condition.{k}'), pct(c['Off'] / 100), 'as new' if c['Warranty'] > 999 else f"{c['Warranty']} days", pct(c['Trust'])) for k, c in E['Conditions'].items()])
def shipping(): return table(['Way', 'Customer pays', 'It costs you', 'Time'], [(text(f"shipping.{s['Id']}"), taka(s['Charge']) if s['Charge'] else 'nothing', taka(s['Cost']) if s['Cost'] else 'nothing', 'when they come by' if s['DaysMax'] == 0 else days(s['DaysMin'], s['DaysMax'])) for s in E['Shipping']])
def staff(): return table(['Job', 'Usual pay a day'] + (['From level'] if any(r.get('Level', 0) > 1 for r in S['Roles']) else []) + ['Work'], [(text(f"role.{r['Id']}.name"), taka(r['Wage'])) + ((r['Level'],) if any(q.get('Level', 0) > 1 for q in S['Roles']) else ()) + (text(f"role.{r['Id']}.text"),) for r in S['Roles']])
def loans(): return table(['Loan', 'Interest', 'Days', 'Level'], [(taka(l['Amount']), pct(l['Interest']), l['Days'], l['Level']) for l in E['Loans']])
def adverts(): return table(['Advertising', 'Price', 'Days', 'Visitors', 'Level'], [(text(f"campaign.{c['Id']}.name"), taka(c['Price']), c['Days'], f"+{(c['Visitors'] - 1) * 100:.0f} %", c['Level']) for c in E['Campaigns']])
def space(): return table(['Space', 'Price', 'Level', 'Rent a day afterwards'], [(text(f"expansion.{x['Id']}.name"), taka(x['Price']), x['Level'], taka(E['Rent'][x['Stage']])) for x in E['Expansions']])
def tools(): return table(['Equipment', 'Price', 'Level', 'What it does'], [(text(f"tool.{t['Id']}.name"), taka(t['Price']), t['Level'], text(f"tool.{t['Id']}.text")) for t in E['Tools']])
def furniture(): return f"{len(F)} kinds from {taka(min(f['Price'] for f in F))} to {taka(max(f['Price'] for f in F))}"
def start(): return f"**Career** starts with {taka(E['StartCash']['Career'])}, a few cartons and the basic furniture. **Free play** starts with {taka(E['StartCash']['Sandbox'])} and everything unlocked. The rent of the first shop is {taka(E['Rent'][1])} a day."

if __name__ == '__main__':
    doc = DOC.read_text('utf8'); done = []
    def put(m):
        done.append(m[1]); return f'<!-- {m[1]} -->{m[2]}{globals()[m[1]]()}{m[2]}<!-- / -->'
    doc = re.sub(r'<!-- ([a-z]+) -->(\n?).*?\n?<!-- / -->', put, doc, flags=re.S)
    DOC.write_text(doc, encoding='utf8', newline='\n'); print(f'{len(done)} parts written: ' + ', '.join(done))
