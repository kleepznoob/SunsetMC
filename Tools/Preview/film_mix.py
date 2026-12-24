#!/usr/bin/env python3
"""python3 Tools/Preview/film_mix.py <folder of film.js> <out.mp4> <clip> ...   Puts the game's own sounds under each clip, adds the last card, and joins them."""
import json, os, re, subprocess, sys
import numpy as np
SR = 48000; ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'); AUDIO = os.path.join(ROOT, 'Assets/Zurbax/Resources/Audio'); FONT = os.path.join(ROOT, 'Assets/Zurbax/Resources/Fonts/PatrickHandSC.ttf'); have = {}
folder, out, clips = sys.argv[1], sys.argv[2], sys.argv[3:]
def sound(n):
    n = os.path.splitext(os.path.basename(n))[0]
    if n not in have: have[n] = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{AUDIO}/{n}.ogg', '-f', 'f32le', '-ac', '1', '-ar', str(SR), '-'], capture_output=True, check=True).stdout, 'f4').astype(float)
    return have[n]
def run(*a): subprocess.run(['ffmpeg', '-y', '-v', 'error', *a], check=True)
parts = []; ok = no = 0
for c in clips:
    S = json.load(open(f'{folder}/{c}.sounds.json')); n = int(float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', f'{folder}/{c}.mp4'], capture_output=True, text=True).stdout) * SR); mix = np.zeros((n, 2))
    for t, name, loud, pitch, pan in S['sounds']:
        x = sound(name); x = np.interp(np.arange(0, len(x) - 1, pitch), np.arange(len(x)), x) * loud; i = int(t * SR); x = x[:max(0, n - i)]
        mix[i:i + len(x), 0] += x * np.cos((pan + 1) * np.pi / 4) * 1.2; mix[i:i + len(x), 1] += x * np.sin((pan + 1) * np.pi / 4) * 1.2
    for k in (0, 1):  # the song and the wind
        L = [l[k] for l in S['loops']]
        if not L: continue
        at = np.arange(len(L)) * SR / 24; t = np.arange(n); vol = np.interp(t, at, [l[1] for l in L]); pos = np.cumsum(np.interp(t, at, [l[2] for l in L])); which = np.minimum((t * 24 // SR).astype(int), len(L) - 1); names = np.array([l[0] for l in L])[which]
        for nm in set(names) - {''}: x = sound(nm); on = names == nm; mix[on] += (np.interp(pos[on] % (len(x) - 1), np.arange(len(x)), x) * vol[on])[:, None]
    f = int(SR * .06); mix[:f] *= np.linspace(0, 1, f)[:, None]; mix[-f:] *= np.linspace(1, 0, f)[:, None]; mix = np.tanh(mix * .85)
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', '-', f'{folder}/{c}.wav'], input=mix.astype('f4').tobytes(), check=True); parts.append(c)
    log = open(f'{folder}/{c}.log').read(); ok += len(re.findall('^OK ', log, re.M)); no += len(re.findall('^NO ', log, re.M))
lines = [('ZURBAX', 110, '#ffc21a', 190), (f'{ok} of {ok + no} checks worked', 58, '#7dea6c' if not no else '#ffffff', 330), ('Recorded in a test copy of the game on a computer.', 34, '#ffffff', 440), ('Not tried on a real headset yet.', 34, '#ffffff', 486), ('Online servers and voice chat are not in the game yet.', 34, '#ffffff', 532)]
cmd = ['convert', '-size', '1280x720', 'xc:#14161c', '-font', FONT, '-gravity', 'north']
for t, size, col, y in lines: cmd += ['-fill', col, '-pointsize', str(size), '-annotate', f'+0+{y - size // 2}', t]
subprocess.run(cmd + [f'{folder}/end.png'], check=True); run('-loop', '1', '-framerate', '24', '-t', '5', '-i', f'{folder}/end.png', '-c:v', 'libx264', '-crf', '17', '-pix_fmt', 'yuv420p', f'{folder}/end.mp4')
run('-f', 'lavfi', '-t', '5', '-i', f'anullsrc=r={SR}:cl=stereo', f'{folder}/end.wav'); parts.append('end')
args = []; [args.extend(['-i', f'{folder}/{c}.mp4', '-i', f'{folder}/{c}.wav']) for c in parts]
run(*args, '-filter_complex', ''.join(f'[{2 * i}:v]setsar=1[v{i}];' for i in range(len(parts))) + ''.join(f'[v{i}][{2 * i + 1}:a]' for i in range(len(parts))) + f'concat=n={len(parts)}:v=1:a=1[v][a]', '-map', '[v]', '-map', '[a]', '-c:v', 'libx264', '-preset', 'medium', '-crf', '22', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', '-movflags', '+faststart', out)
print(f'{ok} of {ok + no} checks worked')
