// The ZURBAX room server. It keeps the list of rooms and hands messages from one player to the others in the same room.
// What is in a message is the game's business: this never looks inside.
//
//   GET /rooms?v=1                         the public rooms, a line each
//   WS  /join?v=1&key=…&room=…             into a room from the list
//   WS  /join?v=1&key=…&code=…&mode=0      the room with this code, or a new private one that then has it
//   WS  /join?v=1&key=…&name=…&mode=0      a new public room
//
// Text is about the room, its words apart by tabs. Bytes are the game:
//   up    again and again: how many it is for (1), who (8 each), how long (2), the message
//   down  again and again: who it is from (8), how long (2), the message
import { DurableObject } from 'cloudflare:workers';

const MOST = 8, MODES = 5, ROOMS = 400;
/** A room that has not said anything for this long is not there any more. One that nobody has reached yet gets less. */
const STALE = 150e3, COMING = 20e3;
/** Somebody whose game has not said "ping" for this long is gone, even if nobody told us. */
const SILENT = 35e3;
/** What one player may send. The game needs a quarter of it. */
const FRAME = 32768, FRAMES = 50, BYTES = 200e3;

const text = (s, most) => String(s ?? '').toUpperCase().replace(/[^ -~]/g, '').trim().slice(0, most);
const number = (s, most) => { const n = Number(s); return Number.isInteger(n) && n >= 0 && n < most ? n : 0; };
const hall = env => env.HALL.get(env.HALL.idFromName('hall'));

export default {
  async fetch(request, env) {
    const url = new URL(request.url), q = url.searchParams, v = number(q.get('v'), 1e6);
    try {
      if (url.pathname == '/rooms') return new Response(await hall(env).list(v), { headers: { 'content-type': 'text/plain; charset=utf-8', 'cache-control': 'no-store' } });
      if (url.pathname != '/join') return new Response('ZURBAX room server\n', { status: url.pathname == '/' ? 200 : 404 });
      if (request.headers.get('upgrade')?.toLowerCase() != 'websocket') return new Response('This is for the game.\n', { status: 426 });
      const key = q.get('key') ?? ''; if (!/^[0-9a-f]{32}$/.test(key)) return refuse('key');
      // Only the game that made up the key can be this number, so nobody can speak for somebody else.
      const me = new DataView(await crypto.subtle.digest('SHA-256', Uint8Array.from(key.match(/../g), h => parseInt(h, 16)))).getBigUint64(0, true);
      const spot = await hall(env).place({ v, room: q.get('room') ?? '', code: text(q.get('code'), 8).replace(/[^A-Z0-9]/g, ''), name: text(q.get('name'), 22), mode: number(q.get('mode'), MODES) });
      if (spot.no) return refuse(spot.no);
      return await env.ROOM.get(env.ROOM.idFromName(spot.id)).fetch(new Request('https://room/?' + new URLSearchParams({ ...spot, me }), request));
    } catch (e) {
      // Mostly: the free part of today is used up. It starts again at midnight UTC.
      console.error(e); return url.pathname == '/join' ? refuse('rest') : new Response('rest\n', { status: 503 });
    }
  }
};

/** Says no in words. A game cannot see why a connection was not made, only that it was not. */
function refuse(why) {
  const [theirs, ours] = Object.values(new WebSocketPair()); ours.accept(); ours.send('no\t' + why); ours.close(1000, why);
  return new Response(null, { status: 101, webSocket: theirs });
}

/** The one list of all rooms. */
export class Hall extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env); this.sql = ctx.storage.sql;
    this.sql.exec('CREATE TABLE IF NOT EXISTS rooms(id TEXT PRIMARY KEY, v INT, name TEXT, code TEXT, private INT, mode INT, playing INT, players INT, max INT, at INT)');
  }

  sweep() { const now = Date.now(); this.sql.exec('DELETE FROM rooms WHERE at < CASE WHEN players > 0 THEN ? ELSE ? END', now - STALE, now - COMING); }

  list(v) {
    return this.sql.exec('SELECT * FROM rooms WHERE v = ? AND private = 0 AND players > 0 AND at > ? ORDER BY players DESC, id LIMIT 60', v, Date.now() - STALE).toArray()
      .map(r => [r.id, r.name, r.code, r.mode, r.playing, r.players, r.max].join('\t') + '\n').join('');
  }

  /** Finds the room somebody asked for, or makes it. One at a time, so two friends with one code end up in one room. */
  place({ v, room, code, name, mode }) {
    this.sweep();
    const found = room ? this.sql.exec('SELECT * FROM rooms WHERE id = ? AND v = ?', room, v).toArray()[0] : code ? this.sql.exec('SELECT * FROM rooms WHERE code = ? AND v = ?', code, v).toArray()[0] : null;
    if (found) return found.players >= found.max ? { no: 'full' } : found;
    if (room) return { no: 'gone' };
    if (code && code.length < 3) return { no: 'code' };
    if (this.sql.exec('SELECT COUNT(*) AS n FROM rooms').one().n >= ROOMS) return { no: 'rest' };
    // Older rooms have lower numbers. Two people alone in two rooms go to the older one.
    let id = Date.now() * 1000; while (this.sql.exec('SELECT 1 FROM rooms WHERE id = ?', String(id)).toArray().length) id++;
    let own = code; while (!own || !code && this.sql.exec('SELECT 1 FROM rooms WHERE code = ?', own).toArray().length) own = Array.from(crypto.getRandomValues(new Uint8Array(5)), b => 'BCDFGHJKLMNPQRSTVWXZ23456789'[b % 28]).join('');
    const made = { id: String(id), v, name: code ? 'ROOM ' + code : name || 'ROOM', code: own, private: code ? 1 : 0, mode, playing: 0, players: 0, max: MOST }; this.told(made); return made;
  }

  /** A room says how it is. */
  told(r) {
    if (r.gone) this.sql.exec('DELETE FROM rooms WHERE id = ?', r.id);
    else this.sql.exec('INSERT OR REPLACE INTO rooms VALUES(?, ?, ?, ?, ?, ?, ?, ?, ?, ?)', r.id, r.v, r.name, r.code, r.private, r.mode, r.playing, r.players, r.max, Date.now());
  }
}

/** One room. It sleeps while nobody says anything, and then costs nothing. */
export class Room extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env); ctx.setWebSocketAutoResponse(new WebSocketRequestResponsePair('ping', 'pong'));
    // Everything it has to know after a nap is written on the lines themselves.
    this.who = new Map(); this.told = 0;
    for (const ws of ctx.getWebSockets()) { const a = ws.readyState == WebSocket.OPEN && ws.deserializeAttachment(); if (a) this.who.set(ws, { ...a, second: 0, frames: 0, bytes: 0 }); }
  }

  /** Everybody, whoever came first in front. That one owns the room. */
  all() { return [...this.who.entries()].sort((a, b) => a[1].n - b[1].n); }

  async fetch(request) {
    const q = Object.fromEntries(new URL(request.url).searchParams), me = BigInt(q.me);
    this.sweep();
    // The same player again, before we noticed that the first line broke.
    for (const [ws, p] of this.who) if (p.me == me) this.drop(ws, 4001, 'again');
    const all = this.all(), first = all[0]?.[1]; if (all.length >= Number(q.max)) return refuse('full');
    const room = first ? first.room : { id: q.id, v: Number(q.v), name: q.name, code: q.code, private: Number(q.private), mode: Number(q.mode), playing: 0, max: Number(q.max) };
    const [theirs, ours] = Object.values(new WebSocketPair()), p = { me, n: all.length ? all[all.length - 1][1].n + 1 : 1, room };
    this.ctx.acceptWebSocket(ours); ours.serializeAttachment(p); this.who.set(ours, { ...p, second: 0, frames: 0, bytes: 0 });
    this.say(ours, ['in', me, room.id, room.name, room.code, room.private, room.mode, room.max].join('\t')); this.changed();
    return new Response(null, { status: 101, webSocket: theirs });
  }

  say(ws, what) { try { ws.send(what); } catch { } }

  /** Tells everybody who is here, and the hall how many. */
  changed() {
    const all = this.all(), line = ['who', all[0]?.[1].me ?? 0, all.map(([, p]) => p.me).join(',')].join('\t'); for (const [ws] of all) this.say(ws, line); this.report();
  }

  report() {
    const all = this.all(); this.told = Date.now(); if (all.length) this.last = all[0][1].room; if (!this.last) return;
    this.ctx.waitUntil(hall(this.env).told(all.length ? { ...this.last, players: all.length } : { id: this.last.id, gone: true }).catch(e => console.error(e)));
  }

  drop(ws, code, why) { const p = this.who.get(ws); if (!p) return false; this.last = p.room; this.who.delete(ws); try { ws.close(code, why); } catch { } return true; }

  sweep() {
    let some = false; const now = Date.now(); this.swept = now;
    for (const ws of [...this.who.keys()]) { const at = this.ctx.getWebSocketAutoResponseTimestamp(ws)?.getTime(), p = this.who.get(ws); if (now - (at ?? (p.since ??= now)) > SILENT) some = this.drop(ws, 4002, 'silent') || some; }
    return some;
  }

  webSocketMessage(ws, data) {
    const p = this.who.get(ws), now = Date.now(); if (!p) return;
    if (now - p.second >= 1000) { p.second = now; p.frames = p.bytes = 0; }
    p.bytes += data.byteLength ?? data.length; if (++p.frames > FRAMES || p.bytes > BYTES || (data.byteLength ?? 0) > FRAME) { if (this.drop(ws, 1008, 'too much')) this.changed(); return; }
    if (now - (this.swept ?? 0) > 10e3 && this.sweep()) this.changed();
    if (typeof data == 'string') {
      const [what, mode, playing] = data.split('\t'); if (what != 'tell' || this.all()[0]?.[0] != ws) return;
      const next = { ...p.room, mode: number(mode, MODES), playing: number(playing, 2) }; if (next.mode == p.room.mode && next.playing == p.room.playing && now - this.told < 45e3) return;
      for (const [w, o] of this.who) { o.room = next; w.serializeAttachment({ me: o.me, n: o.n, room: next }); } this.report(); return;
    }
    this.carry(p.me, data);
  }

  /** One bundle from one player becomes one bundle for each player it is meant for. */
  carry(from, data) {
    const d = new DataView(data), end = data.byteLength, post = new Map(); let at = 0;
    while (at < end) {
      const n = d.getUint8(at), to = at + 1, len = to + n * 8; if (len + 2 > end) return; const size = d.getUint16(len, true); at = len + 2 + size; if (at > end) return;
      for (let i = 0; i < n; i++) { const id = d.getBigUint64(to + i * 8, true); let l = post.get(id); if (!l) post.set(id, l = []); l.push(len, size + 2); }
    }
    const raw = new Uint8Array(data);
    for (const [ws, p] of this.who) {
      const l = post.get(p.me); if (!l || p.me == from) continue; let size = 0; for (let i = 1; i < l.length; i += 2) size += l[i] + 8;
      const out = new Uint8Array(size), o = new DataView(out.buffer); for (let i = 0, k = 0; i < l.length; i += 2) { o.setBigUint64(k, from, true); out.set(raw.subarray(l[i], l[i] + l[i + 1]), k + 8); k += 8 + l[i + 1]; }
      this.say(ws, out);
    }
  }

  webSocketClose(ws) { if (this.drop(ws, 1000, 'bye')) this.changed(); }
  webSocketError(ws) { if (this.drop(ws, 1011, 'broken')) this.changed(); }
}
