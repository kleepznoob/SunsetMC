import { World } from './world.js';
import { FOES, Foe, gore, run, ready, sheet } from './foes.js';

// When the game has its Steam page: put the link between the quotes, and the button shows up by itself.
const STEAM = '';

const $ = s => document.querySelector(s), $$ = s => [...document.querySelectorAll(s)], root = document.documentElement, still = matchMedia('(prefers-reduced-motion: reduce)').matches;
const keep = { get(k) { try { return localStorage.getItem('zurbax.' + k); } catch { return null; } }, set(k, v) { try { localStorage.setItem('zurbax.' + k, v); } catch { } } };
if (STEAM) { $('#steam a').href = STEAM; $('#steam').hidden = false; $('#when').textContent = 'It is on Steam.'; }

// Sound: off until somebody asks for it.
let ctx, music, musicOf = '', loud = false; const heard = {};
const sample = n => heard[n] ??= fetch(`sound/${n}.mp3`).then(r => r.arrayBuffer()).then(b => ctx.decodeAudioData(b));
async function sfx(n) { if (!loud) return; try { const b = await sample(n), s = ctx.createBufferSource(), g = ctx.createGain(); s.buffer = b; s.playbackRate.value = .94 + Math.random() * .12; g.gain.value = .7; s.connect(g).connect(ctx.destination); s.start(); } catch { } }
function tune() { if (!music) { music = new Audio(); music.loop = true; music.volume = .35; } const n = root.dataset.map; if (musicOf != n) { musicOf = n; music.src = `sound/music_${n}.mp3`; } loud && !document.hidden ? music.play().catch(() => { }) : music.pause(); }
$('#sound').onclick = e => { loud = !loud; ctx ??= new AudioContext(); ctx.resume(); e.currentTarget.textContent = 'Sound: ' + (loud ? 'on' : 'off'); e.currentTarget.setAttribute('aria-pressed', loud); tune(); sfx('press'); };
document.addEventListener('visibilitychange', () => music && tune());

// The map you voted for is the one the page is in.
let world = null; try { world = World($('#world'), still); } catch (e) { console.warn('No 3D here, a picture instead.', e); }
function enter(map) {
  root.dataset.map = map; for (const b of $$('.vote')) b.setAttribute('aria-pressed', b.dataset.to == map); $('.shot').src = `art/still_${map}.webp`; if (music) tune();
  world?.go(map, shut => $('.hero').classList.toggle('shut', shut)).catch(e => { console.warn(e); $('#world').classList.remove('on'); });
}
for (const b of $$('.vote')) b.onclick = () => { sfx('vote'); keep.set('map', b.dataset.to); const other = b.dataset.to != root.dataset.map; scrollTo({ top: 0, behavior: still ? 'auto' : 'smooth' }); if (!other) return; for (const v of $$('.vote')) v.setAttribute('aria-pressed', v == b); setTimeout(() => { sfx('dive'); enter(b.dataset.to); }, still ? 0 : 500); };
const kept = keep.get('map'); enter(['skies', 'rust', 'burn'].includes(kept) ? kept : 'skies');

// Clips play while you look at them.
const seen = new IntersectionObserver(es => { for (const e of es) e.isIntersecting && !still ? e.target.play().catch(() => { }) : e.target.pause(); }, { threshold: .4 });
for (const v of $$('video')) { if (still) v.controls = true; seen.observe(v); }

// The monsters.
const all = []; let scrap = 0;
for (const f of FOES) { const b = document.createElement('button'); b.className = 'foe'; b.innerHTML = `<canvas></canvas><b>${f.name}</b><span>${f.does}</span>`; $('#foes').append(b); all.push(new Foe(b, b.firstChild, f, 128, sfx)); }
document.addEventListener('ripped', e => { for (const f of all) f.b.classList.toggle('torn', f.b == e.target); const f = all.find(f => f.b == e.target); scrap += f.foe.pay; $('#score').textContent = `You have ${scrap.toLocaleString('en')} scrap.`; });
for (const f of all) { f.b.addEventListener('pointerenter', () => f.hot = true); f.b.addEventListener('pointerleave', () => f.hot = false); }
for (const b of $$('[data-gore]')) b.onclick = () => { sfx('press'); gore.mode = b.dataset.gore; keep.set('gore', gore.mode); for (const o of $$('[data-gore]')) o.setAttribute('aria-pressed', o == b); };
$(`[data-gore="${['confetti', 'off'].includes(keep.get('gore')) ? keep.get('gore') : 'red'}"]`).click();

// The ones you can be.
const BE = [['cubey', 1, 'Split', 'Throw cubes that knock them over.'], ['disc', 3, 'Throw', 'A disc that takes an arm off.'], ['marsh', 5, 'Spit', 'Goo that slows them down.'], ['bomby', 8, 'Bomb', 'Throw a bomb.'], ['shreddy', 12, 'Dig', 'Go under the floor and come up close.'], ['corrupt', 16, 'Reach', 'A long arm that drags one over.']];
const big = new Foe($('#big'), $('#big canvas'), FOES.at(-1), 256, sfx); all.push(big);
function be(i, quiet) { const [id, level, power, text] = BE[i], f = FOES.find(f => f.id == id); if (!quiet) { sfx('press'); big.be(f); } big.b.setAttribute('aria-label', 'Rip ' + f.name); $('#power').innerHTML = `<b>${f.name}: ${power}</b>${text}<br>${level == 1 ? 'Yours from the start.' : `Opens at level ${level}.`}`; $$('#who button').forEach((b, k) => b.setAttribute('aria-pressed', k == i)); }
BE.forEach(([id], i) => { const f = FOES.find(f => f.id == id), b = document.createElement('button'), c = document.createElement('canvas'); c.width = c.height = 128; b.setAttribute('aria-label', f.name); b.append(c); b.onclick = () => be(i); $('#who').append(b); ready.then(() => c.getContext('2d').drawImage(sheet, f.calm[0] % 16 * 128, (f.calm[0] >> 4) * 128, 128, 128, 0, 0, 128, 128)); });
be(5, true); ready.then(() => run(all));
