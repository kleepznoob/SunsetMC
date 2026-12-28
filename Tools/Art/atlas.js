// One picture per map: 8x8 cells, two per material (what you see from above, then from the side).
import { Pen, hex, tone, sheet } from './draw.js';
export const MATS = 'Ground Dirt Rock Wood Leaf Metal Hazard Concrete Tile Crate Ice Bounce Volt Crumble Water Scrap Beacon Thorn Trunk Accent Glass Ink White Dark Red Blue Yellow Pipe Gore Bone Sign Glow'.split(' ');
export const LOOK = {
  skies: { grass: 0x5fd038, grassD: 0x2f8a22, dirt: 0xc07a3e, rock: 0x9aa0b4, wood: 0xe0a050, leaf: 0x3fae30, metal: 0xb4c0d0, concrete: 0xf0ebdc, tile: 0xf6eed2, crate: 0xe8a84e, dark: 0x2c3150, accent: 0xffc21a, pipe: 0x35b6a4, trunk: 0x9a5b30, thorn: 0x3a9e3f, plain: false },
  rust: { grass: 0x7b8088, grassD: 0x4c4f56, dirt: 0x64524a, rock: 0x676a74, wood: 0xb0743e, leaf: 0x4b7a3a, metal: 0x909aa8, concrete: 0xd6d0be, tile: 0xa4aab0, crate: 0xc08a44, dark: 0x24252d, accent: 0xff3b30, pipe: 0xa65e34, trunk: 0x6e4628, thorn: 0x557a35, plain: true, grime: true },
  burn: { grass: 0xf8b84c, grassD: 0xc87426, dirt: 0xcf6a30, rock: 0xc05e3c, wood: 0xd29048, leaf: 0x7fae3c, metal: 0xa4b0b2, concrete: 0xf2c87e, tile: 0xf6d698, crate: 0xda9242, dark: 0x4a2430, accent: 0x24b5a5, pipe: 0x24a598, trunk: 0xa3542c, thorn: 0x4f9e4a, plain: false, bricks: true },
  base: { grass: 0x868c96, grassD: 0x565b63, dirt: 0x94623e, rock: 0x86889a, wood: 0xd6964c, leaf: 0x55b53c, metal: 0xa4b0c0, concrete: 0xf8e2aa, tile: 0xa8d0cc, crate: 0xe4a44e, dark: 0x292b35, accent: 0xff8a2b, pipe: 0x2fb5a4, trunk: 0x8a5530, thorn: 0x557a35, plain: true, grime: true, stripe: 0xe23b3b }
};
const S = 256;
// One small brush, flat colours, a few lines, and patches of colour that nobody bothered to fit to the lines.
function draw(p, m, top, L, id) {
  const g = p.g, t = tone, fill = c => { g.fillStyle = hex(c); g.fillRect(-4, -4, S + 8, S + 8) }, w = (x, k = 5) => x + p.n(-k, k), ink = (q, c, k) => p.ink(q, c, k ?? 2), flat = (q, c) => p.flat(q.map(([x, y]) => [w(x, 4), w(y, 4)]), c), dot = (x, y, c) => ink([[w(x, 8), w(y, 8)]], c, 3);
  // Lines from one side to the other meet themselves on the next cell.
  const across = (y, c, k = 7) => ink([[-4, y], [w(70, 20), w(y, k)], [w(180, 20), w(y, k)], [260, y]], c), down = (x, c, k = 7) => ink([[x, -4], [w(x, k), w(80, 20)], [w(x, k), w(180, 20)], [x, 260]], c);
  const frame = c => { ink([[w(10), w(14)], [w(246), w(9)], [w(244), w(247)], [w(13), w(243)], [w(9), w(6)]], c) }, dirty = () => { if (L.grime) flat([[10, 190], [60, 168], [120, 200], [104, 246], [20, 240]], t(L.metal, .72)) };
  switch (m) {
    case 'Ground':
      if (L.plain) { fill(top ? L.grass : L.grassD); if (top) { flat([[120, 36], [226, 20], [240, 96], [150, 118]], t(L.grass, .9)); ink([[36, 190], [70, 184], [92, 200]], t(L.grass, .5)); dot(170, 214, t(L.grass, .5)); dot(60, 60, t(L.grass, .5)) } else { g.fillStyle = hex(L.grass); g.fillRect(0, 0, S, 32); across(34, 0, 4) } break }
      if (top) {
        fill(L.grass); const at = [[44, 60], [150, 36], [208, 120], [90, 150], [36, 214], [180, 210]]; if (id == 'burn') { flat([[20, 120], [130, 96], [160, 160], [60, 190]], t(L.grass, .92)); for (const [x, y] of [at[1], at[4], at[2]]) ink([[x - 24, w(y)], [x, w(y - 8)], [x + 26, w(y)]], L.grassD); break }
        at.forEach(([x, y], i) => { for (let k = 0; k < 1 + i % 3; k++) ink([[x + k * 13, w(y, 4)], [x + k * 13 + p.n(-12, 12), y - p.n(18, 32)]], L.grassD) }); const x = p.n(100, 140), y = p.n(76, 110); ink([[x, y]], '#fff', 5); ink([[x, y]], 0xffc21a, 2)
      } else {
        fill(L.dirt); const e = [[-4, 58], [24, w(76)], [44, w(48)], [92, w(96, 9)], [118, w(60)], [168, w(70)], [196, w(104, 9)], [226, w(50)], [260, 58]]; p.flat([[-8, -8], ...e.map(([x, y], i) => i % 2 || i == 0 || i == 8 ? [x + 4, y + (i == 0 || i == 8 ? 0 : 6)] : null).filter(Boolean), [264, -8]], L.grass); ink(e); dot(60, 170, t(L.dirt, .55)); dot(190, 150, t(L.dirt, .55)); ink([[110, 214], [146, 208]], t(L.dirt, .55))
      } break;
    case 'Dirt': fill(L.dirt); flat([[140, 24], [236, 40], [220, 120], [130, 104]], t(L.dirt, .86)); for (const [x, y, k] of [[70, 80, 1], [180, 184, 1.3]]) { const q = [[-22, 6], [-8, -14], [18, -10], [24, 8], [4, 16]].map(([a, b]) => [x + w(a * k, 3), y + w(b * k, 3)]); p.flat(q.map(([a, b]) => [a + 6, b - 5]), t(L.dirt, .62)); ink([...q, q[0]]) } dot(40, 210, t(L.dirt, .5)); break;
    case 'Rock': fill(L.rock); flat([[136, 20], [240, 48], [224, 150], [150, 130]], t(L.rock, .84)); if (L.bricks && !top) { across(88); across(176) } else { ink([[w(40), -4], [w(74), w(70)], [w(30), w(136)]]); ink([[w(74), w(70)], [w(150), w(110)], [w(140), w(200)], [w(196), 260]]); if (top) ink([[w(150), w(110)], [w(214), w(84)]]) } break;
    case 'Wood': fill(L.wood); p.flat([[-8, 88], [264, 84], [264, 172], [-8, 176]], t(L.wood, .86)); across(3, 0, 3); across(86, 0, 4); across(172, 0, 4); ink([[60, w(40)], [110, w(34)], [150, w(44)]], t(L.wood, .55)); ink([[140, w(214)], [196, w(208)]], t(L.wood, .55)); ink([[176, -4 + 90], [w(176), 172]]); ink([[84, 172], [w(84), 260]]); dot(196, 128); dot(66, 214); break;
    case 'Leaf': fill(L.leaf); flat([[14, 130], [90, 96], [150, 170], [80, 236]], t(L.leaf, .8)); flat([[150, 14], [236, 40], [220, 110], [164, 90]], t(L.leaf, 1.25)); for (const [x, y, a, b] of [[60, 50, 18, -20], [190, 170, 20, 16], [120, 120, -16, -22], [40, 200, 20, -10], [210, 226, -20, -14]]) ink([[w(x), w(y)], [w(x + a), w(y + b)]], t(L.leaf, .45)); break;
    case 'Metal': fill(L.metal); flat([[24, 150], [160, 120], [236, 236], [30, 240]], t(L.metal, .88)); dirty(); frame(); for (const [x, y] of [[34, 36], [220, 34], [218, 220], [36, 218]]) dot(x, y); break;
    case 'Hazard': fill(0xffc21a); for (let i = -3; i < 4; i++) p.flat([[i * 85.33, 264], [i * 85.33 + 46, 264], [i * 85.33 + 40 + 268, -8], [i * 85.33 + 268, -8]], '#000'); break;
    case 'Concrete':
      if (L.bricks) { fill(L.concrete); p.flat([[62, 70], [190, 66], [186, 124], [66, 130]], t(L.concrete, .84)); p.flat([[-8, 196], [120, 198], [124, 260], [-8, 260]], t(L.concrete, .9)); const c = t(L.concrete, .42); for (let r = 0; r < 4; r++) { across(r * 64 + 3, c, 4); const o = r % 2 ? 64 : 0; for (let k = 0; k < 2; k++) ink([[o + k * 128 + w(3, 6), r * 64], [o + k * 128 + w(3, 6), r * 64 + 66]], c) } break }
      fill(L.concrete); if (!L.grime) flat([[110, 30], [230, 50], [210, 130], [130, 110]], t(L.concrete, .92)); if (!top && L.stripe) { p.flat([[-8, 154], [264, 150], [264, 184], [-8, 180]], L.stripe); across(150, 0, 5); across(184, 0, 5) } ink([[50, w(210)], [92, w(222)]], t(L.concrete, .6)); if (!L.grime) frame(); break;
    case 'Tile': fill(L.tile); for (const o of [0, 128]) p.flat([[o + w(2, 3), o + 2], [o + 130, o + 4], [o + 126, o + 130], [o, o + 126]], t(L.tile, .84)); for (const x of [3, 131]) { down(x, t(L.tile, .36), 4); across(x, t(L.tile, .36), 4) } break;
    case 'Crate': fill(L.crate); flat([[48, 40], [214, 48], [208, 212], [40, 206]], t(L.crate, .78)); if (top) for (const x of [96, 156]) ink([[w(x), 44], [w(x), 210]]); else { p.flat([[36, 60], [66, 36], [222, 190], [192, 218]], L.crate); ink([[42, 74], [180, 214]]); ink([[76, 42], [214, 178]]) } ink([[44, 46], [212, 40], [210, 212], [42, 216], [44, 44]]); frame(); dot(24, 26); dot(232, 24); dot(228, 230); dot(26, 232); break;
    case 'Ice': fill(0xb8ecff); flat([[40, 60], [110, 36], [130, 90], [60, 130]], '#fff'); flat([[130, 150], [230, 130], [214, 226], [150, 220]], 0x8fd4f4); ink([[70, 170], [100, 196], [90, 226]], 0x3f9ad0); frame(); break;
    case 'Bounce': fill(0xff4fa0); if (top) { flat([[128, 20], [214, 60], [236, 140], [180, 226], [80, 224], [22, 150], [46, 56]], 0xffd1e6); ink([[126, 24], [206, 50], [234, 126], [200, 204], [120, 232], [48, 200], [22, 124], [56, 46], [126, 24]]); ink([[130, 196], [126, 66]], 0, 4); ink([[74, 122], [126, 64], [182, 118]], 0, 4) } else for (const y of [70, 150, 230]) p.path([[-6, y - 20], [64, y + 14], [128, y - 20], [192, y + 14], [262, y - 20]], 15, 0xffd1e6); frame(); break;
    case 'Volt': fill(0x2b3a88); p.flat([[158, 18], [58, 148], [120, 150], [92, 240], [204, 98], [138, 100]], 0xffe45c); ink([[150, 28], [70, 142], [124, 140], [104, 228], [192, 106], [134, 108], [150, 28]]); frame(); break;
    case 'Crumble': fill(t(L.dirt, 1.25)); flat([[130, 130], [230, 120], [220, 230], [150, 220]], t(L.dirt, 1.05)); ink([[-4, 92], [60, 112], [100, 70], [150, 122], [260, 92]]); ink([[100, 70], [88, -4]]); ink([[150, 122], [140, 186], [172, 260]]); ink([[60, 112], [40, 176], [66, 260]]); frame(); break;
    case 'Scrap': fill(0xffc21a); flat([[20, 130], [130, 100], [170, 230], [40, 236]], 0xe39c12); break;
    case 'Beacon': fill(0x18c8a8); flat([[128, 24], [216, 66], [230, 160], [150, 234], [52, 204], [26, 96]], 0xb8fff0); ink([[120, 28], [210, 60], [228, 150], [160, 226], [64, 212], [24, 120], [60, 46], [120, 28]]); flat([[120, 78], [178, 110], [160, 176], [90, 170], [76, 112]], 0x18c8a8); break;
    case 'Thorn': fill(L.thorn); for (const x of [50, 170]) { down(x, t(L.thorn, .5)); for (const y of [60, 180]) { const k = x > 100 ? 40 : 0; p.flat([[x - 20, y + k + 12], [x + 4, y + k - 34], [x + 18, y + k + 10]], 0xfff1d6); ink([[x - 14, y + k + 8], [w(x), y + k - 28], [x + 16, y + k + 6]]) } } break;
    case 'Trunk': fill(L.trunk); if (top) { for (const r of [100, 58]) { const q = [0, 1, 2, 3, 4, 5, 6].map(i => [128 + Math.cos(i * .9) * w(r, 6), 128 + Math.sin(i * .9) * w(r, 6)]); ink([...q, q[0]]) } dot(128, 128) } else { p.flat([[-8, -8], [70, -8], [60, 264], [-8, 264]], t(L.trunk, .84)); down(66); down(190, t(L.trunk, .55), 12); ink([[116, 90], [134, 72], [150, 96], [136, 124], [118, 108], [116, 90]]) } break;
    case 'Accent': fill(L.accent); flat([[90, 110], [230, 90], [240, 226], [110, 236]], t(L.accent, .86)); break;
    case 'Glass': fill(0x9fdcf2); p.flat([[30, 210], [100, 40], [150, 34], [86, 224]], 0xd6f3fc); frame(); break;
    case 'Ink': fill('#000'); break;
    case 'White': {
      // Half the maps stand on this one, and without anything on it a cloud or a wall looks like its picture is missing.
      const c = L.grime ? 0xece8dc : 0xffffff, a = L.grime ? t(c, .9) : 0xdfeaf6, d = L.grime ? t(c, .74) : 0xb4c9de; fill(c); // The middle stays empty: round clouds are painted with it.
      if (top) { flat([[10, 58], [70, 14], [172, 22], [206, 62], [150, 88], [48, 92]], a); flat([[96, 190], [168, 164], [244, 184], [236, 236], [130, 244]], a); ink([[26, 156], [48, 140], [78, 146]], d) }
      else { flat([[132, 16], [244, 28], [236, 92], [150, 96]], a); flat([[-8, 206], [110, 196], [180, 214], [264, 206], [264, 264], [-8, 264]], a); ink([[34, 150], [80, 144]], d) }
      break
    }
    case 'Dark': fill(L.dark); flat([[20, 30], [150, 20], [130, 130], [30, 150]], t(L.dark, 1.12)); frame(); break;
    case 'Red': case 'Blue': case 'Yellow': { const c = { Red: 0xea3a3a, Blue: 0x3f86f0, Yellow: 0xffc81e }[m]; fill(c); if (top) { ink([[120, 24], [210, 56], [232, 140], [184, 220], [90, 228], [26, 160], [44, 62], [120, 24]]); dot(172, 90) } else { p.flat([[150, -8], [264, -8], [264, 264], [170, 264]], t(c, .84)); across(78); across(180); if (L.grime) flat([[20, 200], [80, 190], [90, 244], [30, 250]], t(c, .66)) } break }
    case 'Pipe': fill(L.pipe); p.flat([[-8, 180], [264, 176], [264, 264], [-8, 264]], t(L.pipe, .74)); down(4, 0, 3); break;
    case 'Gore': fill(0x8c0a14); flat([[20, 30], [130, 20], [150, 110], [50, 130]], 0x5c0710); p.scribble(110, 150, 120, 70, 0xc2202a, 1, 5); dot(60, 200, 0x4a040a); dot(210, 60, 0x4a040a); break;
    case 'Bone': fill(0xf6e8c8); flat([[120, 120], [230, 110], [220, 220], [140, 230]], 0xe6d2a4); ink([[40, 80], [84, 88]], 0xb79a68); ink([[60, 200], [96, 206]], 0xb79a68); break;
    case 'Sign': fill(0x100e14); p.text('SHOP', 128, 96, 82, '#fff', 'Marker', 0, -.05); ink([[52, 182], [120, 190], [198, 180]], 0xffc21a, 4); ink([[164, 150], [202, 180], [168, 216]], 0xffc21a, 4); frame('#fff'); break;
    case 'Glow': fill(id == 'rust' ? 0xff5a48 : 0xfff6c0); p.flat([[26, 88], [226, 78], [230, 168], [30, 176]], '#fff'); break;
    default: fill(0x3a8fe0)
  }
}
export function atlas(cv, id) {
  cv.width = cv.height = 512; const G = cv.getContext('2d');
  MATS.forEach((m, i) => { for (let s = 0; s < 2; s++) { const n = i * 2 + s, g = sheet(64, 64); draw(new Pen(g, n + 3), m, s == 0, LOOK[id], id); G.drawImage(g.canvas, n % 8 * 64, (n >> 3) * 64) } });
}
export function water(cv, c) {
  const g = sheet(128, 128), p = new Pen(g, 5); g.fillStyle = hex(c); g.fillRect(0, 0, 512, 512); p.j = 0;
  const wave = (x, y, l, col) => { const q = [[-l / 2, p.n(-6, 6)], [-l * .15, p.n(-16, -6)], [l * .12, p.n(4, 14)], [l / 2, p.n(-10, 4)]]; for (const ox of [-512, 0, 512]) for (const oy of [-512, 0, 512]) p.ink(q.map(([a, b]) => [x + a + ox, y + b + oy]), col, 2) };
  for (const [x, y, l] of [[90, 60, 120], [330, 120, 190], [180, 250, 90], [440, 300, 110], [70, 390, 170], [300, 450, 130]]) wave(x, y, l, tone(c, .66));
  for (const [x, y, l] of [[230, 40, 80], [460, 190, 110], [60, 200, 90], [270, 350, 150], [400, 420, 60], [170, 490, 70]]) wave(x, y, l, tone(c, 1.5));
  cv.width = cv.height = 128; cv.getContext('2d').drawImage(g.canvas, 0, 0)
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
