// Hand-drawn look for everything that is not gore: thick wobbly ink, flat bright colour, a few brush marks.
// Used by paint.html, which render.js opens in Chromium.
export function rng(seed) { let s = seed >>> 0 || 1; return () => { s ^= s << 13; s >>>= 0; s ^= s >>> 17; s ^= s << 5; s >>>= 0; return s / 4294967296 } }
export const hex = c => typeof c == 'number' ? '#' + c.toString(16).padStart(6, '0') : c;
export function tone(c, k) { const n = typeof c == 'number' ? c : parseInt(c.slice(1), 16); const f = v => Math.max(0, Math.min(255, Math.round(k < 1 ? v * k : v + (255 - v) * (k - 1)))); return `rgb(${f(n >> 16)},${f(n >> 8 & 255)},${f(n & 255)})` }
export class Pen {
  constructor(g, seed = 1) { this.g = g; this.r = rng(seed * 7919 + 13); g.lineCap = g.lineJoin = 'round'; this.ink = '#120e14'; this.w = 7; this.j = 1.6 }
  n(a, b) { return a + (b - a) * this.r() }
  // points -> smooth wobbly path
  trace(p, close) { const g = this.g, q = p.map(([x, y]) => [x + this.n(-this.j, this.j), y + this.n(-this.j, this.j)]); g.beginPath(); if (close) { const m = (a, b) => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2]; const s = m(q[q.length - 1], q[0]); g.moveTo(...s); q.forEach((a, i) => g.quadraticCurveTo(...a, ...m(a, q[(i + 1) % q.length]))); g.closePath() } else { g.moveTo(...q[0]); for (let i = 1; i < q.length; i++) { if (i == q.length - 1) g.lineTo(...q[i]); else { g.quadraticCurveTo(...q[i], (q[i][0] + q[i + 1][0]) / 2, (q[i][1] + q[i + 1][1]) / 2) } } } }
  // hard-cornered shape whose edges still wobble
  hard(p, close = true) { const g = this.g; g.beginPath(); const n = p.length; for (let i = 0; i < (close ? n : n - 1); i++) { const a = p[i], b = p[(i + 1) % n], k = Math.max(1, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 34)); for (let t = i ? 1 : 0; t <= k; t++) { const e = t == 0 || t == k ? .5 : 1; const x = a[0] + (b[0] - a[0]) * t / k + this.n(-this.j, this.j) * e, y = a[1] + (b[1] - a[1]) * t / k + this.n(-this.j, this.j) * e; i == 0 && t == 0 ? g.moveTo(x, y) : g.lineTo(x, y) } } if (close) g.closePath() }
  fill(c) { this.g.fillStyle = hex(c); this.g.fill(); return this }
  line(c, w) { this.g.strokeStyle = hex(c ?? this.ink); this.g.lineWidth = w ?? this.w; this.g.stroke(); return this }
  shape(p, c, w) { this.trace(p, true); if (c != null) this.fill(c); if (w !== 0) this.line(null, w); return this }
  poly(p, c, w, ink) { this.hard(p); if (c != null) this.fill(c); if (w !== 0) this.line(ink, w); return this }
  rect(x, y, w, h, c, lw) { return this.poly([[x, y], [x + w, y], [x + w, y + h], [x, y + h]], c, lw) }
  round(x, y, w, h, r, c, lw) { return this.shape([[x + r, y], [x + w / 2, y], [x + w - r, y], [x + w, y], [x + w, y + r], [x + w, y + h / 2], [x + w, y + h - r], [x + w, y + h], [x + w - r, y + h], [x + w / 2, y + h], [x + r, y + h], [x, y + h], [x, y + h - r], [x, y + h / 2], [x, y + r], [x, y]], c, lw) }
  oval(x, y, rx, ry, c, lw, rot = 0) { const j0 = this.j; this.j *= Math.min(1, Math.min(rx, ry) / 34); const p = [], n = 14; for (let i = 0; i < n; i++) { const a = i * 2 * Math.PI / n, u = Math.cos(a) * rx * 1.026, v = Math.sin(a) * ry * 1.026; p.push([x + u * Math.cos(rot) - v * Math.sin(rot), y + u * Math.sin(rot) + v * Math.cos(rot)]) } this.shape(p, c, lw); this.j = j0; return this }
  path(p, w, c) { this.trace(p, false); return this.line(c, w) }
  seg(a, b, w, c) { this.hard([a, b], false); return this.line(c, w) }
  star(x, y, ro, ri, n, c, lw, rot = -Math.PI / 2) { const p = []; for (let i = 0; i < n * 2; i++) { const a = rot + i * Math.PI / n, r = i % 2 ? ri : ro; p.push([x + Math.cos(a) * r, y + Math.sin(a) * r]) } return this.poly(p, c, lw) }
  // brush marks inside whatever is clipped
  brush(x, y, w, h, c, n, len = 60, ang = 0, lw = 8, al = .5) { const g = this.g; g.save(); g.globalAlpha = al; for (let i = 0; i < n; i++) { const a = x + this.n(0, w), b = y + this.n(0, h), l = this.n(.4, 1) * len, q = ang + this.n(-.18, .18); this.path([[a, b], [a + Math.cos(q) * l / 2, b + Math.sin(q) * l / 2 + this.n(-4, 4)], [a + Math.cos(q) * l, b + Math.sin(q) * l]], this.n(.4, 1) * lw, c) } g.restore() }
  specks(x, y, w, h, c, n, r = 3, al = 1) { const g = this.g; g.save(); g.globalAlpha = al; g.fillStyle = hex(c); for (let i = 0; i < n; i++) { g.beginPath(); g.ellipse(x + this.n(0, w), y + this.n(0, h), this.n(.4, 1) * r, this.n(.3, .8) * r, this.n(0, 3), 0, 7); g.fill() } g.restore() }
  clip(f) { this.g.save(); this.g.clip(); f(); this.g.restore(); return this }
  eye(x, y, r, px = 0, py = 0, k = .38, w) { this.oval(x, y, r, r * 1.12, '#fff', w ?? 6); this.oval(x + px * r * .45, y + py * r * .45, r * k, r * k * 1.15, this.ink, 0); return this }
  dead(x, y, r) { this.seg([x - r, y - r], [x + r, y + r], 9); this.seg([x + r, y - r], [x - r, y + r], 9); return this }
  text(s, x, y, size, c = '#fff', font = 'Marker', out = 0, rot = 0) { const g = this.g; g.save(); g.translate(x, y); g.rotate(rot); g.font = `${size}px ${font}`; g.textAlign = 'center'; g.textBaseline = 'middle'; if (out) { g.strokeStyle = this.ink; g.lineWidth = out; g.strokeText(s, 0, 0) } g.fillStyle = hex(c); g.fillText(s, 0, 0); g.restore() }
}
