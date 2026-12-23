// The look of the whole game: a drawing made with a mouse in a cheap paint program. Hard pixels, flat colours, thick
// black lines from a shaky hand, fills that do not quite sit inside their lines, and a quick scribble for shade.
// Pictures are painted at their real, tiny size. Coordinates are "design units", four to a drawn pixel unless said.
// Used by paint.html, which render.js opens in Chromium.
export function rng(seed) { let s = seed >>> 0 || 1; return () => { s ^= s << 13; s >>>= 0; s ^= s >>> 17; s ^= s << 5; s >>>= 0; return s / 4294967296 } }
export const hex = c => typeof c == 'number' ? '#' + c.toString(16).padStart(6, '0') : c;
const parts = c => { if (typeof c == 'number') return [c >> 16, c >> 8 & 255, c & 255]; if (c[0] == '#') { if (c.length == 4) c = '#' + [...c.slice(1)].map(x => x + x).join(''); const n = parseInt(c.slice(1), 16); return [n >> 16, n >> 8 & 255, n & 255] } return c.match(/[\d.]+/g).map(Number) };
export function tone(c, k) { const f = v => Math.max(0, Math.min(255, Math.round(k < 1 ? v * k : v + (255 - v) * (k - 1)))), [r, g, b] = parts(c); return `rgb(${f(r)},${f(g)},${f(b)})` }
/** A small canvas to draw on in design units. */
export function sheet(w, h, unit = 4) { const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d', { willReadFrequently: true }); g.scale(1 / unit, 1 / unit); return g }

export class Pen {
  constructor(g, seed = 1) {
    this.g = g; this.r = rng(seed * 7919 + 13); this.ink0 = '#000000'; this.w = 9; this.j = 3; this.slip = 6;
    this.l = document.createElement('canvas'); this.l.width = g.canvas.width; this.l.height = g.canvas.height; this.lg = this.l.getContext('2d', { willReadFrequently: true });
  }
  n(a, b) { return a + (b - a) * this.r() }

  /** Everything ends up here: whatever f paints becomes whole pixels of one flat colour. */
  stamp(c, al, f) {
    const g = this.g, l = this.lg, W = this.l.width, H = this.l.height; l.setTransform(1, 0, 0, 1, 0, 0); l.clearRect(0, 0, W, H); l.setTransform(g.getTransform()); l.lineCap = l.lineJoin = 'round'; l.fillStyle = l.strokeStyle = '#000'; f(l);
    const d = l.getImageData(0, 0, W, H), a = d.data, [r, gg, b] = parts(c), A = Math.round(255 * al); for (let i = 0; i < a.length; i += 4) { const on = a[i + 3] > 110; a[i] = r; a[i + 1] = gg; a[i + 2] = b; a[i + 3] = on ? A : 0 }
    l.putImageData(d, 0, 0); g.save(); g.setTransform(1, 0, 0, 1, 0, 0); g.drawImage(this.l, 0, 0); g.restore(); return this;
  }

  /** The pencil tool: one square brush, pulled from point to point, the same for everything. */
  ink(pts, c, size = 3, al = 1) {
    const m = this.g.getTransform(), g = this.lg, W = this.l.width, H = this.l.height, q = pts.map(([x, y]) => [Math.round(x * m.a + m.e), Math.round(y * m.d + m.f)]), o = size - 1 >> 1; g.setTransform(1, 0, 0, 1, 0, 0); g.clearRect(0, 0, W, H); g.fillStyle = hex(c ?? this.ink0);
    if (q.length == 1) q.push(q[0]); for (let i = 1; i < q.length; i++) { let [x, y] = q[i - 1]; const [X, Y] = q[i], dx = Math.abs(X - x), dy = -Math.abs(Y - y), sx = x < X ? 1 : -1, sy = y < Y ? 1 : -1; let e = dx + dy; for (;;) { g.fillRect(x - o, y - o, size, size); if (x == X && y == Y) break; const f = 2 * e; if (f >= dy) { e += dy; x += sx } if (f <= dx) { e += dx; y += sy } } }
    const t = this.g; t.save(); t.setTransform(1, 0, 0, 1, 0, 0); t.globalAlpha = al; t.drawImage(this.l, 0, 0); t.restore(); return this
  }
  /** A flat patch with just these corners. */
  flat(pts, c) { return this.stamp(c, 1, l => { l.beginPath(); pts.forEach(([x, y]) => l.lineTo(x, y)); l.closePath(); l.fill() }) }

  // ------------------------------------------------ paths: soft ones bend through their points, hard ones have corners
  shake(p, e = 1) { return p.map(([x, y]) => [x + this.n(-this.j, this.j) * e, y + this.n(-this.j, this.j) * e]) }
  trace(p, close) {
    const q = this.shake(p), t = new Path2D(); if (close) { const m = (a, b) => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2]; t.moveTo(...m(q[q.length - 1], q[0])); q.forEach((a, i) => t.quadraticCurveTo(...a, ...m(a, q[(i + 1) % q.length]))); t.closePath() }
    else { t.moveTo(...q[0]); for (let i = 1; i < q.length - 1; i++) t.quadraticCurveTo(...q[i], (q[i][0] + q[i + 1][0]) / 2, (q[i][1] + q[i + 1][1]) / 2); t.lineTo(...q[q.length - 1]) } this.t = t; this.q = q; return this
  }
  hard(p, close = true) {
    const t = new Path2D(), n = p.length; for (let i = 0; i < (close ? n : n - 1); i++) { const a = p[i], b = p[(i + 1) % n], k = Math.max(1, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 52)); for (let s = i ? 1 : 0; s <= k; s++) { const e = s == 0 || s == k ? .5 : 1, x = a[0] + (b[0] - a[0]) * s / k + this.n(-this.j, this.j) * e, y = a[1] + (b[1] - a[1]) * s / k + this.n(-this.j, this.j) * e; i + s ? t.lineTo(x, y) : t.moveTo(x, y) } } if (close) t.closePath(); this.t = t; this.q = p; return this
  }
  fill(c, al = 1) { return this.stamp(c, al, l => l.fill(this.t)) }
  line(c, w, al = 1) { return this.stamp(c ?? this.ink0, al, l => { l.lineWidth = w ?? this.w; l.stroke(this.t) }) }
  /** The colour goes on first, with the straight-line tool, in a hurry: fewer corners than the outline and a bit beside it. */
  rough(p, c, few) {
    const s = this.slip, dx = this.n(-1, 1) * s, dy = this.n(-1, 1) * s, step = few && p.length > 11 ? 2 : 1, o = this.r() * step | 0; let cx = 0, cy = 0; p.forEach(q => { cx += q[0] / p.length; cy += q[1] / p.length });
    return this.stamp(c, 1, l => { l.beginPath(); p.forEach(([x, y], i) => { if (i % step != o) return; const g = step == 2 ? 1.04 : 1; l.lineTo(cx + (x - cx) * g + dx + this.n(-s, s) * .6, cy + (y - cy) * g + dy + this.n(-s, s) * .6) }); l.closePath(); l.fill() })
  }
  body(p, c, w, ink, few) { if (c != null) w === 0 ? this.fill(c) : this.rough(p, c, few); if (w !== 0) this.line(ink, w); return this }
  shape(p, c, w, ink) { return this.trace(p, true).body(p, c, w, ink, true) }
  poly(p, c, w, ink) { return this.hard(p).body(p, c, w, ink) }
  rect(x, y, w, h, c, lw) { return this.poly([[x, y], [x + w, y], [x + w, y + h], [x, y + h]], c, lw) }
  round(x, y, w, h, r, c, lw) { return this.shape([[x + r, y], [x + w / 2, y], [x + w - r, y], [x + w, y], [x + w, y + r], [x + w, y + h / 2], [x + w, y + h - r], [x + w, y + h], [x + w - r, y + h], [x + w / 2, y + h], [x + r, y + h], [x, y + h], [x, y + h - r], [x, y + h / 2], [x, y + r], [x, y]], c, lw) }
  oval(x, y, rx, ry, c, lw, rot = 0) { const j0 = this.j, s0 = this.slip, k = Math.min(1, Math.min(rx, ry) / 34); this.j *= k; this.slip *= k; const p = [], n = 14, o = this.r(); for (let i = 0; i < n; i++) { const a = (i + o) * 2 * Math.PI / n, u = Math.cos(a) * rx * 1.026, v = Math.sin(a) * ry * 1.026; p.push([x + u * Math.cos(rot) - v * Math.sin(rot), y + u * Math.sin(rot) + v * Math.cos(rot)]) } this.shape(p, c, lw); this.j = j0; this.slip = s0; return this }
  path(p, w, c, al) { return this.trace(p, false).line(c, w, al) }
  seg(a, b, w, c, al) { return this.hard([a, b], false).line(c, w, al) }
  star(x, y, ro, ri, n, c, lw, rot = -Math.PI / 2) { const p = []; for (let i = 0; i < n * 2; i++) { const a = rot + i * Math.PI / n, r = i % 2 ? ri : ro; p.push([x + Math.cos(a) * r, y + Math.sin(a) * r]) } return this.poly(p, c, lw) }

  /** The only shading there is: back and forth without lifting the mouse. */
  scribble(x, y, w, h, c, al = .35, turns = 6, lw = 5) { const p = [], n = Math.round(turns * 1.7), lean = h * .45; for (let i = 0; i <= n; i++) p.push([x + w * (i + this.n(-.5, .5)) / n + (i % 2 ? lean : 0), y + (i % 2 ? h * this.n(-.05, .25) : h * this.n(.7, 1.05))]); return this.hard(p, false).line(c, lw, al) }
  /** Kept from the brush days: a few marks and no more. */
  brush(x, y, w, h, c, n, len = 60, ang = 0, lw = 8, al = .5) { for (let i = 0; i < Math.ceil(n / 4); i++) { const a = x + this.n(.1, .8) * w, b = y + this.n(.1, .9) * h, l = this.n(.5, 1) * len; this.seg([a, b], [a + Math.cos(ang) * l, b + Math.sin(ang) * l], Math.max(4, lw * .6), c, al) } return this }
  specks(x, y, w, h, c, n, r = 3, al = 1) { for (let i = 0; i < Math.ceil(n / 3); i++) this.dot(x + this.n(0, w), y + this.n(0, h), Math.max(2.2, this.n(.5, 1) * r), c, al); return this }
  dot(x, y, r, c, al = 1) { return this.stamp(c ?? this.ink0, al, l => { l.beginPath(); l.arc(x, y, r, 0, 7); l.fill() }) }
  clip(f) { this.g.save(); this.g.clip(this.t); f(); this.g.restore(); return this }
  dead(x, y, r) { this.seg([x - r, y - r], [x + r, y + r], 9); this.seg([x + r, y - r], [x - r, y + r], 9); return this }
  text(s, x, y, size, c = '#fff', font = 'Marker', out = 0, rot = 0) { const g = this.g; g.save(); g.translate(x, y); g.rotate(rot); const put = (l, k) => { l.font = `${size}px ${font}`; l.textAlign = 'center'; l.textBaseline = 'middle'; if (k) { l.lineWidth = out; l.strokeText(s, 0, 0) } else l.fillText(s, 0, 0) }; if (out) this.stamp(this.ink0, 1, l => put(l, 1)); this.stamp(c, 1, l => put(l, 0)); g.restore(); return this }
}

/** No half-clear pixels, and the colour next door under the clear ones, so nothing gets a pale rim when it is far away. */
export function crisp(g) {
  const { width: W, height: H } = g.canvas, d = g.getImageData(0, 0, W, H), a = d.data; for (let i = 3; i < a.length; i += 4) a[i] = a[i] > 110 ? 255 : 0;
  let on = new Uint8Array(W * H); for (let i = 0; i < W * H; i++) on[i] = a[i * 4 + 3] ? 1 : 0;
  for (let k = 0; k < 8; k++) { const was = on.slice(); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (was[i]) continue; let r = 0, gg = 0, b = 0, n = 0; for (const [u, v] of [[-1, 0], [1, 0], [0, -1], [0, 1]]) { const X = x + u, Y = y + v; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (was[j]) { r += a[j * 4]; gg += a[j * 4 + 1]; b += a[j * 4 + 2]; n++ } } if (n) { a[i * 4] = r / n; a[i * 4 + 1] = gg / n; a[i * 4 + 2] = b / n; on[i] = 1 } } }
  return d
}
/** One PNG byte stream, because a canvas forgets the colour of clear pixels. */
export async function png(d) {
  const W = d.width, H = d.height, raw = new Uint8Array((W * 4 + 1) * H); for (let y = 0; y < H; y++) raw.set(d.data.subarray(y * W * 4, (y + 1) * W * 4), y * (W * 4 + 1) + 1);
  const z = new Uint8Array(await new Response(new Blob([raw]).stream().pipeThrough(new CompressionStream('deflate'))).arrayBuffer()), T = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xEDB88320 ^ n >>> 1 : n >>> 1; return n >>> 0 });
  const crc = b => { let c = ~0 >>> 0; for (const x of b) c = T[(c ^ x) & 255] ^ c >>> 8; return ~c >>> 0 }, chunk = (t, b) => { const o = new Uint8Array(b.length + 12), v = new DataView(o.buffer); v.setUint32(0, b.length); o.set([...t].map(c => c.charCodeAt(0)), 4); o.set(b, 8); v.setUint32(b.length + 8, crc(o.subarray(4, b.length + 8))); return o };
  const h = new Uint8Array(13), v = new DataView(h.buffer); v.setUint32(0, W); v.setUint32(4, H); h.set([8, 6, 0, 0, 0], 8); const all = [new Uint8Array([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', h), chunk('IDAT', z), chunk('IEND', new Uint8Array(0))];
  const s = new Uint8Array(await new Blob(all).arrayBuffer()); let o = ''; for (let i = 0; i < s.length; i += 32768) o += String.fromCharCode(...s.subarray(i, i + 32768)); return 'data:image/png;base64,' + btoa(o)
}
