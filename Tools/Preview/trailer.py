#!/usr/bin/env python3
"""python3 Tools/Preview/trailer.py <folder of film.js> <out.mp4> [check]   Cuts the trailer from the t_ clips to the beat of the game's own music. "check" makes a sheet of every shot instead."""
import json, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
SR, FPS, W, H = 48000, 24, 1920, 1080; HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, '../../Assets/Zurbax/Resources'); have = {}
folder, out = sys.argv[1], sys.argv[2]; check = 'check' in sys.argv[3:]
INTRO = 1.6; SKIES, BURN, MONSTER = 60 / 152, 60 / 157.99, 60 / 126  # a beat of each song
# clip, from second, beats, beat, words, where the words stand (share of the picture), how loud its sounds are
CUT = [
    ('t_wide', 0, 6, SKIES, None, None, 1),
    ('t_eyes0', 2.1, 8, SKIES, 'YOUR ARMS|ARE YOUR LEGS', (.06, .62), 1),
    ('t_front0', .2, 6, SKIES, None, None, 1),
    ('t_pack', .4, 8, SKIES, 'THE SLOWEST|GET CUT', (.5, .07), 1),
    ('t_burn', 3.9, 4, SKIES, None, None, 1),
    ('t_worm', .5, 8, BURN, 'THEY LIVE HERE', (.05, .07), 1.2),
    ('t_foes', .9, 4, BURN, None, None, 1), ('t_bomb', 1.4, 4, BURN, None, None, 1), ('t_foes', 3.75, 3, BURN, None, None, 1), ('t_foes', 5.95, 3, BURN, None, None, 1), ('t_foes', 8.9, 4, BURN, None, None, 1),
    ('t_cubey', 2.75, 6, BURN, 'GRAB ONE|AND PULL', (.06, .62), 1.2),
    ('t_rip', .7, 4, BURN, None, None, 1.2), ('t_rip', 3.7, 4, BURN, None, None, 1.2), ('t_rip', 6.3, 4, BURN, None, None, 1.2), ('t_rip', 9.2, 4, BURN, None, None, 1.2),
    ('t_glass', 0, 6, MONSTER, 'OR BE|THE MONSTER', (.05, .72), 1),
    ('t_mon5', 2.0, 4, MONSTER, None, None, 1.2), ('t_mon2', 6.9, 4, MONSTER, None, None, 1.2), ('t_mon0', 7.7, 4, MONSTER, None, None, 1.2), ('t_hunt', 6.2, 4, MONSTER, None, None, 1.2),
    ('t_five', 2.4, 4, MONSTER, 'THEN HIGH FIVE|ABOUT IT', (.05, .74), 1),
]
END = 5.0
def run(*a, **k): return subprocess.run(['ffmpeg', '-y', '-v', 'error', *a], check=True, **k)
def sound(n):
    n = os.path.splitext(os.path.basename(n))[0]
    if n not in have: have[n] = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{RES}/Audio/{n}.ogg', '-f', 'f32le', '-ac', '1', '-ar', str(SR), '-'], capture_output=True, check=True).stdout, 'f4').astype(float)
    return have[n]

# Where every shot starts, in whole pictures, so that the picture never runs away from the music.
t = 0; shots = []
for i, (clip, src, beats, beat, words, spot, loud) in enumerate(CUT):
    end = t + beats * beat + (INTRO if i == 0 else 0); shots.append((clip, src, round(t * FPS), round(end * FPS), words, spot, loud)); t = end
total = round((t + END) * FPS); print(f'{len(shots)} shots, {total / FPS:.1f} s')

if check:
    import tempfile; box = tempfile.mkdtemp(); rows = []
    for i, (clip, src, a, b, *_) in enumerate(shots):
        n = (b - a) / FPS; f = f'{box}/{i:02}.png'; run('-ss', str(src), '-t', str(n), '-i', f'{folder}/{clip}.mp4', '-vf', f'fps={6 / n},scale=256:-1,tile=6x1', '-frames:v', '1', f); im = Image.open(f).convert('RGB'); ImageDraw.Draw(im).text((4, 2), f'{i} {clip} {src}', fill='red'); rows.append(im)
    sheet = Image.new('RGB', (rows[0].width * 1, sum(r.height + 4 for r in rows))); y = 0
    for r in rows: sheet.paste(r, (0, y)); y += r.height + 4
    sheet.save(out, quality=88); sys.exit()

# ---------------------------------------------------------------- lettering: marker on pixels, like the logo
FONT = os.path.join(RES, 'Fonts/PermanentMarker.ttf'); PX = 4
def letters(words, size=30, fill='#ffffff', first='#ffc21a', edge=3):
    f = ImageFont.truetype(FONT, size); lines = words.split('|'); w = max(int(f.getlength(l)) for l in lines) + 16; h = len(lines) * int(size * 1.02) + 16; im = Image.new('RGBA', (w, h))
    for i, l in enumerate(lines):
        m = Image.new('L', (w, h)); d = ImageDraw.Draw(m); d.fontmode = '1'; d.text((8, 4 + i * int(size * 1.02)), l, font=f, fill=255); e = Image.new('L', (w, h)); a = np.array(m) > 0; o = a.copy()
        for x in range(-edge, edge + 1):
            for y in range(-edge, edge + 2):
                if x * x + y * y <= edge * edge + 3: o |= np.roll(np.roll(a, x, 1), y, 0)
        im.paste('#14101c', mask=Image.fromarray((o * 255).astype('u1'))); im.paste(first if i == 0 and len(lines) > 1 else fill, mask=m)
    return im
def big(im, k): return im.resize((max(1, round(im.width * PX * k)), max(1, round(im.height * PX * k))), Image.NEAREST)

def words_on(pic, im, spot, age):
    if age < 0: return
    spot = min(spot[0], .95 - im.width * PX / W), min(spot[1], .95 - im.height * PX / H)
    k = 1 + .5 * max(0, 1 - age / .12); b = big(im, k); shake = 0 if age > .25 else (int(age * 24) % 2 * 2 - 1) * 5; x, y = spot[0] * W - (b.width - im.width * PX) / 2 + shake, spot[1] * H - (b.height - im.height * PX) / 2; pic.paste(b, (round(x), round(y)), b)

# ---------------------------------------------------------------- pictures
def pictures(clip, src, n):
    p = subprocess.Popen(['ffmpeg', '-v', 'error', '-ss', str(src), '-i', f'{folder}/{clip}.mp4', '-frames:v', str(n), '-vf', f'scale={W}:{H}', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdout=subprocess.PIPE); last = None
    for _ in range(n):
        raw = p.stdout.read(W * H * 3); last = Image.frombytes('RGB', (W, H), raw) if len(raw) == W * H * 3 else last; yield last.copy()
    p.stdout.close(); p.wait()
silent = out + '.silent.mp4'; enc = subprocess.Popen(['ffmpeg', '-y', '-v', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-', '-c:v', 'libx264', '-preset', 'fast', '-crf', '21', '-pix_fmt', 'yuv420p', silent], stdin=subprocess.PIPE)
for clip, src, a, b, words, spot, _ in shots:
    im = letters(words) if words else None
    for i, pic in enumerate(pictures(clip, src, b - a)):
        if im: words_on(pic, im, spot, i / FPS - .3)
        enc.stdin.write(pic.tobytes())
logo = Image.open(f'{RES}/Art/logo.png').convert('RGBA'); logo = logo.crop(logo.getbbox()); lk = max(1, round(1050 / logo.width)); one = letters('A VR GAME FOR PC AND QUEST', 17, edge=2); two = letters('IN THE MAKING', 17, fill='#b9b2c8', edge=2); web = letters('ZURBAX.COM', 26, fill='#ffc21a')
for i in range(total - shots[-1][3]):
    s = i / FPS; pic = Image.new('RGB', (W, H), '#17141f'); k = (1 + .6 * max(0, 1 - s / .14)) * 1050 / logo.width; l = logo.resize((round(logo.width * k), round(logo.height * k)), Image.NEAREST); jolt = (i % 2 * 2 - 1) * round(9 * max(0, 1 - s / .3)); pic.paste(l, ((W - l.width) // 2 + jolt, 330 - l.height // 2 + jolt), l)
    for im, y, at in ((one, 690, .95), (two, 765, 1.43), (web, 900, 1.9)):
        if s >= at: b = big(im, 1 + .3 * max(0, 1 - (s - at) / .1)); pic.paste(b, ((W - b.width) // 2, y - b.height // 2), b)
    if s > END - .5: pic = Image.eval(pic, lambda v, f=(END - s) / .5: int(v * max(0, f)))
    enc.stdin.write(pic.tobytes())
enc.stdin.close(); enc.wait()

# ---------------------------------------------------------------- sound
N = int(total / FPS * SR); fx = np.zeros((N, 2)); music = np.zeros(N)
def put(x, at, loud=1, pitch=1, pan=0, stop=None):
    x = np.interp(np.arange(0, len(x) - 1, pitch), np.arange(len(x)), x) * loud; i = int(at * SR); n = min(len(x), (N if stop is None else min(N, int(stop * SR))) - i)
    if n <= 0 or i < 0: return
    x = x[:n].copy(); f = min(n, int(.05 * SR)); x[-f:] *= np.linspace(1, 0, f); fx[i:i + n, 0] += x * np.cos((pan + 1) * np.pi / 4) * 1.2; fx[i:i + n, 1] += x * np.sin((pan + 1) * np.pi / 4) * 1.2
for clip, src, a, b, _, _, loud in shots:
    for at, name, v, pitch, pan in json.load(open(f'{folder}/{clip}.sounds.json'))['sounds']:
        if src <= at < src + (b - a) / FPS: put(sound(name), a / FPS + at - src, v * loud, pitch, pan, b / FPS + .35)
def song(name, at, seconds, fade=.02):
    x = sound(name); i, n = int(at * SR), int(seconds * SR); y = np.tile(x, n // len(x) + 1)[:n].copy(); f = int(fade * SR); y[-f:] *= np.linspace(1, 0, f); n = min(n, N - i); music[i:i + n] += y[:n]
skies, burn, monster = 32 * SKIES, 48 * BURN, 26 * MONSTER
song('music_skies', INTRO, skies); song('music_burn', INTRO + skies, burn); song('music_monster', INTRO + skies + burn, monster)
last = shots[-1][3] / FPS; put(sound('rip_big'), last, .9); put(sound('boom'), last, .8); put(sound('gong'), last, .55); put(sound('splat'), last + .95, .4); put(sound('splat'), last + 1.43, .4); put(sound('dunk'), last + 1.9, .5); put(sound('wind'), 0, .35, stop=INTRO + 1)
for q in (INTRO + skies, INTRO + skies + burn): put(sound('boom'), q, .45)
# The music steps back a little whenever something loud happens.
loud = np.abs(fx).max(1); k = int(.03 * SR); env = np.repeat([loud[i:i + k].max() for i in range(0, N, k)], k)[:N]; soft = np.convolve(env[::480], np.hanning(24) / np.hanning(24).sum(), 'same'); duck = 1 - .4 * np.clip(np.interp(np.arange(N), np.arange(len(soft)) * 480, soft), 0, 1)
rms = lambda x: np.sqrt((x[np.abs(x) > 1e-4] ** 2).mean()); mix = fx * .85 + (music * duck * .15 / rms(music))[:, None]; mix[-int(.5 * SR):] *= np.linspace(1, 0, int(.5 * SR))[:, None]; mix = np.tanh(mix * 1.1)
run('-i', silent, '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', '-', '-af', 'loudnorm=I=-14:TP=-1.2:LRA=9', '-ar', str(SR), '-c:v', 'copy', '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', out, input=mix.astype('f4').tobytes()); os.remove(silent); print(out)
