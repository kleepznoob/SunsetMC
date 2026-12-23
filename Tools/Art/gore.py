#!/usr/bin/env python3
"""Paints the realistic flesh and blood textures from nothing but noise.
usage: gore.py <output folder> [flesh|blood|soak]
flesh.png  4x4 cells: see CELLS. Alpha is the torn edge.   flesh_n.jpg  its normal map
blood.png  4x4 cells: 0-5 splats, 6-9 slanted hits, 10-11 pools, 12-13 runs, 14 mist, 15 drop.   blood_n.jpg
soak.png   tileable; alpha says how early each spot gets bloody.   soak_n.jpg
"""
import os, sys, numpy as np
from PIL import Image, ImageDraw
N = 512
CELLS = "arm neck waist socket muscle bone gut heart meat brain eye skin gash ribs vertebra clot".split()
yy, xx = np.mgrid[0:N, 0:N]; X = (xx + .5) / N * 2 - 1; Y = 1 - (yy + .5) / N * 2
R = np.hypot(X, Y); TH = np.arctan2(Y, X)

def ss(a, b, x): t = np.clip((x - a) / (b - a + 1e-9), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): t = np.asarray(t)[..., None]; return np.asarray(a, float) * (1 - t) + np.asarray(b, float) * t
def noise(rng, scale=8, power=1.7, ax=1.0, ay=1.0, n=N):
    """Tileable noise with a chosen feature size; ax/ay stretch it into fibres."""
    f = np.fft.fft2(rng.standard_normal((n, n))); k = np.fft.fftfreq(n) * n; kx, ky = np.meshgrid(k, k)
    q = np.hypot(kx * ax, ky * ay) / scale; g = np.fft.ifft2(f / (1 + q ** 2) ** power).real
    g -= g.mean(); g /= g.std() + 1e-9
    return g
def u(n): return np.clip(n * .28 + .5, 0, 1)
def blur(a, s):
    k = np.fft.fftfreq(a.shape[0]); kx, ky = np.meshgrid(k, k)
    return np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * s) ** 2 * (kx ** 2 + ky ** 2))).real
def normal(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength; dy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * strength
    n = np.stack([-dx, -dy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * .5 + .5
def voronoi(rng, pts, wx, wy, w=None):
    d1 = np.full((N, N), 9.); d2 = np.full((N, N), 9.); idx = np.zeros((N, N), int)
    for i, (px, py) in enumerate(pts):
        d = np.hypot(wx - px, wy - py) - (w[i] if w is not None else 0); c = d < d1
        d2 = np.where(c, d1, np.minimum(d2, d)); d1 = np.where(c, d, d1); idx[c] = i
    return d1, d2, idx

DEEP, RED, WETR, FASCIA = np.array([58, 6, 9.]), np.array([128, 20, 22.]), np.array([96, 6, 10.]), np.array([205, 150, 140.])
FAT, FATB = np.array([222, 178, 112.]), np.array([186, 104, 70.])
IVORY, MARROW, CLOT = np.array([226, 208, 178.]), np.array([112, 22, 20.]), np.array([34, 2, 5.])

def muscle_cut(rng, wx, wy, count, size=1.0):
    """Muscle cut across: bundles wrapped in pale fascia, each full of fibre ends."""
    pts = rng.uniform(-1.05, 1.05, (count, 2)); d1, d2, idx = voronoi(rng, pts, wx, wy)
    edge = d2 - d1; tone = rng.uniform(.0, 1, count)[idx]
    fibre = u(noise(rng, 70, 1.3)); big = u(noise(rng, 7))
    c = mix(DEEP * 1.25, RED * 1.12, tone * .55 + fibre * .45); c = mix(c, WETR, big * .5)
    f = 1 - ss(.0, .035 * size, edge); c = mix(c, FASCIA * (.72 + .28 * big[..., None]), f * .75 * ss(.2, .6, big + .2))
    h = ss(0, .16 * size, edge) * .75 + fibre * .2 + big * .15
    # small bundles inside the big ones
    p2 = rng.uniform(-1.05, 1.05, (count * 9, 2)); a, b, _ = voronoi(rng, p2, wx, wy)
    g = 1 - ss(0, .018 * size, b - a); c = mix(c, DEEP, g * .55); h -= g * .16
    return c, h

def vessel(c, h, x, y, r, wall=(214, 150, 138), hollow=(22, 1, 3), t=.36):
    d = np.hypot(X - x, Y - y) / r; ring = ss(1.08, .92, d) * ss(1 - t - .1, 1 - t + .06, d); lum = ss(1 - t + .04, 1 - t - .12, d)
    c = mix(c, wall, ring * .92); c = mix(c, hollow, lum); h = h * (1 - ss(1.2, .95, d)) + ring * 1.15 - lum * .5 + h * 0
    return c, h

def bone_cut(rng, c, h, x, y, r, wall=.42, sx=1, sy=1):
    w = noise(rng, 6) * .045; d = np.hypot((X - x) / sx, (Y - y) / sy) / r + w; sp = u(noise(rng, 60, 1.1)); s2 = u(noise(rng, 26, 1.2))
    outer = ss(1.04, .97, d); inner = ss(1 - wall + .05, 1 - wall - .05, d); rim = np.exp(-((d - 1.03) / .06) ** 2)
    col = mix(IVORY * .93, IVORY * .7 + np.array([40, -20, -18]), ss(.45, .8, s2)); c = mix(c, DEEP * .7, rim * .8); c = mix(c, col, outer)
    m = mix(MARROW, np.array([196, 120, 78.]), ss(.5, .85, sp)); m = mix(m, CLOT, ss(.6, .9, s2) * .8); c = mix(c, m, inner)
    return c, h * (1 - outer) + outer * (1.25 + .1 * s2) - inner * (.55 - .4 * sp)

def rind(rng, c, h, r0=.80, skin=(176, 128, 112)):
    """Fat under the skin, the cut skin itself, and a ragged edge."""
    wob = noise(rng, 3)[N // 2][:, None] * 0; ang = (TH / (2 * np.pi) + .5) * N; line = noise(rng, 14, 1.3)[7]; rag = noise(rng, 46, 1.1)[11]
    ai = ang.astype(int) % N; edge = .90 + line[ai] * .022 + rag[ai] * .014; q = r0 + noise(rng, 7) * .03 + wob
    pts = np.stack([np.cos(a := rng.uniform(0, 2 * np.pi, 330)), np.sin(a)], 1) * rng.uniform(r0 - .05, 1.0, 330)[:, None]
    d1, d2, idx = voronoi(rng, pts, X, Y); lobe = ss(0, .035, d2 - d1); t = rng.uniform(0, 1, 330)[idx]
    f = mix(mix(FATB, FAT, t), WETR, u(noise(rng, 9)) * .55); f = mix(f, WETR * .9, (1 - lobe) * .8)
    k = ss(q - .012, q + .012, R); c = mix(c, f, k); h = h * (1 - k) + k * (.35 + lobe * .6)
    s = ss(edge - .055, edge - .035, R); c = mix(c, mix(np.array(skin, float), WETR, ss(.35, .7, u(noise(rng, 18)))), s); h = h * (1 - s) + s * .9
    return c, h, ss(edge + .012, edge - .004, R)

def wet(rng, c, h, much=.5):
    """A film of blood that gathers in the low spots, and a few clots."""
    low = ss(.62, .1, h) * u(noise(rng, 6)); film = np.clip(low * 1.1 + ss(.55, .85, u(noise(rng, 5))) * .7, 0, 1) * much
    c = mix(c, c * .42 + WETR * .42, film); cl = ss(.66, 1.05, u(noise(rng, 11))) * much; c = mix(c, CLOT, cl * .7)
    return c, h * (1 - film * .5) + film * .25 + cl * .25

def warp(rng, k=.05): return X + noise(rng, 5) * k, Y + noise(rng, 5) * k

def cell(name):
    rng = np.random.default_rng(1000 + CELLS.index(name) * 7); one = np.ones((N, N)); a = one
    if name == "arm":
        c, h = muscle_cut(rng, *warp(rng), 17); c, h, a = rind(rng, c, h, .82); c, h = bone_cut(rng, c, h, .06, .05, .235)
        for v in [(-.36, -.16, .075), (-.27, -.27, .055), (.42, -.3, .05)]: c, h = vessel(c, h, *v)
        c, h = vessel(c, h, -.42, -.03, .05, (226, 206, 168), (190, 160, 120), .5); c, h = wet(rng, c, h, .55)
    elif name == "neck":
        c, h = muscle_cut(rng, *warp(rng), 26); c, h, a = rind(rng, c, h, .84)
        c, h = bone_cut(rng, c, h, 0, .28, .25, .8, 1.15, .85); c, h = bone_cut(rng, c, h, 0, .56, .10, .9, .55, 1.5)
        c, h = vessel(c, h, 0, .47, .085, (228, 214, 180), (206, 176, 140), .5)
        c, h = vessel(c, h, 0, -.36, .21, (222, 196, 178), (16, 1, 3), .24); c, h = vessel(c, h, 0.02, -.08, .12, (176, 78, 76), (40, 3, 6), .62)
        for s in (-1, 1): c, h = vessel(c, h, .34 * s, -.2, .085); c, h = vessel(c, h, .46 * s, -.1, .1, (120, 34, 44), (24, 1, 4), .25)
        c, h = wet(rng, c, h, .5)
    elif name == "waist":
        c, h = muscle_cut(rng, *warp(rng), 34); c, h, a = rind(rng, c, h, .86)
        cav = ss(.70, .66, np.hypot(X, (Y + .08) * 1.12) + noise(rng, 5) * .02); c = mix(c, CLOT * 1.2, cav); h = h * (1 - cav) - .1 * cav
        for x, y, r in [(-.38, -.05, .21), (-.12, -.34, .22), (.2, -.36, .2), (.42, -.1, .21), (.07, -.06, .2), (-.42, -.42, .16), (.45, -.45, .13), (-.2, .16, .15), (.3, .17, .14)]:
            c, h = vessel(c, h, x, y, r, tuple(np.array([206, 120, 112.]) + rng.uniform(-16, 16, 3)), (70, 14, 14), .3)
        c, h = bone_cut(rng, c, h, 0, .5, .2, .82, 1.2, .85); c, h = vessel(c, h, 0, .70, .07, (228, 214, 180), (206, 176, 140), .5); c, h = wet(rng, c, h, .6)
    elif name == "socket":
        c, h = muscle_cut(rng, *warp(rng, .09), 20); c, h, a = rind(rng, c, h, .8)
        d = np.hypot(X + .02, (Y - .02) * .86) + noise(rng, 6) * .016; cup = ss(.40, .36, d); c = mix(c, IVORY * .82, ss(.47, .42, d)); s = u(noise(rng, 12))
        c = mix(c, mix(np.array([214, 200, 196.]), np.array([150, 60, 60.]), ss(.3, .75, s)), cup); h = h * (1 - ss(.47, .42, d)) + ss(.47, .42, d) * 1.2 - cup * (.9 - d)
        c, h = vessel(c, h, .5, -.4, .08); c, h = vessel(c, h, .6, -.25, .07, (120, 34, 44)); c, h = wet(rng, c, h, .6)
    elif name in ("muscle", "heart"):
        f = u(noise(rng, 9, 1.15, 1, .10).T); g = u(noise(rng, 34, 1.1, 1, .06).T); b = u(noise(rng, 4)); c = mix(DEEP * 1.2, RED * 1.15, f * .6 + g * .4)
        pale = ss(.66, .9, u(noise(rng, 12, 1.2, 1, .07).T)); c = mix(c, FASCIA * .9, pale * .55); h = f * .55 + g * .45 + pale * .2
        if name == "heart":
            c = mix(c, np.array([92, 14, 20.]), .55); fat = ss(.62, .8, u(noise(rng, 4)) * .6 + .6 * np.exp(-((Y - .55 + .1 * np.sin(X * 9)) / .16) ** 2)); lob = u(noise(rng, 30)); c = mix(c, mix(FATB, FAT, lob), fat * .85); h = h * .5 + fat * (.4 + lob * .4)
            for k in range(9):
                x0 = rng.uniform(-.95, .95); wx = x0 + .11 * np.sin(Y * rng.uniform(3, 7) + k) + .05 * np.sin(Y * 17 + k); w = .017 * ss(-1, .8, Y) + .004; l = np.exp(-((X - wx) / w) ** 2); c = mix(c, (150, 16, 20) if k % 2 else (72, 14, 40), l * .85); h += l * .5
        c, h = wet(rng, c, h, .45)
    elif name in ("bone", "vertebra"):
        g = u(noise(rng, 30, 1.1, 1, .12).T); s = u(noise(rng, 5)); p = ss(.72, .9, u(noise(rng, 60, 1.0))); c = mix(IVORY * .92, IVORY * .74, g * .6); c = mix(c, np.array([150, 60, 44.]), ss(.4, .75, s) * .6)
        c = mix(c, WETR, ss(.6 if name == "bone" else .48, .85, u(noise(rng, 7, 1.4, 1, .5).T)) * .9); c = mix(c, DEEP, p * .5); h = .6 + g * .16 - p * .3
        if name == "vertebra": m = ss(.62, .74, u(noise(rng, 9, 1.2, 1, .3).T)); c = mix(c, RED, m * .9); h += m * .3 * u(noise(rng, 40, 1.2, 1, .1).T)
        c, h = wet(rng, c, h, .3)
    elif name == "gut":
        s = u(noise(rng, 5)); c = mix(np.array([198, 118, 112.]), np.array([156, 66, 68.]), s); c = mix(c, np.array([214, 156, 132.]), ss(.6, .9, u(noise(rng, 9))) * .5); h = .5 + .1 * s
        band = .5 + .5 * np.cos(Y * np.pi * 9 + noise(rng, 4) * .7); h += band * .4; c = mix(c, c * .72, (1 - band) * .6)
        for k in range(34):
            x0 = rng.uniform(-1, 1); y0 = rng.uniform(-1, 1); ang = rng.uniform(0, 3.1); p = (X - x0) * np.cos(ang) + (Y - y0) * np.sin(ang); q = -(X - x0) * np.sin(ang) + (Y - y0) * np.cos(ang); l = np.exp(-((q + .05 * np.sin(p * 11 + k) + .02 * np.sin(p * 31)) / .0065) ** 2) * ss(.55, .1, np.abs(p)); c = mix(c, (112, 14, 26), l * .75); h += l * .12
        c, h = wet(rng, c, h, .35)
    elif name == "meat":
        c, h = muscle_cut(rng, *warp(rng, .12), 13, 1.3); m = ss(.60, .72, u(noise(rng, 8, 1.2, 1, .45))); c = mix(c, mix(FATB, FAT, u(noise(rng, 40))), m * .8); h += m * .25; c, h = wet(rng, c, h, .6)
    elif name == "brain":
        f = noise(rng, 7, 2.2); g = np.abs(np.sin(f * 3.4)); h = g ** .55; c = mix(np.array([132, 40, 44.]), np.array([216, 158, 148.]), ss(.1, .75, h)); v = ss(.12, .0, np.abs(noise(rng, 6, 1.6))); c = mix(c, (126, 14, 24), v * .5); c, h = wet(rng, c, h, .45)
    elif name == "eye":
        w = noise(rng, 9) * .012; r = R + w; c = mix(np.array([232, 222, 212.]), np.array([196, 120, 112.]), ss(.4, 1, R)); h = one * .5
        for k in range(46):
            t = rng.uniform(-np.pi, np.pi); d = np.angle(np.exp(1j * (TH - t - .16 * np.sin(R * 13 + k)))) * R; l = np.exp(-(d / .008) ** 2) * ss(.36, .75, R); c = mix(c, (168, 16, 22), l * .8)
        iris = ss(.262, .25, r); fib = u(noise(rng, 40)[np.clip((R * 60).astype(int), 0, N - 1), ((TH / 6.283 + .5) * (N - 1)).astype(int)]); c = mix(c, mix(np.array([58, 34, 14.]), np.array([150, 98, 40.]), fib), iris); c = mix(c, (24, 12, 8), np.exp(-((r - .255) / .02) ** 2)); c = mix(c, (4, 2, 2), ss(.115, .10, r)); h = h + ss(.34, .1, R) * .5
        c = mix(c, WETR, ss(.62, .85, u(noise(rng, 5))) * ss(.3, .6, R) * .8)
    elif name == "skin":
        g = u(noise(rng, 40)); c = mix(np.array([176, 120, 104.]), np.array([140, 58, 52.]), u(noise(rng, 7))); c = mix(c, WETR, ss(.45, .7, u(noise(rng, 6)))); h = .4 + .3 * g; c, h = wet(rng, c, h, .5)
    elif name in ("gash", "ribs"):
        c, h = muscle_cut(rng, *warp(rng, .1), 22, 1.1); f = u(noise(rng, 26, 1.1, .12, 1)); c = mix(c, RED * .95, .35); h = h * .7 + f * .3
        el = np.hypot(X * (1 if name == "ribs" else 1.05), Y * (1.15 if name == "ribs" else 1.7)); ang = ((TH / (2 * np.pi) + .5) * N).astype(int) % N; e = .82 + noise(rng, 10, 1.2)[9][ang] * .075 + noise(rng, 50, 1.)[3][ang] * .02
        if name == "ribs":
            cav = ss(.6, .5, el); c = mix(c, CLOT * 1.3, cav * .85); h = h * (1 - cav * .8)
            for k in range(4):
                y0 = .50 - k * .33; l = Y - y0 + .32 * X * X + noise(rng, 4) * .012; b = ss(.085, .06, np.abs(l)); s = u(noise(rng, 7, 1.4, .3, 1)); c = mix(c, mix(IVORY, np.array([160, 50, 40.]), ss(.4, .75, s)), b); h = h * (1 - b) + b * (1 + .5 * np.sqrt(np.clip(1 - (l / .085) ** 2, 0, 1)))
        lip = ss(e - .17, e - .06, el); c = mix(c, mix(FATB, FAT, u(noise(rng, 34))), lip * .7); s = ss(e - .055, e - .03, el); c = mix(c, WETR * .8, s); h = h * (1 - lip) + lip * 1.1; a = ss(e + .012, e - .01, el); c, h = wet(rng, c, h, .55)
    else:
        s = u(noise(rng, 9)); c = mix(CLOT, WETR, s); h = s * .7
    if a is not one:  # let the colour run past the edge so filtering never shows a halo
        c = mix(np.broadcast_to(WETR * .7, c.shape), c, ss(0, .5, a))
    return np.clip(c, 0, 255), h, a

def pack(items, out, strength):
    C = np.zeros((N * 4, N * 4, 4)); H = np.zeros((N * 4, N * 4, 3))
    for i, (c, h, a) in enumerate(items):
        y, x = divmod(i, 4); s = np.s_[y * N:y * N + N, x * N:x * N + N]; C[s] = np.dstack([c, a * 255]); H[s] = normal(h, strength) * 255
    Image.fromarray(C.round().astype("uint8"), "RGBA").save(out + ".png"); Image.fromarray(H.round().astype("uint8")).save(out + "_n.jpg", quality=93)

# ------------------------------------------------------------------ blood
S = 2
def shape(draw):
    im = Image.new("L", (N * S, N * S), 0); draw(ImageDraw.Draw(im)); return np.asarray(im.resize((N, N), Image.LANCZOS)) / 255.
def dot(d, x, y, r, sx=1., sy=1.):
    x, y, r = (x * .5 + .5) * N * S, (.5 - y * .5) * N * S, r * .5 * N * S; d.ellipse([x - r * sx, y - r * sy, x + r * sx, y + r * sy], fill=255)
def poly(d, p): d.polygon([((x * .5 + .5) * N * S, (.5 - y * .5) * N * S) for x, y in p], fill=255)

def liquid(rng, mask, thick=1.0, soft=1.2):
    """Colour and height of a puddle with this outline: bright where thin, nearly black where deep, a raised lip at the edge."""
    a = np.clip(blur(mask, soft), 0, 1); a = ss(.25, .75, a); d1, d2, d3 = (np.clip(blur(mask, s), 0, 1) for s in (5, 14, 34)); deep = np.clip((d1 * .3 + d2 * .4 + d3 * .5 - .15) * thick, 0, 1)
    v = u(noise(rng, 6)) * .5 + u(noise(rng, 20)) * .25; c = mix(np.array([150, 8, 12.]), np.array([62, 1, 5.]), np.clip(deep * .95 + v * .35 - .1, 0, 1)); lip = ss(.35, .75, d1) * ss(1., .7, d1)
    c = mix(c, np.array([48, 1, 4.]), lip * .45); h = np.sqrt(np.clip(d1 * .55 + d2 * .45, 0, 1)) * a + lip * .12 + noise(rng, 8) * .012
    return c, h, a * np.clip(.86 + deep * .14, 0, 1)

def splat(rng, slant):
    parts = []; n = 150; t = np.linspace(0, 2 * np.pi, n, endpoint=False); r = .27 + .035 * np.interp(t, np.linspace(0, 2 * np.pi, 13), np.append(q := rng.standard_normal(12), q[0])) + .012 * rng.standard_normal(n)
    sp = rng.integers(16, 30)
    for k in range(sp):
        a = rng.uniform(0, 2 * np.pi); ln = rng.uniform(.02, .2) ** 1.25 * 1.3 * (1.3 if slant and np.cos(a) > .3 else 1) * (.5 if slant and np.cos(a) < -.2 else 1); w = rng.uniform(.02, .055); r += ln * np.exp(-(np.angle(np.exp(1j * (t - a))) / w) ** 2); parts.append((a, .27 + ln))
    sx = 1.35 if slant else 1.; ox = -.25 if slant else 0.; sy = .72 if slant else 1.
    def draw(d):
        poly(d, [(np.cos(a) * b * sx + ox, np.sin(a) * b * sy) for a, b in zip(t, r)])
        for a, l in parts:
            for j in range(rng.integers(1, 5)):
                f = l + rng.uniform(.03, .42) * (j * .5 + .5); x, y = np.cos(a) * f * sx + ox, np.sin(a) * f * sy
                if abs(x) < .93 and abs(y) < .93: dot(d, x, y, rng.uniform(.008, .034) / (1 + j * .35), 1.35 if slant else 1)
        for _ in range(190):
            a = rng.normal(0, .45) if slant else rng.uniform(0, 6.28); f = rng.uniform(.3, .92) ** .8 * .95; x, y = np.cos(a) * f * sx + ox, np.sin(a) * f * sy
            if abs(x) < .95 and abs(y) < .95: dot(d, x, y, rng.uniform(.0025, .011) * rng.uniform(.4, 1.5), 1.7 if slant else 1)
    return liquid(rng, shape(draw), .95)

def blood(i):
    rng = np.random.default_rng(500 + i)
    if i < 6: return splat(rng, False)
    if i < 10: return splat(rng, True)
    if i < 12:
        e = .74 + noise(rng, 4, 1.6)[5][((TH / 6.283 + .5) * N).astype(int) % N] * .055; m = ss(e + .008, e - .008, R); sat = shape(lambda d: [dot(d, *(np.array([np.cos(a), np.sin(a)]) * rng.uniform(.84, .94)), rng.uniform(.008, .03)) for a in rng.uniform(0, 6.28, 14)]); return liquid(rng, np.maximum(m, sat), 1.35)
    if i < 14:  # a run: v goes from where it starts (top) to the heavy drop at its end
        t = (Y + 1) / 2; cx = noise(rng, 2, 2.4)[9][yy] * .05; w = (.17 + .02 * noise(rng, 3, 2.4)[3][yy]) * (1 - .25 * ss(.9, .2, t)); body = ss(w + .03, w - .03, np.abs(X - cx)) * ss(.1, .16, t); hx = cx[int(N * .87), 0]; head = ss(1.05, .95, np.hypot((X - hx) / .25, (Y + .74) / .22)); return liquid(rng, np.clip(np.maximum(body, head), 0, 1), .8)
    if i == 14:
        m = shape(lambda d: [dot(d, *(rng.normal(0, .36, 2)), rng.uniform(.002, .011)) for _ in range(900)]); a = np.clip(blur(m, .8) * .8 + ss(1, .1, R) * u(noise(rng, 9)) * .42, 0, 1) * ss(1, .6, R); return np.broadcast_to(np.array([120, 8, 12.]), (N, N, 3)), a * .2, a
    return liquid(rng, ss(.82, .78, R), 1.2)

def soak(out):
    rng = np.random.default_rng(9); f = noise(rng, 4) * .8 + noise(rng, 11) * .5 + noise(rng, 34) * .22
    im = np.zeros((N, N))
    for _ in range(150):
        x, y, r = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(1.5, 9) ** 1.25; dx = np.abs(xx - x); dy = np.abs(yy - y); dx = np.minimum(dx, N - dx); dy = np.minimum(dy, N - dy); im = np.maximum(im, ss(r + 1.2, r - 1.2, np.hypot(dx, dy * rng.uniform(.6, 1))) * rng.uniform(1.0, 3.4))
    f = f + im; rank = np.empty(N * N); rank[np.argsort(f.ravel())] = np.linspace(0, 1, N * N); a = blur(rank.reshape(N, N), .7)
    c = mix(np.array([126, 6, 10.]), np.array([58, 1, 4.]), ss(.4, 1, a) * .7 + .3 * u(noise(rng, 18))); Image.fromarray(np.dstack([c, np.clip(a, .004, 1) * 255]).round().astype("uint8"), "RGBA").save(out + ".png"); Image.fromarray((normal(blur(f, 2), 5) * 255).round().astype("uint8")).save(out + "_n.jpg", quality=92)

# ------------------------------------------------------------------ the look of the rest of the game
def pixels(name, size, shades):
    """Real flesh, drawn small: big hard pixels and only a handful of colours. The bumps get the same pixels, so the shine is square too."""
    p = Image.open(name + ".png").convert("RGBA"); k = p.width // size; a = np.asarray(p, float); a = a.reshape(size, k, size, k, 4); w = a[..., 3:] + 1; rgb = (a[..., :3] * w).sum((1, 3)) / w.sum((1, 3)); al = a[..., 3].mean((1, 3))
    rgb = np.clip((rgb - rgb.mean((0, 1))) * 1.12 + rgb.mean((0, 1)), 0, 255); flat = Image.fromarray(rgb.round().astype("uint8")).quantize(shades, Image.MEDIANCUT, 3, dither=Image.NONE).convert("RGB"); al = np.round(al / 255 * 12) / 12 * 255
    Image.fromarray(np.dstack([np.asarray(flat), al.round().astype("uint8")]), "RGBA").save(name + ".png", optimize=True)
    n = np.asarray(Image.open(name + "_n.jpg").convert("RGB"), float).reshape(size, k, size, k, 3).mean((1, 3)) / 127.5 - 1; n[..., :2] = np.round(n[..., :2] * 5) / 5; n /= np.linalg.norm(n, axis=2, keepdims=True); Image.fromarray(((n * .5 + .5) * 255).round().astype("uint8")).save(name + "_n.png", optimize=True)

if __name__ == "__main__":
    out = sys.argv[1]; what = sys.argv[2] if len(sys.argv) > 2 else ""
    if what in ("", "flesh"): pack([cell(c) for c in CELLS], out + "/flesh", 9)
    if what in ("", "blood"): pack([blood(i) for i in range(16)], out + "/blood", 22)
    if what in ("", "soak"): soak(out + "/soak")
    for n, size, shades in (("flesh", 256, 40), ("blood", 256, 14), ("soak", 128, 8)):
        if what in ("", n): pixels(out + "/" + n, size, shades); os.remove(out + "/" + n + "_n.jpg")
