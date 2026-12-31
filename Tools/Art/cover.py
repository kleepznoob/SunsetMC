#!/usr/bin/env python3
"""python3 Tools/Art/cover.py <out.png>   Paints the cover picture: a mouse, a fat brush and no smoothing, 640 by 360, then three times as big."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
W, H = 640, 360; RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Zurbax/Resources'); INK = (12, 9, 16)
rnd = np.random.default_rng(7); pic = np.zeros((H, W, 3)); YY, XX = np.mgrid[0:H, 0:W].astype(float)
def rgb(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float) if isinstance(h, str) else np.array(h, float)

# ---------------------------------------------------------------- brushes
def curve(p, closed=False, step=1.0):
    """A soft line through the points, the way a hand would take it."""
    p = np.array(p, float); n = len(p); out = []; q = np.vstack([p[-1], p, p[0], p[1]]) if closed else np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    for i in range(1, n + 1 if closed else n):
        a, b, c, d = q[i - 1:i + 3]; m = max(2, int(np.hypot(*(c - b)) / step)); t = np.linspace(0, 1, m, endpoint=False)[:, None]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.vstack(out + ([] if closed else [p[-1:]]))
def shaky(p, much):
    """A hand is never quite still."""
    n = len(p); k = max(3, n // 16); s = np.linspace(0, k, n); a = np.stack([np.interp(s, np.arange(k + 1), rnd.normal(0, much, k + 1)) for _ in (0, 1)], 1); return p + a
def area(p):
    im = Image.new('1', (W, H)); ImageDraw.Draw(im).polygon([tuple(x) for x in np.array(p, float)], fill=1); return np.array(im)
def track(p, w, ends=(1, 1)):
    """Where a round brush goes. It is pressed a little harder here and there."""
    im = Image.new('1', (W, H)); d = ImageDraw.Draw(im); n = len(p); k = max(3, n // 22); press = np.interp(np.linspace(0, k, n), np.arange(k + 1), rnd.uniform(.8, 1.18, k + 1)); t = np.linspace(0, 1, n)
    press *= np.interp(t, [0, .25, .75, 1], [ends[0], 1, 1, ends[1]])
    for (x, y), r in zip(p, press * w / 2): d.ellipse((round(x - r), round(y - r), round(x + r), round(y + r)), fill=1)
    return np.array(im)
def put(mask, color, much=1.0):
    c = color if isinstance(color, np.ndarray) and color.ndim == 3 else rgb(color); a = (mask * much)[..., None] if not isinstance(much, np.ndarray) else (mask * much)[..., None]; pic[:] = pic * (1 - a) + c * a
def line(p, w=5, color=INK, soft=True, closed=False, wob=.5, ends=(1, 1)):
    q = curve(p, closed) if soft else np.vstack([np.linspace(a, b, max(2, int(np.hypot(*(np.subtract(b, a)))))) for a, b in zip(p[:-1], p[1:])]); q = shaky(q, wob)
    if closed: q = np.vstack([q, q[:7]])
    m = track(q, w, ends); put(m, color); return m
def ramp(a, b, y0, y1, x0=None, x1=None):
    t = np.clip((YY - y0) / (y1 - y0), 0, 1) if x0 is None else np.clip(((XX - x0) * (x1 - x0) + (YY - y0) * (y1 - y0)) / ((x1 - x0) ** 2 + (y1 - y0) ** 2), 0, 1); return rgb(a) * (1 - t[..., None]) + rgb(b) * t[..., None]
def loose(p, over=4, corners=11):
    """The colour under a drawing: a few straight cuts around it, a bit too big. Nobody stays inside the lines."""
    q = curve(p, True); c = q.mean(0); i = (np.linspace(0, len(q), corners, endpoint=False) + rnd.uniform(-.2, .2, corners) * len(q) / corners).astype(int) % len(q); v = q[i] - c; return c + v * (1 + (over + rnd.uniform(-1.5, 3, corners))[:, None] / np.hypot(v[:, 0], v[:, 1])[:, None])
def shape(p, a, b, w=5, over=4, corners=11, rim=None, rimat=(3, 3), dark=None, edge=INK, wob=.6):
    """Colour first, then light along one side, then the line on top, not quite in the same place."""
    q = curve(p, True); m = area(loose(p, over, corners)) | area(q); lo, hi = np.array(p)[:, 1].min(), np.array(p)[:, 1].max(); put(m, ramp(a, b, lo, hi)); inner = area(q)
    if dark: put(inner & ~np.roll(np.roll(inner, -rimat[0] * 3, 1), -rimat[1] * 3, 0), dark, .55)
    if rim:
        k = np.roll(np.roll(inner, rimat[0], 1), rimat[1], 0); k2 = np.roll(np.roll(inner, rimat[0] * 2, 1), rimat[1] * 2, 0); put(inner & k & ~k2, rim, .85)
    if w: line(p, w, edge, closed=True, wob=wob)
    return inner
def dab(x, y, w, h, turn=0, color='#ffffff', much=.85):
    a = np.deg2rad(turn); p = [(-w, -h * .6), (-w * .5, -h), (w * .7, -h), (w, -h * .3), (w * .8, h), (-w * .6, h), (-w, h * .4)]; put(area([(x + u * np.cos(a) - v * np.sin(a), y + u * np.sin(a) + v * np.cos(a)) for u, v in p]), color, much)
def around(x, y, rx, ry, n=10, turn=0, rough=.03): t = np.linspace(0, 2 * np.pi, n, endpoint=False) + np.deg2rad(turn); return [(x + rx * np.cos(a) * (1 + rnd.normal(0, rough)), y + ry * np.sin(a) * (1 + rnd.normal(0, rough))) for a in t]
def limb(p, widths, a, b, **k):
    """An arm along a few points."""
    q = curve(p); n = len(q); d = np.gradient(q, axis=0); s = np.stack([-d[:, 1], d[:, 0]], 1) / np.hypot(d[:, 0], d[:, 1])[:, None]; w = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(widths)), widths)[:, None] / 2; i = np.linspace(0, n - 1, len(p) * 2 + 1).astype(int); return shape(np.vstack([(q + s * w)[i], (q - s * w)[i][::-1]]), a, b, **k)

# ---------------------------------------------------------------- behind everything: painted water-blue, and fire
def back():
    put(np.ones((H, W), bool), ramp('#5cc4ff', '#3a36c9', 20, 340, 60, 420))
    for _ in range(150):
        x, y = rnd.uniform(-20, W + 20), rnd.uniform(-10, H + 10); l = rnd.uniform(30, 120); a = np.deg2rad(rnd.normal(-24, 9)); t = (x * .5 + y) / 620; c = rgb('#8fe0ff') * (1 - t) + rgb('#4a4bea') * t if rnd.random() < .55 else rgb('#3b8df5') * (1 - t) + rgb('#2a1fa0') * t
        p = curve([(x, y), (x + np.cos(a) * l * .5, y + np.sin(a) * l * .5 + rnd.normal(0, 4)), (x + np.cos(a) * l, y + np.sin(a) * l)]); m = track(p, rnd.uniform(5, 15), (.3, .2)); grain = rnd.random((H, W)) < .8; put(m & grain, np.clip(c, 0, 255), rnd.uniform(.25, .55))
    # The fire lights up the whole right side, in spikes.
    cx, cy = 500, 180; far = np.hypot(XX - cx, (YY - cy) * 1.1); put(np.ones((H, W), bool), '#7a1238', np.clip(1.5 - far / 230, 0, 1) * .8)
    for r, n, c, much in ((300, 15, '#6d1040', .9), (232, 15, '#a81a34', .95), (160, 14, '#de3a1e', .95)):
        p = []
        for i in range(n):
            a = 2 * np.pi * (i + rnd.uniform(-.1, .1)) / n; b = 2 * np.pi * (i + .5) / n; s = rnd.uniform(.82, 1.18); p += [(cx + np.cos(a) * r * s, cy + np.sin(a) * r * s * .85), (cx + np.cos(b) * r * .62, cy + np.sin(b) * r * .54)]
        put(area(p), c, much)
    for _ in range(70):
        a = rnd.uniform(0, 2 * np.pi); r0 = rnd.uniform(70, 230); l = rnd.uniform(18, 60); p = np.array([(cx + np.cos(a) * q, cy + np.sin(a) * q * .85) for q in np.linspace(r0, r0 + l, 12)]); put(track(p, rnd.uniform(3, 9), (.4, .1)) & (rnd.random((H, W)) < .8), '#ff8a2a' if r0 < 150 else '#d8304a', rnd.uniform(.2, .45))
    put(np.ones((H, W), bool), '#ffb03a', np.clip(1 - far / 140, 0, 1) ** 1.3 * .7)

def corners():
    for p in ([(0, 0), (292, 0), (262, 13), (170, 62), (92, 98), (0, 146)], [(W, H), (404, H), (452, 338), (544, 296), (W, 250)]): put(area(p), '#07060a')

# ---------------------------------------------------------------- the one who misses something
def owner():
    x, y = 503, 157; ox, oy = 18, 2; at = lambda p: [(a + ox, b + oy) for a, b in p]
    def flame(r, tall, c, c2, w, seed, n=15):
        g = np.random.default_rng(seed); p = []
        for i in range(n + 1): t = i / n; a = np.pi * (1.16 - 1.32 * t); top = np.sin(np.clip((t * 1.0), 0, 1) * np.pi) ** .6; k = 1 + tall * top * g.uniform(.65, 1.2); p.append((x + np.cos(a) * r * k * .92, y + 8 - np.sin(a) * r * k)); a2 = np.pi * (1.16 - 1.32 * (i + .5) / n); p.append((x + np.cos(a2) * r * 1.02, y + 8 - np.sin(a2) * r * 1.02)) if i < n else None
        p += [(x + r * .7, y + r * .75), (x - r * .7, y + r * .75)]; put(area(p), ramp(c2, c, y - r * 1.7, y + r)); line(p + p[:1], w, '#3a0710', soft=False, wob=.9)
    flame(74, .78, '#ff5a14', '#e0221a', 5, 3); flame(62, .55, '#ffd23c', '#ff8a1c', 0.01, 9, 13)
    # the arm that is still there, and it points
    limb(at([(530, 236), (584, 262), (606, 222)]), [30, 28, 24], '#8a76ac', '#54427a', w=5, rim='#c3b0e8', dark='#2c1f45')
    shape(at([(590, 214), (586, 196), (597, 186), (612, 184), (624, 194), (622, 214), (606, 224)]), '#9a86bd', '#6a5790', 5, rim='#cdbcf0'); 
    for a, b in (((596, 189), (598, 204)), ((605, 186), (606, 203)), ((614, 187), (614, 203))): line(at([a, b]), 3.5, wob=.2)
    for a, b in (((576, 186), (566, 178)), ((582, 172), (576, 162)), ((598, 166), (598, 154))): line(at([a, b]), 4, '#ffffff', wob=.2)
    # and the one that is not
    shape(at([(464, 222), (424, 222), (404, 230), (400, 240), (410, 252), (430, 254), (464, 250)]), '#8a76ac', '#5d4a84', 5, rim='#c3b0e8')
    shape(at([(408, 227), (400, 224), (396, 232), (388, 236), (397, 242), (394, 252), (406, 252), (412, 246), (409, 238)]), '#e02030', '#8a0f1c', 3.5, over=1); line(at([(400, 238), (380, 234)]), 10, wob=.2); line(at([(400, 238), (381, 234)]), 5.5, '#f3ead0', wob=.2); dab(379 + ox, 233 + oy, 3.4, 4.6, 0, '#f3ead0', 1)
    for px, l in ((397, 26), (405, 40), (413, 20)): line(at([(px, 250), (px + 1, 250 + l)]), 4.6, '#7a0c18', wob=.3, ends=(1, .7)); line(at([(px, 250), (px + 1, 249 + l)]), 2.6, '#e3202e', wob=.2)
    # body, with a window
    shape(at([(438, 218), (470, 208), (506, 208), (538, 220), (534, 262), (520, 292), (500, 286), (484, 306), (468, 284), (448, 294), (440, 256)]), '#8a76ac', '#4d3c6e', 5, rim='#c3b0e8', dark='#2c1f45')
    shape(at([(476, 224), (504, 220), (512, 244), (506, 272), (486, 276), (474, 252)]), '#3a0a14', '#5c0f1c', 3, over=0)
    for i, (a, b) in enumerate((((480, 234), (507, 229)), ((478, 247), (510, 243)), ((481, 260), (508, 257)))): line(at([a, ((a[0] + b[0]) / 2, a[1] - 3), b]), 6.5, wob=.3); line(at([a, ((a[0] + b[0]) / 2, a[1] - 3), b]), 3, '#f3ead0', wob=.3)
    for p in ([(484, 292), (470, 310), (488, 322), (474, 338), (486, 352)], [(500, 286), (516, 304), (500, 318), (512, 336)]): line(at(p), 11, '#5a1020'); line(at(p), 6.5, '#ef8c9a') 
    # head
    for ex, s in ((x - 58, -1), (x + 58, 1)): shape(around(ex, y + 6, 14, 18, 8), '#8a76ac', '#5d4a84', 5); shape(around(ex + s, y + 7, 6, 9, 7), '#b09bd6', '#7d69a6', 0, over=0)
    head = shape([(x - 54, y - 14), (x - 34, y - 46), (x + 4, y - 53), (x + 38, y - 42), (x + 55, y - 12), (x + 52, y + 26), (x + 26, y + 50), (x - 18, y + 52), (x - 48, y + 32)], '#9d88c6', '#54427a', 6, over=5, rim='#d8c8ff', rimat=(-3, 3), dark='#33244f')
    dab(x - 26, y - 34, 9, 5, -28, '#efe6ff', .8); dab(x - 39, y - 22, 3.5, 3, -40, '#efe6ff', .8)
    shape([(x + 18, y - 52), (x + 40, y - 44), (x + 52, y - 26), (x + 40, y - 24), (x + 34, y - 34), (x + 24, y - 36)], '#c91c2a', '#7a0c18', 4, over=1); line([(x + 28, y - 45), (x + 42, y - 34)], 3, '#ff5a5a', wob=.4)
    # eyes: both on what is his
    for ex, ey, r in ((x - 24, y - 6, 17), (x + 20, y - 4, 16)):
        shape(around(ex, ey, r, r * .96, 9), '#ffffff', '#ffe9dc', 5, over=0); put(area(around(ex - 6, ey + 4, 6.4, 7, 8)), '#d3131f'); put(area(around(ex - 7, ey + 4, 2.8, 3.4, 7)), INK)
    # The lids press the eyes shut from above.
    for p in ([(x - 46, y - 26), (x - 26, y - 22), (x - 6, y - 8), (x - 6, y - 30), (x - 26, y - 36)], [(x + 42, y - 26), (x + 22, y - 20), (x + 4, y - 8), (x + 4, y - 30), (x + 22, y - 36)]): put(area(p) & head, '#8f7ab8')
    line([(x - 48, y - 27), (x - 24, y - 20), (x - 5, y - 6), (x - 7, y - 20)], 6.5, soft=False); line([(x + 44, y - 29), (x + 21, y - 19), (x + 3, y - 6), (x + 5, y - 22)], 6.5, soft=False)
    m = [(x - 33, y + 34), (x - 20, y + 20), (x + 4, y + 16), (x + 26, y + 20), (x + 35, y + 32), (x + 22, y + 38), (x, y + 34), (x - 18, y + 40)]; mouth = shape(m, '#4c0711', '#23030a', 5, over=0)
    for i, tx in enumerate(range(-25, 30, 10)): b = 21 - abs(tx) * .05 + (3 if abs(tx) > 20 else 0); put(area([(x + tx - 5, y + b - 3), (x + tx + 5, y + b - 3), (x + tx + rnd.uniform(-1, 1), y + b + 7)]) & mouth, '#f6efd8'); u = 38 - (3 if abs(tx - 2) < 10 else 0); put(area([(x + tx - 1, y + u + 1), (x + tx + 9, y + u + 1), (x + tx + 4, y + u - 7)]) & mouth, '#e2d8b8')
    line(m, 4.6, closed=True)
    for px, py, l in ((x - 14, y + 40, 15), (x + 20, y + 38, 22), (x + 44, y - 26, 13)): line([(px, py), (px, py + l)], 4.4, '#7a0c18', wob=.2); line([(px, py), (px, py + l - 1)], 2.4, '#e3202e', wob=.2)

# ---------------------------------------------------------------- the ones in the back
def worm():
    shape([(548, 372), (552, 330), (572, 308), (604, 304), (634, 318), (650, 372)], '#a6e84a', '#4f9a24', 6, over=5, rim='#dcff9a', rimat=(-3, 3), dark='#2f6a1c')
    m = [(566, 372), (568, 344), (584, 328), (606, 325), (626, 336), (634, 372)]; shape(m, '#4c0711', '#23030a', 5, over=0)
    for tx in (574, 588, 603, 617, 628): put(area([(tx - 6, 331 + abs(tx - 602) * .22), (tx + 7, 331 + abs(tx - 602) * .22), (tx, 345 + abs(tx - 602) * .1)]), '#f6efd8')
    for ex, ey, r in ((574, 299, 15), (620, 297, 17)): shape(around(ex, ey, r, r, 9), '#ffffff', '#e4ecd8', 5, over=1); put(area(around(ex - 6, ey - 4, 4.2, 4.8, 8)), INK)
def bomb():
    x, y = 604, 76; line([(x + 6, y - 32), (x + 12, y - 46), (x + 2, y - 54), (x + 10, y - 66)], 4.5); shape(around(x, y, 32, 31, 10), '#8b8ba0', '#2f2f42', 6, over=4, rim='#c4c4dc', rimat=(-3, 3)); shape([(x - 8, y - 38), (x + 14, y - 38), (x + 13, y - 28), (x - 8, y - 28)], '#d8d8d8', '#909090', 4, over=1, corners=6); dab(x + 15, y - 17, 6, 4, 35, much=.9)
    for ex, ey, r in ((x - 14, y - 1, 11), (x + 11, y + 1, 10)): shape(around(ex, ey, r, r, 9), '#ffffff', '#e8e8f4', 4, over=0); put(area(around(ex - 5, ey + 3, 3, 3.4, 7)), INK)
    line([(x - 12, y + 19), (x - 6, y + 16), (x, y + 20), (x + 6, y + 16), (x + 11, y + 20)], 3.4, soft=False, wob=.2)
    p = []; 
    for i in range(16): a = 2 * np.pi * i / 16; r = 15 if i % 2 == 0 else 6; p.append((x + 10 + np.cos(a) * r * rnd.uniform(.8, 1.2), y - 68 + np.sin(a) * r * rnd.uniform(.8, 1.2)))
    put(area(p), '#ffd23c'); line(p + p[:1], 3, '#c23208', soft=False, wob=.2)
    for a in ((x - 42, y - 20, x - 50, y - 26), (x - 44, y - 6, x - 54, y - 6)): line([a[:2], a[2:]], 4, '#ffffff', wob=.2)

# ---------------------------------------------------------------- the one who found something
def zurby():
    y1, y2, sh, hi = '#ffe04a', '#e89a10', '#b86a08', '#fff6b0'; cream, cream2 = '#fff1dc', '#e2b996'
    # body
    limb([(232, 312), (290, 338), (322, 300), (322, 232)], [40, 40, 35, 28], '#f7bd22', '#c9760c', w=7, rim=hi, rimat=(-3, 3), dark='#8f4c06')
    limb([(126, 296), (76, 320), (58, 378)], [38, 36, 34], '#f7bd22', '#c9760c', w=7, rim=hi, rimat=(3, 3), dark='#8f4c06')
    shape([(112, 372), (104, 322), (122, 284), (160, 268), (214, 266), (254, 280), (270, 318), (266, 372)], '#f7bd22', '#c9760c', 7, over=5, rim=hi, rimat=(-3, 3), dark='#8f4c06')
    shape([(150, 372), (146, 330), (160, 300), (192, 294), (220, 302), (232, 332), (230, 372)], cream, cream2, 5, over=3)
    # what he found
    limb([(372, 260), (345, 205), (320, 150), (304, 104)], [30, 30, 27, 24], '#a18cca', '#54427a', w=6, rim='#d8c8ff', rimat=(3, 2), dark='#33244f')
    # a hand that has given up
    shape([(293, 108), (290, 90), (298, 74), (314, 70), (324, 80), (324, 98), (318, 110)], '#a996d0', '#7b67a6', 6, rim='#d8c8ff')
    for p in ([(296, 82), (282, 74), (268, 80), (262, 96)], [(302, 74), (288, 60), (272, 62), (262, 72)], [(312, 72), (306, 56), (292, 48), (280, 50)]): line(p, 16); line(p, 9.5, '#9d88c6', wob=.4); line([(a - 1, b - 2) for a, b in p], 2.6, '#cdbcf0', wob=.4)
    put(area([(296, 80), (304, 72), (318, 78), (318, 100), (300, 102)]), '#a18cca')
    line([(322, 82), (334, 90), (338, 104)], 14); line([(322, 82), (334, 90), (338, 103)], 8, '#8f7ab8')
    # where it came off
    go = lambda p: [(a + 29, b - 4) for a, b in p]
    line(go([(346, 268), (352, 298)]), 15, wob=.3); line(go([(346, 268), (352, 297)]), 9, '#f3ead0', wob=.3); shape(around(378, 296, 6, 5, 7), '#fff8e4', '#e2d8b8', 4, over=0); shape(around(386, 294, 5, 5, 7), '#fff8e4', '#e2d8b8', 4, over=0); put(area(go([(347, 290), (354, 288), (356, 298), (350, 300)])), '#f6efd8')
    shape(go([(324, 258), (334, 252), (348, 250), (362, 256), (364, 268), (356, 264), (354, 276), (346, 268), (340, 280), (336, 268), (328, 274)]), '#ee2a38', '#8a0f1c', 5, over=1); line(go([(334, 260), (350, 257)]), 3, '#ff7a7a', wob=.4)
    for px, py, l in ((330, 274, 24), (341, 280, 36), (361, 270, 17)): line(go([(px, py), (px + 1, py + l)]), 6, '#6a0a14', wob=.3); line(go([(px, py), (px + 1, py + l - 1)]), 3.4, '#e3202e', wob=.2)
    for px, py in ((342, 330), (331, 312), (363, 300)): shape(around(px + 29, py - 4, 3.4, 5, 7), '#e3202e', '#a01220', 3, over=0, edge='#6a0a14')
    # his fist around it
    shape([(300, 236), (296, 214), (304, 196), (330, 188), (350, 194), (356, 214), (350, 236), (328, 246)], cream, cream2, 6, over=3, rim='#ffffff')
    for i, (a, b) in enumerate((((302, 200), (350, 190)), ((300, 215), (355, 205)), ((303, 230), (353, 221)))): line([a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 1), b], 18); 
    for i, (a, b) in enumerate((((302, 200), (350, 190)), ((300, 215), (355, 205)), ((303, 230), (353, 221)))): line([a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 1), b], 10.5, cream, wob=.3); line([(a[0] + 5, a[1] - 3), (b[0] - 12, b[1] - 3)], 2.6, '#ffffff', wob=.2); line([(b[0] - 4, b[1] - 3), (b[0] + 1, b[1] + 3)], 3, cream2, wob=.2)
    # ears
    for ex, s in ((95, -1), (277, 1)): shape(around(ex, 190, 22, 26, 9), y1, y2, 7, over=4); shape(around(ex + s, 191, 11, 15, 8), cream, cream2, 4, over=0)
    # head
    h = [(104, 186), (112, 146), (142, 118), (186, 108), (230, 118), (260, 146), (268, 188), (256, 232), (226, 262), (186, 270), (144, 262), (116, 232)]
    head = shape(h, y1, y2, 8, over=8, corners=10, rim=hi, rimat=(-5, 4), dark=sh)
    dab(226, 140, 13, 7, 32); dab(245, 159, 5, 4, 45); put(track(curve([(122, 236), (140, 252), (166, 260)]), 5, (.4, .4)), '#ffe88a', .8)
    # a few hairs, and rosy cheeks scribbled on
    for p in ([(180, 110), (176, 96), (166, 90)], [(188, 109), (190, 92), (184, 82)], [(196, 109), (203, 97), (212, 94)]): line(p, 5, ends=(1, .5))
    for cx in (128, 236): line([(cx - 11, 222), (cx + 8, 218), (cx - 9, 228), (cx + 10, 225), (cx - 5, 234), (cx + 8, 232)], 3.4, '#f0741c', soft=False, wob=.4)
    # eyes
    for ex, ey, r in ((147, 185, 29), (222, 183, 30)):
        shape(around(ex, ey, r, r * 1.03, 11), '#ffffff', '#ffffff', 7, over=0); e = area(around(ex, ey, r - 3, r - 2, 12)); put(e & ~np.roll(e, 5, 0), '#cfd6ea'); put(area(around(ex + 4, ey + 2, 12, 13.5, 11)), INK)
    # two holes and a very small, very happy mouth
    line([(180, 216), (180, 218)], 5); line([(191, 216), (191, 218)], 5); line([(165, 230), (168, 239), (176, 242), (184, 238), (186, 231), (189, 238), (197, 242), (205, 238), (207, 229)], 6, wob=.3)

def words(s, x, y, size, turn, fill, edge=3):
    f = ImageFont.truetype(f'{RES}/Fonts/PermanentMarker.ttf', size); im = Image.new('L', (W, H)); d = ImageDraw.Draw(im); d.fontmode = '1'; d.text((x, y), s, font=f, fill=255); im = im.rotate(turn, Image.NEAREST, center=(x, y)); a = np.array(im) > 0; o = a.copy()
    for i in range(-edge, edge + 1):
        for j in range(-edge, edge + 1):
            if i * i + j * j <= edge * edge + 1: o |= np.roll(np.roll(a, i, 1), j, 0)
    put(o, INK); put(a, fill)

back(); corners(); bomb(); worm(); owner()
logo = Image.open(f'{RES}/Art/logo.png').convert('RGBA'); logo = logo.crop(logo.getbbox()); a = np.array(logo).astype(float); x, y = 8, 2; h, w = a.shape[:2]; m = a[..., 3:] / 255; pic[y:y + h, x:x + w] = pic[y:y + h, x:x + w] * (1 - m) + a[..., :3] * m
zurby()
words('found', 352, 22, 30, 7, '#ffffff'); words('this!', 362, 52, 30, 7, '#ffffff')
Image.fromarray(np.clip(pic, 0, 255).astype('u1')).resize((W * 3, H * 3), Image.NEAREST).save(sys.argv[1])
