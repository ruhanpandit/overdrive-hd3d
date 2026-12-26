"""Writes ASSET_LICENSES.md from tools/asset_log.json."""
import json
d = json.load(open('tools/asset_log.json', encoding='utf8'))
o = ['# Asset licences', '', 'Everything in the game that was not made for it, and where it came from. `tools/fetch_assets.py` logs each download.', '',
     '## Downloaded, CC0 1.0 (public domain)', '', '| Asset | Kind | Size | Author | Page | Files |', '|---|---|---|---|---|---|']
bad = [k for k, v in d.items() if not v['licence'].startswith('CC0') or v['source'] not in ('polyhaven.com', 'ambientcg.com')]
assert not bad, bad
for k, v in sorted(d.items(), key=lambda x: x[0].lower()):
    o.append(f"| {k} | {v['kind']} | {v.get('res', '')} | {v['author']} | {v['page']} | {', '.join(f'`{f}`' for f in v['files'])} |")
o += ['', '## Fonts, SIL Open Font License 1.1', '', '- **Inter** (The Inter Project Authors), in the menus and HUD: static cuts made by `tools/make_fonts.py` from the copy that ships with Blender 5.3. Licence text: `Licences/Inter-OFL.txt`.',
      '- **Noto Sans CJK** (Adobe, Google), only drawn into the city sign textures, from the copy that ships with Blender 5.3. The font itself is not in the game.', '',
      '## Made for this game', '', '- The four cars, the props that are not listed above and all track geometry: `tools/blender`, `Assets/Editor/Build`. The cars start from the proportions of the web version of Overdrive.',
      '- Signs, posters, hoardings, dashboards and effect textures: `tools/make_signs.py`, `make_trackside.py`, `dash.py`, `fx_textures.py`.', '- Room pictures behind windows: rendered in Blender by `tools/interiors.py`, with the CC0 assets above.',
      '- All sounds and music: synthesised offline by `tools/audio`. The melodies are those of the web version.', '- The Overdrive name and look: M.O.N.C.H. Studios.', '']
open('ASSET_LICENSES.md', 'w', encoding='utf8', newline='\n').write('\n'.join(o)); print(len(d), 'assets')
