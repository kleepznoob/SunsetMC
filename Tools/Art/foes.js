// The enemies, on one sheet of 16 by 8 cells of 128 pixels. The first six are painted over the game maker's own pencil
// lines (lines.js); the other six borrow their eyes from those.
// One brush for every line. The colours are flat patches with few corners that do not care much where the line is.
// Most are there twice, the second time with a less steady hand, so they tremble when the game flips between the two.
// The order of CELLS is the order of the Cut enum in Core/Art/FoeArt.cs.
import { Pen, sheet, crisp } from './draw.js';
import { LINES } from './lines.js';
const BLOOD = 0xa80f1a, MEAT = 0xc8323a, DEEP = 0x4a0a10, BONE = 0xefe6c8, FUR = 0x77698f, SKIN = 0xbfaecb, TOOTH = 0xf4efd8, GREEN = 0x8ccf3f, BOMB = 0x7b7b8d, PINK = 0xf6a5bd, GREY = 0xc9c9c9, RED = 0xe0281c;

/** One of the drawings on its place in a cell. */
class Hand {
  constructor(p, name, at, wild) { this.p = p; this.l = typeof name == 'string' ? LINES[name] : name; this.at = at; this.a = p.r() * 9; this.b = p.r() * 9; this.wild = wild }
  /** Where a point ends up, with the tremble of this time round. */
  to([x, y]) { const [u, v] = this.at(x, y), k = this.wild; return [u + k * Math.sin(v * .021 + this.a) + k * .6 * Math.sin(v * .067 + this.b), v + k * Math.sin(u * .019 + this.b) + k * .6 * Math.sin(u * .073 + this.a)] }
  pts(q) { return (typeof q == 'string' ? this.l[q] : q).map(a => this.to(a)) }
  line(...n) { for (const q of n) this.p.ink(this.pts(q)); return this }
  thin(...n) { for (const q of n) this.p.ink(this.pts(q), 0, 2); return this }
  fill(q, c) { this.p.flat(this.pts(q), c); return this }
  col(q, c, w = 3) { this.p.ink(this.pts(q), c, w); return this }
  /** Back and forth a few times without lifting the brush. */
  scrawl(x, y, w, h, c, al = .4) { this.p.ink(this.pts([[x, y], [x + w, y + h * .1], [x + w * .1, y + h * .45], [x + w * .9, y + h * .6], [x + w * .25, y + h]]), c, 3, al); return this }
  mid(q) { const l = this.l[q]; return [l.reduce((s, a) => s + a[0], 0) / l.length, l.reduce((s, a) => s + a[1], 0) / l.length] }
  /** Two circles, as on paper. */
  eye(s, mood, lid) {
    const o = 'eye' + s, n = 'in' + s, [x, y] = this.mid(n), r = Math.abs(this.l[n].reduce((m, a) => Math.max(m, a[0]), 0) - x);
    this.fill(o, mood == 'shut' ? lid : '#fff'); if (mood == 'red') this.fill(n, RED); this.line(o);
    if (mood == 'shut') this.line([[x - r * 1.1, y - r * .1], [x + r * .2, y + r * .25], [x + r * 1.2, y - r * .1]]); else if (mood == 'dazed') this.line([[x - r, y - r], [x + r * .9, y + r]], [[x + r, y - r * .9], [x - r * .9, y + r * .8]]); else this.line(n); return this
  }
  /** Cross: a line down to the nose, and a tick up. */
  brow(a, b, c) { this.p.ink(this.pts([a, b, c])); return this }
}
/** Somebody else's eyes, moved to where they are needed. */
const eyes = (from, xl, yl, kl, xr, yr, kr) => { const o = {}, L = LINES[from]; for (const [s, x, y, k] of [['L', xl, yl, kl], ['R', xr, yr, kr]]) { const e = L['eye' + s], cx = e.reduce((a, q) => a + q[0], 0) / e.length, cy = e.reduce((a, q) => a + q[1], 0) / e.length; for (const n of ['eye', 'in']) o[n + s] = L[n + s].map(([u, v]) => [x + (u - cx) * k, y + (v - cy) * k]) } return o };
const same = (x, y) => [x, y];
const map = (cx, cy, k, x = 256, y = 256) => (a, b) => [(a - cx) * k + x, (b - cy) * k + y];

function cubey(p, mood, w) {
  const h = new Hand(p, 'cubey', map(423, 336, 1.33), w), A = [357, 221], B = [475, 223], D = [603, 311], M = [502, 312], E = [410, 450], F = [243, 353], G = [510, 441], mix = (a, b, k) => [a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k];
  const paint = [0xf4d03c, 0xffffff, 0xee6f4c, 0x8468d8, 0x3dbfae, 0xf088b4], pick = [[0, 4, 2, 5, 1, 3, 2, 0, 4], [3, 0, 5, 4, 2, 1, 0, 5, 3], [1, 5, 0, 2, 3, 4, 5, 1, 2]];
  [[A, B, D, M], [A, M, E, F], [M, D, G, E]].forEach(([a, b, c, d], f) => { const at = (u, v) => mix(mix(a, b, u), mix(d, c, u), v), x = p.n(-7, 7), y = p.n(-7, 7), t = 1 / 3; for (let i = 0; i < 9; i++) { const u = i % 3 / 3, v = (i / 3 | 0) / 3; h.fill([at(u, v), at(u + t, v), at(u + t, v + t), at(u, v + t)].map(([X, Y]) => [X + x + p.n(-2, 2), Y + y + p.n(-2, 2)]), paint[pick[f][i]]) } });
  h.thin('a1', 'a1b', 'a2', 'b1', 'b1b', 'b2', 'b2b', 'c1', 'd1', 'd2', 't1', 't2', 'u1', 'u2').line('top', 'topright', 'far', 'right', 'right2', 'low', 'lowleft', 'left', 'edge', 'mid');
  const lid = 0xf4d03c; h.eye('L', mood, lid).eye('R', mood, 0xee6f4c); if (mood == 'mad') h.brow([352, 268], [447, 300], [450, 276]).brow([598, 286], [500, 306], [494, 280])
}
function disc(p, mood, w) {
  const h = new Hand(p, 'disc', map(1291, 1131, 1.72), w); h.fill([[1176, 1036], [1236, 986], [1335, 984], [1404, 1032], [1424, 1120], [1404, 1222], [1330, 1266], [1262, 1278], [1190, 1206], [1158, 1130]], 0xd3d7de);
  // The shine, done with four felt tips: top right and lower left, where the pencil has it.
  const rays = (from, to, n, r0, r1, back) => { const c = [0xf088b4, 0xf4d03c, 0x6fd08c, 0x5aaeea]; for (let i = 0; i < n; i++) { const a = from + (to - from) * i / (n - 1), s = r0 * p.n(.95, 1.2), e = r1(a) * p.n(.88, 1); h.col([[1283 + Math.cos(a) * s, 1128 + Math.sin(a) * s], [1283 + Math.cos(a + .015) * e, 1128 + Math.sin(a + .015) * e]], c[(back ? n - 1 - i : i) * 4 / n | 0], 4) } };
  rays(-1.22, -.16, 17, 50, a => 128 - 6 * Math.sin(a), 0); rays(1.76, 2.86, 17, 50, a => 114 + 22 * Math.sin(a), 0);
  h.line('body').eye('L', mood, 0xd3d7de).eye('R', mood, 0xd3d7de).fill('nose', '#fff').line('nose');
  if (mood == 'mad') h.brow([1186, 1030], [1262, 1062], [1266, 1040]).brow([1388, 1048], [1314, 1072], [1306, 1046]).line([[1222, 1206], [1236, 1190], [1262, 1184], [1300, 1186], [1336, 1196]]); else if (mood == 'dazed') h.line([[1222, 1184], [1246, 1198], [1272, 1186], [1300, 1204], [1336, 1190]]); else h.line('mouth')
}
function marsh(p, mood, w) {
  const h = new Hand(p, 'marsh', map(1351, 456, 1.74), w); h.fill([[1208, 376], [1296, 352], [1398, 322], [1430, 372], [1494, 508], [1420, 540], [1258, 568]], PINK).line('cL', 'cT', 'cR', 'cB');
  h.fill([[1272, 340], [1388, 356], [1494, 396], [1456, 580], [1338, 560], [1222, 512]], '#fff');
  if (mood == 'shut') h.line([[1284, 402], [1328, 410]], [[1374, 420], [1420, 424]]); else if (mood == 'dazed') h.line([[1290, 378], [1330, 424]], [[1332, 384], [1286, 416]], [[1380, 398], [1416, 444]], [[1420, 402], [1376, 436]]);
  // Looks at you from the corner of its eye.
  else for (const [e, d, f] of [['eyeL', 'darkL', [[1323, 378], [1344, 379], [1324, 427], [1307, 415]]], ['eyeR', 'darkR', [[1408, 397], [1421, 398], [1415, 447], [1398, 440]]]]) h.fill(f, 0).line(e, d);
  if (mood == 'mad' || mood == 'spit') h.brow([1280, 354], [1346, 370], [1350, 348]).brow([1446, 384], [1384, 384], [1378, 362]);
  h.fill([[1340, 440], [1412, 450], [1410, 512], [1352, 494]], 0xf07f9e).line('nose', 'top', 'right', 'low', 'left');
  if (mood == 'spit') h.fill([[1296, 506], [1322, 494], [1342, 512], [1334, 538], [1304, 540]], DEEP).line([[1296, 506], [1320, 495], [1342, 511], [1335, 537], [1306, 540], [1295, 522], [1296, 506]]); else if (mood == 'mad') h.line([[1268, 520], [1296, 500], [1330, 500], [1366, 522]]); else if (mood == 'dazed') h.line([[1268, 500], [1290, 516], [1312, 502], [1338, 522], [1366, 508]]); else h.line('mouth')
}
function bomby(p, mood, w) {
  const hot = mood == 'hot', open = mood == 'open', c = hot ? RED : BOMB, h = new Hand(p, 'bomby', map(358, 1112, 2, 252, 498), w), m = open ? 'calm' : mood, angry = hot || mood == 'mad';
  if (open) h.fill([[355, 934], [402, 930], [402, 962], [354, 960]], 0).fill([[398, 926], [420, 892], [446, 912], [418, 944]], GREY).line([[401, 948], [398, 930], [424, 893], [448, 909], [420, 944], [402, 934]]);
  h.fill([[288, 980], [340, 944], [402, 948], [452, 992], [446, 1066], [392, 1118], [322, 1120], [268, 1072], [268, 1016]], c); if (!open) h.fill([[354, 930], [402, 932], [406, 956], [352, 960]], GREY).line('cap', 'fuse'); else h.line([[359, 953], [361, 938]], [[398, 952], [397, 938]]);
  h.scrawl(288, 1058, 34, 14, 0).line('lid', 'body').eye('L', m, c).eye('R', m, c); if (angry) h.brow([286, 984], [360, 1012], [362, 986]).brow([450, 990], [380, 1012], [376, 988]);
  if (angry) h.line([[316, 1094], [330, 1080], [346, 1086], [358, 1078], [372, 1092]]); else if (mood == 'dazed') h.line([[318, 1080], [334, 1090], [348, 1078], [366, 1090]]); else h.line('mouth')
}
function mini(p, hot) { const h = new Hand(p, 'bomby', map(358, 1112, 2, 252, 498), 3); h.fill([[282, 984], [346, 942], [420, 956], [454, 1010], [440, 1080], [372, 1122], [300, 1106], [264, 1050]], hot ? RED : BOMB).fill([[354, 930], [402, 932], [406, 956], [352, 960]], GREY).line('cap', 'fuse', 'lid', 'body', [[440, 1032], [446, 1008], [443, 984]]); for (const [x, y] of [[322, 1022], [398, 1026]]) p.ink([h.to([x, y])], hot ? '#fff' : 0, 9); h.line('mouth') }
function goo(p, s) { const h = new Hand(p, 'bomby', (x, y) => [x, y], s ? 9 : 4); h.fill([[96, 270], [150, 130], [300, 104], [424, 220], [400, 372], [240, 420], [120, 372]], PINK).line([[106, 262], [130, 176], [214, 122], [322, 140], [404, 214], [398, 318], [330, 392], [226, 398], [130, 356], [106, 262]]) }

// ------------------------------------------------------------------ Shreddy
const WR = 236;
/** A round slice of worm. The black behind it is a piece of its own, and shows wherever the green does not reach. */
function ring(p, marks) { const o = p.r() * 6.28, q = []; for (let i = 0; i < 10; i++) { const a = o + i * .6283; q.push([256 + Math.cos(a) * WR * p.n(.98, 1.07), 256 + Math.sin(a) * WR * p.n(.98, 1.07)]) } p.flat(q, GREEN); if (marks) { const h = new Hand(p, 'shreddy', map(365, 684, 3.4, 60, 330), 3); h.line('h1', 'h2') } }
function worm(p, wide, mood, w, at = map(552, 552, 3.05, 238, 306)) {
  const chew = mood == 'chew', h = new Hand(p, 'shreddy', at, w), C = [553, 549], mouth = q => q.map(([x, y]) => [C[0] + (x - C[0]) * (wide ? 1.03 : 1), C[1] + (y - C[1]) * (chew ? .5 : wide ? 1.06 : 1)]);
  // Its teeth, twice as long as on paper: from across the map they have to look like teeth.
  const T = h.l.teeth, R = T.map(([x, y]) => Math.hypot(x - C[0], y - C[1])), long = T.map(([x, y], i) => { let m = 0; for (let k = -4; k <= 4; k++) m += R[(i + k + T.length) % T.length] / 9; const f = Math.min(1.06, (m * .93 + (R[i] - m) * 2) / R[i]); return [C[0] + (x - C[0]) * f, C[1] + (y - C[1]) * f] }), jaw = [[494, 509], [485, 526], [483, 552], [490, 580], [510, 599], [548, 607], [588, 603], [614, 582], [624, 548], [628, 517]];
  h.fill([[512, 500], [540, 498], [548, 520], [506, 522]], GREEN).fill([[594, 508], [622, 510], [616, 534], [588, 530]], GREEN).fill([[500, 498], [560, 488], [606, 500], [630, 548], [606, 598], [548, 614], [496, 596], [478, 546]], GREEN);
  h.fill(mouth([[500, 512], [528, 500], [562, 497], [600, 508], [617, 540], [612, 570], [594, 594], [558, 601], [524, 598], [498, 580], [491, 548]]), TOOTH).fill(mouth(long), DEEP); if (!chew) h.fill([[532, 582], [534, 566], [560, 552], [588, 556], [594, 570], [584, 580], [560, 586]], 0xe8707f).thin('tongue', 'hole'); h.thin([...mouth(long), mouth(long)[0]]).line(jaw, [[548, 497], [566, 494], [584, 499]]);
  h.eye('L', chew ? 'calm' : mood, GREEN).eye('R', chew ? 'calm' : mood, GREEN); if (mood == 'mad' || chew) h.brow([502, 468], [548, 484], [550, 470]).brow([632, 484], [586, 496], [584, 480])
}
/** Seen from the side, on its way to the right, the way it is on paper. */
function side(p, wide) { p.flat([[-10, 74], [200, 60], [340, 90], [350, 520], [120, 530], [-10, 520]], GREEN); const h = new Hand(p, 'shreddy', (x, y) => [x, y], 3); h.line([[-8, 88], [90, 78], [200, 84], [300, 112]], [[-8, 500], [110, 508], [230, 498], [330, 470]]).line([[70, 440], [120, 390], [190, 366]], [[78, 446], [150, 410], [214, 404]]); worm(p, wide, wide ? 'mad' : 'calm', 3, (x, y) => [(x - 552) * 1.9 + 352, (y - 552) * 3.05 + 306]) }
function away(p) { const h = new Hand(p, 'shreddy', map(552, 552, 3.05, 238, 306), 3); for (const s of ['eyeL', 'eyeR']) h.fill(s, GREEN).line(s); h.fill([[506, 502], [560, 492], [602, 506], [622, 552], [600, 594], [548, 606], [502, 590], [484, 548]], GREEN).line([[497, 503], [484, 522], [482, 552], [490, 582], [512, 600], [548, 606], [588, 602], [614, 580], [624, 546], [614, 516], [588, 500], [546, 494], [497, 503]]) }
/** Its other end, cut straight. */
function tail(p) { const h = new Hand(p, 'shreddy', (x, y) => [x, y], 3); h.fill([[14, 516], [26, 120], [262, 96], [490, 130], [502, 516]], GREEN).line([[24, 512], [34, 300], [38, 124], [150, 112], [300, 118], [476, 128], [484, 300], [490, 512]], [[40, 128], [120, 190], [250, 214], [380, 192], [474, 132]]) }

// ------------------------------------------------------------------ Corrupt
const bone = (h, a, b) => { h.p.ink(h.pts([a, b]), 0, 9); h.p.ink(h.pts([a, b]), BONE, 4) };
const drips = (h, ...l) => { for (const [x, y, n] of l) h.col([[x, y], [x + (n % 3) - 1, y + n]], BLOOD) };
function head(p, wide, mood, w) {
  const h = new Hand(p, 'corrupt', map(1604, 775, 2.95, 256, 250), w), g = q => q.map(([x, y]) => [x, wide && y > 803 ? y + (y - 803) * .55 : y]);
  h.fill([[1528, 744], [1552, 738], [1556, 796], [1534, 788]], FUR).fill([[1656, 754], [1682, 754], [1684, 798], [1658, 806]], FUR).line('earL', 'earR').fill([[1556, 730], [1602, 712], [1646, 722], [1666, 764], [1660, 808], [1624, 832], [1574, 832], [1546, 800], [1542, 756]], FUR);
  // A piece of the skull is gone.
  h.fill([[1622, 712], [1650, 722], [1666, 752], [1650, 750], [1640, 738], [1628, 740]], DEEP).col([[1630, 722], [1646, 730], [1640, 734], [1656, 742]], MEAT).line([[1620, 724], [1630, 741], [1639, 737], [1648, 752], [1657, 750]]);
  h.line('head', 'cheek', 'jaw', 'jaw2').line([[1659, 797], [1652, 812], [1636, 824]]).scrawl(1596, 776, 18, 8, 0);
  // Ear to ear.
  const low = g(h.l.chin), up = h.l.lip.slice(0, -1); h.fill([...up, ...low.slice().reverse()], DEEP); h.fill([[1550, 790], ...h.l.up, [1652, 797], [1600, 795]], TOOTH).fill([...g(h.l.down), ...low.slice(2, -2).reverse()], TOOTH); h.thin(h.l.up, g(h.l.down)).line(low, 'lip');
  h.eye('L', mood == 'mad' ? 'red' : mood, FUR).eye('R', mood == 'mad' ? 'red' : mood, FUR); if (mood == 'mad') h.brow([1548, 734], [1600, 752], [1602, 736]).brow([1660, 742], [1612, 756], [1608, 740]);
  drips(h, [1652, 754, 22], [1570, 812, wide ? 28 : 13], [1583, 818, 9], [1631, 824, wide ? 24 : 16], [1541, 786, 12])
}
function trunk(p, w) {
  const h = new Hand(p, 'corrupt', map(1607, 829, 3.18, 256, 60), w); h.fill([[1552, 908], [1568, 890], [1650, 890], [1664, 916], [1654, 938], [1636, 920], [1630, 936], [1612, 916], [1598, 954], [1584, 926], [1572, 908], [1562, 924]], MEAT);
  h.fill([[1548, 836], [1582, 822], [1640, 826], [1660, 840], [1668, 908], [1650, 914], [1640, 904], [1630, 920], [1612, 900], [1598, 934], [1586, 898], [1560, 908]], FUR).fill([[1564, 838], [1648, 836], [1650, 898], [1636, 906], [1612, 896], [1600, 916], [1588, 892], [1568, 898]], SKIN);
  // Torn open at the side, and what holds it up shows.
  h.fill([[1606, 850], [1632, 846], [1642, 862], [1640, 892], [1622, 900], [1606, 884], [1612, 868]], DEEP); for (const [a, b, c] of [[[1608, 858], [1624, 854], [1640, 860]], [[1610, 870], [1626, 867], [1638, 873]], [[1608, 884], [1622, 880], [1636, 887]]]) { h.p.ink(h.pts([a, b, c]), 0, 7); h.p.ink(h.pts([a, b, c]), BONE, 3) } h.line([[1604, 851], [1618, 846], [1633, 845], [1643, 861], [1640, 880], [1641, 893], [1622, 901]], [[1604, 851], [1613, 867], [1605, 884], [1613, 896]]);
  h.line('sideL', 'sideR', 'neck', 'shirt', 'rag'); h.col([[1586, 832], [1594, 842], [1602, 834], [1612, 846], [1620, 834]], BLOOD, 4); drips(h, [1597, 946, 9], [1570, 912, 14], [1632, 926, 16], [1652, 926, 12], [1612, 846, 14], [1624, 896, 26])
}
function guts(p, w) { const h = new Hand(p, 'corrupt', (x, y) => [x, y], w * 2.4), soft = q => { for (let k = 0; k < 2; k++) q = [q[0], ...q.slice(1).flatMap((b, i) => { const a = q[i]; return [[a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25], [a[0] * .25 + b[0] * .75, a[1] * .25 + b[1] * .75]] }), q[q.length - 1]]; return q }, tube = q => { q = soft(q); h.p.ink(h.pts(q), 0, 13); h.p.ink(h.pts(q), 0xe0808a, 7) }; bone(h, [262, 10], [250, 150]); tube([[330, 20], [390, 110], [330, 190], [388, 290], [350, 400]]); tube([[190, 20], [130, 100], [180, 190], [300, 150], [330, 230], [210, 280], [140, 260], [150, 370], [240, 390], [270, 470]]); h.fill([[210, 30], [290, 20], [300, 90], [230, 120]], 0x7a1822); drips(h, [346, 410, 70], [268, 480, 24], [146, 372, 90]) }
/** Arms lie on their side, with the shoulder at the left edge and what is up on top. */
function arm(p, which, w) {
  const [a, b] = [[[1566, 858], [1452, 828]], [[1644, 860], [1750, 830]], [[1756, 827], [1868, 882]]][which], L = Math.hypot(b[0] - a[0], b[1] - a[1]), d = [(b[0] - a[0]) / L, (b[1] - a[1]) / L], n = d[0] < 0 ? [-d[1], d[0]] : [d[1], -d[0]], x0 = which == 2 ? 84 : 0;
  const h = new Hand(p, 'corrupt', (x, y) => [x0 + ((x - a[0]) * d[0] + (y - a[1]) * d[1]) * 3.18, 256 - ((x - a[0]) * n[0] + (y - a[1]) * n[1]) * 3.18], w);
  if (which == 0) { bone(h, [1480, 834], [1426, 818]); h.fill([[1492, 812], [1444, 806], [1448, 820], [1438, 828], [1452, 848], [1490, 860]], MEAT).fill([[1572, 830], [1520, 822], [1474, 806], [1480, 824], [1460, 822], [1470, 834], [1450, 838], [1470, 852], [1520, 868], [1570, 884]], FUR).line('aL1', 'aL2', 'aLr').scrawl(1476, 828, 20, 12, BLOOD, 1); drips(h, [1462, 844, 26], [1480, 850, 16], [1452, 836, 12]) }
  else if (which == 1) { bone(h, [1716, 838], [1776, 820]); h.fill([[1730, 812], [1754, 810], [1750, 822], [1762, 830], [1762, 848], [1726, 856]], MEAT).fill([[1640, 832], [1700, 812], [1744, 808], [1736, 820], [1746, 828], [1736, 832], [1748, 842], [1752, 850], [1706, 866], [1640, 884]], FUR).line('aR1', 'aR2', 'aRr').scrawl(1712, 826, 20, 14, BLOOD, 1); drips(h, [1750, 846, 28], [1734, 850, 14], [1744, 830, 34]) }
  else { bone(h, [1790, 842], [1734, 816]); h.fill([[1776, 812], [1752, 806], [1756, 824], [1748, 834], [1752, 852], [1776, 862]], MEAT).fill([[1768, 808], [1820, 834], [1856, 854], [1874, 850], [1878, 874], [1884, 890], [1880, 912], [1856, 906], [1846, 892], [1806, 878], [1762, 850], [1772, 838], [1762, 826]], FUR).line('aO1', 'aO2', 'aOr', 'hand').scrawl(1770, 826, 18, 14, BLOOD, 1); drips(h, [1762, 846, 30], [1774, 850, 14]) }
}
/** The fire of the drawing. Every time round the tips are somewhere else. */
function fire(p, f) {
  const h = new Hand(p, 'corrupt', map(1605, 830, 2, 256, 498), 0), lick = (q, k) => q.map(([x, y], i) => { const u = q[i - 1], v = q[i + 1]; if (!u || !v) return [x, 834]; const tip = y < u[1] && y < v[1]; return [x + p.n(-1, 1) * k * .5, y + (tip ? p.n(-1, .5) : p.n(-.3, .8)) * k] });
  const a = lick(h.l.fire, 9), b = lick(h.l.fire2.filter((_, i) => i != 2 && i != 3), 8), off = (q, x, y) => q.map(([u, v]) => [u + x, Math.min(834, v + y)]); h.fill(off(a, p.n(-5, 5), p.n(-7, 1)), 0xf0541e); h.p.ink(h.pts(a)); h.fill(off(b, p.n(-4, 4), p.n(-5, 2)), 0xfbc02d); h.p.ink(h.pts(b), 0xc9360c)
}

// ------------------------------------------------------------------ the other six
const sliced = (h, x, y, k, c = 0xd9a05a) => { const at = q => q.map(([a, b]) => [x + a * k, y + b * k]); h.fill(at([[-118, 118], [-122, -70], [-70, -118], [84, -124], [128, -60], [112, 122]]), c).line(at([[-104, 108], [-108, -36], [-126, -66], [-100, -104], [-30, -112], [70, -108], [118, -84], [114, -42], [100, -28], [104, 104], [-30, 110], [-104, 108]])) };
function toasty(p, mood, w, pop) {
  const h = new Hand(p, { ...eyes('bomby', 186, 300, 1.45, 336, 306, 1.45) }, same, w); if (pop) { sliced(h, 196, 150, .58); sliced(h, 322, 138, .58) }
  h.fill([[62, 246], [92, 196], [418, 182], [448, 232], [430, 450], [90, 462]], 0x8ecfc0).line([[88, 238], [104, 212], [140, 200], [270, 196], [392, 194], [420, 214], [430, 250], [424, 380], [414, 428], [390, 446], [240, 450], [112, 450], [90, 430], [84, 330], [88, 238]]);
  h.line([[150, 224], [250, 220], [364, 220]]).fill([[424, 268], [470, 262], [472, 292], [426, 296]], GREY).line([[430, 280], [466, 276]], [[466, 254], [470, 300]], [[126, 452], [128, 474], [156, 474]], [[350, 450], [354, 472], [380, 470]]).line([[86, 408], [54, 414], [40, 440], [58, 468], [34, 490]]);
  h.eye('L', mood, 0x8ecfc0).eye('R', mood, 0x8ecfc0); if (mood == 'mad') h.brow([112, 232], [232, 266], [238, 236]).brow([410, 242], [292, 268], [282, 240]);
  if (pop) h.fill([[214, 380], [306, 376], [300, 424], [222, 426]], 0).line([[214, 382], [306, 378], [298, 422], [224, 424], [214, 382]]); else if (mood == 'mad') h.line([[204, 408], [236, 390], [280, 390], [316, 410]]); else if (mood == 'dazed') h.line([[204, 392], [236, 408], [266, 390], [316, 406]]); else h.line([[208, 388], [240, 402], [312, 394]])
}
function toast(p) { const h = new Hand(p, {}, same, 4); sliced(h, 256, 262, 1.5); h.scrawl(200, 190, 110, 70, 0x8a4f1e, .8) }
/** From a distance it is just a nut, like all the others. */
function lootie(p, mood, w) {
  const h = new Hand(p, { ...eyes('disc', 178, 96, 1.2, 330, 92, 1.2) }, same, w), nut = [[136, 118], [262, 104], [388, 122], [444, 256], [380, 398], [250, 410], [128, 396], [76, 262]], hole = [[256, 190], [308, 208], [326, 256], [304, 304], [252, 322], [204, 302], [184, 254], [208, 206]];
  const o = nut.map(([x, y]) => [x + (x < 256 ? -14 : 14), y + p.n(-8, 8)]); if (mood == 'hide') { h.fill(o, 0xffc21a).line([...nut, nut[0]]).fill(hole, 0x5a3a08).line([...hole, hole[0]]).line([[118, 196], [160, 148]]); return }
  const big = hole.map(([x, y]) => [256 + (x - 256) * 1.7, 270 + (y - 256) * (mood == 'run' ? .5 : 1.45)]);
  h.fill([[126, 150], [150, 92], [204, 104], [214, 150]], 0xffc21a).fill([[292, 148], [306, 92], [360, 92], [378, 146]], 0xffc21a).fill(o, 0xffc21a).line([...nut, nut[0]]).fill(big, DEEP); if (mood != 'run' && mood != 'dazed') for (const [a, b, c] of [[[170, 196], [206, 250], [226, 182]], [[232, 178], [262, 236], [290, 180]], [[296, 186], [318, 250], [342, 208]], [[176, 344], [212, 300], [236, 366]], [[250, 368], [276, 306], [304, 360]], [[308, 354], [324, 304], [342, 328]]]) h.fill([a, b, c], TOOTH).thin([a, b, c]);
  h.line([...big, big[0]]).eye('L', mood == 'dazed' ? 'dazed' : 'calm', 0).eye('R', mood == 'dazed' ? 'dazed' : 'calm', 0); if (mood == 'bite') h.brow([112, 40], [214, 66], [218, 40]).brow([398, 36], [298, 64], [290, 40]); if (mood == 'run') h.line([[150, 404], [134, 456], [100, 460]], [[330, 402], [364, 446], [398, 436]])
}
function magno(p, mood, w, on) {
  const h = new Hand(p, { ...eyes('bomby', 160, 262, .98, 360, 258, .98) }, same, w); h.fill([[92, 104], [206, 98], [204, 262], [232, 322], [290, 318], [318, 256], [314, 94], [424, 100], [428, 300], [380, 420], [262, 462], [138, 412], [90, 290]], 0xd8382e).fill([[92, 88], [208, 86], [206, 168], [90, 172]], GREY).fill([[312, 84], [426, 86], [430, 166], [314, 166]], GREY);
  h.line([[104, 96], [98, 250], [118, 350], [178, 424], [262, 446], [346, 422], [402, 348], [418, 250], [410, 92]], [[196, 92], [200, 240], [220, 300], [262, 318], [306, 296], [322, 236], [320, 88]], [[102, 98], [198, 94]], [[318, 90], [412, 94]], [[100, 164], [198, 160]], [[320, 158], [414, 164]]);
  h.eye('L', mood, 0xd8382e).eye('R', mood, 0xd8382e); if (mood == 'mad') h.brow([108, 206], [204, 232], [210, 206]).brow([414, 200], [318, 230], [310, 204]);
  if (mood == 'dazed') h.line([[204, 372], [236, 388], [268, 368], [312, 384]]); else if (mood == 'mad') h.line([[206, 392], [240, 374], [280, 374], [314, 390]]); else h.line([[204, 366], [236, 384], [312, 376]]);
  if (on) for (const [x, s] of [[126, 1], [344, -1]]) h.col([[x, 76], [x + 20 * s, 50], [x + 4 * s, 40], [x + 30 * s, 8]], 0, 5).col([[x, 76], [x + 20 * s, 50], [x + 4 * s, 40], [x + 30 * s, 8]], 0xffe45c, 3).col([[x + 54, 78], [x + 40, 48], [x + 58, 38], [x + 46, 12]], 0, 5).col([[x + 54, 78], [x + 40, 48], [x + 58, 38], [x + 46, 12]], 0xffe45c, 3)
}
function ticky(p, mood, w, ring) {
  const face = LINES.disc.body.map(([x, y]) => [256 + (x - 1291) * 1.36, 296 + (y - 1131) * 1.28]), k = ring || 0, h = new Hand(p, { ...eyes('disc', 186, 268, 1.12, 326, 274, 1.12), face }, same, w);
  h.line([[150, 430], [112, 486]], [[356, 432], [398, 484]]); for (const [x, s] of [[142, -1], [370, 1]]) h.fill([[x - 66, 138 + k * s * 8], [x - 40, 70 + k * s * 8], [x + 34, 66 - k * s * 8], [x + 66, 130 - k * s * 8]], 0xf4c430).line([[x - 58, 132 + k * s * 8], [x - 44, 86 + k * s * 8], [x, 70], [x + 42, 84 - k * s * 8], [x + 56, 128 - k * s * 8], [x - 58, 132 + k * s * 8]]);
  h.line([[256, 116], [256 + k * 26, 62]]).fill([[236 + k * 26, 40], [282 + k * 26, 38], [280 + k * 26, 72], [238 + k * 26, 72]], 0);
  h.fill([[92, 200], [190, 100], [330, 104], [428, 206], [424, 384], [326, 470], [176, 468], [86, 380]], 0xd8382e).fill([[118, 220], [206, 138], [320, 140], [398, 226], [394, 368], [306, 440], [198, 436], [114, 358]], 0xfbf3dc).line([...face, face[0]]);
  h.line([[258, 146], [258, 166]], [[384, 300], [364, 300]], [[254, 440], [254, 420]], [[128, 296], [148, 296]]).eye('L', mood, 0xfbf3dc).eye('R', mood, 0xfbf3dc); if (mood == 'mad') h.brow([128, 200], [232, 236], [238, 208]).brow([392, 206], [290, 238], [282, 212]);
  if (ring) h.fill([[212, 356], [250, 342], [300, 354], [304, 394], [258, 412], [216, 396]], DEEP).line([[212, 358], [252, 344], [300, 356], [302, 392], [258, 410], [218, 394], [212, 358]]); else if (mood == 'dazed') h.line([[204, 380], [236, 396], [268, 376], [310, 392]]); else h.line([[256, 330], [256, 388], [312, 372]])
}
function bulby(p, mood, w, lit) {
  const glass = lit ? 0xffe45c : 0xcfe0ea, h = new Hand(p, { ...eyes('bomby', 188, 196, 1.45, 330, 200, 1.45) }, same, w);
  if (lit == 2) for (const [a, b, c, d] of [[70, 90, 22, 50], [440, 84, 488, 40], [46, 214, 4, 220], [468, 210, 508, 208], [92, 330, 50, 366], [424, 326, 464, 362], [256, 26, 254, 2]]) h.line([[a, b], [c, d]]);
  h.fill([[70, 200], [116, 74], [256, 26], [404, 74], [446, 204], [388, 318], [330, 372], [184, 374], [122, 318]], glass).fill([[182, 366], [336, 362], [326, 452], [272, 486], [240, 486], [192, 452]], GREY);
  h.line([[192, 370], [178, 336], [122, 288], [92, 214], [106, 126], [170, 62], [258, 44], [346, 64], [410, 128], [424, 214], [392, 290], [336, 338], [324, 368]], [[186, 374], [330, 368]], [[190, 404], [328, 396]], [[196, 432], [324, 424]], [[190, 374], [198, 446], [240, 478], [272, 478], [318, 442], [328, 370]]);
  h.eye('L', mood, glass).eye('R', mood, glass); if (mood == 'mad') h.brow([112, 122], [236, 158], [240, 130]).brow([408, 126], [286, 160], [278, 134]);
  if (mood == 'dazed') h.line([[212, 306], [240, 290], [268, 310], [300, 294]]); else h.line([[204, 300], [222, 316], [236, 290], [254, 318], [270, 290], [288, 314], [306, 296]])
}
function boxy(p, mood, w) {
  const open = mood == 'mad', h = new Hand(p, { ...eyes('bomby', 206, open ? 196 : 236, open ? 1.35 : .95, 330, open ? 200 : 240, open ? 1.35 : .95) }, same, w), c = 0xc8955a, d = 0xa87440;
  if (open) h.fill([[78, 214], [40, 110], [150, 60], [196, 180]], d).fill([[320, 176], [366, 50], [480, 96], [436, 214]], d).fill([[88, 170], [430, 160], [436, 280], [92, 286]], DEEP).line([[84, 210], [52, 116], [146, 74], [186, 176]], [[326, 172], [368, 64], [468, 104], [430, 204]]);
  else { h.fill([[60, 190], [128, 112], [398, 104], [452, 178], [440, 212], [70, 220]], d).line([[78, 200], [138, 124], [392, 116], [436, 188]], [[256, 122], [258, 196]]) }
  if (open) { h.eye('L', 'calm', c).eye('R', 'calm', c).brow([124, 128], [250, 166], [254, 138]).brow([414, 130], [290, 168], [282, 142]) }
  h.fill([[66, 262], [88, 196], [436, 190], [454, 240], [440, 462], [80, 470]].map(([x, y]) => [x, open && y < 270 ? y + 74 : y]), c);
  if (open) { const t = [[84, 286], [112, 344], [146, 280], [180, 346], [214, 280], [250, 350], [284, 278], [318, 344], [350, 278], [384, 340], [410, 276], [432, 330], [436, 272]]; h.fill([...t, [434, 256], [84, 264]], TOOTH).line(t, [[84, 286], [80, 452], [430, 446], [436, 272]], [[84, 286], [90, 262], [430, 254], [436, 272]]) }
  else { h.line([[78, 200], [80, 452], [430, 446], [438, 188], [78, 200]]).fill([[142, 216], [398, 210], [396, 266], [146, 270]], 0).line([[142, 216], [396, 210], [396, 264], [146, 268], [142, 216]]); if (mood == 'dazed') h.col([[186, 226], [222, 258]], '#fff').col([[222, 226], [186, 258]], '#fff').col([[312, 222], [346, 256]], '#fff').col([[346, 224], [312, 256]], '#fff'); else if (mood == 'peek') { h.fill('eyeL', '#fff').fill('eyeR', '#fff').line('eyeL', 'inL', 'eyeR', 'inR') } h.line([[318, 330], [316, 398]], [[298, 352], [317, 328], [338, 350]], [[372, 326], [370, 396]], [[352, 348], [371, 324], [392, 346]]) }
}

const CELLS = [
  p => cubey(p, 'calm', 0), p => cubey(p, 'calm', 4), p => cubey(p, 'mad', 0), p => cubey(p, 'mad', 5), p => cubey(p, 'dazed', 3), p => cubey(p, 'shut', 2), p => disc(p, 'calm', 0), p => disc(p, 'calm', 4),
  p => disc(p, 'mad', 0), p => disc(p, 'mad', 5), p => disc(p, 'dazed', 3), p => disc(p, 'shut', 2), p => marsh(p, 'calm', 0), p => marsh(p, 'calm', 4), p => marsh(p, 'mad', 0), p => marsh(p, 'mad', 5),
  p => marsh(p, 'dazed', 3), p => marsh(p, 'shut', 2), p => marsh(p, 'spit', 2), p => bomby(p, 'calm', 0), p => bomby(p, 'calm', 4), p => bomby(p, 'mad', 0), p => bomby(p, 'mad', 5), p => bomby(p, 'dazed', 3),
  p => bomby(p, 'shut', 2), p => bomby(p, 'hot', 3), p => bomby(p, 'open', 2), p => mini(p, 0), p => mini(p, 1), p => goo(p, 0), p => goo(p, 1), p => p.dot(256, 256, WR + 14, '#000'),
  p => ring(p, 0), p => ring(p, 1), p => ring(p, 0), p => tail(p), p => worm(p, 0, 'calm', 0), p => worm(p, 0, 'calm', 4), p => worm(p, 1, 'mad', 0), p => worm(p, 1, 'mad', 5),
  p => worm(p, 0, 'chew', 3), p => worm(p, 0, 'dazed', 3), p => side(p, 0), p => side(p, 1), p => away(p), p => head(p, 0, 'calm', 0), p => head(p, 0, 'calm', 4), p => head(p, 1, 'mad', 0),
  p => head(p, 1, 'mad', 5), p => head(p, 0, 'dazed', 3), p => trunk(p, 0), p => trunk(p, 4), p => guts(p, 1), p => guts(p, 4), p => arm(p, 0, 2), p => arm(p, 1, 2),
  p => arm(p, 2, 2), p => fire(p, 0), p => fire(p, 1), p => fire(p, 2), p => fire(p, 3), p => toasty(p, 'calm', 0), p => toasty(p, 'calm', 4), p => toasty(p, 'mad', 2),
  p => toasty(p, 'mad', 5), p => toasty(p, 'dazed', 3), p => toasty(p, 'shut', 2), p => toasty(p, 'calm', 2, 1), p => toast(p), p => lootie(p, 'hide', 1), p => lootie(p, 'bite', 1), p => lootie(p, 'bite', 5),
  p => lootie(p, 'run', 1), p => lootie(p, 'run', 5), p => lootie(p, 'dazed', 3), p => magno(p, 'calm', 0), p => magno(p, 'calm', 4), p => magno(p, 'mad', 1), p => magno(p, 'mad', 5), p => magno(p, 'mad', 1, 1),
  p => magno(p, 'mad', 6, 1), p => magno(p, 'dazed', 3), p => magno(p, 'shut', 2), p => ticky(p, 'calm', 0), p => ticky(p, 'calm', 4), p => ticky(p, 'mad', 3, 1), p => ticky(p, 'mad', 6, -1), p => ticky(p, 'dazed', 3),
  p => ticky(p, 'shut', 2), p => bulby(p, 'calm', 0), p => bulby(p, 'calm', 4), p => bulby(p, 'mad', 2), p => bulby(p, 'mad', 4, 1), p => bulby(p, 'mad', 5, 2), p => bulby(p, 'dazed', 3), p => bulby(p, 'shut', 2),
  p => boxy(p, 'still', 1), p => boxy(p, 'peek', 1), p => boxy(p, 'peek', 4), p => boxy(p, 'mad', 1), p => boxy(p, 'mad', 5), p => boxy(p, 'dazed', 3)
];
/** The pictures on the cards in the shop. */
export const FACES = { cubey: [0], disc: [6], shreddy: [36], marsh: [12], bomby: [19], corrupt: [57, 45], toasty: [61], lootie: [70], magno: [75], ticky: [84], bulby: [90], boxy: [99] };
export function face(cv, k) { const G = sheet(128, 128, 1); for (const i of FACES[k]) { const g = sheet(128, 128); CELLS[i](new Pen(g, i + 40)); G.drawImage(g.canvas, 0, k == 'corrupt' && i == 45 ? 14 : k == 'toasty' ? -17 : 0) } cv.width = cv.height = 128; cv.raw = crisp(G) }
export function foes(cv) {
  const G = sheet(2048, 1024, 1); CELLS.forEach((f, i) => { const g = sheet(128, 128), p = new Pen(g, i + 40); f(p); G.putImageData(crisp(g), i % 16 * 128, (i >> 4) * 128) }); cv.width = 2048; cv.height = 1024; cv.raw = G.getImageData(0, 0, 2048, 1024)
}
