// The icons, the logo and the effects.
import { Pen, hex, tone, sheet, crisp } from './draw.js';
const INK = '#000';
function zap(p, x, y, s, c = 0xffe45c) { p.poly([[x + 4 * s, y - 40 * s], [x - 26 * s, y + 6 * s], [x - 4 * s, y + 6 * s], [x - 12 * s, y + 44 * s], [x + 26 * s, y - 8 * s], [x + 4 * s, y - 8 * s]], c, 7) }
function brow(p, x, y, w, tilt, lw = 16) { p.seg([x - w, y - tilt], [x + w, y + tilt], lw) }

// ------------------------------------------------------------------ icons, 256 each
const heart = (p, x, y, s, c) => p.shape([[x, y + 58 * s], [x - 50 * s, y + 14 * s], [x - 62 * s, y - 22 * s], [x - 34 * s, y - 50 * s], [x, y - 24 * s], [x + 34 * s, y - 50 * s], [x + 62 * s, y - 22 * s], [x + 50 * s, y + 14 * s]], c, 10);
const nut = (p, x, y, r, c = 0xffc21a) => { const q = []; for (let i = 0; i < 6; i++) q.push([x + Math.cos(i * 1.0472 + .3) * r, y + Math.sin(i * 1.0472 + .3) * r]); p.poly(q, c, r < 40 ? 6 : 10); p.oval(x, y, r * .42, r * .42, '#241d2b', r < 40 ? 4 : 8) };
const clock = (p, x, y, r, c = '#fff') => { p.oval(x, y, r, r, c, 11); p.seg([x, y], [x, y - r * .62], 11); p.seg([x, y], [x + r * .45, y + r * .15], 11); p.rect(x - 14, y - r - 24, 28, 18, 0x8c929c, 8) };
const bone = (p, x0, y0, x1, y1, w, c = 0xfff1d6) => { const a = Math.atan2(y1 - y0, x1 - x0), nx = -Math.sin(a), ny = Math.cos(a); for (const k of [1, 0]) { const lw = k ? w + 18 : w, col = k ? INK : c; p.seg([x0, y0], [x1, y1], lw, col); for (const [x, y] of [[x0, y0], [x1, y1]]) for (const s of [-1, 1]) { p.dot(x + nx * w * .5 * s, y + ny * w * .5 * s, w * .62 + (k ? 9 : 0), col) } } };
const ape = (p, x, y, s, c, o = {}) => {
  // The same head as in the game: a round ball of fur, ears at the sides, ring eyes, two dots for a nose and a small w.
  for (const d of [-1, 1]) { p.oval(x + d * 74 * s, y + 2 * s, 21 * s, 24 * s, c, 9); p.oval(x + d * 76 * s, y + 3 * s, 11 * s, 14 * s, 0xf1ddc8, 0) }
  p.oval(x, y, 72 * s, 72 * s, c, 10);
  for (const [a, b, l] of [[-38, -44, 15], [-12, -58, 14], [18, -56, 15], [44, -38, 13], [-58, 8, 14], [58, 10, 14], [-44, 36, 13], [46, 36, 13], [2, 56, 9]]) p.path([[x + a * s, y + b * s], [x + a * s + 2, y + (b + l) * s]], 4 * s, tone(c, .72));
  if (o.dead) { p.dead(x - 28 * s, y - 14 * s, 14 * s); p.dead(x + 28 * s, y - 14 * s, 14 * s) }
  else for (const d of [-1, 1]) { const u = x + d * 28 * s, v = y - 14 * s; p.oval(u, v, 25 * s, 25 * s, '#fff', 7); p.oval(u - d * 2 * s, v + s, 11 * s, 11 * s, p.ink0, 0); p.oval(u - d * 2 * s, v + s, 4.6 * s, 4.6 * s, '#fff', 0) }
  if (o.mad) { brow(p, x - 28 * s, y - 42 * s, 24 * s, 9 * s, 11); brow(p, x + 28 * s, y - 42 * s, 24 * s, -9 * s, 11) }
  for (const d of [-1, 1]) p.oval(x + d * 7 * s, y + 19 * s, 2.8 * s, 2.8 * s, p.ink0, 0);
  p.path([[x - 22 * s, y + 33 * s], [x - 18 * s, y + 41 * s], [x - 11 * s, y + 44 * s], [x - 4 * s, y + 41 * s], [x, y + 35 * s], [x + 4 * s, y + 41 * s], [x + 11 * s, y + 44 * s], [x + 18 * s, y + 41 * s], [x + 22 * s, y + 33 * s]], 6.5);
};
const arm = (p, a, b, c, w = 34) => { p.trace([a, [(a[0] + b[0]) / 2 + 12, (a[1] + b[1]) / 2 - 16], b], false); p.line(null, w + 18); p.line(c, w); p.oval(b[0], b[1], w * .78, w * .7, 0xf1ddc8, 9) };
const splat = (p, x, y, r, c = 0xb3121d) => { p.star(x, y, r, r * .55, 9, c, 9); p.oval(x + r * 1.1, y - r * .6, r * .16, r * .16, c, 6); p.oval(x - r * 1.05, y + r * .5, r * .13, r * .13, c, 6) };
export const ICONS = {
  mode_0: p => { ape(p, 104, 118, .95, 0x3fa9f5); arm(p, [150, 170], [222, 60], 0x3fa9f5); p.path([[14, 60], [50, 66]], 9); p.path([[8, 112], [30, 114]], 9); p.path([[20, 170], [52, 166]], 9) },
  mode_1: p => { p.rect(44, 30, 14, 200, 0xc98b4a, 7); for (let i = 0; i < 4; i++) for (let k = 0; k < 3; k++) p.rect(60 + i * 40, 34 + k * 40, 40, 40, (i + k) % 2 ? '#fff' : 0x2a2730, 5); p.text('3', 178, 206, 86, 0xff8a2b, 'Marker', 18) },
  mode_2: p => { ape(p, 128, 110, 1.15, 0xe23b3b, { mad: 1 }); arm(p, [52, 236], [36, 150], 0xe23b3b, 28); splat(p, 214, 206, 32) },
  mode_3: p => { p.round(34, 44, 188, 180, 22, '#fff', 11); p.poly([[36, 48], [220, 48], [220, 98], [36, 98]], 0xffc21a, 10); for (const x of [84, 172]) p.rect(x - 7, 24, 14, 44, 0x8c929c, 8); p.star(128, 160, 52, 24, 5, 0xe23b3b, 10) },
  mode_4: p => {
    // A cube with the arms of an ape.
    const c = 0x8e6bff; arm(p, [58, 150], [30, 44], c, 34); arm(p, [198, 150], [226, 44], c, 34); p.poly([[56, 74], [84, 44], [206, 44], [186, 74]], tone(c, 1.25), 9); p.poly([[186, 74], [206, 44], [206, 158], [186, 194]], tone(c, .7), 9); p.rect(56, 74, 130, 120, c, 11);
    p.poly([[74, 98], [110, 112], [104, 128], [78, 122]], '#000', 0); p.poly([[168, 98], [132, 112], [138, 128], [164, 122]], '#000', 0); p.poly([[78, 146], [164, 146], [152, 180], [90, 180]], 0x2a1030, 8);
    for (let i = 0; i < 4; i++) p.poly([[84 + i * 19, 148], [100 + i * 19, 148], [92 + i * 19, 162]], '#fff', 0); splat(p, 60, 218, 26) },
  class_0: p => { ape(p, 128, 138, 1, 0x3fa9f5); p.path([[40, 30], [128, 14], [216, 30]], 12, '#fff'); arm(p, [66, 210], [44, 120], 0x3fa9f5, 26); arm(p, [190, 210], [212, 120], 0x3fa9f5, 26) },
  class_1: p => { ape(p, 140, 122, 1, 0xe23b3b, { mad: 1 }); for (const y of [70, 120, 170]) p.path([[8, y], [56, y + 4]], 12, 0xffc21a); zap(p, 208, 206, .9) },
  class_2: p => { ape(p, 128, 104, .92, 0x8e5be0); for (let i = 0; i < 3; i++) p.oval(128, 196 + i * 18, 64 - i * 18, 11, null, 8); p.path([[52, 60], [30, 40]], 9, '#fff'); p.path([[204, 60], [226, 40]], 9, '#fff') },
  up_lungs: p => { p.path([[128, 26], [128, 96]], 34); p.path([[128, 30], [128, 96]], 18, 0xffd0dc); for (const d of [-1, 1]) p.shape([[128 + d * 14, 96], [128 + d * 60, 66], [128 + d * 98, 130], [128 + d * 98, 210], [128 + d * 40, 216], [128 + d * 16, 170]], 0xff7ab8, 11); p.brush(60, 110, 120, 60, '#fff', 4, 36, .5, 9, .7) },
  up_heart: p => { heart(p, 128, 130, 1.65, 0xe23b3b); p.oval(88, 92, 15, 11, '#fff', 0, -.6) },
  up_magnet: p => { p.g.save(); p.g.translate(128, 120); p.g.rotate(-.5); p.g.translate(-128, -120); p.path([[72, 190], [70, 90], [128, 40], [186, 90], [184, 190]], 62); p.path([[72, 188], [72, 92], [128, 46], [184, 92], [184, 188]], 42, 0xe23b3b); p.rect(49, 172, 46, 34, '#fff', 9); p.rect(161, 172, 46, 34, '#fff', 9); p.g.restore(); nut(p, 208, 210, 26) },
  up_shiny: p => { nut(p, 120, 136, 82); for (const [x, y, s] of [[206, 52, 34], [44, 52, 22], [218, 190, 20]]) p.star(x, y, s, s * .3, 4, '#fff', 7) },
  up_clock: p => { clock(p, 116, 140, 80); p.text('+', 214, 60, 100, 0x5dbb3f, 'Marker', 20) },
  up_wind: p => { for (const [y, l, r] of [[76, 180, 26], [130, 206, 30], [186, 150, 22]]) { p.path([[18, y], [l - 40, y], [l, y - 10], [l + 6, y - r - 10], [l - 24, y - r - 16], [l - 34, y - r + 6]], 24); p.path([[18, y], [l - 40, y], [l, y - 10], [l + 6, y - r - 10], [l - 24, y - r - 16], [l - 34, y - r + 6]], 11, 0xbfeeff) } },
  up_spring: p => { const q = []; for (let i = 0; i < 9; i++) q.push([128 + (i % 2 ? 58 : -58), 214 - i * 18]); p.hard(q, false); p.line(null, 28); p.line(0xc9d1dc, 13); p.oval(128, 48, 52, 36, 0xff8a2b, 11); p.rect(60, 212, 136, 24, 0x4a505c, 9) },
  up_flow: p => { for (let i = 0; i < 3; i++) p.poly([[30 + i * 62, 50], [84 + i * 62, 50], [132 + i * 54, 128], [84 + i * 62, 206], [30 + i * 62, 206], [78 + i * 62, 128]], [0x3fa9f5, 0x5dbb3f, 0xffc21a][i], 10) },
  up_spare: p => { ape(p, 92, 112, .78, 0x8c929c); ape(p, 160, 146, .9, 0xff8a2b); p.text('+1', 206, 46, 58, '#fff', 'Marker', 15) },
  up_fur: p => { p.oval(118, 146, 74, 74, 0x2b2733, 12); p.rect(98, 54, 40, 26, 0x8c929c, 9); p.path([[118, 54], [140, 24], [176, 34]], 11, 0xfff1d6); p.star(186, 40, 32, 14, 7, 0xffc21a, 8); p.oval(94, 122, 16, 22, '#fff', 0, .5); for (let i = 0; i < 9; i++) p.path([[56 + i * 16, 206 + Math.sin(i) * 6], [50 + i * 17, 240]], 11, 0x5dbb3f) },
  up_hop: p => { p.poly([[128, 20], [206, 104], [160, 104], [160, 152], [96, 152], [96, 104], [50, 104]], 0x5dbb3f, 12); for (let i = 0; i < 2; i++) p.oval(128, 186 + i * 32, 66 - i * 22, 13, '#fff', 9) },
  up_moss: p => { ape(p, 128, 136, 1, 0x5dbb3f); for (const [x, y] of [[70, 70], [128, 46], [186, 72]]) { p.shape([[x, y + 14], [x - 22, y - 10], [x, y - 40], [x + 22, y - 10]], 0x8fe05a, 8) } p.text('+', 218, 206, 80, 0x8fe05a, 'Marker', 17) },
  up_parry: p => { p.shape([[128, 24], [212, 52], [206, 140], [128, 230], [50, 140], [44, 52]], 0x3fa9f5, 12); p.shape([[128, 58], [180, 76], [176, 134], [128, 190], [80, 134], [76, 76]], '#fff', 8); zap(p, 128, 122, .95) },
  up_socket: p => { arm(p, [30, 200], [196, 120], 0xff8a2b, 44); for (let i = 0; i < 4; i++) p.path([[70 + i * 20, 134 - i * 8], [84 + i * 20, 200 - i * 14]], 11); p.poly([[128, 20], [156, 60], [196, 34], [180, 84], [100, 84]], 0x8c929c, 0); p.rect(98, 40, 60, 44, 0xffc21a, 10); p.path([[108, 40], [112, 14], [144, 14], [148, 40]], 12) },
  up_butcher: p => { p.g.save(); p.g.translate(128, 128); p.g.rotate(-.6); p.poly([[-90, -62], [52, -62], [52, 34], [-78, 34], [-92, 0]], 0xc9d1dc, 12); p.oval(-62, -36, 9, 9, '#241d2b', 5); p.rect(52, -52, 78, 34, 0x9a5b30, 11); p.g.restore(); splat(p, 78, 196, 36) },
  up_bones: p => { bone(p, 66, 186, 176, 86, 28); p.shape([[150, 40], [206, 16], [240, 40], [226, 88], [176, 104]], '#fff', 9); p.path([[160, 100], [222, 34]], 7) },
  curse_pockets: p => { p.shape([[50, 60], [206, 60], [212, 150], [128, 204], [44, 150]], 0x3f7fe0, 12); p.path([[62, 84], [194, 84]], 7, '#fff'); for (const [x, y] of [[66, 220], [128, 236], [196, 214]]) nut(p, x, y, 19) },
  curse_clockless: p => { clock(p, 128, 140, 82, 0x8c929c); p.seg([42, 224], [220, 44], 30); p.seg([44, 222], [218, 46], 15, 0xe23b3b) },
  curse_heavy: p => { bone(p, 58, 78, 198, 78, 26); p.path([[128, 92], [128, 134]], 12); p.poly([[82, 134], [174, 134], [206, 226], [50, 226]], 0x4a505c, 12); p.text('HEAVY', 128, 188, 36, '#fff') },
  curse_breath: p => { ape(p, 112, 128, 1.05, 0x9ab6d8, { dead: 1 }); for (const [x, y, r] of [[202, 60, 20], [226, 104, 13], [212, 142, 9]]) p.oval(x, y, r, r, '#fff', 8) },
  curse_fog: p => { for (const [y, o, c] of [[70, 0, 0xc9d1dc], [128, 26, 0xf4f8ff], [186, -10, 0xc9d1dc]]) { p.path([[40 + o, y], [100 + o, y - 14], [150 + o, y + 10], [214 + o * .3, y - 4]], 50); p.path([[40 + o, y], [100 + o, y - 14], [150 + o, y + 10], [214 + o * .3, y - 4]], 32, c) } },
  curse_season: p => { for (const [x, y, r] of [[82, 100, 46], [182, 92, 36], [138, 184, 52]]) { p.oval(x, y, r, r, 0x2b2733, 11); p.path([[x + r * .3, y - r], [x + r * .7, y - r * 1.4]], 9, 0xfff1d6); p.star(x + r * .8, y - r * 1.45, 17, 7, 6, 0xffc21a, 6); p.oval(x - r * .35, y - r * .35, r * .2, r * .28, '#fff', 0, .5) } },
  curse_weak: p => { arm(p, [120, 130], [222, 60], 0xff8a2b, 40); splat(p, 100, 146, 38); p.oval(48, 176, 50, 60, 0xff8a2b, 11); p.path([[86, 150], [112, 138]], 12, 0xb3121d) },
  curse_tide: p => { p.g.save(); p.g.beginPath(); p.g.rect(8, 8, 240, 240); p.g.clip(); p.g.fillStyle = '#eaf8ff'; p.g.fillRect(0, 0, 256, 256); for (const [y, c] of [[110, 0x7fdcff], [156, 0x3fa9f5], [202, 0x1c6fe0]]) p.shape([[-20, y], [40, y - 34], [80, y], [128, y - 34], [170, y], [220, y - 34], [280, y], [280, 290], [-20, 290]], c, 11); p.g.restore(); p.w = 9; p.rect(8, 8, 240, 240, null, 12); p.star(190, 54, 34, 12, 6, '#fff', 8) },
  curse_hurry: p => { clock(p, 140, 142, 78, 0xffb0a0); for (const y of [90, 140, 190]) p.path([[6, y], [44, y]], 12, '#fff'); p.text('-', 218, 52, 110, 0xe23b3b, 'Marker', 20) },
  curse_lap: p => { p.path([[196, 78], [128, 40], [60, 80], [50, 150], [100, 206], [170, 200], [210, 150]], 40); p.path([[196, 78], [128, 40], [60, 80], [50, 150], [100, 206], [170, 200], [210, 150]], 22, 0xff8a2b); p.poly([[176, 34], [232, 64], [178, 110]], 0xff8a2b, 10); p.text('2', 130, 128, 90, '#fff', 'Marker', 18) },
  scrap: p => nut(p, 128, 128, 100), lock: p => { p.path([[80, 120], [84, 50], [128, 30], [172, 50], [176, 120]], 34); p.path([[80, 120], [84, 54], [128, 36], [172, 54], [176, 120]], 16, 0xc9d1dc); p.rect(50, 112, 156, 116, 0xffc21a, 12); p.oval(128, 160, 16, 16, INK, 0); p.seg([128, 160], [128, 196], 13) }
};
/** Icons are 64 drawn pixels, the logo 256 by 128. */
export function icon(cv, id) { const g = sheet(64, 64); g.translate(128, 128); g.scale(.9, .9); g.translate(-128, -128); const p = new Pen(g, id.length * 17 + id.charCodeAt(id.length - 1)); p.w = 10; ICONS[id](p); put(cv, g) }
export function logo(cv) { const g = sheet(256, 128), p = new Pen(g, 4); splat(p, 700, 250, 200, 0x9c0d18); const L = [...'ZURBAX']; let x = 100; L.forEach((c, i) => { p.text(c, x + 60, 256 + (i % 2 ? -14 : 16), 226, i > 2 ? '#fff' : 0xffd80f, 'Marker', 34, (i % 2 ? .05 : -.06)); x += 152 }); p.path([[60, 420], [400, 398], [960, 430]], 16, '#fff'); put(cv, g) }
/** The same name with clean edges, for the website and the trailer: the marker as it comes from the font, with nothing on a grid. */
export function clean(cv) {
  cv.width = 1536; cv.height = 768; const g = cv.getContext('2d'); g.translate(20, 20); g.scale(1.45, 1.45); g.lineCap = g.lineJoin = 'round'; const blot = (x, y, r, n, seed) => { let k = seed; const rnd = () => (k = k * 16807 % 2147483647) / 2147483647; g.beginPath(); for (let i = 0; i < n * 2; i++) { const a = Math.PI * i / n + rnd() * .12, q = r * (i % 2 ? .52 + rnd() * .1 : .8 + rnd() * .3), X = x + Math.cos(a) * q, Y = y + Math.sin(a) * q; i ? g.lineTo(X, Y) : g.moveTo(X, Y); } g.closePath(); g.lineWidth = 16; g.strokeStyle = '#000'; g.stroke(); g.fillStyle = '#9c0d18'; g.fill(); };
  blot(690, 200, 164, 11, 77); for (const [x, y, r] of [[902, 96, 26], [470, 78, 15], [936, 150, 11]]) { g.beginPath(); g.arc(x, y, r, 0, 7); g.lineWidth = 16; g.stroke(); g.fill(); }
  const all = f => { let x = 100; [...'ZURBAX'].forEach((c, i) => { g.save(); g.translate(x + 60, 256 + (i % 2 ? -14 : 16)); g.rotate(i % 2 ? .05 : -.06); g.font = '226px Marker'; g.textAlign = 'center'; g.textBaseline = 'middle'; f(c, i); g.restore(); x += 152; }); };
  all((c, i) => { g.lineWidth = 36; g.strokeStyle = '#000'; g.strokeText(c, 0, 0); g.fillStyle = i > 2 ? '#fff' : '#ffd80f'; g.fillText(c, 0, 0); });
  // One stroke under it, fat in the middle and thin where the pen leaves.
  const line = (w, c) => { g.beginPath(); g.moveTo(56, 422); g.bezierCurveTo(300, 388 - w, 640, 398 - w, 968, 428); g.bezierCurveTo(640, 408 + w, 300, 408 + w, 56, 422 + w * .6); g.closePath(); g.fillStyle = g.strokeStyle = c; g.fill(); if (c == '#000') { g.lineWidth = 16; g.stroke(); } }; line(9, '#000'); line(9, '#fff');
}
export function put(cv, g) { const d = crisp(g); cv.width = d.width; cv.height = d.height; cv.raw = d }
// ------------------------------------------------------------------ effects, 4x4 cells of 32 drawn pixels
export function fx(cv) {
  const G = sheet(128, 128, 1), puff = (p, r, n, c, sh) => { const q = []; for (let i = 0; i < n * 2; i++) { const a = i * Math.PI / n, k = i % 2 ? r * .74 : r * p.n(.98, 1.12); q.push([64 + Math.cos(a) * k, 64 + Math.sin(a) * k]) } p.shape(q, c, 6); p.scribble(64 - r * .5, 64 + r * .1, r * .7, r * .4, sh, .8, 5) };
  const D = [
    p => puff(p, 34, 5, '#fff', '#b9b2a6'), p => puff(p, 46, 6, '#fff', '#b9b2a6'), p => { for (let i = 0; i < 6; i++) { const a = i * 1.047; p.rect(58 + Math.cos(a) * 42, 58 + Math.sin(a) * 42, 13, 13, '#fff', 5) } }, p => p.star(64, 64, 54, 23, 5, 0xffe45c, 8),
    p => { p.star(64, 64, 52, 26, 9, 0xffc21a, 7); p.star(64, 64, 26, 14, 7, '#fff', 0) }, p => { p.star(64, 64, 60, 34, 11, 0xff6a1a, 8); p.star(64, 64, 40, 22, 9, 0xffd23c, 0); p.star(64, 64, 20, 11, 7, '#fff', 0) }, p => puff(p, 50, 7, 0x6c6674, 0x3a3640), p => zap(p, 64, 62, 1.25),
    p => { p.oval(64, 64, 48, 48, null, 17); p.line('#fff', 8) }, p => p.shape([[64, 10], [86, 54], [92, 86], [64, 110], [36, 86], [42, 54]], 0x7fdcff, 8), p => { p.seg([10, 64], [118, 64], 20); p.seg([14, 64], [114, 64], 9, '#fff') }, p => { p.hard([[62, 6], [80, 40], [94, 34], [98, 84], [80, 112], [48, 112], [30, 86], [32, 48], [46, 60]]).body([[62, 6], [80, 40], [94, 34], [98, 84], [80, 112], [48, 112], [30, 86], [32, 48], [46, 60]], 0xff5a14, 8); p.poly([[64, 50], [80, 82], [70, 104], [52, 102], [48, 80]], 0xffd63c, 0) },
    p => p.stamp('#000', 1, l => { l.beginPath(); l.ellipse(64, 64, 54, 54, 0, 0, 7); l.fill() }), p => p.rect(40, 30, 48, 68, '#fff', 0), p => { p.poly([[48, 10], [82, 10], [75, 78], [55, 78]], 0xff3b30, 9); p.oval(65, 104, 13, 13, 0xff3b30, 9) }, p => p.poly([[64, 12], [112, 66], [82, 66], [82, 116], [46, 116], [46, 66], [16, 66]], 0xffc21a, 9)
  ];
  D.forEach((f, i) => { const g = sheet(32, 32), p = new Pen(g, i + 9); p.w = 7; p.j = 2; p.slip = 4; f(p); G.putImageData(crisp(g), i % 4 * 32, (i >> 2) * 32) }); cv.width = cv.height = 128; cv.raw = G.getImageData(0, 0, 128, 128)
}
