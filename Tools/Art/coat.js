// What the ape is covered in, on one picture that repeats sideways: fur at the bottom, then a Christmas knit, a beach
// print and the wizard's stars. Fur is grey so the game can tint it. The corners are white: skin and ink look there.
import { hex, tone } from './draw.js';
const W = 1024, H = 2048, rnd = seed => () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296 };
const grey = k => { const v = Math.round(255 * Math.min(1, k)); return `rgb(${v},${v},${v})` };

function fur(g, top, high) {
  const r = rnd(7); g.save(); g.beginPath(); g.rect(0, top, W, high); g.clip(); g.fillStyle = grey(.9); g.fillRect(0, top, W, high); g.lineCap = 'round';
  // One hair: thick at the root, thin at the tip, a little bent.
  const hair = (x, y, l, w, bend, c) => { for (const o of [-W, 0, W]) { const X = x + o; if (X < -60 || X > W + 60) continue; g.beginPath(); g.moveTo(X - w, y); g.quadraticCurveTo(X - w * .5 + bend * .25, y + l * .6, X + bend, y + l); g.quadraticCurveTo(X + w * .9 + bend * .25, y + l * .55, X + w, y); g.fillStyle = c; g.fill() } };
  // Thousands of them, top ones over lower ones. They lean together in clumps, and each clump throws a little shadow.
  for (let y = top + high + 10; y > top - 130; y -= 15) for (let i = 0; i < 30; i++) {
    const x = (i + r()) * W / 30, yy = y + r() * 15, lean = (r() - .5) * 30 + 9 * Math.sin(x / W * Math.PI * 4), n = 4 + (r() * 3 | 0), light = .93 + r() * .07, l = 58 + r() * 60;
    hair(x + 2, yy + 9, l * 1.05, 11, lean, 'rgba(72,60,74,.34)');
    for (let k = 0; k < n; k++) { const t = k / (n - 1) - .5, d = r() * .05; hair(x + t * 22, yy + r() * 8, l * (1 - Math.abs(t) * .5) * (.85 + r() * .25), 3.4 + r() * 2.2, lean - t * 15, grey(light - d)) }
    if (r() < .55) hair(x + (r() - .5) * 14, yy + 6, l * .8, 1.5, lean * .9, 'rgba(60,48,62,.4)');
    if (r() < .45) hair(x + (r() - .5) * 14, yy + 4, l * .7, 1.7, lean * .9, '#fff');
  }
  g.restore();
}

const PICS = {
  tree: ['.......Y.......', '......GGG......', '.....GGWGG.....', '......GGG......', '.....GGGGG.....', '....GWGGGWG....', '.....GGGGG.....', '....GGGWGGG....', '...GGGGGGGGG...', '..GGWGGGGGWGG..', '......BBB......', '......BBB......'],
  snow: ['.....W.....', '..W..W..W..', '...W.W.W...', '....WWW....', '.W.WW.WW.W.', '..WWW.WWW..', '.W.WW.WW.W.', '....WWW....', '...W.W.W...', '..W..W..W..', '.....W.....'],
  banana: ['..........B', '.........YY', '........YYY', 'D......YYYY', 'YY...YYYYY.', '.YYYYYYYY..', '..YYYYYY...', '....YY.....']
};
const YARN = { R: 0xC4202C, W: 0xF6F1E6, G: 0x2E8B3C, Y: 0xFFC21A, B: 0x7A4524, D: 0x5A3A1C };

/** Sixty-four stitches round, fifty-six rows, every stitch a little v. */
function knit(g, top) {
  const cols = 64, rows = 56, sw = W / cols, sh = 8, map = Array.from({ length: rows }, () => Array(cols).fill('R')), r = rnd(3);
  const zig = (y, c, d) => { for (let x = 0; x < cols; x++) { const k = Math.abs(x % 8 - 4); map[y + k][x] = c; if (d) map[y + k + 1][x] = d } }, dots = (y, c, o) => { for (let x = o; x < cols; x += 4) map[y][x] = c };
  const row = (y, pic, gap, shift) => { for (let k = 0; k < cols / gap; k++) PICS[pic].forEach((l, j) => [...l].forEach((c, i) => { if (c != '.') map[y + j][(k * gap + shift + i) % cols] = c })) };
  zig(1, 'W', 'G'); row(9, 'tree', 16, 0); dots(23, 'W', 0); dots(24, 'W', 2); row(27, 'snow', 16, 2); dots(40, 'G', 0); dots(41, 'G', 2); row(44, 'banana', 16, 3); for (let x = 0; x < cols; x++) { map[54][x] = x % 2 ? 'W' : 'G'; map[55][x] = 'W' }
  for (let y = 0; y < rows; y++) for (let x = 0; x < cols; x++) {
    const c = tone(YARN[map[y][x]], .94 + r() * .12), X = x * sw, Y = top + y * sh; g.fillStyle = tone(YARN[map[y][x]], .5); g.fillRect(X, Y, sw, sh);
    for (const s of [-1, 1]) { g.save(); g.translate(X + sw / 2 + s * sw * .24, Y + sh * .42); g.rotate(-s * .42); g.beginPath(); g.ellipse(0, 0, sw * .235, sh * .74, 0, 0, 7); g.fillStyle = c; g.fill(); g.lineWidth = 1; g.strokeStyle = 'rgba(0,0,0,.28)'; g.stroke(); g.beginPath(); g.ellipse(-1, -1.2, sw * .07, sh * .36, 0, 0, 7); g.fillStyle = 'rgba(255,255,255,.28)'; g.fill(); g.restore() }
  }
}

/** Calls draw at spots that keep their distance, also over the edge on both sides. */
function scatter(g, top, high, n, apart, seed, draw) {
  const r = rnd(seed), had = [];
  for (let t = 0; t < 6000 && had.length < n; t++) {
    const x = r() * W, y = r() * high * 1.5, q = [x, y]; if (had.some(p => Math.hypot(Math.min(Math.abs(p[0] - x), W - Math.abs(p[0] - x)), p[1] - y) < apart)) continue; had.push(q);
    const a = r() * 6.28, k = r(); for (const o of [-W, 0, W]) { g.save(); g.translate(x + o, top + y / 1.5); g.scale(1, 1 / 1.5); g.rotate(a); draw(had.length, k); g.restore() }
  }
}
const petal = (g, n, long, wide, fill, line) => { for (let i = 0; i < n; i++) { g.save(); g.rotate(i * 2 * Math.PI / n); g.beginPath(); g.ellipse(0, -long * .55, wide, long * .55, 0, 0, 7); g.fillStyle = fill; g.fill(); g.lineWidth = 5; g.strokeStyle = line; g.stroke(); g.restore() } };
function beach(g, top, high) {
  g.save(); g.beginPath(); g.rect(0, top, W, high); g.clip(); g.fillStyle = hex(0x12A5A8); g.fillRect(0, top, W, high);
  scatter(g, top, high, 46, 88, 5, (i, k) => { g.beginPath(); g.moveTo(0, -56); g.quadraticCurveTo(34, 0, 0, 56); g.quadraticCurveTo(-34, 0, 0, -56); g.fillStyle = hex(k < .5 ? 0x0B6E5A : 0x5DBB3F); g.fill(); g.lineWidth = 5; g.strokeStyle = '#0a2b33'; g.stroke(); g.lineWidth = 3; g.beginPath(); g.moveTo(0, -44); g.lineTo(0, 50); for (let y = -24; y < 44; y += 16) { g.moveTo(0, y + 8); g.lineTo(14, y - 4); g.moveTo(0, y + 8); g.lineTo(-14, y - 4) } g.stroke() });
  scatter(g, top, high, 20, 170, 21, i => { petal(g, 5, 62, 27, hex([0xFF5C9A, 0xFFF3D8, 0xFFC21A][i % 3]), '#0a2b33'); g.beginPath(); g.arc(0, 0, 13, 0, 7); g.fillStyle = hex(i % 3 == 2 ? 0xE23B3B : 0xFFC21A); g.fill(); g.lineWidth = 4; g.stroke() });
  g.restore();
}
function stars(g, top, high) {
  g.save(); g.beginPath(); g.rect(0, top, W, high); g.clip(); g.fillStyle = hex(0x4A2D9C); g.fillRect(0, top, W, high); const r = rnd(11);
  g.lineCap = 'round'; for (let i = 0; i < 70; i++) { const x = r() * W, y = top + r() * high, l = 60 + r() * 120; g.globalAlpha = .28; g.strokeStyle = hex(r() < .5 ? 0x371F7C : 0x6644C4); g.lineWidth = 7; for (const o of [-W, 0, W]) { g.beginPath(); g.moveTo(x + o, y); g.quadraticCurveTo(x + o + 8, y + l / 2, x + o, y + l); g.stroke() } } g.globalAlpha = 1;
  const star = (R, n) => { g.beginPath(); for (let i = 0; i < n * 2; i++) { const a = i * Math.PI / n, q = i % 2 ? R * .45 : R; g.lineTo(Math.sin(a) * q, -Math.cos(a) * q) } g.closePath() };
  scatter(g, top, high, 26, 138, 9, (i, k) => {
    g.lineJoin = 'round'; g.lineWidth = 6; g.strokeStyle = '#1c1038'; g.fillStyle = hex(0xFFC21A);
    if (i % 4 == 0) { g.beginPath(); g.arc(0, 0, 40, .7, 5.6); g.arc(15, 0, 30, 5.2, 1.1, true); g.closePath() } else star(24 + k * 20, 5); g.stroke(); g.fill();
  });
  scatter(g, top, high, 60, 62, 15, () => { g.beginPath(); g.arc(0, 0, 4.5, 0, 7); g.fillStyle = hex(0xFFE9A8); g.fill() });
  g.restore();
}

export function coat(cv) {
  cv.width = W; cv.height = H; const g = cv.getContext('2d');
  stars(g, 0, 448); beach(g, 448, 448); knit(g, 896); fur(g, 1344, 704);
  g.fillStyle = '#fff'; for (const x of [0, W - 16]) for (const y of [0, H - 16]) g.fillRect(x, y, 16, 16);
}
