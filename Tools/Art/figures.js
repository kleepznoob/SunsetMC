// The enemies (flat cut-outs that always face you), the icons and the logo.
import { Pen, hex, tone } from './draw.js';
const INK = '#120e14';
function zap(p, x, y, s, c = 0xffe45c) { p.poly([[x + 4 * s, y - 40 * s], [x - 26 * s, y + 6 * s], [x - 4 * s, y + 6 * s], [x - 12 * s, y + 44 * s], [x + 26 * s, y - 8 * s], [x + 4 * s, y - 8 * s]], c, 7) }
function brow(p, x, y, w, tilt, lw = 16) { p.seg([x - w, y - tilt], [x + w, y + tilt], lw) }

// ------------------------------------------------------------------ icons, 256 each
const heart = (p, x, y, s, c) => p.shape([[x, y + 58 * s], [x - 50 * s, y + 14 * s], [x - 62 * s, y - 22 * s], [x - 34 * s, y - 50 * s], [x, y - 24 * s], [x + 34 * s, y - 50 * s], [x + 62 * s, y - 22 * s], [x + 50 * s, y + 14 * s]], c, 10);
const nut = (p, x, y, r, c = 0xffc21a) => { const q = []; for (let i = 0; i < 6; i++) q.push([x + Math.cos(i * 1.0472 + .3) * r, y + Math.sin(i * 1.0472 + .3) * r]); p.poly(q, c, r < 40 ? 6 : 10); p.oval(x, y, r * .42, r * .42, '#241d2b', r < 40 ? 4 : 8) };
const clock = (p, x, y, r, c = '#fff') => { p.oval(x, y, r, r, c, 11); p.seg([x, y], [x, y - r * .62], 11); p.seg([x, y], [x + r * .45, y + r * .15], 11); p.rect(x - 14, y - r - 24, 28, 18, 0x8c929c, 8) };
const bone = (p, x0, y0, x1, y1, w, c = 0xfff1d6) => { const a = Math.atan2(y1 - y0, x1 - x0), nx = -Math.sin(a), ny = Math.cos(a); for (const k of [1, 0]) { const lw = k ? w + 18 : w, col = k ? INK : c; p.seg([x0, y0], [x1, y1], lw, col); for (const [x, y] of [[x0, y0], [x1, y1]]) for (const s of [-1, 1]) { p.g.fillStyle = hex(col); p.g.beginPath(); p.g.arc(x + nx * w * .5 * s, y + ny * w * .5 * s, w * .62 + (k ? 9 : 0), 0, 7); p.g.fill() } } };
const ape = (p, x, y, s, c, o = {}) => {
  // The same head as in the game: a round ball of fur, ears at the sides, ring eyes, two dots for a nose and a small w.
  for (const d of [-1, 1]) { p.oval(x + d * 74 * s, y + 2 * s, 21 * s, 24 * s, c, 9); p.oval(x + d * 76 * s, y + 3 * s, 11 * s, 14 * s, 0xf1ddc8, 0) }
  p.oval(x, y, 72 * s, 72 * s, c, 10);
  for (const [a, b, l] of [[-38, -44, 15], [-12, -58, 14], [18, -56, 15], [44, -38, 13], [-58, 8, 14], [58, 10, 14], [-44, 36, 13], [46, 36, 13], [2, 56, 9]]) p.path([[x + a * s, y + b * s], [x + a * s + 2, y + (b + l) * s]], 4 * s, tone(c, .72));
  if (o.dead) { p.dead(x - 28 * s, y - 14 * s, 14 * s); p.dead(x + 28 * s, y - 14 * s, 14 * s) }
  else for (const d of [-1, 1]) { const u = x + d * 28 * s, v = y - 14 * s; p.oval(u, v, 25 * s, 25 * s, '#fff', 7); p.oval(u - d * 2 * s, v + s, 11 * s, 11 * s, p.ink, 0); p.oval(u - d * 2 * s, v + s, 4.6 * s, 4.6 * s, '#fff', 0) }
  if (o.mad) { brow(p, x - 28 * s, y - 42 * s, 24 * s, 9 * s, 11); brow(p, x + 28 * s, y - 42 * s, 24 * s, -9 * s, 11) }
  for (const d of [-1, 1]) p.oval(x + d * 7 * s, y + 19 * s, 2.8 * s, 2.8 * s, p.ink, 0);
  p.path([[x - 22 * s, y + 33 * s], [x - 18 * s, y + 41 * s], [x - 11 * s, y + 44 * s], [x - 4 * s, y + 41 * s], [x, y + 35 * s], [x + 4 * s, y + 41 * s], [x + 11 * s, y + 44 * s], [x + 18 * s, y + 41 * s], [x + 22 * s, y + 33 * s]], 6.5);
};
const arm = (p, a, b, c, w = 34) => { p.trace([a, [(a[0] + b[0]) / 2 + 12, (a[1] + b[1]) / 2 - 16], b], false); p.line(null, w + 18); p.line(c, w); p.oval(b[0], b[1], w * .78, w * .7, 0xf1ddc8, 9) };
const splat = (p, x, y, r, c = 0xb3121d) => { p.star(x, y, r, r * .55, 9, c, 9); p.oval(x + r * 1.1, y - r * .6, r * .16, r * .16, c, 6); p.oval(x - r * 1.05, y + r * .5, r * .13, r * .13, c, 6) };
export const ICONS = {
  mode_0: p => { ape(p, 104, 118, .95, 0x3fa9f5); arm(p, [150, 170], [222, 60], 0x3fa9f5); p.path([[14, 60], [50, 66]], 9); p.path([[8, 112], [30, 114]], 9); p.path([[20, 170], [52, 166]], 9) },
  mode_1: p => { p.rect(44, 30, 14, 200, 0xc98b4a, 7); for (let i = 0; i < 4; i++) for (let k = 0; k < 3; k++) p.rect(60 + i * 40, 34 + k * 40, 40, 40, (i + k) % 2 ? '#fff' : 0x2a2730, 5); p.text('3', 178, 206, 86, 0xff8a2b, 'Marker', 18) },
  mode_2: p => { ape(p, 128, 110, 1.15, 0xe23b3b, { mad: 1 }); arm(p, [52, 236], [36, 150], 0xe23b3b, 28); splat(p, 214, 206, 32) },
  mode_3: p => { p.round(34, 44, 188, 180, 22, '#fff', 11); p.poly([[36, 48], [220, 48], [220, 98], [36, 98]], 0xffc21a, 10); for (const x of [84, 172]) p.rect(x - 7, 24, 14, 44, 0x8c929c, 8); p.star(128, 160, 52, 24, 5, 0xe23b3b, 10) },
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
export function icon(cv, id) { cv.width = cv.height = 256; const g = cv.getContext('2d'); g.translate(128, 128); g.scale(.9, .9); g.translate(-128, -128); const p = new Pen(g, id.length * 17 + id.charCodeAt(id.length - 1)); p.w = 9; ICONS[id](p) }
export function logo(cv) { cv.width = 1024; cv.height = 512; const g = cv.getContext('2d'), p = new Pen(g, 4); splat(p, 700, 250, 200, 0x9c0d18); const L = [...'ZURBAX']; let x = 100; L.forEach((c, i) => { p.text(c, x + 60, 256 + (i % 2 ? -14 : 16), 226, i > 2 ? '#fff' : 0xffd80f, 'Marker', 34, (i % 2 ? .05 : -.06)); x += 152 }); p.path([[60, 420], [400, 398], [960, 430]], 14, '#fff') }
// ------------------------------------------------------------------ effects, 4x4 cells of 128
export function fx(cv) {
  cv.width = cv.height = 512; const g = cv.getContext('2d');
  const puff = (p, r, n, c) => { const L = []; for (let i = 0; i < n; i++) { const a = i * 6.283 / n; L.push([64 + Math.cos(a) * r * .62, 64 + Math.sin(a) * r * .62, r * p.n(.42, .58)]) } L.push([64, 64, r * .7]); for (const [k, w] of [[INK, 5], [c, 0], ['#fff', -1]]) for (const [x, y, q] of L) { g.fillStyle = k; g.beginPath(); w < 0 ? g.arc(x - q * .15, y - q * .2, q * .6, 0, 7) : g.arc(x, y, q + w, 0, 7); g.fill() } };
  const D = [
    p => puff(p, 30, 5, '#dcd6cc'), p => puff(p, 42, 7, '#dcd6cc'), p => { for (let i = 0; i < 7; i++) { const a = i * .9; p.oval(64 + Math.cos(a) * 42, 64 + Math.sin(a) * 42, 8 + i % 3 * 3, 8 + i % 3 * 3, '#fff', 4) } }, p => p.star(64, 64, 52, 22, 5, 0xffe45c, 7),
    p => { p.star(64, 64, 50, 26, 11, 0xffc21a, 6); p.star(64, 64, 28, 15, 9, '#fff', 0) }, p => { p.star(64, 64, 58, 34, 13, 0xff7a1f, 6); p.star(64, 64, 40, 24, 11, 0xffd23c, 0); p.star(64, 64, 20, 12, 9, '#fff', 0) }, p => puff(p, 48, 9, '#5a5560'), p => zap(p, 64, 62, 1.25),
    p => { p.oval(64, 64, 50, 50, null, 14); p.oval(64, 64, 50, 50, null, 7); g.globalCompositeOperation = 'source-atop'; g.globalCompositeOperation = 'source-over'; p.oval(64, 64, 50, 50, null, 1); g.strokeStyle = '#fff'; g.lineWidth = 8; g.beginPath(); g.arc(64, 64, 50, 0, 7); g.stroke() }, p => p.shape([[64, 14], [84, 54], [88, 84], [64, 106], [40, 84], [44, 54]], 0x7fdcff, 6), p => { p.seg([12, 64], [116, 64], 15); p.seg([14, 64], [112, 64], 7, '#fff') }, p => { for (let i = 0; i < 3; i++) { const a = i * 1.047; p.seg([64 - Math.cos(a) * 44, 64 - Math.sin(a) * 44], [64 + Math.cos(a) * 44, 64 + Math.sin(a) * 44], 16); } for (let i = 0; i < 3; i++) { const a = i * 1.047; p.seg([64 - Math.cos(a) * 42, 64 - Math.sin(a) * 42], [64 + Math.cos(a) * 42, 64 + Math.sin(a) * 42], 8, 0xbff0ff) } },
    p => { const q = g.createRadialGradient(64, 64, 4, 64, 64, 60); q.addColorStop(0, 'rgba(0,0,0,.6)'); q.addColorStop(.6, 'rgba(0,0,0,.45)'); q.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = q; g.fillRect(0, 0, 128, 128) }, p => p.rect(40, 30, 48, 68, '#fff', 0), p => { p.poly([[50, 14], [80, 14], [74, 78], [56, 78]], 0xff3b30, 7); p.oval(65, 102, 12, 12, 0xff3b30, 7) }, p => p.poly([[64, 12], [112, 66], [82, 66], [82, 116], [46, 116], [46, 66], [16, 66]], 0xffc21a, 7)
  ];
  D.forEach((f, i) => { g.save(); g.translate(i % 4 * 128, (i >> 2) * 128); g.beginPath(); g.rect(0, 0, 128, 128); g.clip(); const p = new Pen(g, i + 9); p.w = 6; p.j = 1.2; f(p); g.restore() })
}
