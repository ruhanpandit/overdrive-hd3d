// Exports reference runs from the TypeScript simulation, which is only read, never changed.
//   node tools/reference/export.mjs
// The web sources use extensionless imports, so a small resolver adds ".ts". Node strips the types.
import { registerHooks } from 'node:module';
import { existsSync, mkdirSync, writeFileSync } from 'node:fs';
import { fileURLToPath, pathToFileURL } from 'node:url';
import path from 'node:path';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
registerHooks({
  resolve(specifier, context, next) {
    if (specifier.startsWith('.') && context.parentURL) {
      const file = path.resolve(path.dirname(fileURLToPath(context.parentURL)), specifier + '.ts');
      if (existsSync(file)) return next(pathToFileURL(file).href, context);
    }
    return next(specifier, context);
  },
});
const load = (p) => import(pathToFileURL(path.join(root, 'overdrive/src', p + '.ts')).href);
const { TRACKS } = await load('data/tracks');
const { CARS } = await load('data/cars');
const { SIM_DT, RACE } = await load('data/tuning');
const { buildTrack } = await load('sim/track');
const { createCar, idleInput, stepCar } = await load('sim/car');
const { referenceBot, speedProfile, racingLine } = await load('sim/ai');
const { Race } = await load('sim/race');
const { createRng } = await load('sim/rng');

const out = [];
const line = (...v) => out.push(v.join(' '));
const carRow = (c) => [c.x, c.z, c.yaw, c.vf, c.vr, c.yawRate, c.grip, c.boost, c.i, c.d, c.hits];

for (const def of TRACKS) {
  const t = buildTrack(def.points);
  line('track', def.id, t.n, t.length);
  for (let i = 0; i < t.n; i += 97) { const s = t.samples[i]; line('sample', i, s.x, s.z, s.y, s.w, s.tx, s.tz, s.grade, s.k); }
  const r = racingLine(t);
  for (let i = 0; i < t.n; i += 97) line('line', i, r[i]);
  // Reference bot: three laps in every car.
  for (const car of CARS) {
    const p = car.params, c = createCar(t), input = idleInput(), prof = speedProfile(t, p.latAccel * 0.85, 20, p.vTop);
    let progress = 0, last = 0, time = 0, laps = 0, step = 0;
    line('bot', car.id);
    while (laps < 3 && time < 400) {
      const before = c.i;
      referenceBot(c, t, prof, input, p);
      stepCar(c, input, t, SIM_DT, p);
      time += SIM_DT;
      let d = c.i - before;
      if (d > t.n / 2) d -= t.n;
      if (d < -t.n / 2) d += t.n;
      progress += d;
      if (progress >= t.n * (laps + 1)) { line('lap', time - last); last = time; laps++; }
      if (++step % 600 === 0) line('car', step, ...carRow(c));
    }
  }
}
// Random inputs: drifting, boosting, hitting walls.
for (let seed = 0; seed < 9; seed++) {
  const t = buildTrack(TRACKS[seed].points), rng = createRng(seed), c = createCar(t, Math.floor(rng() * t.n)), input = idleInput();
  line('fuzz', TRACKS[seed].id, seed);
  for (let i = 0; i < 60 / SIM_DT; i++) {
    if (i % 30 === 0) {
      input.throttle = rng() < 0.8 ? rng() : 0;
      input.brake = rng() < 0.2 ? rng() : 0;
      input.steer = rng() * 2 - 1;
      input.drift = rng() < 0.4;
      input.boost = rng() < 0.4;
    }
    stepCar(c, input, t, SIM_DT, CARS[seed % 4].params, RACE.slopeGravity);
    if ((i + 1) % 600 === 0) line('car', i + 1, ...carRow(c));
  }
}
// Full six-car races with contact and damage.
TRACKS.forEach((def, k) => {
  const opts = { track: def, mode: 'race', playerCar: CARS[k % 4].id, difficulty: [50, 100, 75, 25, 0, 60, 90, 40, 80][k], seed: k + 1, damage: ['realistic', 'light', 'off'][k % 3], bot: true };
  const race = new Race(opts), idle = idleInput();
  line('race', def.id, opts.playerCar, opts.difficulty, opts.seed, opts.damage);
  race.start();
  let step = 0;
  while (step < 400 * 120 && race.cars.some((c) => c.lapsDone < 3)) {
    race.step(SIM_DT, idle);
    if (++step % 600 === 0) for (const r of race.cars) line('rc', step, r.index, r.car.x, r.car.z, r.car.vf, r.progress, r.position);
  }
  for (const r of race.cars) line('end', r.index, step, r.bestLap, r.finishTime, r.lapsDone, r.damage.front, r.damage.rear, r.damage.left, r.damage.right);
});

const dir = path.join(root, 'tools/reference');
mkdirSync(dir, { recursive: true });
writeFileSync(path.join(dir, 'reference.txt'), out.join('\n') + '\n');
console.log(out.length, 'lines');
