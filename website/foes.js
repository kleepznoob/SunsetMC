// The monsters: the drawings of the game on a small canvas each, so every drop of blood has the same square pixels. Pull one and the paper tears.
export const sheet = new Image(), ready = new Promise(r => { sheet.onload = r; }); sheet.src = 'art/foes.webp';
const CELL = 128, still = matchMedia('(prefers-reduced-motion: reduce)').matches;
export const gore = { mode: 'red' };
const COLORS = { red: ['#5a0a10', '#8f1119', '#c3202a', '#e23b3b'], confetti: ['#ffc21a', '#3fa9f5', '#ff5fa8', '#7dea4a', '#ffffff'], off: [] };

// calm, angry, knocked out, eyes shut, empty part under the feet, scrap for tearing it
export const FOES = [
  { id: 'cubey', name: 'Cubey', does: 'Splits in three', calm: [0, 1], mad: [2, 3], out: 4, shut: 5, foot: .19, pay: 30 },
  { id: 'disc', name: 'Disc', does: 'Flies past, then comes back', calm: [6, 7], mad: [8, 9], out: 10, shut: 11, foot: .01, pay: 30 },
  { id: 'toasty', name: 'Toasty', does: 'Shoots toast. Catch it and eat it', calm: [61, 62], mad: [63, 64], out: 65, shut: 66, foot: .02, pay: 30 },
  { id: 'lootie', name: 'Lootie', does: 'Looks like scrap. Steals yours', calm: [72, 73], mad: [70, 71], out: 74, shut: 72, foot: .09, pay: 30 },
  { id: 'marsh', name: 'Marsh', does: 'Spits goo. Bounce on its head', calm: [12, 13], mad: [14, 15], out: 16, shut: 17, foot: .05, pay: 40 },
  { id: 'magno', name: 'Magno', does: 'Pulls you in', calm: [75, 76], mad: [79, 80], out: 81, shut: 82, foot: .09, pay: 40 },
  { id: 'ticky', name: 'Ticky', does: 'Puts you back 3 seconds', calm: [83, 84], mad: [85, 86], out: 87, shut: 88, foot: .03, pay: 40 },
  { id: 'shreddy', name: 'Shreddy', does: 'Digs under you', calm: [36, 37], mad: [38, 39], out: 41, shut: 40, foot: .04, pay: 40 },
  { id: 'bomby', name: 'Bomby', does: 'Throws bombs. Throw them back', calm: [19, 20], mad: [21, 25], out: 23, shut: 24, foot: 0, pay: 60 },
  { id: 'bulby', name: 'Bulby', does: 'Blinds you if you look', calm: [89, 90], mad: [92, 93], out: 94, shut: 95, foot: .05, pay: 60 },
  { id: 'boxy', name: 'Boxy', does: 'Only moves when you do not look', calm: [98, 97], mad: [99, 100], out: 101, shut: 96, foot: .08, pay: 60 },
  { id: 'corrupt', name: 'Corrupt', does: 'Hunts you from behind for an arm', calm: [45, 46], mad: [47, 48], out: 49, shut: 45, foot: 0, pay: 60 }
];

const make = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); x.imageSmoothingEnabled = false; return [c, x]; };
const rnd = (a, b) => a + Math.random() * (b - a), pick = a => a[Math.random() * a.length | 0];

export class Foe {
  /// unit: how many pixels one drawing is wide. The sound is the page's business.
  constructor(button, canvas, foe, unit, sfx) {
    this.b = button; this.c = canvas; this.x = canvas.getContext('2d'); this.unit = unit; this.sfx = sfx; this.t = rnd(0, 9); this.pull = 0; this.want = 0; this.side = 1; this.state = 'idle'; this.bits = []; this.stains = []; this.halves = []; this.back = 1; this.seen = false; this.tick = 0;
    this.W = canvas.width = Math.round(unit * 2.8); this.H = canvas.height = Math.round(unit * 2.25); this.floor = this.H - unit * .24; this.x.imageSmoothingEnabled = false;
    [this.body, this.bx] = make(this.W, this.H); this.h = [make(this.W, this.H), make(this.W, this.H)]; this.be(foe);
    button.addEventListener('pointerdown', e => { if (this.state != 'idle' || e.button) return; this.state = 'held'; this.from = e.clientX; this.moved = 0; const r = canvas.getBoundingClientRect(); this.k = this.W / r.width; this.side = e.clientX < r.left + r.width / 2 ? -1 : 1; this.want = 2; button.setPointerCapture(e.pointerId); sfx('grab'); });
    button.addEventListener('pointermove', e => { if (this.state != 'held') return; const d = e.clientX - this.from; this.moved = Math.max(this.moved, Math.abs(d)); if (Math.abs(d) > 4) this.side = Math.sign(d); const was = this.want; this.want = 2 + Math.abs(d) * this.k; if (was < unit * .22 && this.want >= unit * .22) sfx('stretch'); });
    const drop = tap => { if (this.state != 'held') return; if (tap && this.moved < 6) { this.state = 'auto'; sfx('stretch'); } else { this.state = 'idle'; this.want = 0; } };
    button.addEventListener('pointerup', () => drop(true)); button.addEventListener('pointercancel', () => drop(false));
    button.addEventListener('click', e => { if (e.detail == 0 && this.state == 'idle') { this.state = 'auto'; sfx('stretch'); } });
    button.addEventListener('dragstart', e => e.preventDefault());
  }
  be(foe) { this.foe = foe; this.state = 'idle'; this.pull = this.want = 0; this.back = 0; this.halves = []; this.tear(); }
  /// Where the paper will give way.
  tear() { this.jag = []; for (let y = 0, s = 1; y < this.H + 8; y += rnd(4, 9) * this.unit / 128, s = -s) this.jag.push([this.W / 2 + s * rnd(1, 7) * this.unit / 128, y]); }

  cell(x, c, cx, cy, w, h, a = 0) { x.save(); x.translate(Math.round(cx), Math.round(cy)); if (a) x.rotate(a); x.drawImage(sheet, c % 16 * CELL, (c >> 4) * CELL, CELL, CELL, -w / 2, -h / 2, w, h); x.restore(); }

  /// The whole drawing, standing on the floor.
  paint(x, mood) {
    const f = this.foe, t = still ? 1 : this.t, k = Math.floor(t * 5) & 1, U = this.unit, mad = mood == 'mad', out = mood == 'out', c = out ? f.out : !mad && (t + f.pay) % 4.3 < .16 ? f.shut : (mad ? f.mad : f.calm)[k]; x.clearRect(0, 0, this.W, this.H);
    if (f.id == 'corrupt') return this.corrupt(x, mood, t, k); if (f.id == 'shreddy') return this.worm(x, c, t, out);
    let w = 1, h = 1, a = out ? .16 * Math.sin(t * 7) : .05 * Math.sin(t * (mad ? 19 : 2.6)), up = 0; const hop = Math.abs(Math.sin(t * 3.2));
    if (!out) {
      if (f.id == 'cubey' || f.id == 'bomby') { h = .9 + .14 * hop; w = 1.08 - .12 * hop; up = .1 * hop; } else if (f.id == 'disc' && !mad) w = .5 + .5 * Math.abs(Math.cos(t * .9)); else if (f.id == 'marsh') { const s = .06 * Math.sin(t * 4); w = 1 + s; h = 1 - s; }
      else if (f.id == 'ticky') a = mad ? .13 * Math.sin(t * 46) : .11 * (((t * 2) & 1) * 2 - 1); else if (f.id == 'lootie') { a = .14 * Math.sin(t * 9); up = .06 * Math.abs(Math.sin(t * 9)); } else if (f.id == 'boxy') { a = mad ? a : 0; h = 1; } else { h = 1 + .03 * Math.sin(t * 3); }
    }
    this.cell(x, c, this.W / 2, this.floor - U * (h * (.5 - f.foot) + up), U * w, U * h, a);
  }
  worm(x, c, t, out) {
    const U = this.unit * .86, top = this.floor - U * .47, n = 7, at = i => [this.W / 2 + U * (.17 * i + .06 * Math.sin(t * 3 - i * .8)), top - U * (.34 * Math.sin(i / n * Math.PI * 1.02)) + U * (.03 * i + .03 * Math.sin(t * 5 - i))];
    // It comes out of the floor behind its own head.
    x.save(); x.beginPath(); x.rect(0, 0, this.W, this.floor); x.clip(); for (let i = n; i > 0; i--) { const [a, b] = at(i), s = U * (.72 - .035 * i); this.cell(x, 31, a, b, s * 1.12, s * 1.12); this.cell(x, i % 3 ? 32 : 33, a, b, s, s); } x.restore();
    this.cell(x, c, this.W / 2, top, U, U, out ? .2 * Math.sin(t * 6) : .06 * Math.sin(t * 3));
  }
  corrupt(x, mood, t, k) {
    // The same pieces in the same places as in the game: FoeArt.Corrupt.
    const U = this.unit * .7, out = mood == 'out', mad = mood == 'mad', X = this.W / 2, Y = this.floor - U * (out ? 1.2 : 1.52), breath = .012 * Math.sin(t * 3.1), swing = .09 * Math.sin(t * 1.9), f = Math.floor(t * 9), P = (px, py) => [X + px * U, Y - py * U];
    const put = (c, px, py, w, h, a = 0) => { const [cx, cy] = P(px, py); this.cell(x, c, cx, cy, w * U, h * U, -a); }, burn = mad ? 1.08 : out ? .62 : 1;
    put(57 + f % 4, 0, -.33 + .75 * burn, 1.59, 1.59 * burn);
    const arm = (c, sx, sy, dx, dy) => { const [cx, cy] = P(sx, sy); let ux = -dy, uy = dx; if (uy < 0) { ux = -ux; uy = -uy; } x.save(); x.transform(dx, -dy, -ux, uy, cx, cy); x.drawImage(sheet, c % 16 * CELL, (c >> 4) * CELL, CELL, CELL, 0, -U / 2, U, U); x.restore(); };
    const reach = out ? -.55 : .25 + .1 * Math.sin(t * 2.4), other = out ? -.6 : .25 + .09 * Math.sin(t * 2.1 + 2), dl = [-Math.cos(reach), Math.sin(reach)], dr = [Math.cos(other), Math.sin(other)]; arm(54, -.25, -.49 + breath, ...dl); arm(55, .24, -.5 + breath, ...dr);
    const hang = other - (out ? -.35 : .72) - .16 * Math.sin(t * 3.3), off = .76 + .05 * Math.sin(t * 2.7), ax = .24 + dr[0] * off, ay = -.5 + dr[1] * off + .03 * Math.sin(t * 4.3), dh = [Math.cos(hang), Math.sin(hang)]; arm(56, ax, ay, ...dh);
    for (const [n, px, py, w] of [[1, -.25 + dl[0] * .42, -.49 + dl[1] * .42, .36], [2, ax + dh[0] * .36, ay + dh[1] * .36, .3]]) put(57 + (f + n) % 4, px, py + .16 * burn, w, w * 1.15 * burn);
    if (gore.mode == 'red') put(52 + k, .01 + swing * .9, (out ? -.95 : -1.16) + breath, out ? .85 : .6, out ? .42 : .66, out ? 0 : swing * 1.4);
    put(50 + k, 0, -.7 + breath, 1, 1, swing * .3); put(out ? 49 : (mad ? 47 : 45) + k, 0, -.03 + .02 * Math.sin(t * 3.1 + 1), 1, 1, out ? .3 * Math.sin(t * 6) : -.1 + .06 * Math.sin(t * (mad ? 16 : 2.2)));
  }

  /// Cuts the drawing along the tear into two canvases, with a raw edge on both.
  split() {
    for (const i of [0, 1]) {
      const [, x] = this.h[i]; x.globalCompositeOperation = 'source-over'; x.clearRect(0, 0, this.W, this.H); x.drawImage(this.body, 0, 0); x.globalCompositeOperation = 'destination-in'; x.beginPath(); x.moveTo(i ? this.W : 0, -9); for (const [a, b] of this.jag) x.lineTo(a, b); x.lineTo(i ? this.W : 0, this.H + 9); x.fill();
      x.globalCompositeOperation = 'source-atop'; const line = (c, w) => { x.strokeStyle = c; x.lineWidth = w * this.unit / 128; x.beginPath(); for (const [a, b] of this.jag) x.lineTo(a, b); x.stroke(); };
      if (gore.mode == 'red') { line('#5a0a10', 19); line('#b3131f', 13); line('#ff8d96', 5); } else { line('#c9c2b4', 13); line('#fff', 9); }
    }
  }
  spray(n, x, y, fast) { const c = COLORS[gore.mode], u = this.unit / 128; if (c.length) for (let i = 0; i < n; i++) { const a = rnd(0, 6.3), v = rnd(.2, 1) * fast * u; this.bits.push({ x, y: y + rnd(-34, 34) * u, vx: Math.cos(a) * v, vy: Math.sin(a) * v - 90 * u, s: Math.round(rnd(2, gore.mode == 'red' ? 8 : 6) * u), c: pick(c) }); } }
  half(i, dx, dy, a) { const x = this.x; x.save(); x.translate(Math.round(this.W / 2 + dx), Math.round(this.floor - this.unit * .4 + dy)); x.rotate(a); x.drawImage(this.h[i][0], -this.W / 2, -(this.floor - this.unit * .4)); x.restore(); }

  step(dt) {
    const x = this.x, U = this.unit, u = U / 128, busy = this.state != 'idle' || this.pull > .5 || this.bits.length || this.halves.length || this.back < 1; this.t += dt; if (this.hot && this.state == 'idle') this.t += dt * .4;
    // Nothing going on: it is drawn again ten times a second, which is how it looks in the game too.
    if (!busy && !this.stains.length) { const n = Math.floor(this.t * 14); if (n == this.tick) return; this.tick = n; this.paint(x, this.hot ? 'mad' : 'calm'); return; }
    if (this.state == 'auto') { this.want += dt * U * 2.6; this.side = 1; } this.pull += (this.want - this.pull) * Math.min(1, dt * 22);
    if ((this.state == 'held' || this.state == 'auto') && this.pull > U * .5) this.rip();
    x.clearRect(0, 0, this.W, this.H);
    for (const s of this.stains) { s.life -= dt; x.globalAlpha = Math.min(1, s.life); x.fillStyle = s.c; x.fillRect(s.x, s.y, s.w, s.h); } x.globalAlpha = 1; this.stains = this.stains.filter(s => s.life > 0);
    if (this.state == 'gone') { if ((this.wait -= dt) <= 0) { this.state = 'idle'; this.back = 0; this.pull = this.want = 0; this.tear(); this.sfx('pop'); } }
    else {
      const p = this.pull, mood = p > U * .2 ? 'out' : p > 1 || this.hot ? 'mad' : 'calm';
      if (p < 1) { if (this.back < 1) { this.back = Math.min(1, this.back + dt * 3.4); this.paint(this.bx, mood); const b = this.back, s = still ? 1 : b < .6 ? b / .6 * 1.18 : 1.18 - (b - .6) / .4 * .18; x.save(); x.translate(this.W / 2, this.floor); x.scale(s, s); x.translate(-this.W / 2, -this.floor); x.drawImage(this.body, 0, 0); x.restore(); } else this.paint2(x, mood); }
      else {
        this.paint(this.bx, mood); this.split(); const far = p * .8, near = p * .22, l = this.side < 0 ? -far : -near, r = this.side < 0 ? near : far, shake = Math.min(3, p / U * 5) * (Math.random() - .5) * u; this.half(0, l + shake, 0, -p / U * .16); this.half(1, r - shake, 0, p / U * .16);
        if (gore.mode == 'red') this.strings(l, r, p / U); if (Math.random() < p / U * .9) this.spray(1, this.W / 2 + (l + r) / 2, this.floor - U * .4, 60);
      }
    }
    for (const h of this.halves) { h.vy += 900 * u * dt; h.x += h.vx * dt; h.y += h.vy * dt; h.a += h.va * dt; if (h.y > 0 && h.vy > 0 && !h.hit) { h.hit = 1; h.vy *= -.28; h.vx *= .4; h.va *= .2; h.y = 0; this.spray(5, this.W / 2 + h.x, this.floor, 80); } x.globalAlpha = Math.min(1, (h.life -= dt) * 3); if (h.life > 0) this.half(h.i, h.x, Math.min(h.y, U * .1), h.a); } x.globalAlpha = 1; this.halves = this.halves.filter(h => h.life > 0);
    this.bits = this.bits.filter(b => { b.vy += 700 * u * dt; b.x += b.vx * dt; b.y += b.vy * dt; if (gore.mode == 'confetti') { b.vx *= .97; b.vy = Math.min(b.vy, 90 * u); } x.fillStyle = b.c; x.fillRect(Math.round(b.x), Math.round(b.y), b.s, b.s); const land = this.floor + U * .06; if (b.vy > 0 && b.y > land + (b.s % 3) * 4 * u) { if (this.stains.length < 70) this.stains.push({ x: Math.round(b.x - b.s), y: Math.round(b.y), w: b.s * 3, h: Math.max(1, b.s >> 1), c: b.c, life: 3.2 }); return false; } return b.x > -9 && b.x < this.W + 9; });
    if (this.pop) { const q = this.pop; q.t += dt; x.save(); x.globalAlpha = Math.min(1, (1.5 - q.t) * 3); x.font = `${Math.round(U * .2)}px "Permanent Marker"`; x.textAlign = 'center'; x.lineJoin = 'round'; x.lineWidth = U * .06; const y = this.floor - U * (.95 + .5 * Math.min(1, q.t * 1.4)); x.strokeStyle = '#000'; x.strokeText(q.s, this.W / 2, y); x.fillStyle = '#7dea4a'; x.fillText(q.s, this.W / 2, y); x.restore(); if (q.t > 1.45) this.pop = null; }
  }
  paint2(x, mood) { this.paint(this.bx, mood); x.drawImage(this.body, 0, 0); }
  /// What still holds the two halves together.
  strings(l, r, k) {
    const x = this.x, U = this.unit, u = U / 128; x.lineCap = 'round'; for (let i = 0; i < 4; i++) { if (k > .24 + i * .075) continue; const y = this.floor - U * (.2 + i * .15), a = this.W / 2 + l - 3 * u, b = this.W / 2 + r + 3 * u, sag = (8 + 5 * i) * u + 14 * u * Math.sin(this.t * 9 + i) * k; for (const [c, w] of [['#000', 9], [i & 1 ? '#d9677a' : '#a3121d', 5]]) { x.strokeStyle = c; x.lineWidth = Math.max(1.5, w * u * (1.1 - k * 1.4)); x.beginPath(); x.moveTo(a, y); x.quadraticCurveTo((a + b) / 2, y + sag, b, y); x.stroke(); } }
  }
  rip() {
    const U = this.unit, u = U / 128, l = this.side < 0 ? -this.pull * .8 : -this.pull * .22, r = this.side < 0 ? this.pull * .22 : this.pull * .8; this.state = 'gone'; this.wait = 1.7; this.want = this.pull = 0;
    this.halves = [{ i: 0, x: l, y: 0, vx: -190 * u, vy: -250 * u, a: -.1, va: -3.2, life: 1.5 }, { i: 1, x: r, y: 0, vx: 190 * u, vy: -290 * u, a: .1, va: 3.6, life: 1.5 }]; this.spray(gore.mode == 'red' ? 70 : 60, this.W / 2 + (l + r) / 2, this.floor - U * .42, 330); this.pop = { s: '+' + this.foe.pay + ' SCRAP', t: 0 };
    this.sfx('rip_big'); this.sfx(gore.mode == 'red' ? 'splat' : 'tear'); this.b.dispatchEvent(new CustomEvent('ripped', { bubbles: true }));
  }
}

/// Keeps all of them moving, but only the ones on the screen.
export function run(all) {
  const watch = new IntersectionObserver(es => { for (const e of es) all.find(f => f.c == e.target).seen = e.isIntersecting; }, { rootMargin: '80px' }); for (const f of all) watch.observe(f.c);
  let last = 0; const loop = now => { const dt = Math.min(.05, (now - last) / 1000); last = now; if (!document.hidden) for (const f of all) if (f.seen) f.step(dt); requestAnimationFrame(loop); }; requestAnimationFrame(loop);
}
