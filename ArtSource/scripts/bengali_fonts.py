"""Makes the two Bengali typefaces that stand behind Barlow from the variable font Anek Bangla (Open Font License).

BengaliDigits: only the digits and the Taka sign, enlarged so that they are as high as the figures of Barlow.
AnekBangla: all letters, for names that players type and for a translation.
Both get the line height of Barlow: the engine makes every line as high as the tallest typeface behind it, so all texts of the game would be half as high again."""
import sys
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.ttLib.scaleUpem import scale_upem
from fontTools.varLib import instancer
from fontTools import subset

ROOT = Path(__file__).resolve().parents[2]
SOURCE, OUT = ROOT / 'ArtSource/fonts/AnekBangla-wdth-wght.ttf', ROOT / 'Game/Assets/Fonts'
DIGITS = [*range(0x09E6, 0x09F0), 0x09F3]
LARGER = 1.09  # 0.64 em high, the figures of Barlow 0.70

def named(font, family, style):
    for n in font['name'].names:
        if n.nameID in (1, 16): n.string = family
        elif n.nameID in (2, 17): n.string = style
        elif n.nameID == 4: n.string = f'{family} {style}'
        elif n.nameID == 6: n.string = f'{family.replace(" ", "")}-{style}'

def lines(font):
    em = font['head'].unitsPerEm; up, down = round(1.0 * em), round(0.2 * em)
    h, o = font['hhea'], font['OS/2']
    h.ascent, h.descent, h.lineGap = up, -down, 0
    o.sTypoAscender, o.sTypoDescender, o.sTypoLineGap, o.usWinAscent, o.usWinDescent = up, -down, 0, up, down

def only(font, codes, features):
    o = subset.Options(); o.layout_features = features; o.name_IDs = ['*']; o.notdef_outline = True; o.hinting = False
    s = subset.Subsetter(o); s.populate(unicodes=codes); s.subset(font)

for weight, style in ((500, 'Medium'), (700, 'Bold')):
    font = instancer.instantiateVariableFont(TTFont(SOURCE), {'wght': weight, 'wdth': 100}, inplace=False)
    letters = [c for c in font.getBestCmap() if 0x0980 <= c <= 0x09FF or c in (0x0964, 0x0965, 0x200C, 0x200D, 0x25CC)]
    only(font, letters, ['*']); lines(font); named(font, 'Anek Bangla', style); font.save(OUT / f'AnekBangla-{style}.ttf')

    font = instancer.instantiateVariableFont(TTFont(SOURCE), {'wght': weight, 'wdth': 100}, inplace=False)
    only(font, DIGITS, []); em = font['head'].unitsPerEm
    scale_upem(font, round(em * LARGER)); font['head'].unitsPerEm = em
    lines(font); named(font, 'Bengali Digits', style); font.save(OUT / f'BengaliDigits-{style}.ttf')
    print(style, 'letters', len(letters))
