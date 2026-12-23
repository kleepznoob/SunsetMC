// node Tools/Preview/shot.js <folder with scenes> [width height scale] [name ...]   -> name.png next to every name.json
const { chromium } = require('playwright'), http = require('http'), fs = require('fs'), path = require('path');
const [dir, ...rest] = process.argv.slice(2), nums = []; while (rest.length && /^[\d.]+$/.test(rest[0])) nums.push(+rest.shift());
const [w = 1280, h = 720, scale = 1] = nums, out = path.resolve(dir), res = path.join(__dirname, '../../Assets/Zurbax/Resources');
const names = fs.readdirSync(out).filter(f => f.endsWith('.json')).map(f => f.slice(0, -5)).filter(n => !rest.length || rest.some(r => n.startsWith(r)));
const type = { '.html': 'text/html', '.json': 'application/json', '.png': 'image/png', '.jpg': 'image/jpeg', '.ttf': 'font/ttf' };
(async () => {
  const srv = http.createServer((q, r) => { const u = decodeURIComponent(q.url.split('?')[0]), f = u.startsWith('/out/') ? path.join(out, u.slice(5)) : u.startsWith('/res/') ? path.join(res, u.slice(5)) : path.join(__dirname, u); fs.readFile(f, (e, d) => { r.writeHead(e ? 404 : 200, { 'content-type': type[path.extname(f)] || 'application/octet-stream' }); r.end(d); }); }).listen(0);
  const url = 'http://localhost:' + srv.address().port + '/view.html?', b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const todo = names.slice(); await Promise.all([0, 1, 2].map(async () => {
    for (let n; (n = todo.shift());) { const p = await b.newPage({ viewport: { width: w, height: h }, deviceScaleFactor: scale }); p.on('console', m => /GL Driver|404/.test(m.text()) || console.log(n, m.text())); p.on('pageerror', e => console.log(n, 'ERROR', e.message)); await p.goto(url + encodeURIComponent(n)); await p.waitForFunction("document.title=='ok'", null, { timeout: 30000 }).catch(() => console.log(n, 'timed out')); await p.screenshot({ omitBackground: true, path: path.join(out, n + '.png') }); await p.close(); }
  })); await b.close(); srv.close(); console.log(names.length + ' pictures');
})();
