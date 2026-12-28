// What the ape is covered in, on one picture that repeats sideways: fur at the bottom, then a Christmas knit, a beach
// print and the wizard's stars. Fur is grey so the game can tint it. The corners are white: skin and ink look there.
// 256 by 512 drawn pixels, in the same mouse-drawn look as everything else.
import { Pen, hex, tone, sheet } from './draw.js';
const W = 1024, H = 2048, rnd = seed => () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296 };
const wide = f => { for (const o of [-W, 0, W]) f(o) };

/** Fur in tufts that lie over each other like shingles: dark where a tuft comes out from under the last one, light at its tip. Warm in the shade, so yellow stays yellow. */
function fur(g, p, top, high) {
  const w = W / 4, h = high / 4, y0 = top / 4, r = rnd(7), tones = [.5, .66, .8, .9, .97, 1].map(k => `rgb(${Math.min(255, 255 * k * (1 + (1 - k) * .16)) | 0},${255 * k * (1 - (1 - k) * .06) | 0},${255 * k * (1 - (1 - k) * .1) | 0})`);
  const put = (x, y, c) => { x = Math.round(x); y = Math.round(y); if (y < 0 || y >= h) return; g.fillStyle = tones[c]; g.fillRect((x % w + w) % w * 4, (y0 + y) * 4, 4, 4) };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) put(x, y, 2);
  const rows = Math.ceil(h / 7) + 2; for (let k = rows; k >= -2; k--) for (let i = 0; i < 30; i++) {
    const x = (i + (k & 1) * .5 + (r() - .5) * .6) * w / 30, y = k * 7 + r() * 5 - 6, len = 11 + r() * 7, wide = 7 + r() * 5, lean = (r() - .5) * 5, mood = r() < .16 ? -1 : r() < .3 ? 1 : 0;
    for (let j = 0; j < len; j++) { const t = j / len, half = wide / 2 * (1 - t ** 1.9), mid = x + lean * t * t, a = Math.round(mid - half), b = Math.round(mid + half); for (let u = a; u <= b; u++) put(u, y + j, Math.max(0, Math.min(5, u == b ? 1 : t < .22 ? 2 : u == a ? 5 : (t < .5 ? 3 : 4) + mood))) }
    put(x + lean, y + len, 0); put(x + lean, y + len + 1, 1);
    if (r() < .5) { const s = x + (r() - .5) * wide * .5; for (let j = 3; j < len * .7; j++) put(s + lean * (j / len) ** 2, y + j, 2) }
  }
}

const PICS = {
  tree: ['.......Y.......', '......GGG......', '.....GGWGG.....', '......GGG......', '.....GGGGG.....', '....GWGGGWG....', '.....GGGGG.....', '....GGGWGGG....', '...GGGGGGGGG...', '..GGWGGGGGWGG..', '......BBB......', '......BBB......'],
  snow: ['.....W.....', '..W..W..W..', '...W.W.W...', '....WWW....', '.W.WW.WW.W.', '..WWW.WWW..', '.W.WW.WW.W.', '....WWW....', '...W.W.W...', '..W..W..W..', '.....W.....'],
  banana: ['..........B', '.........YY', '........YYY', 'D......YYYY', 'YY...YYYYY.', '.YYYYYYYY..', '..YYYYYY...', '....YY.....']
};
const YARN = { R: 0xD8232F, W: 0xFFFFFF, G: 0x2FA044, Y: 0xFFC21A, B: 0x7A4524, D: 0x5A3A1C };

/** Sixty-four stitches round, fifty-six rows, every stitch a few whole pixels. */
function knit(g, top) {
  const cols = 64, rows = 56, sw = W / cols, sh = 8, map = Array.from({ length: rows }, () => Array(cols).fill('R'));
  const zig = (y, c, d) => { for (let x = 0; x < cols; x++) { const k = Math.abs(x % 8 - 4); map[y + k][x] = c; if (d) map[y + k + 1][x] = d } }, dots = (y, c, o) => { for (let x = o; x < cols; x += 4) map[y][x] = c };
  const row = (y, pic, gap, shift) => { for (let k = 0; k < cols / gap; k++) PICS[pic].forEach((l, j) => [...l].forEach((c, i) => { if (c != '.') map[y + j][(k * gap + shift + i) % cols] = c })) };
  zig(1, 'W', 'G'); row(9, 'tree', 16, 0); dots(23, 'W', 0); dots(24, 'W', 2); row(27, 'snow', 16, 2); dots(40, 'G', 0); dots(41, 'G', 2); row(44, 'banana', 16, 3); for (let x = 0; x < cols; x++) { map[54][x] = x % 2 ? 'W' : 'G'; map[55][x] = 'W' }
  for (let y = 0; y < rows; y++) for (let x = 0; x < cols; x++) { g.fillStyle = hex(YARN[map[y][x]]); g.fillRect(x * sw, top + y * sh, sw, sh); g.fillStyle = tone(YARN[map[y][x]], .78); g.fillRect(x * sw + (y % 2 ? 0 : 8), top + y * sh + 4, 4, 4) }
}

/** Calls draw at spots that keep their distance, also over the edge on both sides. */
function scatter(top, high, n, apart, seed, draw) {
  const r = rnd(seed), had = []; for (let t = 0; t < 6000 && had.length < n; t++) {
    const x = r() * W, y = r() * high; if (had.some(p => Math.hypot(Math.min(Math.abs(p[0] - x), W - Math.abs(p[0] - x)), p[1] - y) < apart)) continue; had.push([x, y]); const a = r() * 6.28, k = r();
    wide(o => { if (x + o > -90 && x + o < W + 90) draw(x + o, top + y, had.length, k, a) })
  }
}
const cut = (g, top, high, c, f) => { g.save(); g.beginPath(); g.rect(0, top, W, high); g.clip(); g.fillStyle = hex(c); g.fillRect(0, top, W, high); f(); g.restore() };
function beach(g, p, top, high) {
  p.j = 0; p.slip = 0; cut(g, top, high, 0x12B2B6, () => {
    scatter(top, high, 30, 96, 5, (x, y, i, k, a) => { const c = Math.cos(a), s = Math.sin(a), at = (u, v) => [x + u * c - v * s, y + u * s + v * c], q = [at(0, -52), at(26, 0), at(0, 52), at(-26, 0)]; p.shape([q[0], q[0], q[1], q[2], q[2], q[3]], k < .5 ? 0x0B7E5A : 0x6BD044, 7); p.seg(at(0, -34), at(0, 38), 5) });
    scatter(top, high, 13, 190, 21, (x, y, i, k, a) => { const c = [0xFF5C9A, 0xFFFFFF, 0xFFC21A][i % 3]; for (let b = 0; b < 5; b++) { const w = a + b * 1.2566; p.shape([[x, y], [x + Math.cos(w - .55) * 46, y + Math.sin(w - .55) * 46], [x + Math.cos(w) * 74, y + Math.sin(w) * 74], [x + Math.cos(w + .55) * 46, y + Math.sin(w + .55) * 46]], c, 7) } p.dot(x, y, 17, '#000'); p.dot(x, y, 10, i % 3 == 2 ? 0xE23B3B : 0xFFC21A) })
  })
}
function stars(g, p, top, high) {
  p.j = 0; p.slip = 0; cut(g, top, high, 0x4A2DAC, () => {
    scatter(top, high, 15, 160, 9, (x, y, i, k, a) => { if (i % 4 == 0) { const q = []; for (let b = 0; b <= 8; b++) { const w = a + .6 + b * .62; q.push([x + Math.cos(w) * 40, y + Math.sin(w) * 40]) } for (let b = 8; b >= 0; b--) { const w = a + .9 + b * .55; q.push([x + Math.cos(a) * 15 + Math.cos(w) * 28, y + Math.sin(a) * 15 + Math.sin(w) * 28]) } p.poly(q, 0xFFC21A, 7) } else p.star(x, y, 30 + k * 18, 14 + k * 7, 5, 0xFFC21A, 7, a) });
    scatter(top, high, 40, 74, 15, (x, y) => p.dot(x, y, 4, 0xFFE9A8))
  })
}

export function coat(cv) {
  const g = sheet(256, 512), p = new Pen(g, 3); stars(g, p, 0, 448); beach(g, p, 448, 448); knit(g, 896); fur(g, p, 1344, 704);
  g.fillStyle = '#fff'; for (const x of [0, W - 16]) for (const y of [0, H - 16]) g.fillRect(x, y, 16, 16); cv.width = 256; cv.height = 512; cv.getContext('2d').drawImage(g.canvas, 0, 0)
}
