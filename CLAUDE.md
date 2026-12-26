# Overdrive HD

Unity 6000.7.1f1, HDRP 17.7, Input System. A realistic remake of the web game in `./overdrive`, which is **read only**: never edit, commit in or push it. `C:\Users\ruhan\Downloads\overdrive\assets-raw` is also read only; never run an .exe there.

**After a context reset: read this file, then PROGRESS.md, then carry on.**

## Drive the Editor
- `tools/u.sh <group> <command> [flags]` wraps `unity command` for this project. `tools/u.sh <group>` lists a group.
- After changing scripts: `tools/u.sh script recompile --wait`, then `tools/u.sh console get --level error`.
- Tests: `tools/u.sh test run --mode editor --filter <name>`.
- Never edit scene or prefab files as text. Generate them from editor code (`Assets/Editor`) so they can be rebuilt.
- Auto tick was off before this work: set it back with `editor set_auto_tick --enabled false` when finished.

- `tools/editor.sh` starts the Editor. `tools/build.sh`, then `tools/build.sh wait`, makes the game (3 to 10 min). After a build the Editor has an empty scene open: open a track before testing in play mode.
- `tools/bench.sh <track> <quality 0-3> <seconds> <dlss 0-3>` and `tools/flow.sh keys|pad` test the build. `tools/check.sh <track> <round>` takes the realism pictures (`CAR=`, `OUT=` for a car). `tools/bake.sh <Theme>` rebuilds a track.
- `Drive.To` hands the player's car to the AI (`Race.Bot`). Switch that off before testing input.
- `tools/trace_build.sh` then `tools/states.sh` record GPU pipeline states, which only development builds can do.

## Layout
- `Assets/Sim`: plain C# port of `overdrive/src/sim`, no Unity types, 120 Hz, no allocations per step. Do not tune it: tests compare it with the web version.
- `tools/reference`: exports reference runs from the web version (`node tools/reference/export.mjs`).
- `tools/fetch_assets.py`: the only way assets are downloaded (polyhaven.com and ambientcg.com, CC0). It logs to `tools/asset_log.json`; `ASSET_LICENSES.md` is made from that.
- `tools/blender`: scripts that build the cars and props.
- `Staging/`, `SourceDownloads/`, `Temp_ref/`, `Builds/`: not in git.

## Rules
- `Sample.W` is the FULL road width. Use `SimSpace.Half(s)` for the edge, and run `Contact.Edges(<track>)` after changing scenery. `tools/rebuild_all.sh` does both for every track.
- The sim is right-handed (facing +Z, right is -X). Unity is left-handed. `SimSpace` mirrors X, once, at the boundary.
- Don't run Blender during a light bake or a build: 16 GB of RAM.
- Commit after each step. Never push or publish.
- Never lower a target to pass it. Record failures honestly in PROGRESS.md.
