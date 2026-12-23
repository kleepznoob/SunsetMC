// node render.js <output folder> [name prefix]     draws the maps' textures, skies, enemies, icons and the logo
const { chromium } = require('playwright'), http = require('http'), fs = require('fs'), path = require('path');
(async () => {
  const out = path.resolve(process.argv[2]), only = process.argv[3] || '', root = path.resolve(__dirname, '../..');
  const srv = http.createServer((q, r) => fs.readFile(path.join(root, q.url.split('?')[0]), (e, d) => { r.writeHead(e ? 404 : 200, { 'content-type': { '.html': 'text/html', '.js': 'text/javascript' }[path.extname(q.url)] || 'application/octet-stream' }); r.end(d || '') })).listen(0);
  const b = await chromium.launch(), p = await b.newPage(); p.on('pageerror', e => { console.log('ERR', e.message); process.exitCode = 1 });
  await p.goto(`http://localhost:${srv.address().port}/Tools/Art/paint.html`); await p.waitForFunction('window.jobs');
  for (const k of (await p.evaluate('jobs')).filter(k => k.startsWith(only))) { const u = await p.evaluate(k => paint(k), k), f = path.join(out, k + (u.startsWith('data:image/jpeg') ? '.jpg' : '.png')); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, Buffer.from(u.split(',')[1], 'base64')) }
  await b.close(); srv.close();
})();
