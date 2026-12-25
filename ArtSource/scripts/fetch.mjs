// Fetches the free sources this game builds on, into the folders the other scripts read. Files that are already there stay as they are.
// Usage: node ArtSource/scripts/fetch.mjs chars|anims|gloss|models|tex [NAME…]     Without names: everything the game uses.
//   chars, anims, gloss   characters, movements and shine maps of the Microsoft Rocketbox Avatar Library (MIT, see ArtSource/rocketbox/LICENSE.md)
//   models, tex           models and surfaces of Poly Haven (CC0)
// The pictures of the characters (*.tga, 1.6 GB) are only needed to run people.py, outfits.py and people_gloss.py again; they are not kept in the project.
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), [mode, ...wanted] = process.argv.slice(2);
const PEOPLE = 'Business_Female_01 Business_Male_02 Business_Male_07 Delivery_Male_01 Female_Adult_01 Female_Adult_04 Female_Adult_05 Female_Adult_06 Female_Adult_07 Female_Adult_08 Female_Adult_09 Female_Adult_12 Female_Adult_13 Female_Adult_15 Female_Adult_17 Male_Adult_02 Male_Adult_03 Male_Adult_04 Male_Adult_05 Male_Adult_06 Male_Adult_08 Male_Adult_09 Male_Adult_11 Male_Adult_12 Male_Adult_13 Male_Adult_14 Male_Adult_16 Male_Adult_17';
const MOVES = 'cell_phone_talk_01 cell_phone_textmessage cheer_01 claphands_01 crouch_gestic crouch_idle documents_check documents_idle documents_note drink_idle gestic_listen_accept_01 gestic_listen_accept_02 gestic_listen_deny_01 gestic_listen_neutral_01 gestic_listen_neutral_02 gestic_presentation_left_01 gestic_shrug_01 gestic_talk_angry_01 gestic_talk_excited_01 gestic_talk_neutral_01 gestic_talk_neutral_02 gestic_talk_neutral_03 gestic_talk_relaxed_01 gestic_thoughtful_01 headphones_idle hold_bag_idle hold_bag_idle_01 idle_breathe_01 idle_breathe_02 idle_look_around_01 idle_look_around_02 idle_nervous_01 idle_neutral_01 idle_neutral_02 idle_neutral_03 idle_neutral_04 idle_neutral_05 idle_scratch_head_01 idle_stretch_arms_01 idle_touch_face_01 idle_waiting_01 idle_yawn_01 sit_chair_idle_neutral_01 sit_chair_idle_neutral_02 sit_chair_idle_waiting_01 trolley_idle umbrella_idle_01 walk_fast_01 walk_neutral_01 walk_neutral_02 walk_neutral_03 walk_slow_01 walk_stroll_01 wave_01 work_mid work_table';
const MODELS = 'CoffeeCart_01 WetFloorSign_01 binder_notebook clipboard covered_car desk_lamp_arm_01 exterior_aircon_unit fire_alarm hand_truck hanging_picture_frame_01 korean_fire_extinguisher_01 measuring_tape_01 metal_stool_01 metal_tool_chest metal_trash_can modern_arm_chair_01 modern_coffee_table_01 modular_street_seating modular_urban_apartments_facade office_notepads outdoor_table_chair_set_01 pachira_aquatica_01 planter_box_01 planter_box_02 plastic_crate_01 plastic_thermos pliers potted_plant_01 potted_plant_02 power_box_01 ratchet_wrench retro_multimeter rubber_duck_toy screwdriver security_camera_02 sofa_02 standing_chalkboard_01 street_lamp_01 street_lamp_02 throw_pillows_01 trashbag utility_box_01 utility_box_02 vintage_stapler wall_clock water_manhole_cover';
const SURFACES = 'asphalt_04 brick_wall_006 brick_wall_10 brushed_concrete_2 concrete_pavement concrete_wall_006 grey_plaster_03 laminate_floor_02 large_floor_tiles_02 large_red_bricks oak_veneer_01 pavement_04 smooth_concrete_floor';
const names = all => wanted.length ? wanted : all.split(' '), headers = { 'User-Agent': 'asset-fetch' };
const ask = async u => { const r = await fetch(u, { headers }); if (!r.ok) throw new Error(`${r.status} ${u}`); return r; };
const load = async (u, f) => {
  if (fs.existsSync(f) && fs.statSync(f).size > 0) return;
  fs.mkdirSync(path.dirname(f), { recursive: true });
  for (let t = 0; ; t++) try { return fs.writeFileSync(f, Buffer.from(await (await ask(u)).arrayBuffer())); } catch (e) { if (t > 2) return console.log('FAILED', e.message); }
};
const run = async (jobs, at = 10) => { let i = 0; console.log(jobs.length, 'files'); await Promise.all([...Array(at)].map(async () => { while (i < jobs.length) await load(...jobs[i++]); })); };
const haven = async n => (await ask(`https://api.polyhaven.com/files/${n}`)).json();

if (['chars', 'anims', 'gloss'].includes(mode)) {
  const tree = (await (await ask('https://api.github.com/repos/microsoft/Microsoft-Rocketbox/git/trees/master?recursive=1')).json()).tree.map(e => e.path);
  const raw = p => 'https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/' + p.split('/').map(encodeURIComponent).join('/');
  const to = path.join(root, 'ArtSource/rocketbox', mode), jobs = [];
  for (const p of tree) {
    const c = p.match(/^Assets\/Avatars\/(?:Adults|Professions)\/([^/]+)\/(Export|Textures)\/(.+)$/), a = p.match(/^Assets\/Animations\/[^/]+\/([fm]_(.+?))\.max\.fbx$/);
    if (mode === 'anims' && a && names(MOVES).includes(a[2])) jobs.push([raw(p), path.join(to, a[1] + '.fbx')]);
    if (!c || !names(PEOPLE).includes(c[1])) continue;
    if (mode === 'chars' && (c[3] === c[1] + '.fbx' || c[2] === 'Textures' && /_(color|normal)\.tga$/i.test(c[3]) && !/wrinkle/i.test(c[3]))) jobs.push([raw(p), path.join(to, c[1], c[3])]);
    if (mode === 'gloss' && c[2] === 'Textures' && /_specular\.tga$/i.test(c[3])) jobs.push([raw(p), path.join(to, c[1], c[3])]);
  }
  await run(jobs);
} else if (mode === 'models') {
  const jobs = await Promise.all(names(MODELS).map(async n => {
    const g = (await haven(n)).gltf, k = (g['1k'] ?? Object.values(g)[0]).gltf, to = path.join(root, 'ArtSource/polyhaven', n);
    return [[k.url, path.join(to, n + '.gltf')], ...Object.entries(k.include).map(([f, v]) => [v.url, path.join(to, f)])];
  }));
  await run(jobs.flat());
} else if (mode === 'tex') {
  const jobs = await Promise.all(names(SURFACES).map(async n => { const j = await haven(n); return [['Diffuse', 'diff'], ['nor_gl', 'nor'], ['Rough', 'rough']].filter(([k]) => j[k]).map(([k, s]) => [j[k]['1k'].jpg.url, path.join(root, 'Game/Assets/Textures/Pbr', `${n}_${s}.jpg`)]); }));
  await run(jobs.flat());
} else console.log('Usage: node ArtSource/scripts/fetch.mjs chars|anims|gloss|models|tex [NAME…]');
