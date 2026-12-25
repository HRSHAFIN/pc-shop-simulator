# Asset licences

Everything that is not listed here was made for this project: all rules, code, products, furniture, boxes, signs, posters, screens, icons, most sounds and all music. The scripts are in `ArtSource/scripts`.

The full licence texts that must travel with the game are in `Licences.txt`. `Tools/dev/export.sh` puts the file next to the program; `Tools/dev/licences.py` writes it again after changes.

## People

| What | Source | Licence |
|---|---|---|
| 28 characters, 55 movements for women and men each, pictures for shine | [Microsoft Rocketbox Avatar Library](https://github.com/microsoft/Microsoft-Rocketbox) | MIT, © 2020 Microsoft; text in `ArtSource/rocketbox/LICENSE.md` |

Changed for the game: fewer triangles, other clothes, new materials, joined movements. The original pictures (1.6 GB) are not kept here; `node ArtSource/scripts/fetch.mjs chars` loads them again.

## Models and surfaces

All from [Poly Haven](https://polyhaven.com), licence CC0 (public domain). Each name can be opened as `https://polyhaven.com/a/NAME`. `node ArtSource/scripts/fetch.mjs models` or `tex` loads them again.

| Kind | Names |
|---|---|
| Surfaces | `asphalt_04` `brick_wall_006` `brick_wall_10` `brushed_concrete_2` `concrete_pavement` `concrete_wall_006` `grey_plaster_03` `laminate_floor_02` `large_floor_tiles_02` `large_red_bricks` `oak_veneer_01` `pavement_04` `smooth_concrete_floor` |
| Street | `covered_car` `exterior_aircon_unit` `metal_trash_can` `modular_street_seating` `modular_urban_apartments_facade` `outdoor_table_chair_set_01` `planter_box_01` `planter_box_02` `power_box_01` `standing_chalkboard_01` `street_lamp_01` `street_lamp_02` `trashbag` `utility_box_01` `utility_box_02` `water_manhole_cover` `CoffeeCart_01` |
| Shop | `modern_arm_chair_01` `modern_coffee_table_01` `sofa_02` `throw_pillows_01` `pachira_aquatica_01` `potted_plant_01` `potted_plant_02` `hanging_picture_frame_01` `wall_clock` `security_camera_02` `fire_alarm` `korean_fire_extinguisher_01` `WetFloorSign_01` |
| Workshop and office | `binder_notebook` `clipboard` `desk_lamp_arm_01` `hand_truck` `measuring_tape_01` `metal_stool_01` `metal_tool_chest` `office_notepads` `plastic_crate_01` `plastic_thermos` `pliers` `ratchet_wrench` `retro_multimeter` `rubber_duck_toy` `screwdriver` `vintage_stapler` |

## Sounds

Recordings are in `ArtSource/audio` and are mixed with computed sounds by `ArtSource/scripts/audio.py`. All are CC0 (public domain).

| Collection | Author |
|---|---|
| [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) and its predecessor, [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx), [80 CC0 RPG SFX](https://opengameart.org/content/80-cc0-rpg-sfx) | rubberduck, OpenGameArt |
| [Fantozzi's Footsteps](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone) | Fantozzi, OpenGameArt |
| [51 UI sound effects](https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks), [Casino Audio](https://kenney.nl/assets/casino-audio), RPG Audio | Kenney |

## Typefaces

SIL Open Font Licence 1.1; texts beside the fonts in `ArtSource/fonts`.

- Interface and signs: Barlow. Taka sign, Bengali digits and letters: Anek Bangla. `bengali_fonts.py` cuts them out and gives them the height of Barlow's digits; the cut-out has its own name, "Bengali Digits".
- Lettering on boxes and shop signs: Archivo Black, Audiowide, Barlow Condensed, Comfortaa, Exo 2, Josefin Sans, Michroma, Nunito, Orbitron, Outfit, Pacifico, Poppins, Raleway, Saira Stencil One, Sora, Space Grotesk.

## Program

| What | Licence |
|---|---|
| Godot Engine 4.8 and the libraries in it | MIT and others, all in `Licences.txt` |
| .NET 10 runtime | MIT |

Used only for making the game, not part of it: Blender (GPL), Python with NumPy, SciPy and Pillow, ffmpeg.

## The sample game

Nothing from the sample project is used: no code, model, picture, sound, name or text.
