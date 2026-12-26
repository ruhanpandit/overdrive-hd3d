"""Renders every sound effect and engine loop, from nothing but maths, into Assets/Resources/Audio. Run: python tools/audio/make_audio.py
An engine loop is a train of combustion pulses, each cylinder a little different, sent down pipes that ring at their own pitches.
Everything is filtered in the frequency domain over the whole loop, so tails wrap round and there is no seam."""
import numpy as np, wave, os, sys
SR = 44100; OUT = 'Assets/Resources/Audio'; rng = np.random.default_rng(7)

def save(name, x, peak=0.85):
    x = np.asarray(x, float); x = x / (np.abs(x).max() + 1e-9) * peak; ch = 1 if x.ndim == 1 else x.shape[1]
    with wave.open(f'{OUT}/{name}.wav', 'wb') as w: w.setnchannels(ch); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())
def level(x, rms): return x * rms / (np.sqrt(np.mean(x ** 2)) + 1e-9)
def shape(x, f):
    X = np.fft.rfft(x); q = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(X * f(q), len(x))
def modes(freqs, qs, gains): return lambda q: sum(g / (1 + 1j * Q * (q / f - f / np.maximum(q, 1e-3))) for f, Q, g in zip(freqs, qs, gains))
def lp(fc, n=2): return lambda q: 1 / (1 + (q / fc) ** (2 * n)) ** 0.5
def hp(fc, n=2): return lambda q: 1 - 1 / (1 + (q / fc) ** (2 * n)) ** 0.5
def bp(a, b, n=2): return lambda q: hp(a, n)(q) * lp(b, n)(q)
def noise(n): return rng.standard_normal(n)

CARS = {  # cylinders, redline, firing order as banks, pipe length in m, grit, brightness
    'zenra': (8, 8600, 'LRLRLRLR', 1.05, 0.9, 1.0), 'quinque': (12, 9000, 'LRLRLRLRLRLR', 0.82, 0.55, 1.25), 'goliath': (8, 6400, 'LRLLRLRR', 1.65, 1.3, 0.62)}
BANDS = [0.18, 0.36, 0.56, 0.78, 1.0]

def engine(car, band, load):
    cyl, red, banks, L, grit, bright = CARS[car]; rpm = red * band; cyc = 120 / rpm; k = max(6, round(1.9 / cyc)); n = int(round(k * cyc * SR)); cyc = n / SR / k; t = np.arange(n) / SR
    pipes = {b: np.zeros(n) for b in 'LR'}; gain = 1 + rng.normal(0, 0.07 if load else 0.16, cyl); late = rng.normal(0, 0.006, cyl)
    for c in range(k):
        for i in range(cyl):
            at = ((c + (i + late[i]) / cyl) * cyc + rng.normal(0, 0.012) * cyc / cyl) * SR; j = int(at) % n; a = gain[i] * (1 + rng.normal(0, 0.06 if load else 0.22))
            pipes[banks[i % len(banks)]][j] += a * (1 - at % 1); pipes[banks[i % len(banks)]][(j + 1) % n] += a * (at % 1)
    # One blowdown pulse: a sharp front, then a decaying rush of gas.
    tau = 0.0011 * (1.25 if not load else 1) / (0.6 + 0.6 * band); pulse = lambda q: 1 / (1 + 1j * 2 * np.pi * q * tau) / (1 + 1j * 2 * np.pi * q * 0.00012)
    y = 0
    for b, off, g in (('L', 1.0, 1.0), ('R', 1.045, 0.92)):
        c0 = 520.0; f0 = c0 / (4 * L * off); fr = [f0 * m for m in (1, 3, 5, 7, 9, 13)]; res = modes(fr, [2.2, 3, 3.6, 4, 4.5, 5], [1, 0.8, 0.62, 0.42, 0.3, 0.2]); y = y + g * shape(pipes[b], lambda q: pulse(q) * (0.35 + res(q)) * hp(28, 1)(q))
    y = level(y, 1); drive = (1.7 if load else 0.8) * grit; y = np.tanh(y * drive + 0.18) - np.tanh(0.18)
    fire = cyl / 2 * rpm / 60; env = np.clip(shape(np.abs(y), lp(max(60, fire * 1.3), 1)), 0, None); env /= env.mean() + 1e-9
    rush = level(shape(noise(n) * env, bp(420 * bright, 5200 * bright, 1)), 1); mech = level(shape(noise(n) * (1 + 0.6 * np.sin(2 * np.pi * round(k * cyl / 2) * t / (n / SR))), bp(2600, 9500, 2)), 1)
    whine = sum(np.sin(2 * np.pi * round(k * h) / (n / SR) * t + h) * a for h, a in ((23.5, 0.5), (31, 0.35), (47, 0.22)))
    y = level(y, 1) + rush * (0.20 if load else 0.10) * (0.5 + band) + mech * 0.035 * (0.4 + band) + level(whine, 1) * 0.045 * (0.3 + band)
    if not load:
        # Unburnt fuel popping on the overrun.
        pops = np.zeros(n)
        for _ in range(int(2 + 9 * band)): pops[rng.integers(n)] += rng.uniform(0.4, 1)
        y = y + level(shape(pops, lambda q: modes([95, 240, 610, 1500], [1.5, 2, 2, 2], [1, .9, .6, .3])(q)), 0.33 * band)
    y = y - y.mean(); y = shape(y, lambda q: hp(24, 2)(q) * lp((1500 + 6500 * band) * bright * (1 if load else 0.45), 1)(q) * (1 + 0.9 / (1 + ((q - 130) / 90) ** 2))); d = int(0.013 * SR); y = y + 0.22 * np.roll(y, d) + 0.12 * np.roll(y, int(0.029 * SR)); return level(y, 0.2)

def electric(band, load):
    n = int(1.9 * SR); T = n / SR; t = np.arange(n) / SR; f = lambda hz: round(hz * T) / T; r = 60 + 330 * band; y = 0
    for h, a in ((1, 0.35), (2, 0.22), (6, 0.5), (12, 0.25), (18, 0.10), (24, 0.12)): y = y + a * np.sin(2 * np.pi * f(r * h) * t + h + 0.25 * np.sin(2 * np.pi * f(7 + h) * t))
    gear = sum(a * np.sin(2 * np.pi * f(r * m) * t) for m, a in ((8.6, 0.42), (17.2, 0.16))); inv = 0.05 * np.sin(2 * np.pi * f(8800) * t + 1.5 * np.sin(2 * np.pi * f(r * 6) * t)); hum = level(shape(noise(n), bp(90, 420, 1)), 0.25) + level(shape(noise(n), bp(900, 3800, 1)), 0.10 * band)
    y = np.tanh((y + gear) * (1.1 if load else 0.6)) + inv * (1 if load else 0.4) + hum; return level(shape(y, lp(3500 + 7000 * band, 1)), 0.15)

def loop_noise(sec, f, wobble=0.0, rate=3): n = int(sec * SR); t = np.arange(n) / n; x = shape(noise(n), f); return x * (1 + wobble * sum(np.sin(2 * np.pi * (k * t + rng.random())) / k for k in range(1, rate + 2)))
def hit(sec, parts):
    n = int(sec * SR); t = np.arange(n) / SR; y = np.zeros(n)
    for kind, f, dec, g in parts: y += g * np.exp(-t / dec) * (np.sin(2 * np.pi * (f * t + f * 0.02 * np.exp(-t / 0.03))) if kind == 's' else level(shape(noise(n), bp(f * 0.6, f * 1.6, 1)), 1))
    y[:40] *= np.linspace(0, 1, 40); y[-400:] *= np.linspace(1, 0, 400); return y
def tyre(wet):
    n = int(2.4 * SR); T = n / SR; t = np.arange(n) / SR
    if wet: return level(loop_noise(2.4, bp(500, 5200, 1), 0.25), 0.2)
    y = 0
    for f, a in ((610, 1), (905, 0.7), (1290, 0.5), (1830, 0.3), (2600, 0.16)):
        wob = shape(noise(n), lp(9, 2)); wob = wob / np.abs(wob).max(); y = y + a * np.sin(2 * np.pi * round(f * T) / T * t + 26 * np.cumsum(wob - wob.mean()) / SR * 60 / 6 + a * 9) * (0.7 + 0.3 * np.roll(wob, 999))
    return level(np.tanh(y * 1.3), 0.17) + level(loop_noise(2.4, bp(700, 4200, 1), 0.3), 0.07)
def tone(parts, sec): n = int(sec * SR); t = np.arange(n) / SR; return sum(a * np.exp(-t / d) * np.sin(2 * np.pi * (f0 * t + (f1 - f0) * t * t / 2 / sec)) for f0, f1, d, a in parts) * np.minimum(1, t / 0.003) * np.minimum(1, (sec - t) / 0.01)

if __name__ == '__main__':
    os.makedirs(OUT + '/Engines', exist_ok=True)
    for car in list(CARS) + ['retura']:
        for i, b in enumerate(BANDS):
            for load in (1, 0): save(f'Engines/{car}_{"on" if load else "off"}{i}', (y := electric(b, load) if car == 'retura' else engine(car, b, load)), min(0.95, np.abs(y).max()))
    keep = lambda y, r: (level(y, r), min(0.95, np.abs(level(y, r)).max()))
    for name, y in {'skid': tyre(False), 'skid_wet': tyre(True), 'wind': loop_noise(5, lambda q: bp(90, 900, 1)(q) + 0.12 * bp(1500, 6000, 1)(q), 0.18), 'scrape': loop_noise(2.2, lambda q: bp(1400, 7000, 1)(q) + modes([430, 1170, 2650, 4100], [9, 14, 18, 20], [.8, 1.2, 1.4, 1])(q), 0.5, 11),
                    'boost': loop_noise(2, lambda q: bp(250, 2600, 1)(q) + modes([310], [3], [1.2])(q), 0.12, 9), 'road': loop_noise(4, lambda q: bp(55, 420, 1)(q) + 0.25 * bp(700, 2200, 1)(q), 0.12), 'road_wet': loop_noise(4, lambda q: 0.6 * bp(60, 400, 1)(q) + bp(1500, 8500, 1)(q), 0.15),
                    'road_loose': loop_noise(4, lambda q: bp(80, 600, 1)(q) + 0.7 * bp(900, 5000, 1)(q), 0.35, 9)}.items(): save(name, *keep(y, 0.16))
    n = 6 * SR; drops = np.zeros(n); at = rng.integers(0, n, 5200); drops[at] += rng.exponential(1, 5200); save('rain', *keep(level(shape(drops, lambda q: modes([900, 1900, 3300], [2, 2.5, 3], [1, .8, .5])(q)), 1) + 0.6 * level(loop_noise(6, bp(900, 9000, 1), 0.1), 1), 0.13))
    save('thud', hit(0.45, [('s', 72, 0.09, 1), ('s', 151, 0.05, 0.5), ('n', 480, 0.035, 0.5), ('n', 2200, 0.012, 0.25)]))
    save('crash', hit(1.1, [('s', 58, 0.13, 1), ('s', 133, 0.08, 0.6), ('n', 700, 0.09, 0.6), ('n', 3100, 0.16, 0.3), ('s', 873, 0.12, 0.12), ('s', 1417, 0.17, 0.10), ('s', 2391, 0.2, 0.07), ('n', 6200, 0.25, 0.10)]))
    save('shift', hit(0.16, [('n', 1700, 0.012, 0.8), ('s', 190, 0.02, 0.8), ('n', 420, 0.03, 0.4)])); save('boost_hit', hit(0.7, [('n', 900, 0.2, 0.8), ('n', 3200, 0.1, 0.5), ('s', 90, 0.12, 0.5)]))
    save('beep', tone([(520, 520, 0.12, 1), (1040, 1040, 0.08, 0.25)], 0.22), 0.6); save('go', tone([(1040, 1040, 0.3, 1), (1560, 1560, 0.2, 0.3)], 0.7), 0.6)
    save('tick', tone([(1500, 1300, 0.012, 1)], 0.05), 0.4); save('confirm', tone([(660, 700, 0.06, 1), (990, 1050, 0.09, 0.6)], 0.2), 0.5); save('back', tone([(520, 390, 0.07, 1)], 0.18), 0.5); save('lap', tone([(784, 784, 0.2, 1), (1175, 1175, 0.15, 0.3)], 0.5), 0.5)
    a, b = tone([(784, 784, 0.16, 1)], 0.9), tone([(1175, 1175, 0.35, 1), (1568, 1568, 0.3, 0.5)], 0.78); a[-len(b):] += b; save('record', a, 0.6)
    print('ok', len(os.listdir(OUT + '/Engines')))
