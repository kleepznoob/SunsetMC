// The materials of the maps, one pixel at a time. A tile is 60 pixels wide and carries on where it began, so floors and
// walls have no seams. Few tones, no soft edges: everything is a clump, a crack, a plank or a rivet somebody could have clicked in.
import { rng } from './draw.js';
export const N = 60, INK = 0x15101a;
const rgb = c => [c >> 16, c >> 8 & 255, c & 255], pack = (r, g, b) => [r, g, b].reduce((a, v) => a << 8 | Math.max(0, Math.min(255, Math.round(v))), 0);
export const mix = (a, b, k) => { const p = rgb(a), q = rgb(b); return pack(...p.map((v, i) => v + (q[i] - v) * k)) };
/** Seven tones of a colour, dark to light. The fifth is the colour itself; shadows go a little blue and light goes a little yellow. */
export const ramp = c => [.34, .52, .7, .86, 1].map(k => { const [r, g, b] = rgb(c); return pack(r * k * (.93 + .07 * k), g * k * (.95 + .05 * k), b * (k + (1 - k) * .16)) }).concat([mix(c, 0xfff4c8, .24), mix(c, 0xfffbe6, .52)]);

export class Tile {
  constructor(c, seed) { this.a = new Int32Array(N * N).fill(c); this.r = rng(seed * 6151 + 77); for (let i = 0; i < 5; i++) this.r() }
  n(a, b) { return a + (b - a) * this.r() } i(a, b) { return Math.floor(this.n(a, b + 1)) } pick(l) { return l[Math.floor(this.r() * l.length)] }
  at(x, y) { return (((y % N) + N) % N) * N + ((x % N) + N) % N }
  get(x, y) { return this.a[this.at(x, y)] } set(x, y, c) { this.a[this.at(Math.round(x), Math.round(y))] = c; return this }
  rect(x, y, w, h, c) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) this.set(x + i, y + j, c); return this }
  each(f) { for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const c = f(x, y, this.get(x, y)); if (c != null) this.a[y * N + x] = c } return this }
  /** Lumpy hills and valleys that repeat, "k" of them across. */
  hills(k, seed = this.i(1, 9999)) {
    const r = rng(seed), g = Array.from({ length: k * k }, () => r()), s = t => t * t * (3 - 2 * t), at = (x, y) => g[(y % k + k) % k * k + (x % k + k) % k];
    return (x, y) => { const u = ((x % N + N) % N) * k / N, v = ((y % N + N) % N) * k / N, i = Math.floor(u), j = Math.floor(v), a = s(u - i), b = s(v - j); return (at(i, j) * (1 - a) + at(i + 1, j) * a) * (1 - b) + (at(i, j + 1) * (1 - a) + at(i + 1, j + 1) * a) * b }
  }
  /** Patches of another tone, with a ragged edge. */
  blot(k, over, c, only) { const h = this.hills(k), e = this.hills(20); return this.each((x, y, was) => h(x, y) + (e(x, y) - .5) * .22 > over && (only == null || only.includes(was)) ? c : null) }
  specks(n, l) { for (let i = 0; i < n; i++) { const x = this.i(0, 59), y = this.i(0, 59), c = this.pick(l); this.set(x, y, c); if (this.r() < .45) this.set(x + 1, y, c) } return this }
  line(x, y, X, Y, c, w = 1) { x = Math.round(x); y = Math.round(y); X = Math.round(X); Y = Math.round(Y); const dx = Math.abs(X - x), dy = -Math.abs(Y - y), sx = x < X ? 1 : -1, sy = y < Y ? 1 : -1; let e = dx + dy; for (;;) { this.rect(x, y, w, w, c); if (x == X && y == Y) return this; const f = 2 * e; if (f >= dy) { e += dy; x += sx } if (f <= dx) { e += dx; y += sy } } }
  /** A crack that cannot make up its mind. */
  crack(x, y, dir, len, c, light) { for (let i = 0; i < len; i++) { this.set(x, y, c); if (light != null) this.set(x + 1, y + 1, light); dir += this.n(-.7, .7); x += Math.cos(dir); y += Math.sin(dir); if (len > 10 && this.r() < .07) this.crack(x, y, dir + this.pick([-1, 1]), len * .4 | 0, c, light) } return this }
  poly(q, c) { const X = q.map(p => p[0]), Y = q.map(p => p[1]); for (let y = Math.floor(Math.min(...Y)); y <= Math.max(...Y); y++) for (let x = Math.floor(Math.min(...X)); x <= Math.max(...X); x++) { let on = false; for (let i = 0, j = q.length - 1; i < q.length; j = i++) if (q[i][1] > y + .5 != q[j][1] > y + .5 && x + .5 < (q[j][0] - q[i][0]) * (y + .5 - q[i][1]) / (q[j][1] - q[i][1]) + q[i][0]) on = !on; if (on) this.set(x, y, c) } return this }
  loop(q, c, w = 1) { q.forEach((p, i) => { const b = q[(i + 1) % q.length]; this.line(...p, ...b, c, w) }); return this }
  /** A stone: lit from the top left, dark below, with a line round it. */
  stone(x, y, rx, ry, t, ink = INK) {
    const w = Array.from({ length: 7 }, () => this.n(.82, 1.12)), inside = (i, j) => { const a = Math.atan2(j / ry, i / rx) / Math.PI * 3.5 + 3.5, k = Math.floor(a) % 7, f = a - Math.floor(a), r = w[k] * (1 - f) + w[(k + 1) % 7] * f; return Math.hypot(i / rx, j / ry) < r }, R = Math.ceil(Math.max(rx, ry) * 1.2) + 1;
    for (let j = -R; j <= R; j++) for (let i = -R; i <= R; i++) {
      if (!inside(i, j)) { if (ink != null && (inside(i - 1, j) || inside(i + 1, j) || inside(i, j - 1) || inside(i, j + 1))) this.set(x + i, y + j, ink); continue }
      const k = i / rx + j / ry; this.set(x + i, y + j, k < -.75 ? t[6] : k < -.1 ? t[5] : k < .7 ? t[4] : t[2])
    } return this
  }
  /** Light along the top and left of whatever the dark lines leave over, shade along the bottom and right. */
  bevel(lit, shade, ink = INK) { const b = this.a.slice(), is = (x, y) => b[this.at(x, y)] == ink; return this.each((x, y) => is(x, y) ? null : is(x, y - 1) || is(x - 1, y) ? lit(this.get(x, y), x, y) : is(x, y + 1) || is(x + 1, y) ? shade(this.get(x, y), x, y) : null) }
  /** Splits the tile in crooked pieces. f says what a piece looks like. */
  pieces(k, gap, f, ink = INK, wild = .8) {
    const p = []; for (let j = 0; j < k; j++) for (let i = 0; i < k; i++) p.push([(i + .5 + (j % 2) * .5 + this.n(-.5, .5) * wild) * N / k, (j + .5 + this.n(-.5, .5) * wild) * N / k]);
    const far = (a, b) => { const d = Math.abs(a - b) % N; return Math.min(d, N - d) }; return this.each((x, y) => { let a = 1e9, b = 1e9, w = 0; p.forEach(([u, v], i) => { const d = Math.hypot(far(u, x), far(v, y)); if (d < a) { b = a; a = d; w = i } else if (d < b) b = d }); return b - a < gap ? ink : f(w, x, y) })
  }
}

const tuft = (t, x, y, c, big) => { const [lo, mid, hi] = c, q = big ? [[0, 0, lo], [0, -1, lo], [0, -2, mid], [0, -3, mid], [0, -4, hi], [-1, -1, lo], [-1, -2, mid], [-2, -3, hi], [1, 0, lo], [1, -1, mid], [2, -2, mid], [2, -3, hi]] : [[0, 0, lo], [0, -1, mid], [0, -2, hi], [-1, -1, mid], [1, 0, lo], [1, -1, hi]]; for (const [i, j, k] of q) t.set(x + i, y + j, k) };
const flower = (t, x, y, c) => { for (const [i, j] of [[0, -1], [-1, 0], [1, 0], [0, 1]]) t.set(x + i, y + j, c); t.set(x, y, 0xffc21a); t.set(x, y + 2, 0x1f6418) };
const dirt = (t, c, stones = 7, grey) => { const d = ramp(c), g = ramp(grey ?? mix(c, 0x9a8f8a, .5)); t.blot(5, .56, d[3]).blot(7, .66, d[2]).blot(6, .68, d[5]); t.specks(46, [d[2], d[5], d[1]]); for (let i = 0; i < stones; i++) t.stone(t.i(0, 59), t.i(0, 59), t.n(2, 4.6), t.n(1.6, 3.2), i % 3 ? g : d, d[0]); for (let i = 0; i < 3; i++) t.crack(t.i(0, 59), t.i(0, 59), t.n(0, 6), 7, d[1]); return d };
/** The bit of floor that hangs over the edge, in teeth. */
const lip = (t, g, deep, ragged, under) => { const h = t.hills(15), s = t.hills(6); for (let x = 0; x < N; x++) { const e = Math.round(deep + (h(x, 3) - .5) * ragged * 2 + (x % 3 == 1 ? ragged * .35 : 0)); for (let y = 0; y < e; y++) t.set(x, y, y < 2 ? g[6] : y < e * .45 ? (s(x, y) > .55 ? g[5] : g[4]) : y < e - 2 ? (s(x, y * 2) > .5 ? g[4] : g[3]) : g[2]); t.set(x, e, INK); t.set(x, e + 1, under); if (x % 2) t.set(x, e + 2, under) } };
const rivet = (t, x, y, m) => t.rect(x, y, 3, 3, INK).set(x, y, m[6]).set(x + 1, y, m[5]).set(x, y + 1, m[5]).set(x + 1, y + 1, m[3]);
const drip = (t, x, y, len, c) => { for (let j = 0; j < len; j++) { t.set(x, y + j, c[0]); if (j < len * .6) t.set(x + 1, y + j, c[1]); if (j < len * .3) t.set(x - 1, y + j, c[1]) } };
const planks = (t, c, many, up) => {
  const w = ramp(c), h = N / many, put = up ? (x, y, k) => t.set(y, x, k) : (x, y, k) => t.set(x, y, k);
  for (let p = 0; p < many; p++) {
    const y0 = p * h, base = t.pick([3, 4, 4]), from = t.i(0, 59), end = from + t.i(26, 40), tones = [base, Math.max(2, base + t.pick([-1, 1]))];
    for (let x = 0; x < N; x++) { const k = tones[(x - from + N) % N < end - from ? 0 : 1]; for (let y = 0; y < h; y++) put(x, y0 + y, w[k]) }
    for (let i = 0; i < h * .7; i++) { let x = t.i(0, 59), y = y0 + t.i(2, h - 2); const c = w[t.pick([2, 2, 3, 5])], len = t.i(8, 26); for (let j = 0; j < len; j++) { put(x + j, y, c); if (t.r() < .08) y += t.pick([-1, 1]); y = Math.max(y0 + 2, Math.min(y0 + h - 2, y)) } }
    if (p % 2 == 0) { const x = t.i(0, 59), y = y0 + (h >> 1); for (let j = -3; j <= 3; j++) for (let i = -5; i <= 5; i++) { const d = Math.hypot(i / 5, j / 3); if (d < 1) put(x + i, y + j, d < .35 ? INK : d < .62 ? w[2] : d < .82 ? w[4] : w[1]) } }
    for (const e of [from, end]) { for (let y = 0; y < h; y++) { put(e, y0 + y, INK); put(e + 1, y0 + y, w[5]) } for (const s of [-3, 4]) for (const y of [3, h - 4]) { put(e + s, y0 + y, INK); put(e + s, y0 + y - 1, w[6]) } }
    for (let x = 0; x < N; x++) { put(x, y0, INK); put(x, y0 + 1, w[t.r() < .8 ? 6 : 5]); put(x, y0 + h - 1, w[2]) }
  } return w
};
const bricks = (t, c, high, wide, joint) => { const b = ramp(c), tones = Array.from({ length: 64 }, () => t.pick([3, 4, 4, 5, 4, 3, 2])); t.each((x, y) => { const r = Math.floor(y / high), u = (x + (r % 2) * wide / 2) % N, k = Math.floor(u / wide); return y % high == 0 || u % wide == 0 ? joint : b[tones[(r * 7 + k * 3) % 64]] }); t.blot(16, .74, b[3], [b[4], b[5]]); t.specks(50, [b[2], b[5], b[3]]); t.bevel(() => b[6], () => b[2], joint); for (let i = 0; i < 6; i++) { const x = t.i(0, 5) * 10, y = t.i(0, 5) * high; t.rect(x + t.i(1, 5), y + 1, t.i(2, 3), 2, joint) } return b };

/** What every material looks like from above and from the side. L holds the colours of one map. */
export function paint(m, top, L, id, seed) {
  let t = new Tile(0, seed); const flat = c => { t.a.fill(c) }, is = k => id == k;
  switch (m) {
    case 'Ground': {
      const g = ramp(L.grass), d = L.dirt;
      if (is('skies')) {
        if (!top) { flat(d); const e = dirt(t, d, 8); lip(t, g, 13, 5, e[1]); break }
        flat(g[4]); t.blot(4, .55, g[3]).blot(5, .64, g[5]); const at = Array.from({ length: 96 }, () => [t.i(0, 59), t.i(0, 59)]).sort((a, b) => a[1] - b[1]); at.forEach(([x, y], i) => tuft(t, x, y, i % 3 == 0 ? [g[1], g[2], g[4]] : i % 3 == 1 ? [g[2], g[4], g[6]] : [g[2], g[3], g[5]], i % 4 == 0));
        for (const [x, y, c] of [[9, 12, 0xffffff], [37, 7, 0xffffff], [49, 33, 0xff8fc0], [20, 41, 0xffffff], [30, 53, 0xff8fc0]]) flower(t, x + t.i(-2, 2), y + t.i(-2, 2), c); break
      }
      if (is('burn')) {
        const wave = t.hills(4), s = ramp(L.grass);
        if (!top) { bricks(t, L.rock, 12, 30, ramp(L.rock)[0]); lip(t, s, 11, 3.5, ramp(L.rock)[1]); break }
        // The wind has been over it.
        flat(s[4]); t.each((x, y) => { const k = ((y + wave(x, y) * 15 + 2.5 * Math.sin(x / N * 6.283)) % 10 + 10) % 10; return k < 1 ? s[2] : k < 2.3 ? s[3] : k > 7.6 ? s[5] : k > 9 ? s[6] : null }); t.blot(5, .7, s[5], [s[4]]); t.specks(70, [s[3], s[6], s[2]]); for (let i = 0; i < 5; i++) t.stone(t.i(0, 59), t.i(0, 59), t.n(1.6, 3.2), t.n(1.3, 2.2), ramp(L.rock), s[1]); break
      }
      if (is('rust')) {
        // Slabs that trucks have been over, with oil on them.
        flat(g[4]); t.blot(4, .56, g[3]).blot(6, .68, g[5]); t.specks(120, [g[2], g[3], g[5], g[6]]);
        if (!top) { t.rect(0, 0, N, 14, g[5]); t.specks(30, [g[4], g[6]]); for (let x = 0; x < N; x++) { t.set(x, 0, g[6]); t.set(x, 14, INK); t.set(x, 15, g[1]) } for (const x of [12, 41]) drip(t, x, 15, t.i(14, 30), [0x8a4a22, 0x6e564a]); t.crack(25, 20, 1.3, 24, g[1], g[5]); break }
        for (let i = 0; i < N; i++) { t.set(i, 0, INK); t.set(i, 1, g[5]); t.set(0, i, INK); t.set(1, i, g[5]); t.set(i, 59, g[2]); t.set(59, i, g[2]); if (i % 30 > 1) t.set(30, i, g[2]) } t.crack(8, 16, .4, 30, g[0], g[5]); t.crack(44, 40, 2, 16, g[0], g[5]); const o = t.hills(5); t.each((x, y) => Math.hypot(x - 42, (y - 17) * 1.4) + o(x, y) * 7 < 13 ? (o(x, y) > .55 ? g[1] : g[2]) : null); break
      }
      // The clubhouse has a floor with chips of every colour in it.
      flat(top ? g[4] : g[3]); t.blot(5, .6, top ? g[3] : g[2]).blot(6, .7, top ? g[5] : g[4]); for (let i = 0; i < 84; i++) { const c = t.pick([0xe8e4d8, 0xe8e4d8, g[1], g[1], g[6], 0xffc21a, 0xd8574a, 0x35b6a4]), x = t.i(0, 59), y = t.i(0, 59); t.rect(x, y, t.i(1, 3), t.i(1, 2), c); if (t.r() < .5) t.set(x + 1, y + 2, c) } if (!top) { t.rect(0, 0, N, 8, g[5]); for (let x = 0; x < N; x++) { t.set(x, 0, g[6]); t.set(x, 8, INK) } } break
    }
    case 'Dirt': flat(L.dirt); dirt(t, L.dirt, 9); break;
    case 'Rock': {
      if (L.bricks && !top) { bricks(t, L.rock, 15, 30, ramp(L.rock)[0]); break }
      const s = ramp(L.rock), tones = Array.from({ length: 16 }, () => t.pick([3, 4, 4, 5])); t.pieces(top ? 3 : 4, 1.5, w => s[tones[w]]); t.blot(9, .66, s[3], [s[4]]).blot(9, .7, s[4], [s[5], s[3]]); t.specks(70, [s[2], s[5], s[3]]); t.bevel(() => s[6], () => s[2]); for (let i = 0; i < 4; i++) t.crack(t.i(0, 59), t.i(0, 59), t.n(0, 6), 8, s[1], s[5]);
      if (is('skies')) { const g = ramp(L.leaf), h = t.hills(4); t.each((x, y, c) => h(x, y) > (top ? .7 : .78) && (x * 7 + y * 3) % 5 ? (h(x, y + 1) > .7 ? g[(x + y) % 3 ? 3 : 5] : g[1]) : null) } break
    }
    case 'Wood': planks(t, L.wood, 4); break;
    case 'Leaf': {
      const l = ramp(L.leaf); flat(l[1]); const leaf = (x, y, w, c, vein) => { const s = t.pick([-1, 1]); for (let i = -w; i <= w; i++) for (let j = -2; j <= 2; j++) if (Math.abs(i) / (w + .5) + Math.abs(j) / 2.6 < 1) t.set(x + i, y + j + Math.round(i * .5 * s), c); for (let i = -w + 1; i < w; i++) t.set(x + i, y + Math.round(i * .5 * s), vein); t.set(x + w + 1, y + Math.round(w * .5 * s) + 1, l[0]) };
      for (const [n, tones] of [[60, [[2, 1], [2, 0]]], [58, [[3, 2], [4, 2], [3, 5]]], [36, [[4, 6], [5, 3], [5, 4]]], [10, [[6, 4]]]]) for (let i = 0; i < n; i++) { const [a, b] = t.pick(tones); leaf(t.i(0, 59), t.i(0, 59), t.i(3, 4), l[a], l[b]) } break
    }
    case 'Metal': {
      const s = ramp(L.metal), r = [0xa0552a, 0x7a4630]; flat(s[4]); t.blot(4, .58, s[3]).blot(6, .7, s[5]);
      if (top) { t.each((x, y) => { const c = (Math.floor(x / 10) + Math.floor(y / 10)) % 2, u = x % 10 - 4.5, v = (y % 10 - 4.5) * (c ? 1 : -1), a = (u + v) / 1.41, b = (u - v) / 1.41; if (Math.abs(a) < 4.6 && Math.abs(b) < 1.5) return Math.abs(b) > .9 || Math.abs(a) > 3.9 ? (y % 10 < 5 ? s[6] : s[1]) : s[5]; return null }); if (L.grime) t.blot(5, .72, r[0], [s[4], s[3]]); break }
      for (let i = 0; i < 26; i++) { const x = t.i(0, 59), y = t.i(3, 56), c = s[t.pick([3, 5, 5, 6])]; for (let k = 0, n = t.i(4, 16); k < n; k++) t.set(x + k, y, c) } for (let y = 3; y < 57; y++) for (const o of [0, 1, 2, 6]) t.set(44 - y * .5 + o, y, s[o == 6 ? 5 : 6]);
      for (let i = 0; i < N; i++) { t.set(i, 0, INK); t.set(i, 1, s[6]); t.set(i, 59, s[1]); t.set(0, i, INK); t.set(1, i, s[6]); t.set(59, i, s[1]) } for (const k of [4, 18, 32, 46]) { rivet(t, k + 3, 4, s); rivet(t, k + 3, 53, s) } rivet(t, 4, 28, s); rivet(t, 53, 28, s); if (L.grime) { for (const x of [8, 36, 50]) drip(t, x, 7, t.i(8, 26), r); t.each((x, y, c) => y > 44 && t.r() < (y - 44) / 26 && c != INK ? r[(x >> 1) % 2] : null) } break
    }
    case 'Hazard': { const y = ramp(0xffc21a); t.each((a, b) => { const k = (a + b) % 20; return k < 10 ? (k == 0 ? y[6] : k == 9 ? y[2] : y[4]) : INK }); t.blot(12, .76, y[3], [y[4]]).blot(12, .8, 0x3a3440, [INK]); t.specks(26, [0x8d8a90, 0x8d8a90, y[2]]); for (let i = 0; i < 5; i++) t.crack(t.i(0, 59), t.i(0, 59), .1, 7, 0xb8b2aa); break }
    case 'Concrete': {
      if (L.bricks) { const c = ramp(L.concrete); bricks(t, L.concrete, 12, 20, mix(c[1], 0x8a5a30, .4)); break }
      const c = ramp(L.concrete); flat(c[4]); t.blot(4, .58, mix(c[4], c[3], .6)).blot(6, .68, c[5]); t.specks(130, [c[3], c[3], c[6], c[2]]);
      if (!top) for (let i = 0; i < N; i++) { t.set(i, 0, c[1]); t.set(i, 1, c[6]); if (i % 30 == 0) for (let j = 0; j < N; j++) { t.set(i, j, c[2]); t.set(i + 1, j, c[6]) } } for (const [x, y] of [[14, 14], [44, 14], [14, 44], [44, 44]]) t.rect(x, y, 3, 3, c[2]).set(x, y, c[0]).set(x + 1, y, c[0]).set(x, y + 1, c[0]).set(x + 2, y + 2, c[6]);
      t.crack(t.i(4, 20), t.i(20, 30), .5, 20, c[1], c[6]); t.crack(t.i(34, 50), t.i(34, 50), 2.2, 12, c[1], c[6]);
      if (!top && L.stripe) { const s = ramp(L.stripe), e = t.hills(20); t.each((x, y) => y >= 34 && y < 44 ? (y == 34 || y == 43 ? INK : e(x, y) > .83 ? c[4] : y == 35 ? s[6] : y > 40 ? s[2] : s[4]) : null) }
      if (L.grime) { for (let i = 0; i < 5; i++) drip(t, t.i(0, 59), 1, t.i(10, 34), [c[2], c[3]]); const h = t.hills(4); t.each((x, y) => h(x, y) > .76 && t.r() < .7 ? (t.r() < .35 ? 0x6a6a44 : c[2]) : null) } break
    }
    case 'Tile': { const c = ramp(L.tile), k = Array.from({ length: 16 }, () => t.r()); t.each((x, y) => { const i = Math.floor(x / 15), j = Math.floor(y / 15), u = x % 15, v = y % 15, a = (i + j) % 2 ? 4 : 3; if (!u || !v) return c[0]; if (u == 1 || v == 1) return c[a + 2]; if (u == 14 || v == 14) return c[a - 2]; if (u + v > 6 && u + v < 9 && u < 7 && v < 7) return c[6]; return k[j * 4 + i] < .16 ? c[a - 1] : c[a] }); t.specks(26, [c[3], c[2]]); t.crack(17, 32, .7, 13, c[0], c[6]); if (L.grime) { t.crack(48, 4, 1.6, 12, c[0], c[6]); t.blot(5, .74, mix(c[2], 0x6a5a30, .4), [c[3], c[4]]) } break }
    case 'Crate': {
      const w = planks(t, mix(L.crate, 0x000000, .12), 5, top), l = ramp(L.crate), bar = (x, y, W, H) => { t.rect(x, y, W, H, l[4]); const long = W > H; for (let i = 0; i < 12; i++) { const n = t.i(4, 13); if (long) { const u = x + t.i(1, W - n - 1), v = y + t.i(2, H - 3); t.rect(u, v, n, 1, l[t.pick([3, 5, 3])]) } else { const u = x + t.i(2, W - 3), v = y + t.i(1, H - n - 1); t.rect(u, v, 1, n, l[t.pick([3, 5, 3])]) } } t.loop([[x, y], [x + W - 1, y], [x + W - 1, y + H - 1], [x, y + H - 1]], INK); t.rect(x + 1, y + 1, W - 2, 1, l[6]).rect(x + 1, y + 1, 1, H - 2, l[6]).rect(x + 1, y + H - 2, W - 2, 1, l[2]) };
      if (!top) { t.poly([[8, 14], [14, 8], [52, 46], [46, 52]], l[4]); for (let i = 0; i < 38; i++) { t.set(8 + i, 14 + i, INK); t.set(14 + i, 8 + i, INK); t.set(15 + i, 10 + i, l[6]); if (i % 7 < 4) t.set(11 + i, 13 + i, l[3]) } } bar(0, 0, 60, 10); bar(0, 50, 60, 10); bar(0, 10, 10, 40); bar(50, 10, 10, 40); for (const x of [3, 54]) for (const y of [3, 54]) rivet(t, x, y, ramp(0x9a9aa6)); break
    }
    case 'Ice': { const c = [0x4aa8dc, 0x7cc8ee, 0x9fdcf8, 0xb8ecff, 0xd8f6ff, 0xffffff]; t.pieces(3, 1.1, w => c[2 + w % 2], c[5], .9); t.blot(6, .6, c[1], [c[2]]).blot(6, .62, c[4], [c[3]]); for (let i = 0; i < 6; i++) { const x = t.i(0, 59), y = t.i(0, 59); t.line(x, y, x + 6, y - 6, c[5]).line(x + 2, y, x + 6, y - 4, c[4]) } for (let i = 0; i < 4; i++) t.crack(t.i(0, 59), t.i(0, 59), t.n(0, 6), 12, c[0]); t.specks(16, [c[5]]); break }
    case 'Bounce': {
      const p = ramp(0xff4fa0); flat(p[4]); if (!top) { t.each((x, y) => { const k = (y + Math.round(2.4 * Math.sin(x / N * 12.566))) % 15; return k < 2 ? p[6] : k == 2 ? p[5] : k > 12 ? p[2] : k > 10 ? p[3] : null }); break }
      t.each((x, y) => (x % 6 - 2.5) ** 2 + (y % 6 - 2.5) ** 2 < 3.4 ? (y % 6 < 2 ? p[5] : p[3]) : null); const o = [[29, 4], [48, 11], [55, 30], [48, 48], [29, 55], [11, 48], [4, 30], [11, 11]]; t.poly(o, 0xffd1e6); t.blot(8, .62, 0xffbcd9, [0xffd1e6]); t.loop(o, INK, 2); t.poly([[29.5, 12], [46, 30], [35, 30], [35, 47], [24, 47], [24, 30], [13, 30]], INK); t.poly([[29.5, 16], [40, 28], [32, 28], [32, 44], [27, 44], [27, 28], [19, 28]], p[4]); break
    }
    case 'Volt': { const b = ramp(0x2b3a88); flat(b[4]); t.blot(5, .6, b[3]); for (let i = 0; i < 9; i++) { let x = t.i(0, 59), y = t.i(0, 59), h = t.r() < .5; for (let k = 0; k < 3; k++) { const n = t.i(6, 16); h ? t.rect(x, y, n, 1, b[6]) : t.rect(x, y, 1, n, b[6]); if (h) x += n; else y += n; h = !h } t.rect(x - 1, y - 1, 3, 3, 0x7ea0ff) } const q = [[36, 3], [13, 34], [27, 34], [20, 57], [47, 23], [32, 23]]; t.poly(q.map(([x, y]) => [x + 2, y + 1]), INK); t.poly(q, 0xffd42a); t.poly([[35, 6], [18, 32], [22, 32], [36, 10]], 0xfff6b0); t.loop(q, INK); break }
    case 'Crumble': { const d = ramp(mix(L.dirt, 0xffffff, .16)), k = Array.from({ length: 16 }, () => t.pick([3, 4, 5])); t.pieces(4, 2.2, w => d[k[w]]); t.blot(9, .68, d[3], [d[4], d[5]]); t.specks(70, [d[2], d[5], d[1]]); t.bevel(() => d[6], () => d[2]); break }
    case 'Scrap': { const g = ramp(0xffc21a); flat(g[4]); t.blot(4, .56, g[3]).blot(6, .68, g[5]); t.specks(50, [g[2], g[6]]); for (let i = 0; i < 7; i++) t.line(t.i(0, 59), t.i(0, 59), t.i(0, 59), t.i(0, 59), g[t.pick([3, 5])]); for (let i = 0; i < 3; i++) t.stone(t.i(8, 52), t.i(8, 52), 6, 6, g); break }
    case 'Beacon': { const b = ramp(0x18c8a8); t.each((x, y) => { const d = Math.max(Math.abs(x - 29.5), Math.abs(y - 29.5)) * .55 + Math.hypot(x - 29.5, y - 29.5) * .5; return d < 5 ? 0xffffff : d < 8 ? 0xb8fff0 : d < 9.5 ? INK : d < 14 ? b[4] : d < 16 ? b[6] : d < 23 ? 0xb8fff0 : d < 24.5 ? INK : (x + y) % 6 < 2 ? b[5] : b[3] }); break }
    case 'Thorn': { const g = ramp(L.thorn); flat(g[2]); t.blot(5, .5, g[1]); for (const [x0, a, s] of [[12, 5, 0], [32, 6, 2], [49, 4, 4]]) for (let y = 0; y < N; y++) { const x = x0 + Math.round(a * Math.sin((y / N + s / 6) * 6.283)); t.rect(x - 3, y, 7, 1, INK).rect(x - 2, y, 5, 1, g[4]).set(x - 2, y, g[6]).set(x - 1, y, g[5]).set(x + 2, y, g[2]); if (y % 12 == (s * 2) % 12) for (let k = 0; k < 6; k++) { t.rect(x + 3, y - k, 6 - k, 1, k ? 0xfff1d6 : INK); t.set(x + 9 - k, y - k, INK) } if (y % 12 == (s * 2 + 6) % 12) for (let k = 0; k < 6; k++) { t.rect(x - 8 + k, y - k, 6 - k, 1, k ? 0xe4cfa4 : INK); t.set(x - 9 + k, y - k, INK) } } break }
    case 'Trunk': {
      const b = ramp(L.trunk), h = t.hills(6); if (top) { t.each((x, y) => { const d = Math.hypot(x - 29.5, y - 29.5) + h(x, y) * 5, k = d % 6; return d < 3 ? b[1] : k < 1.2 ? b[1] : k < 2.6 ? b[3] : k > 5 ? b[6] : b[5] }); t.crack(30, 30, .6, 24, b[0]); t.crack(30, 30, 3.6, 20, b[0]); break }
      // Bark: ridges that split and join again.
      t.each((x, y) => { const k = ((x + h(x, y) * 13 + 2 * Math.sin(y / N * 6.283)) % 10 + 10) % 10; return k < 1.2 ? INK : k < 2.4 ? b[6] : k < 5 ? b[4] : k < 7.5 ? b[3] : b[2] }); for (let i = 0; i < 26; i++) { const x = t.i(0, 59), y = t.i(0, 59); t.rect(x, y, t.i(2, 5), 1, b[1]).rect(x, y + 1, 2, 1, b[5]) } for (let j = -7; j <= 7; j++) for (let i = -5; i <= 5; i++) { const d = Math.hypot(i / 5, j / 7); if (d <= 1) t.set(40 + i, 25 + j, d < .5 ? INK : d < .7 ? b[1] : d < .88 ? b[5] : INK) } if (is('skies')) { const g = ramp(L.leaf), e = t.hills(5); t.each((x, y) => e(x, y) > .8 ? g[(x + y) % 3 ? 3 : 5] : null) } break
    }
    case 'Accent': { const a = ramp(L.accent); t.each((x, y) => { const k = (x + (Math.floor(y / 6) % 2) * 5) % 10, v = y % 6; return !v ? a[2] : v == 1 ? a[6] : k == 0 ? a[3] : k == 1 ? a[5] : a[4] }); t.blot(5, .66, a[3], [a[4]]); t.specks(24, [a[2], a[6]]); break }
    case 'Glass': { const c = ramp(0x9fdcf2); flat(c[4]); t.blot(4, .6, 0x8acce6); t.each((x, y) => { const k = x + y; return k > 44 && k < 58 || k > 62 && k < 66 ? 0xe2f8ff : null }); for (let i = 0; i < N; i++) { for (const o of [0, 1]) t.set(i, o, INK).set(o, i, INK); t.set(i, 2, 0xffffff).set(2, i, 0xffffff).set(i, 59, c[1]).set(59, i, c[1]) } break }
    case 'Ink': flat(0); break;
    case 'White': { const w = L.grime ? 0xece8dc : 0xffffff, h = t.hills(5); flat(w); t.each((x, y) => { const a = h(x, y); return a > .72 ? mix(w, 0xb9d4ee, L.grime ? .1 : .3) : a > .6 ? mix(w, 0xc9def2, L.grime ? .06 : .18) : null }); if (L.grime) t.specks(40, [0xd8d2c2, 0xc8c0ae]); break }
    case 'Dark': { const d = ramp(L.dark); flat(d[4]); t.blot(4, .56, d[3]).blot(6, .68, mix(d[4], d[5], .5)); const l = mix(L.dark, 0xffffff, .2), hi = mix(L.dark, 0xffffff, .36); for (let i = 0; i < N; i++) { t.set(i, 0, 0).set(i, 1, l).set(0, i, 0).set(1, i, l).set(i, 30, d[1]).set(i, 31, l) } for (let j = 0; j < 5; j++) t.rect(10, 38 + j * 4, 24, 2, 0).rect(10, 40 + j * 4, 24, 1, l); for (const [x, y] of [[4, 4], [54, 4], [4, 25], [54, 25], [4, 54], [54, 54]]) t.rect(x, y, 2, 2, hi).set(x + 1, y + 1, 0); for (let i = 0; i < 10; i++) t.rect(t.i(4, 50), t.i(4, 28), t.i(3, 9), 1, l); t.specks(30, [l, d[1]]); break }
    case 'Red': case 'Blue': case 'Yellow': {
      const c = ramp({ Red: 0xea3a3a, Blue: 0x3f86f0, Yellow: 0xffc81e }[m]), old = L.grime ? 0x7a4630 : mix(c[2], 0x4a4040, .4); flat(c[4]); t.blot(5, .6, c[3]).blot(6, .7, c[5]);
      if (top) { t.each((x, y) => { const d = Math.hypot(x - 29.5, y - 29.5); return d > 26.5 && d < 28.5 ? INK : d > 24.5 && d <= 26.5 ? (x + y < 58 ? c[6] : c[2]) : d > 28.5 ? c[2] : null }); t.stone(42, 20, 5, 5, c); t.stone(18, 38, 3, 3, c) }
      else for (const y of [0, 20, 40]) for (let x = 0; x < N; x++) { t.set(x, y, INK).set(x, y + 1, c[6]).set(x, y + 2, c[5]).set(x, y + 3, c[2]).set(x, y + 4, INK).set(x, y + 5, c[5]) }
      const e = t.hills(12); t.each((x, y, k) => k != INK && e(x, y) > .82 ? old : null); if (L.grime) for (let i = 0; i < 3; i++) drip(t, t.i(0, 59), t.pick([5, 25, 45]), t.i(5, 13), [old, c[2]]); for (let i = 0; i < 6; i++) t.rect(t.i(0, 59), t.i(0, 59), t.i(3, 9), 1, c[6]); break
    }
    case 'Pipe': { const p = ramp(L.pipe); t.each((x, y) => { const k = x % 30; return k < 3 ? p[2] : k < 8 ? p[3] : k < 13 ? p[4] : k < 16 ? p[6] : k < 20 ? p[5] : k < 25 ? p[4] : p[3] }); t.blot(9, .7, p[3], [p[4], p[5]]); t.specks(40, [p[2], p[6]]); if (L.grime) t.blot(7, .72, 0x7a4630); for (let x = 0; x < N; x++) { for (let y = 1; y < 8; y++) t.set(x, y, x % 30 < 8 ? p[2] : x % 30 < 16 ? p[5] : p[4]); t.set(x, 0, INK).set(x, 1, p[6]).set(x, 8, INK).set(x, 9, p[1]) } for (const x of [3, 18, 33, 48]) rivet(t, x, 3, p); break }
    case 'Gore': { const g = [0x3a0308, 0x5c0710, 0x7c0a14, 0x980f1a, 0xb51a24, 0xd8343a, 0xff9a94]; t.pieces(5, 1.6, w => g[2 + w % 3], g[0], .95); t.blot(8, .62, g[1], [g[2], g[3]]).blot(9, .66, g[4], [g[3]]); t.bevel(() => g[5], () => g[1], g[0]); for (let i = 0; i < 16; i++) { const x = t.i(0, 59), y = t.i(0, 59); t.rect(x, y, 2, 1, g[6]).set(x, y + 1, g[6]) } for (let i = 0; i < 4; i++) t.crack(t.i(0, 59), t.i(0, 59), t.n(0, 6), 14, 0x5a1c4a, g[5]); for (let i = 0; i < 2; i++) t.stone(t.i(0, 59), t.i(0, 59), 4, 2, ramp(0xf0e0b8), g[0]); break }
    case 'Bone': { const b = ramp(0xf6e8c8); flat(b[4]); t.blot(4, .55, mix(b[4], b[3], .7)).blot(6, .68, b[3]).blot(6, .68, b[6]); for (let i = 0; i < 7; i++) t.crack(t.i(0, 59), t.i(0, 59), 1.57 + t.n(-.4, .4), t.i(8, 18), b[2], b[6]); for (let i = 0; i < 12; i++) { const x = t.i(0, 59), y = t.i(0, 59); t.rect(x, y, 2, 2, b[1]).set(x + 2, y + 2, b[6]) } break }
    case 'Glow': { const c = is('rust') ? 0xff5a48 : 0xfff6c0, l = ramp(c); t.each((x, y) => { const d = Math.max(Math.abs(x - 29.5) - 24, Math.abs(y - 29.5) - 12); return d > 5 ? l[y % 4 ? 4 : 5] : d > 3 ? INK : d > 0 ? l[6] : 0xffffff }); break }
    case 'Water': flat(0x3a8fe0); t.blot(5, .6, 0x3281cc); break;
    default: return null
  }
  return t.a
}
