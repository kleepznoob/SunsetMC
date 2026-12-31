#!/usr/bin/env python3
"""python3 Tools/Preview/site.py <picture of the "posters" scenario, without .json> website/world/<map>.bin   Packs a scene for the website: world places, merged by material, bytes sorted so they zip well."""
import json, struct, gzip, sys, numpy as np
src, dst = sys.argv[1:]
d = json.load(open(src + '.json')); raw = open(src + '.bin', 'rb').read(); groups = {}; bones = None
for x in d['draws']:
    n = x['name']; f = x['f']
    v = np.frombuffer(raw, np.uint8, x['n'] * 36, x['v']).reshape(-1, 36); idx = np.frombuffer(raw, np.uint32, x['c'], x['i'])
    fl = np.frombuffer(v[:, :32].tobytes(), np.float32).reshape(-1, 8); M = np.array(x['m'], np.float32).reshape(4, 4)  # columns, as WebGL wants them
    pos = np.c_[fl[:, :3], np.ones(len(fl))] @ M; uv = fl[:, 6:8]; col = v[:, 32:36].copy()
    if x['tint'] != [1, 1, 1, 1]: col = np.clip(col * np.array(x['tint']), 0, 255).astype(np.uint8)
    # Turned inside out by a mirrored matrix?
    if np.linalg.det(M[:3, :3]) < 0: idx = idx.reshape(-1, 3)[:, ::-1].ravel()
    who = 'ape' if n in ('Mouth', 'Body', 'Hat') else 'foe' if n in ('Paper', 'Fire') else 'scrap' if n == 'Scrap' else 'still'
    if n in ('Puffs', 'Ground marks', 'Stains'): continue
    key = (who, x['tex'].replace('Art/', ''), n if n in ('Fire', 'Sky', 'Water') else '')
    g = groups.setdefault(key, dict(p=[], u=[], c=[], i=[], b=[], n=0, f=f, q=x['q'], scroll=x['scroll'], one=[]))
    if 'bones' in x: bones = [[round(float(t), 5) for t in o] for o in x['bones']]
    g['b'].append(np.repeat(*np.array(x['corners']).T) if 'corners' in x else np.zeros(len(pos), int)); g['p'].append(pos[:, :3]); g['u'].append(uv); g['c'].append(col); g['i'].append(idx + g['n']); g['one'].append([g['n'], len(pos)] + [round(float(t), 3) for t in pos[:, :3].mean(0)]); g['n'] += len(pos)
out = dict(eye=d['eye'], rot=d['rot'], fov=d['fov'], fog=d['fog'], time=d['time'], bones=bones, draws=[]); body = b''
def shuffle(a): b = a.reshape(len(a), -1).view(np.uint8).reshape(len(a), -1); return b.T.tobytes()
for (who, tex, n), g in sorted(groups.items(), key=lambda t: t[1]['q']):
    p = np.concatenate(g['p']); p = np.round(p * 1024).astype(np.int32); u = np.round(np.concatenate(g['u']) * 16384).astype(np.int32); c = np.concatenate(g['c']); i = np.concatenate(g['i']).astype(np.int32)
    if who == 'ape':
        # One bone after the other, so each can be drawn in its own place.
        of = np.concatenate(g['b'])[i.reshape(-1, 3)[:, 0]]; order = np.argsort(of, kind='stable'); i = i.reshape(-1, 3)[order].ravel(); runs = [[int(b), int((of == b).sum()) * 3] for b in np.unique(of)]
    # Steps between neighbours are small numbers, and small numbers zip well.
    dp = np.diff(p, axis=0, prepend=0).astype('<i4'); du = np.diff(u, axis=0, prepend=0).astype('<i4'); di = np.diff(i, prepend=0).astype('<i4')
    parts = [shuffle(dp), shuffle(du), c.T.tobytes(), shuffle(di[:, None])]
    e = dict(who=who, tex=tex, n=len(p), i=len(i), scroll=g['scroll'], cut=g['f'].get('_Cutoff', 0), cull=g['f'].get('_Cull', 2), fog=g['f'].get('_FogAmount', 1), behind=g['f'].get('_Behind', 0), z=g['f'].get('_ZWrite', 1))
    if who == 'scrap': e['one'] = g['one']
    if who == 'ape': e['runs'] = runs
    out['draws'].append(e); body += b''.join(parts)
h = json.dumps(out, separators=(',', ':')).encode(); blob = struct.pack('<I', len(h)) + h + body
open(dst, 'wb').write(gzip.compress(blob, 9)); print(dst.split('/')[-1], len(blob) // 1024, 'KB ->', len(gzip.compress(blob, 9)) // 1024, 'KB', len(out['draws']), 'draws', [(e['who'], e['tex'], e['n']) for e in out['draws']])
