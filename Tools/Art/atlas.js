// One picture per map: 8x8 cells, two per material (what you see from above, then from the side).
import { Pen, hex, tone, sheet, rng } from './draw.js';
import { paint, ramp, mix, N } from './tiles.js';
export const MATS = 'Ground Dirt Rock Wood Leaf Metal Hazard Concrete Tile Crate Ice Bounce Volt Crumble Water Scrap Beacon Thorn Trunk Accent Glass Ink White Dark Red Blue Yellow Pipe Gore Bone Sign Glow'.split(' ');
export const LOOK = {
  skies: { grass: 0x5fd038, grassD: 0x2f8a22, dirt: 0xc07a3e, rock: 0x9aa0b4, wood: 0xe0a050, leaf: 0x3fae30, metal: 0xb4c0d0, concrete: 0xf0ebdc, tile: 0xf6eed2, crate: 0xe8a84e, dark: 0x2c3150, accent: 0xffc21a, pipe: 0x35b6a4, trunk: 0x9a5b30, thorn: 0x3a9e3f, plain: false },
  rust: { grass: 0x7b8088, grassD: 0x4c4f56, dirt: 0x64524a, rock: 0x676a74, wood: 0xb0743e, leaf: 0x4b7a3a, metal: 0x909aa8, concrete: 0xd6d0be, tile: 0xa4aab0, crate: 0xc08a44, dark: 0x24252d, accent: 0xff3b30, pipe: 0xa65e34, trunk: 0x6e4628, thorn: 0x557a35, plain: true, grime: true },
  burn: { grass: 0xf8b84c, grassD: 0xc87426, dirt: 0xcf6a30, rock: 0xc05e3c, wood: 0xd29048, leaf: 0x7fae3c, metal: 0xa4b0b2, concrete: 0xf2c87e, tile: 0xf6d698, crate: 0xda9242, dark: 0x4a2430, accent: 0x24b5a5, pipe: 0x24a598, trunk: 0xa3542c, thorn: 0x4f9e4a, plain: false, bricks: true },
  base: { grass: 0x868c96, grassD: 0x565b63, dirt: 0x94623e, rock: 0x86889a, wood: 0xd6964c, leaf: 0x55b53c, metal: 0xa4b0c0, concrete: 0xf8e2aa, tile: 0xa8d0cc, crate: 0xe4a44e, dark: 0x292b35, accent: 0xff8a2b, pipe: 0x2fb5a4, trunk: 0x8a5530, thorn: 0x557a35, plain: true, stripe: 0xe23b3b }
};
/** The one picture with letters on it. */
function sign(p) { const g = p.g; g.fillStyle = '#100e14'; g.fillRect(-4, -4, 264, 264); p.text('SHOP', 128, 96, 82, '#fff', 'Marker', 0, -.05); for (const q of [[[52, 182], [120, 190], [198, 180]], [[164, 150], [202, 180], [168, 216]]]) p.ink(q, 0xffc21a, 4); p.ink([[10, 14], [246, 9], [244, 247], [13, 243], [9, 6]], '#fff', 2) }

/** Every cell is 64 pixels: a tile of 60, and round it two more pixels of the same tile, so that far away no cell leaks into the next. */
export function atlas(cv, id) {
  cv.width = cv.height = 512; const G = cv.getContext('2d'), E = (64 - N) / 2;
  MATS.forEach((m, i) => { for (let s = 0; s < 2; s++) {
    const n = i * 2 + s, X = n % 8 * 64, Y = (n >> 3) * 64; if (m == 'Sign') { const g = sheet(64, 64); sign(new Pen(g, n + 3)); G.drawImage(g.canvas, X, Y); continue }
    const a = paint(m, s == 0, LOOK[id], id, n + 3), d = G.createImageData(64, 64); for (let y = 0; y < 64; y++) for (let x = 0; x < 64; x++) { const c = a[(y - E + N) % N * N + (x - E + N) % N], o = (y * 64 + x) * 4; d.data[o] = c >> 16; d.data[o + 1] = c >> 8 & 255; d.data[o + 2] = c & 255; d.data[o + 3] = 255 } G.putImageData(d, X, Y)
  } });
}
/** Water: dark and light patches, and thin bright lines that wander between them and always find their own tail. */
export function water(cv, c) {
  const W = cv.width = cv.height = 128, g = cv.getContext('2d'), r = rng(c ^ 5), put = (x, y, w, k) => { g.fillStyle = hex(k); for (const o of [0, -W]) for (const u of [0, -W]) g.fillRect(x + o, y + u, w, 1) };
  const hills = (k, m) => { const l = Array.from({ length: k * m }, () => r()), s = t => t * t * (3 - 2 * t), at = (x, y) => l[y % m * k + x % k]; return (x, y) => { const u = x * k / W, v = y * m / W, i = Math.floor(u), j = Math.floor(v), a = s(u - i), b = s(v - j); return (at(i, j) * (1 - a) + at(i + 1, j) * a) * (1 - b) + (at(i, j + 1) * (1 - a) + at(i + 1, j + 1) * a) * b } };
  const deep = hills(4, 6), a = hills(7, 14), b = hills(14, 26), t = ramp(c);
  for (let y = 0; y < W; y++) for (let x = 0; x < W; x++) { const d = deep(x, y), h = a(x, y) * .7 + b(x, y) * .3, e = Math.abs(h - .5); put(x, y, 1, e < .012 ? (d > .5 ? mix(c, 0xffffff, .62) : mix(c, 0xffffff, .4)) : e < .034 ? mix(c, 0xffffff, .16) : h < .33 ? t[2] : d > .62 ? mix(c, 0xffffff, .07) : d < .4 ? t[3] : c) }
  for (let i = 0; i < 26; i++) put(r() * W | 0, r() * W | 0, 2 + r() * 4 | 0, mix(c, 0xffffff, .55))
}
export function sky(cv, id) {
  const W = 512, H = 256, g = sheet(W, H), p = new Pen(g, id.length * 3 + id.charCodeAt(0)), Z = { skies: [0x3fa9f8, 0x8ed8ff, 0xdff5ff], rust: [0x101118, 0x2a1c26, 0x5a2a2c], burn: [0xf0682a, 0xfa9a44, 0xffd08a], base: [0x0c0d12, 0x101218, 0x15171e] }[id], block = (y, h, c) => { g.fillStyle = hex(c); g.fillRect(0, y, 2048, h) };
  p.j = 4; block(0, 1024, Z[0]);
  // Three flat bands, coloured in a hurry, instead of a gradient.
  const band = (y, c, high) => { const q = [[-40, 1040]]; for (let i = 0; i <= 16; i++) q.push([i * 128, y + (i % 16 == 0 ? 0 : p.n(-high, high))]); q.push([2088, 1040]); p.poly(q, c, 0) };
  band(420, Z[1], 22); band(id == 'rust' ? 560 : 580, Z[2], 14); block(640, 384, Z[2]);
  const both = (x, half, f) => { for (const o of [-2048, 0, 2048]) if (x + o + half > 0 && x + o - half < 2048) f(x + o) }, again = (seed, f) => { const r = p.r; let s = seed >>> 0 || 1; p.r = () => { s ^= s << 13; s >>>= 0; s ^= s >>> 17; s ^= s << 5; s >>>= 0; return s / 4294967296 }; f(); p.r = r };
  // Three clouds, drawn once and used at different sizes. Plain white, and the white does not quite fit.
  const CLOUDS = [[[-150, 30], [-138, -8], [-96, -18], [-84, -52], [-30, -70], [18, -48], [40, -58], [88, -36], [96, -8], [146, 2], [150, 32], [40, 38], [-60, 30], [-150, 30]], [[-120, 26], [-128, -2], [-90, -30], [-52, -22], [-34, -60], [22, -66], [48, -30], [100, -26], [124, 6], [104, 32], [0, 26], [-120, 26]], [[-170, 22], [-150, -14], [-92, -12], [-70, -40], [-24, -34], [4, -56], [58, -44], [70, -16], [132, -22], [168, 8], [150, 28], [-20, 34], [-170, 22]]];
  const cloud = (x, y, s, i) => both(x, 220, X => { const q = CLOUDS[i % 3].map(([a, b]) => [X + a * s * (i % 2 ? 1 : -1), y + b * s]); p.flat(q.filter((_, k) => k % 2 == 0).map(([a, b], k) => [X + (a - X) * 1.08 + (k % 3 - 1) * 9, y + (b - y) * 1.12 + (k % 2) * 7]), '#fff'); p.ink(q, 0, 1) });
  if (id == 'skies') { p.flat([[1440, 250], [1490, 208], [1560, 236], [1562, 300], [1510, 334], [1446, 312]], 0xffe45c); p.ink([[1452, 262], [1480, 222], [1524, 218], [1554, 258], [1548, 306], [1506, 326], [1462, 308], [1450, 262]], 0, 1); for (const [a, b, c, d] of [[1500, 196, 1496, 158], [1572, 226, 1606, 204], [1580, 286, 1622, 292], [1552, 336, 1576, 368], [1496, 346, 1488, 386], [1436, 324, 1408, 346], [1428, 260, 1388, 250], [1452, 212, 1430, 178]]) p.ink([[a, b], [c, d]], 0, 1); for (let i = 0; i < 13; i++) cloud(i * 158 + p.n(-40, 40), p.n(250, 560), p.n(.36, .85), i) }
  if (id == 'burn') {
    p.flat([[560, 440], [620, 408], [684, 450], [676, 510], [610, 534], [562, 500]], 0xfff3c0); p.ink([[570, 446], [614, 416], [664, 436], [676, 488], [640, 524], [588, 516], [566, 480], [570, 446]], 0, 1); for (let i = 0; i < 6; i++) { const x = p.n(300, 1500), y = 230 + i * 44; p.ink([[x - 180, y], [x - 60, y - 12], [x + 60, y + 8], [x + 190, y - 2]], 0xffd890, 2) }
    for (let i = 0; i < 7; i++) { const x = i * 292 + p.n(-60, 60), w = p.n(80, 170), h = p.n(70, 160), sd = 9 + i * 77; both(x, w + 20, X => again(sd, () => { const q = [[X - w, 646], [X - w * .8, 640 - h * p.n(.3, .5)], [X - w * .62, 640 - h], [X - w * .1, 640 - h * p.n(.9, 1.08)], [X + w * .6, 640 - h * .96], [X + w * .8, 640 - h * p.n(.25, .45)], [X + w, 646]]; p.flat([q[0], [q[2][0] - 14, q[2][1] + 10], [q[4][0] + 10, q[4][1] - 6], q[6]], i % 2 ? 0xe98a48 : 0xd9743a); p.ink(q, 0, 1); p.ink([[X - w * .3, 640 - h * .7], [X - w * .24, 640 - h * .3]], 0xa84a20, 1); p.ink([[X + w * .3, 640 - h * .6], [X + w * .36, 640 - h * .2]], 0xa84a20, 1) })) } block(640, 384, Z[2]); p.ink([[-9, 641], [2057, 641]], 0, 1)
  }
  if (id == 'rust') {
    for (let i = 0; i < 60; i++) p.dot(p.n(0, 2048), p.n(0, 400), 3, '#fff'); p.flat([[1132, 190], [1180, 150], [1232, 180], [1220, 244], [1160, 250]], 0xf2ead0); p.ink([[1140, 186], [1172, 158], [1212, 166], [1226, 206], [1200, 240], [1156, 238], [1138, 206], [1140, 186]], 0, 1);
    for (let i = 0; i < 20; i++) { const x = i * 103 + p.n(-20, 20), w = p.n(50, 96), h = p.n(80, 260), sd = 5 + i * 91; both(x, w + 20, X => again(sd, () => { const a = p.n(-8, 8), b = p.n(-8, 8); p.flat([[X - 4, 654], [X + a + 6, 646 - h], [X + w + 6, 640 - h + b], [X + w, 654]], i % 2 ? 0x1c1822 : 0x2b2230); p.ink([[X, 654], [X + a, 640 - h], [X + w, 634 - h + b], [X + w - 4, 654]], 0, 1); if (i % 3 == 0) p.ink([[X + w * .5, 640 - h], [X + w * .5 + a, 576 - h]], 0, 1); for (let k = 0; k < 5; k++) if (p.r() < .7) { g.fillStyle = p.r() < .75 ? '#ff5a48' : '#ffc21a'; g.fillRect(Math.round((X + 12 + p.n(0, w - 34)) / 4) * 4, Math.round((640 - h + p.n(18, h - 24)) / 4) * 4, 12, 16) } })) } block(640, 384, Z[2]); p.ink([[-9, 641], [2057, 641]], 0, 1)
  }
  finish();
  function finish() { cv.width = W; cv.height = H; cv.getContext('2d').drawImage(g.canvas, 0, 0) }
}
