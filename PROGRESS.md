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

## Steps 2 and 4: the nine tracks
- [x] All nine are built and lit, with baked light. Each had 3 rounds of 6 pictures at 1920x1080 (`Screenshots/<track>/r1..r3`), and I judged each one a pass after round 3. That is my own judgement; nobody else has looked.
- [x] The visible road matches the height cars are placed at: over 26 000 points on nine tracks, none without road, none more than 1 mm off (`Contact.Road`).

## Step 3: the four cars
- [x] Triangles at LOD0: Zenra 149 317, Quinque 146 499, Retura-E 144 405, Goliath 149 596. Four LODs, separate wheels, full interiors.
- [x] Quinque, Retura-E and Goliath: 3 rounds each in `Screenshots/<car>`. **Short of the brief:** 5 pictures a round, without a "worst spot". Zenra has one such round of its own; its other rounds are the Neon City ones.
- [x] Fixed on the way: ragged pillar edges, wipers standing up in the driver's view, lining showing through the bodywork, a stray piece of shut line by the mirrors, cabins too dark by day.
- [x] Measured in the scene (`Contact.Wheels`, two tracks, two moments each, six cars): every tyre's lowest point is 4 to 18 mm into the road, which reads as a flattened footprint. None floats. Cars face the way they travel.
- [x] Steering right turns the drawn car right: 40 frames of full right lock turn the nose by +0.776 and full left by -0.774, against 0.000 with no steering.

## Step 5: menus, garage, settings, saves, photo mode
- [x] `tools/flow.sh keys` and `tools/flow.sh pad` play the built game from start page to Quit with one simulated device: settings, remapping, a full three-lap race, pause, photo mode, results, a time trial with a saved lap.

## Step 6: optimise, test, build
- [x] 147 of 147 tests pass (27 reference, 120 rules), rerun on 26 December. `T02_ThreeCleanLaps` covers every track with every car.
- [x] Quality levels: they used to differ only in shadow maps and light distance. Low now drops screen-space reflections and contact shadows, Medium lowers them and Ultra raises them. High is unchanged.
- [x] Dents took 22 to 39 ms on the main thread. They are now worked out on another thread, under 1 ms a frame.
- [x] Final build: `Builds/Overdrive`, release, 10 scenes, 0 errors, 1.9 GB. Loads in 5 to 8 s and exits with code 0.
- [x] Flow, keyboard only: passed, 3rd of 6 in 100.40 s, 0 resets. Flow, simulated controller only: passed, 3rd of 6 in 99.88 s, 0 resets.
- [x] Video memory: at most 3.6 GB for the whole PC on every track and level measured, against a limit of 5.5 GB.
- [ ] **Steady 60 fps on High: not fully met.** Every track averages 87 to 122 fps, but with short stutters: 3 to 16 frames over 25 ms in 25 s, the longest usually 50 to 70 ms (one of 161 ms).

High, DLSS Quality, 1080p, full grid, V-Sync on (165 Hz screen), about 25 s a track:

| Track | Average ms | 95% ms | 99% ms | Longest ms | Over 16.9 ms | Frames over 25 ms |
|---|---|---|---|---|---|---|
| neon-city | 11.4 | 14.4 | 23.2 | 59 | 3.0% | 9 |
| desert-run | 9.3 | 12.5 | 19.9 | 61 | 3.4% | 13 |
| overdrive-oval | 8.7 | 11.7 | 19.5 | 60 | 2.4% | 12 |
| harbor-nine | 9.9 | 12.5 | 20.2 | 63 | 2.4% | 3 |
| reactor-loop | 10.0 | 12.3 | 20.3 | 53 | 2.1% | 7 |
| glasshouse | 9.6 | 13.0 | 20.0 | 60 | 3.8% | 8 |
| skybridge | 8.2 | 10.8 | 18.3 | 62 | 2.0% | 3 |
| polar-array | 8.5 | 11.0 | 18.6 | 69 | 2.3% | 10 |
| orbital-ring | 9.1 | 12.4 | 20.6 | 63 | 3.6% | 16 |

Other levels, Neon City only, V-Sync off, 15 s (average / 99% / GPU time in ms): Low 9.8 / 15.8 / 4.8, Medium 10.6 / 17.2 / 6.6, Ultra 11.2 / 16.1 / 9.4. High without DLSS: 14.0 / 19.0 / 13.4, with 8% of frames over 16.9 ms.

What is known about the stutters: a profiler capture of the oval (development build, V-Sync off) shows the slowest frames waiting in `DXGI.WaitOnSwapChain`, with only a few ms of game work. They are not garbage collection. Moving dents off the main thread, preparing pipeline states while loading and turning V-Sync on did not remove them. The cause is not found; untested ideas are the frame rate cap, the way Windows shows a borderless window on this laptop, and exclusive full screen.

Not done: Low, Medium and Ultra on the other eight tracks, and frame rates over a full three-lap race.

## Road width fault (found by the user, fixed 26 December)
- `Sample.W` is the full width of the road. The scenery used it as half, so roads were drawn twice as wide and every barrier stood 8 to 13 m beyond the wall that stops the car. The earlier `Contact.Road` check used the same wrong number and only compared heights.
- Fixed in the scenery, the wall sparks and the camera limits. The simulation is unchanged; 147 of 147 tests pass.
- `Contact.Edges` casts rays from the centreline to the first visible thing: on all nine tracks the middle gap to the wall is 0.14 to 0.50 m. Three single points are further out (up to 1.8 m, Neon City and Polar Array).
- All tracks were rebuilt and relit, with one new round of 5 pictures each (`r4`). Rounds 1 to 3, and the frame rates and Low, Medium, Ultra figures further down, are from the old wide roads.
- Both playthroughs pass on the new build: keyboard 5th of 6 in 100.97 s, controller 2nd of 6 in 99.05 s, 0 resets.

New build, High, DLSS Quality, 1080p, full grid, V-Sync on, 15 s a track. **The stutters are still there:**

| Track | Average ms | 99% ms | Longest ms | Over 16.9 ms | Frames over 25 ms |
|---|---|---|---|---|---|
| neon-city | 11.7 | 25.6 | 53 | 7.8% | 16 |
| desert-run | 9.1 | 20.3 | 66 | 4.3% | 6 |
| overdrive-oval | 9.0 | 20.8 | 58 | 3.9% | 5 |
| harbor-nine | 9.6 | 21.5 | 50 | 3.8% | 7 |
| reactor-loop | 10.9 | 26.1 | 53 | 6.1% | 18 |
| glasshouse | 9.7 | 21.5 | 47 | 4.1% | 3 |
| skybridge | 8.3 | 19.3 | 54 | 2.6% | 3 |
| polar-array | 8.8 | 20.0 | 49 | 3.4% | 4 |
| orbital-ring | 9.0 | 21.6 | 64 | 3.5% | 7 |

## Decisions
- `Assets/ThirdParty/Cars` does not exist, so all four cars are built in Blender from the originals' proportions.
- The web version has no node_modules. Node 24 runs its TypeScript directly, so reference runs are exported without writing anything in `./overdrive`.
- Downloads use Python's isolated mode and only the two allowed hosts.

- High means DLSS Quality at 1080p by default. Native 1080p is an option.
- Polar Array is a clear blue dusk, without an aurora. Orbital Ring is a launch site on the coast, Skybridge a bridge above a sea of cloud.
- The garage has no unlocks: every car can be driven from the start.

## What still looks unrealistic
- Mirrors do not reflect the scene behind the car.
- From inside, the windscreen pillars are thick, and cabins are still dark against a bright sky.
- Cars seen from trackside have a soft dark halo under them, and on wet roads a gap between the car and its reflection.
- A small dent shows at the top of the door shut line on Zenra, Quinque and Retura-E.
- Quinque's bonnet looks milky under the garage softboxes, tail lamps are dim there, and the garage background is dark.
- Tyre marks are faint. Some signs are overexposed.
- Tree foliage is clumpy up close (Glasshouse), the crowd is simple up close (Oval), the cloud sea can read as snow (Skybridge), and wide views are a little bare (Orbital Ring).
- HUD text is hard to read in places over bright signs or sky.
- Sound: only checked by measuring it. Nobody has listened to it.

## For the user to clean up
- `C:\Temp_ref` holds three test renders of the Zenra that a script of mine wrote there by mistake (a relative path). Removing it needs your approval, so it was left in place. It is safe to delete.
- `C:\c` holds one screenshot, made when a script passed the Editor a Unix-style path. It is safe to delete too.
