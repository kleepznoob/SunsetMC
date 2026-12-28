// npm test: starts the server on this computer, the way Cloudflare runs it, and plays a few players.
import { spawn } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { rmSync } from 'node:fs';
import assert from 'node:assert/strict';

const PORT = 8797, HERE = `127.0.0.1:${PORT}`, wait = ms => new Promise(r => setTimeout(r, ms));
rmSync('.wrangler/test', { recursive: true, force: true });
const dev = spawn('node_modules/.bin/wrangler', ['dev', '--port', PORT, '--persist-to', '.wrangler/test', '--show-interactive-dev-session=false'], { stdio: ['ignore', 'pipe', 'pipe'], detached: true, env: { ...process.env, WRANGLER_SEND_METRICS: 'false', CI: '1' } });
let log = ''; for (const s of [dev.stdout, dev.stderr]) s.on('data', d => { log += d; });

class Player {
  constructor(ask, key = randomBytes(16).toString('hex'), v = 1) {
    this.key = key; this.said = []; this.got = []; this.ws = new WebSocket(`ws://${HERE}/join?` + new URLSearchParams({ v, key, ...ask })); this.ws.binaryType = 'arraybuffer';
    this.open = new Promise(r => { this.ws.onmessage = e => { if (typeof e.data == 'string') { this.said.push(e.data.split('\t')); r(); } else this.read(new DataView(e.data)); }; });
    this.ws.onclose = e => { this.closed = e.code; };
  }
  read(d) { for (let at = 0; at < d.byteLength;) { const from = d.getBigUint64(at, true), n = d.getUint16(at + 8, true); this.got.push([from, Buffer.from(d.buffer, at + 10, n).toString()]); at += 10 + n; } }
  last(what) { return this.said.findLast(s => s[0] == what); }
  get me() { return BigInt(this.last('in')[1]); } get room() { return this.last('in')[2]; } get no() { return this.last('no')?.[1]; } get owner() { return BigInt(this.last('who')[1]); } get who() { return this.last('who')[2].split(',').map(BigInt); }
  send(...bits) { this.ws.send(Buffer.concat(bits.map(([to, s]) => { const b = Buffer.alloc(3 + to.length * 8 + s.length); b[0] = to.length; to.forEach((id, i) => b.writeBigUInt64LE(id, 1 + i * 8)); b.writeUInt16LE(s.length, 1 + to.length * 8); b.write(s, 3 + to.length * 8); return b; }))); }
}
const come = async (...a) => { const p = new Player(...a); await Promise.race([p.open, wait(4000).then(() => { throw new Error('no answer'); })]); return p; };
const rooms = async (v = 1) => (await (await fetch(`http://${HERE}/rooms?v=${v}`)).text()).split('\n').filter(Boolean).map(l => l.split('\t'));

let bad = 0; const test = async (name, f) => { try { await f(); console.log('ok    ' + name); } catch (e) { bad++; console.log('FAIL  ' + name + '\n      ' + (e.stack || e)); } };
try {
  for (let i = 0; ; i++) { try { if ((await fetch(`http://${HERE}/`)).ok) break; } catch { } if (i > 120) throw new Error('did not start\n' + log); await wait(250); }

  await test('a room is on the list while somebody is in it', async () => {
    assert.deepEqual(await rooms(), []); const a = await come({ name: "bob's room\t!", mode: 2 }); await wait(150);
    const [r] = await rooms(); assert.deepEqual(r.slice(1, 2).concat(r.slice(3)), ["BOB'S ROOM!", '2', '0', '1', '8']); assert.match(r[2], /^[A-Z0-9]{5}$/); assert.equal(r[0], a.room); assert.equal(a.owner, a.me);
    assert.deepEqual(await rooms(2), [], 'another version does not see it'); assert.equal((await come({ room: a.room }, undefined, 2)).no, 'gone');
    a.ws.send('tell\t4\t1'); await wait(150); assert.deepEqual((await rooms())[0].slice(3, 5), ['4', '1']); a.ws.close(); await wait(300); assert.deepEqual(await rooms(), []); assert.equal((await come({ room: a.room })).no, 'gone');
  });

  await test('messages reach only who they are for, and say who really sent them', async () => {
    const a = await come({ name: 'a', mode: 0 }), b = await come({ room: a.room }), c = await come({ room: a.room }); await wait(100);
    assert.deepEqual(a.who, [a.me, b.me, c.me]); assert.deepEqual(c.who, a.who);
    a.send([[b.me, c.me], 'both'], [[c.me], 'only c'], [[b.me], ''], [[a.me], 'myself'], [[77n], 'nobody']); await wait(150);
    assert.deepEqual(b.got, [[a.me, 'both'], [a.me, '']]); assert.deepEqual(c.got, [[a.me, 'both'], [a.me, 'only c']]); assert.deepEqual(a.got, []);
    // Broken bundles change nothing.
    a.ws.send(new Uint8Array([200, 1, 2])); a.ws.send(new Uint8Array([0, 255, 255])); a.ws.send(new Uint8Array(0)); a.send([[b.me], 'still here']); await wait(150); assert.equal(b.got.at(-1)[1], 'still here');
    // The room has somebody else to look after it when the first one leaves, and only that one can say what is played.
    a.ws.close(); await wait(200); assert.equal(b.owner, b.me); assert.deepEqual(b.who, [b.me, c.me]); c.ws.send('tell\t3\t1'); await wait(100); assert.equal((await rooms())[0][3], '0');
    b.ws.send('tell\t1\t0'); await wait(100); assert.equal((await rooms())[0][3], '1'); b.ws.close(); c.ws.close(); await wait(200);
  });

  await test('two friends with the same code at the same moment end up in one private room', async () => {
    const all = await Promise.all([1, 2, 3].map(() => come({ code: 'ape77', mode: 1 }))); await wait(150); assert.equal(new Set(all.map(p => p.room)).size, 1); assert.equal(all[0].last('in')[4], 'APE77'); assert.equal(all[0].last('in')[5], '1');
    assert.equal(all[0].who.length, 3); assert.deepEqual(await rooms(), []); assert.equal((await come({ code: 'a', mode: 0 })).no, 'code'); all.forEach(p => p.ws.close()); await wait(200);
  });

  await test('eight fit, the ninth hears that it is full', async () => {
    const a = await come({ name: 'full', mode: 0 }), rest = await Promise.all(Array.from({ length: 9 }, () => come({ room: a.room }))); const inn = rest.filter(p => !p.no); assert.equal(inn.length, 7); assert.ok(rest.filter(p => p.no).every(p => p.no == 'full')); await wait(150);
    assert.equal((await rooms())[0][5], '8'); inn[0].ws.close(); await wait(200); const late = await come({ room: a.room }); assert.equal(late.no, undefined); [a, late, ...inn].forEach(p => p.ws.close()); await wait(200);
  });

  await test('the same game again takes the place of its broken line', async () => {
    const a = await come({ name: 'x', mode: 0 }), b = await come({ room: a.room }), again = await come({ room: a.room }, b.key); await wait(200); assert.equal(again.me, b.me); assert.ok(b.ws.readyState >= 2); assert.deepEqual(a.who, [a.me, b.me]); a.ws.close(); again.ws.close(); await wait(200);
  });

  await test('whoever sends far too much is out, the others stay', async () => {
    const a = await come({ name: 'x', mode: 0 }), b = await come({ room: a.room }); await wait(50); for (let i = 0; i < 200; i++) b.send([[a.me], 'x'.repeat(50)]); await wait(400); assert.equal(b.closed, 1008); assert.deepEqual(a.who, [a.me]); assert.equal(a.closed, undefined); assert.ok(a.got.length <= 60);
    a.ws.close(); await wait(200);
  });

  await test('what is not the game gets a plain no', async () => {
    assert.equal((await fetch(`http://${HERE}/join?v=1`)).status, 426); assert.equal((await fetch(`http://${HERE}/what`)).status, 404); assert.equal((await come({ name: 'x' }, 'zz')).no, 'key'); assert.deepEqual(await rooms(), []);
  });
} catch (e) { bad++; console.log(e); }
try { process.kill(-dev.pid); } catch { }
console.log(bad ? bad + ' FAILED' : 'all good'); process.exit(bad ? 1 : 0);
