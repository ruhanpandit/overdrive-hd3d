# Progress

Updated as work happens. "Done" means there is evidence listed next to it.

## Step 0: setup
- [x] Git repo, Unity .gitignore, LFS, `./overdrive` ignored
- [x] Editor control: play mode advances frames, eval works, 1920x1080 screenshot (`Screenshots/00_smoke.png`)
- [x] Windows build works: `Builds/Smoke` built with 0 errors and 0 warnings, ran on D3D12 on the RTX 4050, closed with exit code 0. The first build took 12.6 min, nearly all of it HDRP shader variants.

## Step 1: simulation
- [x] `Assets/Sim` is a complete C# port of `overdrive/src/sim` with no engine references.
- [x] 27 of 27 reference tests pass (`ReferenceTests`): on every track, the bot's laps in every car (within 1e-6 s), a minute of random driving (within 1 mm) and a full six-car race (within 1 cm) match the TypeScript version.
- [x] 120 of 120 rule tests pass (`SimTests`): the required tests in PHYSICS.md, damage, contact, no allocation per step, and clean bot laps for all 36 track and car pairs.
- [x] Mutation check: changing slope gravity by 0.1% makes the reference tests fail, so they do detect drift.

## Step 2: vertical slice (Neon City, Zenra)
## Step 3: other cars
## Step 4: other tracks
## Step 5: menus, garage, settings, saves, photo mode
## Step 6: optimise, test, build

## Decisions
- `Assets/ThirdParty/Cars` does not exist, so all four cars are built in Blender from the originals' proportions.
- The web version has no node_modules. Node 24 runs its TypeScript directly, so reference runs are exported without writing anything in `./overdrive`.
- Downloads use Python's isolated mode and only the two allowed hosts.

## What still looks unrealistic
(filled in after each realism check)

## For the user to clean up
- `C:\Temp_ref` holds three test renders of the Zenra that a script of mine wrote there by mistake (a relative path). Removing it needs your approval, so it was left in place. It is safe to delete.
- `C:\c` holds one screenshot, made when a script passed the Editor a Unix-style path. It is safe to delete too.
