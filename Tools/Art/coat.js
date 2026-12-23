// What the ape is covered in, on one picture that repeats sideways: fur at the bottom, then a Christmas knit, a beach
// print and the wizard's stars. Fur is grey so the game can tint it. The corners are white: skin and ink look there.
// 256 by 512 drawn pixels, in the same mouse-drawn look as everything else.
import { Pen, hex, tone, sheet } from './draw.js';
const W = 1024, H = 2048, rnd = seed => () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296 };
const wide = f => { for (const o of [-W, 0, W]) f(o) };

/** Flat fur with short strokes in it, all combed one way, in rows that lie over each other. */
function fur(g, p, top, high) {
  g.fillStyle = '#ececec'; g.fillRect(0, top, W, high); const r = rnd(7), tuft = (x, y, c, w, n, l) => wide(o => { if (x + o < -60 || x + o > W + 60) return; for (let i = 0; i < n; i++) p.stamp(c, 1, g => { g.lineWidth = w; g.beginPath(); g.moveTo(x + o + i * 12 + 5, y - l * (.75 + .3 * ((i * 7 + (x | 0)) % 3))); g.lineTo(x + o + i * 12, y); g.stroke() }) });
  p.j = 0; for (let y = top + 40; y < top + high + 30; y += 44) for (let i = 0; i < 11; i++) {
    const x = (i + .5 * ((y / 44 | 0) % 2) + r() * .5) * W / 11, k = r(), l = 26 + r() * 18; tuft(x, y + r() * 14, k < .5 ? '#a9a9b0' : k < .8 ? '#c9c9ce' : '#ffffff', 5, 2 + (r() * 2.4 | 0), l);
  }
  for (let i = 0; i < 26; i++) tuft(r() * W, top + 30 + r() * (high - 40), '#6f6f78', 5, 2, 24 + r() * 12);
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
