// node Tools/Preview/film.js <folder> <one picture in n> <clip> ...   Plays clips of Film.cs and turns each into <folder>/<clip>.mp4 with its sounds in <clip>.sounds.json.
// With n above 1 it only makes a sheet of every nth picture, to look a clip over quickly.
const { chromium } = require('playwright'), http = require('http'), fs = require('fs'), path = require('path'), { spawn, execFileSync } = require('child_process');
const [dir, every, ...clips] = process.argv.slice(2), sheet = +every > 1, root = path.join(__dirname, '../..'), res = path.join(root, 'Assets/Zurbax/Resources'), out = path.resolve(dir), W = sheet ? 640 : +process.env.WIDE || 1280, H = W * 9 / 16;
const dotnet = process.env.DOTNET || 'dotnet', game = path.join(__dirname, 'bin/Release/net8.0/Preview.dll'), type = { '.html': 'text/html', '.json': 'application/json', '.png': 'image/png', '.jpg': 'image/jpeg', '.ttf': 'font/ttf' };
const nap = t => new Promise(r => setTimeout(r, t));
async function one(clip) {
  const tmp = path.join(process.env.FRAMES || '/dev/shm/zurbax-film', clip); fs.rmSync(tmp, { recursive: true, force: true }); fs.mkdirSync(tmp, { recursive: true });
  const srv = http.createServer((q, r) => { const u = decodeURIComponent(q.url.split('?')[0]), f = u.startsWith('/out/') ? path.join(tmp, u.slice(5)) : u.startsWith('/res/') ? path.join(res, u.slice(5)) : path.join(__dirname, u); fs.readFile(f, (e, d) => { r.writeHead(e ? 404 : 200, { 'content-type': type[path.extname(f)] || 'application/octet-stream' }); r.end(d); }); }).listen(0);
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), p = await b.newPage({ viewport: { width: W, height: H } });
  p.on('pageerror', e => console.log(clip, 'ERROR', e.message)); p.on('console', m => /GL Driver|404/.test(m.text()) || console.log(clip, m.text()));
  await p.goto('http://localhost:' + srv.address().port + '/view.html'); await p.waitForFunction(() => document.title == 'ok');
  let log = '', over = false; const g = spawn(dotnet, [game, tmp, 'film', clip], { env: { ...process.env, EVERY: every } }); g.stdout.on('data', d => log += d); g.stderr.on('data', d => log += d); g.on('close', () => over = true);
  const v = sheet ? null : spawn('ffmpeg', ['-y', '-v', 'error', '-f', 'image2pipe', '-framerate', '24', '-c:v', 'mjpeg', '-i', '-', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '17', '-pix_fmt', 'yuv420p', path.join(out, clip + '.mp4')], { stdio: ['pipe', 'inherit', 'inherit'] });
  let n = 0; const t0 = Date.now(), pics = [];
  for (;; n++) {
    const name = 'f' + String(n).padStart(5, '0'), f = path.join(tmp, name); while (!fs.existsSync(f + '.cap') && !over) await nap(4); if (!fs.existsSync(f + '.cap')) break;
    const jpg = Buffer.from(await p.evaluate(([a, c]) => shot(a, c), [name, JSON.parse(fs.readFileSync(f + '.cap', 'utf8'))]), 'base64');
    if (v) { if (!v.stdin.write(jpg)) await new Promise(r => v.stdin.once('drain', r)); } else { fs.writeFileSync(f + '.jpg', jpg); pics.push(f + '.jpg'); }
    for (const e of ['.json', '.bin', '.cap']) fs.rmSync(f + e);
  }
  if (v) { v.stdin.end(); await new Promise(r => v.on('close', r)); } else if (pics.length) execFileSync('montage', [...pics, '-tile', '5x', '-geometry', '384x216+3+3', path.join(out, clip + '.jpg')]);
  if (fs.existsSync(path.join(tmp, 'sounds.json'))) fs.copyFileSync(path.join(tmp, 'sounds.json'), path.join(out, clip + '.sounds.json'));
  fs.writeFileSync(path.join(out, clip + '.log'), log); await b.close(); srv.close(); fs.rmSync(tmp, { recursive: true, force: true });
  console.log(`== ${clip}: ${n} pictures in ${((Date.now() - t0) / 1000).toFixed(0)} s\n` + log.split('\n').filter(l => /^(OK|NO|  )|xception|   at /.test(l)).slice(0, 40).join('\n'));
}
(async () => { fs.mkdirSync(out, { recursive: true }); const todo = clips.slice(); await Promise.all([0, 1, 2, 3].map(async () => { for (let c; (c = todo.shift());) await one(c); })); })();
