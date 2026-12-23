"""python3 sound.py <folder>   Makes every sound and song in the game from sine waves and noise, as .ogg (needs ffmpeg)."""
import os, subprocess, sys, zlib
import numpy as np
from concurrent.futures import ThreadPoolExecutor
SR = 44100
rng = np.random.default_rng(7)

def t(d): return np.arange(int(d * SR)) / SR
def noise(d): return rng.uniform(-1, 1, int(d * SR))
def env(d, a=.002, k=6.0): x = t(d); return np.minimum(x / a, 1) * np.exp(-k * x / d)
def osc(f, d, shape='sin'):
    f = f(t(d) / d) if callable(f) else np.full(int(d * SR), float(f)); p = np.cumsum(f) / SR
    return {'sin': np.sin(2 * np.pi * p), 'sq': np.tanh(4 * np.sin(2 * np.pi * p)), 'saw': 2 * (p % 1) - 1, 'tri': 2 * np.abs(2 * (p % 1) - 1) - 1}[shape]
def band(x, lo, hi):
    """Clean band filter in one go; everything here is short."""
    n = len(x); X = np.fft.rfft(x, n * 2); f = np.fft.rfftfreq(n * 2, 1 / SR); g = 1 / (1 + (f / max(hi, 1)) ** 6); g *= 1 - 1 / (1 + (f / max(lo, 1)) ** 6) if lo > 0 else 1
    return np.fft.irfft(X * g)[:n]
def sweep(x, f, q=1.2):
    """Band filter whose centre moves: done in overlapping slices."""
    n, h = 1024, 256; w = np.hanning(n); o = np.zeros(len(x) + n); fr = np.fft.rfftfreq(n, 1 / SR); y = np.concatenate([x, np.zeros(n)])
    for i in range(0, len(x), h): c = f(i / len(x)); g = np.exp(-(np.log2(np.maximum(fr, 1) / c) ** 2) * q); o[i:i + n] += np.fft.irfft(np.fft.rfft(y[i:i + n] * w) * g) * w / 1.5
    return o[:len(x)]
def mix(*p):
    n = max(int(a * SR) + len(s) for a, s, _ in p); o = np.zeros(n)
    for a, s, g in p: i = int(a * SR); o[i:i + len(s)] += s * g
    return o
def notes(f, step, d, shape='sq', k=5): return mix(*[(i * step, osc(x, d, shape) * env(d, .003, k), .5) for i, x in enumerate(f)])
def wet(d, n, lo=300, hi=2600, seed=0):
    """Tearing and squelching: many tiny filtered pops, each with its own falling pitch."""
    r = np.random.default_rng(seed); p = []
    for _ in range(n):
        l = r.uniform(.012, .06); f = r.uniform(lo, hi); a = r.uniform(0, 1) ** 1.6 * (d - l)
        p.append((a, sweep(r.uniform(-1, 1, int(l * SR)), lambda q, f=f: f * (1.6 - q), 3) * np.hanning(int(l * SR)), r.uniform(.4, 1.6)))
    return mix(*p)
def crack(d=.09, f=1700, seed=0): r = np.random.default_rng(seed); return mix(*[(r.uniform(0, d), osc(f * r.uniform(.6, 1.5), .012) * env(.012, .0004, 7) + band(r.uniform(-1, 1, 529), 1500, 8000)[:529] * env(.012, .0004, 6)[:529], r.uniform(.5, 1)) for _ in range(6)])
def room(x, d=.35, g=.25): r = np.random.default_rng(3); k = r.uniform(-1, 1, int(d * SR)) * np.exp(-6 * t(d) / d); n = len(x) + len(k); w = np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(k, n), n); w /= max(1e-6, np.abs(w).max()); y = np.zeros(n); y[:len(x)] += x / max(1e-6, np.abs(x).max()); return y + w * g

S = {}
S['scrap'] = lambda: mix((0, osc(1480, .07, 'tri') * env(.07), .6), (.045, osc(2220, .16, 'tri') * env(.16), .6), (0, osc(6100, .05) * env(.05), .2))
S['bag'] = lambda: mix(*[(i * .035, osc(1320 * 1.122 ** (i * 2 % 9), .12, 'tri') * env(.12), .5) for i in range(7)])
S['hurt'] = lambda: mix((0, band(noise(.2), 200, 1800) * env(.2, .001, 8), 1), (0, osc(lambda x: 190 - 110 * x, .2) * env(.2), .9), (.01, wet(.16, 5, seed=2), .6))
S['tear'] = lambda: mix((0, wet(.55, 46, 350, 3200, 5), 1), (0, sweep(noise(.5), lambda x: 700 + 1800 * x, 1.5) * np.linspace(.2, 1, int(.5 * SR)), 1.1), (.4, crack(.06, 1500, 2), .9), (.46, osc(lambda x: 150 - 90 * x, .2) * env(.2), 1))
S['rip'] = lambda: mix((0, wet(.5, 40, 250, 2600, 8), 1), (0, crack(.1, 1300, 4), 1.3), (.03, osc(lambda x: 170 - 120 * x, .35) * env(.35), 1.2), (.05, sweep(noise(.4), lambda x: 1600 - 1300 * x, 1.2) * env(.4, .004, 5), 1.3), (.25, wet(.4, 14, 200, 900, 3), .8))
S['rip_big'] = lambda: mix((0, crack(.2, 900, 6), 1.5), (.05, crack(.2, 700, 7), 1.3), (0, wet(.8, 80, 200, 2400, 11), 1.1), (0, sweep(noise(.7), lambda x: 500 + 1200 * x, 1), .8), (.32, osc(lambda x: 120 - 80 * x, .5) * env(.5), 1.6), (.4, wet(.7, 30, 150, 800, 12), 1))
S['splat'] = lambda: mix((0, band(noise(.12), 80, 900) * env(.12, .001, 7), 1.4), (.01, wet(.2, 12, 200, 1500, 14), .8))
S['squish'] = lambda: mix((0, sweep(noise(.13), lambda x: 380 + 700 * np.sin(x * 3), 4) * np.hanning(int(.13 * SR)), 2), (.03, wet(.1, 5, 300, 1200, 15), .6))
S['death'] = lambda: mix((0, S['rip_big'](), .8), (.1, osc(lambda x: 330 - 250 * x ** .6, .7, 'saw') * env(.7, .01, 3) * .3, .7))
S['gong'] = lambda: room(mix(*[(0, osc(196 * r, 2.2) * env(2.2, .003, k), g) for r, k, g in [(1, 3, .6), (1.48, 4, .45), (2.02, 4.5, .4), (2.71, 6, .3), (3.96, 8, .22), (5.4, 11, .16)]], (0, band(noise(.05), 300, 3000) * env(.05), .8)), .7, .3)
S['dunk'] = lambda: mix((0, osc(lambda x: 150 - 70 * x, .3) * env(.3, .001, 6), 1.1), (.02, band(noise(.3), 1500, 7000) * np.hanning(int(.3 * SR)), .55), (.05, wet(.35, 26, 260, 1500, 9), .8), (.16, notes([523, 659, 784], .06, .22, 'tri', 5), .5))
S['miss'] = lambda: room(mix((0, osc(311, .5) * env(.5, .001, 7), .7), (0, osc(842, .35) * env(.35, .001, 9), .45), (0, osc(1507, .2) * env(.2, .001, 10), .3)), .3, .2)
S['clap'] = lambda: room(mix((0, band(noise(.1), 700, 6500) * env(.1, .0005, 8), 2.2), (0, osc(lambda x: 240 - 120 * x, .09) * env(.09, .0005, 6), .7)), .22, .25)
S['parry'] = lambda: room(mix((0, osc(2600, .5) * env(.5, .0005, 8), .6), (0, osc(3910, .4) * env(.4, .0005, 9), .4), (0, osc(1170, .3, 'tri') * env(.3, .0005, 8), .5), (0, band(noise(.04), 2000, 12000) * env(.04), 1)), .5, .3)
S['dive'] = lambda: mix((0, sweep(noise(.42), lambda x: 500 + 2600 * x ** .5, 1.2) * np.hanning(int(.42 * SR)), 2), (0, osc(lambda x: 160 + 420 * x, .3) * env(.3, .02, 4), .35))
S['launch'] = lambda: sweep(noise(.26), lambda x: 1400 - 700 * x, 1.2) * env(.26, .02, 4)
S['super'] = lambda: mix((0, osc(lambda x: 90 + 500 * x ** 2, .3, 'sq') * env(.3, .01, 3), .4), (0, sweep(noise(.4), lambda x: 400 + 3500 * x, 1) * env(.4, .05, 3), 1.6))
S['ability'] = lambda: mix((0, notes([440, 660, 880, 1320], .045, .2), .7), (0, sweep(noise(.4), lambda x: 600 + 3000 * x, 1.2) * env(.4, .05, 3), 1))
S['land_soft'] = lambda: mix((0, band(noise(.1), 100, 700) * env(.1, .001, 7), 1), (0, osc(lambda x: 120 - 50 * x, .09) * env(.09), .7))
S['land_hard'] = lambda: mix((0, band(noise(.06), 400, 3800) * env(.06, .0005, 8), 1), (0, osc(lambda x: 210 - 90 * x, .07) * env(.07), .8))
S['land_metal'] = lambda: mix(*[(0, osc(f, .3) * env(.3, .0005, 8), g) for f, g in ((431, .5), (817, .4), (1390, .3), (2263, .2))], (0, band(noise(.03), 900, 6000) * env(.03), .7))
S['land_wood'] = lambda: mix((0, osc(lambda x: 330 - 60 * x, .08) * env(.08, .0005, 7), .8), (0, osc(612, .05) * env(.05), .4), (0, band(noise(.03), 300, 2500) * env(.03), .8))
S['bounce'] = lambda: osc(lambda x: 170 + 560 * x ** .7 + 40 * np.sin(x * 60), .35) * env(.35, .004, 3.5)
S['ring'] = lambda: room(mix((0, notes([784, 1175, 1568], .05, .3, 'tri', 5), 1), (0, sweep(noise(.5), lambda x: 900 + 4000 * x, 1) * env(.5, .06, 4), 1.1)), .4, .2)
S['beacon'] = lambda: room(notes([523, 659, 784, 1047], .08, .5, 'tri', 4), .6, .35)
S['fuse'] = lambda: band(noise(.9), 2500, 11000) * (.5 + .5 * np.abs(np.sin(t(.9) * 70))) * np.minimum(1, (.9 - t(.9)) * 9) * .5
S['boom'] = lambda: np.tanh(mix((0, band(noise(1.1), 30, 900) * env(1.1, .001, 5), 2.4), (0, osc(lambda x: 95 - 65 * x ** .5, .8) * env(.8, .001, 4), 2), (0, band(noise(.08), 800, 9000) * env(.08, .0005, 5), 1.4)))
S['aim'] = lambda: notes([880, 0.1, 880], .11, .1, 'sq', 2)
S['zap'] = lambda: np.tanh(mix((0, osc(lambda x: 90 + 30 * np.sign(np.sin(x * 160)), .5, 'saw') * env(.5, .001, 4), 1.2), (0, band(noise(.5), 1500, 10000) * env(.5, .0005, 5) * np.where(np.random.default_rng(1).uniform(size=int(.5 * SR)) > .5, 1, .3), 1.6), (0, band(noise(.6), 40, 300) * env(.6, .001, 4), 2)))
S['ice'] = lambda: mix((0, osc(lambda x: 1900 - 900 * x, .16, 'tri') * env(.16), .6), (0, band(noise(.12), 3000, 12000) * env(.12), .7))
S['ice_hit'] = lambda: mix(*[(i * .018, osc(2100 + 700 * (i * 7 % 5), .12) * env(.12, .0005, 7), .4) for i in range(8)], (0, band(noise(.1), 3000, 12000) * env(.1), .8))
S['shove'] = lambda: mix((0, band(noise(.14), 120, 1500) * env(.14, .001, 6), 1.3), (0, osc(lambda x: 140 - 70 * x, .16) * env(.16), 1))
S['stun'] = lambda: mix((0, osc(lambda x: 700 + 300 * np.sin(x * 40), .5, 'tri') * env(.5, .003, 3), .6), (0, band(noise(.05), 300, 3000) * env(.05), .8))
S['foe_rip'] = lambda: mix((0, S['rip'](), .7), (.05, osc(lambda x: 900 - 700 * x, .4, 'sq') * env(.4, .003, 3), .3), (.1, S['boom']()[:int(.4 * SR)] * env(.4), .5))
S['foe_join'] = lambda: room(notes([196, 185, 147], .13, .3, 'saw', 3), .5, .3)
S['whistle'] = lambda: room(osc(lambda x: 2350 + 180 * np.sign(np.sin(x * 2 * np.pi * 45)), 1.3, 'tri') * np.minimum(1, t(1.3) / .03) * np.minimum(1, (1.3 - t(1.3)) / .15), .9, .5)
S['wake'] = lambda: mix(*[(i * .055, osc(1900 if i % 2 else 2350, .05, 'sq') * env(.05, .001, 1), .5) for i in range(16)])
S['mitts'] = lambda: mix((0, sweep(noise(.35), lambda x: 200 + 900 * x, 1.4) * env(.35, .05, 3), 1.6), (.05, osc(lambda x: 90 + 160 * x, .3, 'saw') * env(.3, .02, 3), .4))
S['grab'] = lambda: mix((0, band(noise(.05), 200, 1400) * env(.05, .002, 5), 1), (0, osc(180, .05) * env(.05), .5))
S['throw'] = lambda: sweep(noise(.2), lambda x: 700 + 1500 * np.sin(x * 3.1), 1.5) * np.hanning(int(.2 * SR))
S['recycle'] = lambda: mix((0, band(noise(.5), 200, 2500) * (.5 + .5 * np.sign(np.sin(t(.5) * 150))) * env(.5, .01, 3), .8), (.05, crack(.3, 900, 9), .7), (.45, S['bag'](), .8))
S['splash'] = lambda: mix((0, sweep(noise(.8), lambda x: 1800 - 1300 * x ** .5, .8) * env(.8, .004, 5), 2.4), (.05, wet(.6, 22, 500, 1900, 17), .5), (0, osc(lambda x: 100 - 50 * x, .3) * env(.3), .8))
S['volt'] = lambda: mix((0, osc(lambda x: 200 + 1400 * x, .35, 'saw') * env(.35, .01, 3), .35), (0, notes([660, 990, 1320], .06, .2), .6))
S['count'] = lambda: osc(523, .22, 'sq') * env(.22, .002, 4) * .7
S['go'] = lambda: room(mix((0, osc(1047, .5, 'sq') * env(.5, .002, 4), .6), (0, osc(1319, .5, 'sq') * env(.5, .002, 4), .4)), .3, .2)
S['crumble'] = lambda: mix(*[(rng.uniform(0, .5), band(noise(.12), 60 + 200 * rng.uniform(), 1800) * env(.12, .001, 6), rng.uniform(.4, 1.2)) for _ in range(14)])
S['collapse'] = lambda: mix((0, S['crumble'](), 1), (.15, S['crumble'](), 1), (0, osc(lambda x: 60 - 20 * x, 1) * env(1, .05, 3), 1.4))
S['regrow'] = lambda: mix((0, wet(.4, 16, 300, 1300, 21), .6), (.1, notes([392, 494, 587, 784], .06, .25, 'tri'), .9))
S['finish'] = lambda: room(notes([523, 659, 784, 1047, 784, 1047, 1319], .09, .35, 'sq', 4), .5, .25)
S['lose'] = lambda: room(notes([392, 370, 330, 262], .16, .4, 'sq', 3), .5, .25)
S['press'] = lambda: mix((0, osc(620, .05, 'tri') * env(.05, .001, 6), .8), (0, band(noise(.02), 500, 4000) * env(.02), .7))
S['vote'] = lambda: mix((0, S['press'](), 1), (.04, notes([880, 1320], .06, .2, 'tri'), .8))
S['buy'] = lambda: mix((0, band(noise(.04), 2000, 9000) * env(.04), .6), (.03, osc(1568, .5) * env(.5, .001, 5), .5), (.09, osc(2093, .5) * env(.5, .001, 5), .5))
S['deny'] = lambda: notes([196, 165], .1, .14, 'sq', 2)
S['quest'] = lambda: room(notes([659, 784, 988, 1319], .08, .3, 'tri', 4), .4, .3)
S['level_up'] = lambda: room(mix((0, notes([523, 659, 784, 1047, 1319, 1568], .07, .4, 'sq', 4), .7), (.42, notes([1047], .1, .8, 'tri', 3), .8)), .6, .35)
S['heart'] = lambda: mix((0, osc(lambda x: 70 - 25 * x, .16) * env(.16, .006, 5), 1), (.2, osc(lambda x: 62 - 22 * x, .18) * env(.18, .006, 5), .8))
S['stretch'] = lambda: mix((0, sweep(noise(.35), lambda x: 300 + 500 * x, 4) * np.hanning(int(.35 * SR)), 1.5), (0, osc(lambda x: 90 + 60 * x + 12 * np.sin(x * 120), .35, 'saw') * np.hanning(int(.35 * SR)), .3))
S['fade_in'] = lambda: sweep(noise(.6), lambda x: 300 + 1500 * x, 1) * np.hanning(int(.6 * SR))

def loop(d): return np.zeros(int(round(d * SR)))
def put(o, a, s, g=1.0):
    i = int(a * SR) % len(o); n = min(len(s), len(o)); k = np.arange(i, i + n) % len(o); o[k] += s[:n] * g
def N(m): return 440 * 2 ** ((m - 69) / 12)
KICK = lambda: osc(lambda x: 45 + 130 * np.exp(-x * 14), .22) * env(.22, .001, 5)
def snare(): a = band(noise(.16), 700, 8000) * env(.16, .001, 6); b = osc(lambda x: 230 - 60 * x, .1) * env(.1, .001, 5); a[:len(b)] += b * .6; return a
def hat(d=.04): return band(noise(d), 6000, 15000) * env(d, .0005, 6)
def song(bpm, bars, chords, lead, bassline, kick, snr, hats, ls='sq', bs='saw', lk=4, pad=.0, seed=0):
    b = 60 / bpm; o = loop(bars * 4 * b); k, sn = KICK(), snare(); r = np.random.default_rng(seed)
    for bar in range(bars):
        root, ch = chords[bar % len(chords)]
        for s in range(16):
            a = (bar * 4 + s / 4) * b
            if kick[s] == 'x': put(o, a, k, .95)
            if snr[s] == 'x' or bar % 4 == 3 and s in (13, 15) and snr[4] == 'x': put(o, a, sn, .55)
            if hats[s] != '.': put(o, a, hat(.12 if hats[s] == 'o' else .035), .28)
            n = bassline[s]
            if n != '.': f = N(root + {'0': 0, '5': 7, '8': 12, '3': 3, '1': 1}[n]); put(o, a, band(osc(f, b * .3, bs), 30, 900) * env(b * .3, .004, 2.5), .6)
            m = lead[(bar * 16 + s) % len(lead)]
            if m is not None: f = N(root + 24 + m); put(o, a, osc(f, b * .6, ls) * env(b * .6, .004, lk), .2); put(o, a + b * .75, osc(f, b * .5, ls) * env(b * .5, .004, lk), .06)
        if pad:
            for i in ch: put(o, bar * 4 * b, band(osc(N(root + 12 + i), 4 * b, 'tri'), 100, 1600) * np.hanning(int(4 * b * SR)) ** .4, pad)
    return np.tanh(o * 1.1)
def L(s): return [None if c == '-' else int(c, 16) for c in s.replace(' ', '')]
S['music_base'] = lambda: song(86, 8, [(38, (0, 3, 7)), (38, (0, 3, 7)), (34, (0, 4, 7)), (33, (0, 4, 7))], L('0---7---3--2---- 0---7-8-7---3--- 0---c---a--7---- 7---5---3---2---'), '0.....0...5.....', 'x.....x...x.....', '....x.......x...', 'x.x.x.x.x.x.x.x.', 'tri', 'sin', 3, .12, 1)
S['music_skies'] = lambda: song(152, 8, [(43, (0, 4, 7)), (40, (0, 3, 7)), (36, (0, 4, 7)), (38, (0, 4, 7))], L('7-7-9-7-4-0-4-7- 7-7-a-7-3-0-3-7- 7-9-c-9-7-4-7-9- b-9-7-4-2-4-7-b-'), '0.0.8.0.0.0.8.5.', 'x...x...x...x...', '....x.......x...', 'x.o.x.o.x.o.x.o.', 'sq', 'sq', 5, .06, 2)
S['music_rust'] = lambda: song(140, 8, [(36, (0, 3, 7)), (36, (0, 3, 7)), (41, (0, 3, 7)), (43, (0, 3, 6))], L('0--0--3-0--0--6- 0--0--3-7-6-3-0- 0--0--3-0--0--8- 7--6--3-1-0-1-3-'), '00.00.0300.00.10', 'x..x..x...x.x...', '....x.......x..x', 'x.xxx.xxx.xxx.xx', 'saw', 'saw', 6, .05, 3)
S['music_burn'] = lambda: song(158, 8, [(40, (0, 4, 7)), (41, (0, 4, 7)), (43, (0, 4, 7)), (41, (0, 4, 7))], L('0-1-4-5-7---5-4- 0-4-7-8-7-5-4-1- 7-8-a-8-7-5-4-5- c---b-8-7-5-4-1-'), '0.8.0.8.0.8.0.8.', 'x...x...x...x...', '..x...x...x...x.', 'x.xxx.xxx.xxx.xx', 'saw', 'sq', 5, .05, 4)
S['wind'] = lambda: (lambda o: [put(o, i * .5, sweep(noise(1.4), lambda x, f=500 + 300 * np.sin(i * 1.7): f, 1.4) * np.hanning(int(1.4 * SR)), .8) for i in range(12)] and o)(loop(6))

def save(name, out):
    np.random.seed(zlib.crc32(name.encode()) % 2 ** 31); x = np.asarray(S[name](), float); m = np.abs(x).max(); x = x / m * (.72 if name.startswith('music') else .9)
    if not name.startswith(('music', 'wind')): n = min(300, len(x)); x[-n:] *= np.linspace(1, 0, n)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 's16le', '-ar', str(SR), '-ac', '1', '-i', '-', '-c:a', 'libvorbis', '-q:a', '4' if name.startswith('music') else '5', os.path.join(out, name + '.ogg')], input=(x * 32767).astype('<i2').tobytes(), check=True)
    return name, len(x) / SR
if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    with ThreadPoolExecutor(4) as p:
        for n, d in p.map(lambda n: save(n, out), S): print(f'{n} {d:.2f}s', end='  ')
