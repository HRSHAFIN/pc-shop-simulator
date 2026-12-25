"""Puts together the licence texts that have to travel with the game: docs/Licences.txt. export.sh copies the file next to the exe.
Run again after a new version of the engine or of .NET, or when something from outside is added. Usage: licences.py"""
import glob, os, re, subprocess, tempfile
from pathlib import Path

root = Path(__file__).resolve().parents[2]; godot = next((root / 'Tools/godot').glob('*/*_console.exe'))
read = lambda p: Path(p).read_text(encoding='utf-8', errors='replace').replace('\r\n', '\n').strip()
with tempfile.TemporaryDirectory() as t:
    f = Path(t) / 'godot.txt'; subprocess.run([str(godot), '--headless', '--path', str(root / 'Game'), '--script', str(root / 'Tools/dev/licences.gd'), '--', f.as_posix()], check=True, capture_output=True, timeout=60); engine = read(f)
packs = Path(os.environ['USERPROFILE']) / '.nuget/packages/microsoft.netcore.app.runtime.win-x64'
net = max((p for p in packs.iterdir() if (p / 'LICENSE.TXT').exists()), key=lambda p: [int(n) for n in re.findall(r'\d+', p.name)])
brand = sorted({read(f).splitlines()[0] for f in glob.glob(str(root / 'ArtSource/fonts/brand/OFL-*.txt'))})
line = '=' * 100
part = lambda title, text: f'\n\n{line}\n{title}\n{line}\n\n{text.strip()}\n'
out = 'PC Shop Simulator: licences\n\nThis game contains work of other people. Their terms allow this use; most of them ask that these texts travel with the game.\nEverything not named here was made for this game. All product and company names in the game are invented.\n'
out += part('1. People and their movements: Microsoft Rocketbox Avatar Library (https://github.com/microsoft/Microsoft-Rocketbox)', read(root / 'ArtSource/rocketbox/LICENSE.md'))
out += part('2. Lettering: Barlow (https://github.com/jpt/barlow) and Anek Bangla (https://github.com/EkType/Anek). "Bengali Digits" is cut out of Anek Bangla and scaled for this game', read(root / 'Game/Assets/Fonts/OFL-AnekBangla.txt').lstrip('\ufeff').splitlines()[0] + '\n' + read(root / 'Game/Assets/Fonts/OFL.txt'))
out += part('3. Lettering that appears only as pictures on boxes and signs, all under the SIL Open Font License 1.1 (text: see 2)', '\n'.join(brand))
out += part('4. Public domain (CC0). No terms; named here with thanks', '''Surfaces, street props and some furniture: Poly Haven, https://polyhaven.com
Sounds: rubberduck on OpenGameArt (100 CC0 SFX; https://opengameart.org/content/100-cc0-sfx-2; https://opengameart.org/content/80-cc0-rpg-sfx; https://opengameart.org/content/100-cc0-metal-and-wood-sfx)
Sounds: Fantozzi (Fantozzi's Footsteps), https://opengameart.org/content/fantozzis-footsteps-grasssand-stone
Sounds: Kenney (RPG Audio, Casino Audio, 51 UI sound effects), https://kenney.nl and https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks''')
out += part('5. .NET (https://dotnet.microsoft.com)', read(net / 'LICENSE.TXT'))
out += part('6. .NET: notices of parts of other people', read(net / 'THIRD-PARTY-NOTICES.TXT'))
out += part('7. Godot Engine (https://godotengine.org/license)', engine)
(root / 'docs/Licences.txt').write_text(out, encoding='utf-8', newline='\n'); print('docs/Licences.txt', len(out) // 1024, 'KB, .NET', net.name)
