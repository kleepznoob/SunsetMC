// The first screen is a real piece of a map, drawn live. Tools/Preview made the scene, and these are the formulas of the game's own shader.
const VS = `#version 300 es
precision highp float; layout(location=0) in vec3 p; layout(location=1) in vec2 u; layout(location=2) in vec4 c;
uniform mat4 M, VP; uniform vec2 scroll; uniform float behind; out vec4 col; out vec2 uv; out vec3 ws;
vec3 lin(vec3 s) { return mix(s / 12.92, pow((s + 0.055) / 1.055, vec3(2.4)), step(0.04045, s)); }
void main() { vec4 w = M * vec4(p, 1.); ws = w.xyz; gl_Position = VP * w; if (behind > 0.) gl_Position.z = gl_Position.w * 0.99999; uv = u + scroll; col = vec4(lin(c.rgb), c.a); }`;
// Two of these: one that can cut holes and one that cannot. A phone skips hidden pixels only where nothing can have a hole.
const FS = holes => `#version 300 es
precision highp float; in vec4 col; in vec2 uv; in vec3 ws; out vec4 o; uniform sampler2D map; uniform float cut, fogAmount; uniform vec3 eye, fog; uniform vec2 range;
// Pixels stay square and sharp up close, and far away the graphics card smooths them by itself.
vec4 pix(vec2 uv) { vec2 z = vec2(textureSize(map, 0)), p = uv * z, w = fwidth(p), e = floor(p + .5); return texture(map, mix(e + clamp((p - e) / max(w, 1e-4), -.5, .5), p, clamp(w * 2. - 1., 0., 1.)) / z); }
void main() { vec4 c = pix(uv) * col;${holes ? ' c.a = clamp((c.a - cut) / max(fwidth(c.a), 1e-4) + .5, 0., 1.); if (c.a < .01) discard;' : ''}
  c.rgb = mix(c.rgb, fog, clamp((distance(ws, eye) - range.x) * range.y, 0., 1.) * fogAmount); o = c; }`;
const COPY = [`#version 300 es
void main() { gl_Position = vec4(vec2((gl_VertexID << 1) & 2, gl_VertexID & 2) * 2. - 1., 0., 1.); }`, `#version 300 es
precision highp float; uniform sampler2D map; out vec4 o; void main() { vec3 c = texelFetch(map, ivec2(gl_FragCoord.xy), 0).rgb; o = vec4(mix(c * 12.92, 1.055 * pow(c, vec3(1. / 2.4)) - .055, step(.0031308, c)), 1.); }`];

// Which drawing follows which. The lines never stand quite still.
const NEXT = { 0: 1, 1: 0, 2: 3, 3: 2, 6: 7, 7: 6, 8: 9, 9: 8, 12: 13, 13: 12, 14: 15, 15: 14, 45: 46, 46: 45, 47: 48, 48: 47, 50: 51, 51: 50, 52: 53, 53: 52, 57: 58, 58: 59, 59: 60, 60: 57 };
// Where to look on a narrow screen: the ape has to be in it.
const TALL = { skies: { yaw: .24, pitch: -.1, wide: 46 }, rust: { yaw: .02, pitch: -.12, wide: 52 }, burn: { yaw: .085, pitch: -.12, wide: 55 } };
// And on a wide one, where the words are on the left.
const WIDE = { skies: { yaw: -.1, pitch: -.02 }, rust: { yaw: -.2, pitch: -.13 }, burn: { yaw: -.14, pitch: -.15 } };

const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const norm = a => { const l = Math.hypot(...a) || 1; return a.map(v => v / l); }, add = (a, b, k = 1) => a.map((v, i) => v + b[i] * k);
const turn = ([x, y, z, w], v) => { const u = [x, y, z], t = cross(u, v).map(k => 2 * k); return add(add(v, t, w), cross(u, t)); };

async function unpack(url) {
  const r = await fetch(url); if (!r.ok) throw new Error(url + ' ' + r.status);
  const buf = await new Response(r.body.pipeThrough(new DecompressionStream('gzip'))).arrayBuffer(), size = new DataView(buf).getUint32(0, true), S = JSON.parse(new TextDecoder().decode(new Uint8Array(buf, 4, size)));
  let at = 4 + size; const raw = new Uint8Array(buf);
  const ints = (n, k) => { const b = new Uint8Array(n * k * 4), w = k * 4; for (let j = 0; j < w; j++) for (let i = 0; i < n; i++) b[i * w + j] = raw[at + j * n + i]; at += n * w; const a = new Int32Array(b.buffer); for (let i = k; i < a.length; i++) a[i] += a[i - k]; return a; };
  for (const d of S.draws) {
    const p = ints(d.n, 3), u = ints(d.n, 2), v = new ArrayBuffer(d.n * 24), f = new Float32Array(v), b = new Uint8Array(v);
    for (let i = 0; i < d.n; i++) { for (let k = 0; k < 3; k++) f[i * 6 + k] = p[i * 3 + k] / 1024; f[i * 6 + 3] = u[i * 2] / 16384; f[i * 6 + 4] = u[i * 2 + 1] / 16384; for (let k = 0; k < 4; k++) b[i * 24 + 20 + k] = raw[at + k * d.n + i]; }
    at += d.n * 4; d.v = f; d.idx = new Uint32Array(ints(d.i, 1).buffer);
    d.mid = [0, 1, 2].map(k => { let lo = 1e9, hi = -1e9; for (let i = 0; i < d.n; i++) { lo = Math.min(lo, f[i * 6 + k]); hi = Math.max(hi, f[i * 6 + k]); } return (lo + hi) / 2; });
    if (d.who == 'scrap' || d.who == 'foe') d.rest = f.slice();
  }
  return S;
}

export function World(canvas, still) {
  const gl = canvas.getContext('webgl2', { antialias: false, alpha: false, powerPreference: 'high-performance' }); if (!gl || !self.DecompressionStream) return null;
  const program = (v, f) => { const p = gl.createProgram(); for (const [t, s] of [[gl.VERTEX_SHADER, v], [gl.FRAGMENT_SHADER, f]]) { const h = gl.createShader(t); gl.shaderSource(h, s); gl.compileShader(h); if (!gl.getShaderParameter(h, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(h)); gl.attachShader(p, h); } gl.linkProgram(p); return { p, u: new Proxy({}, { get: (o, n) => n in o ? o[n] : (o[n] = gl.getUniformLocation(p, n)) }) }; };
  const solid = program(VS, FS(false)), holes = program(VS, FS(true)), copy = program(...COPY), pics = {}, worlds = {}, aniso = gl.getExtension('EXT_texture_filter_anisotropic'), none = gl.createVertexArray();
  const picture = name => pics[name] ??= new Promise((ok, no) => {
    const t = gl.createTexture(), put = src => {
      gl.bindTexture(gl.TEXTURE_2D, t); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); gl.pixelStorei(gl.UNPACK_COLORSPACE_CONVERSION_WEBGL, gl.NONE);
      if (src) gl.texImage2D(gl.TEXTURE_2D, 0, gl.SRGB8_ALPHA8, gl.RGBA, gl.UNSIGNED_BYTE, src); else gl.texImage2D(gl.TEXTURE_2D, 0, gl.SRGB8_ALPHA8, 1, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array([255, 255, 255, 255]));
      gl.generateMipmap(gl.TEXTURE_2D); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR); const tiles = /^(atlas|water)/.test(name), sky = /^sky/.test(name);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, tiles || sky ? gl.REPEAT : gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, tiles ? gl.REPEAT : gl.CLAMP_TO_EDGE); if (aniso) gl.texParameterf(gl.TEXTURE_2D, aniso.TEXTURE_MAX_ANISOTROPY_EXT, 4); ok(t);
    };
    if (!name) return put(null); const i = new Image(); i.onload = () => put(i); i.onerror = no; i.src = 'art/' + name.replace('.png', '.webp');
  });
  const load = name => worlds[name] ??= (async () => {
    const S = await unpack(`world/${name}.bin`); await Promise.all(S.draws.map(async d => { d.pic = await picture(d.tex); })); if (lost) throw new Error('The graphics card is gone.');
    for (const d of S.draws) {
      gl.bindVertexArray(d.vao = gl.createVertexArray()); gl.bindBuffer(gl.ARRAY_BUFFER, d.vbo = gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, d.v, d.rest ? gl.DYNAMIC_DRAW : gl.STATIC_DRAW);
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, d.idx, gl.STATIC_DRAW); if (!d.rest) d.v = null; d.idx = null;
      for (const [i, n, t, o] of [[0, 3, gl.FLOAT, 0], [1, 2, gl.FLOAT, 12], [2, 4, gl.UNSIGNED_BYTE, 20]]) { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, n, t, t != gl.FLOAT, 24, o); }
    }
    // Mouth, body and hat hang together, and so do the pieces of a monster.
    for (const who of ['ape', 'foe']) { const all = S.draws.filter(d => d.who == who), big = all.reduce((a, b) => b.n > a.n ? b : a, all[0]); for (const d of all) d.mid = big.mid; }
    gl.bindVertexArray(null); return S;
  })().catch(e => { delete worlds[name]; throw e; });

  // Starts sharp. Where that is too slow, it draws fewer pixels until it is smooth.
  const STEPS = [[2, 4], [1.5, 4], [1.25, 2], [1, 2], [.75, 0]]; let W = 0, H = 0, ms, flat, tex, bufs = [], step = 0, slow = 0, many = 0, was = 1e9, fixed = false;
  const pace = took => {
    if (took > 250 || fixed) return; slow += took; if (++many < 40) return; const mean = slow / many; slow = many = 0;
    // Fewer pixels did not help, so it was never the pixels: a phone that saves power, for one.
    if (step && mean > was * .93) { step--; fixed = true; } else if (mean > 21 && step < STEPS.length - 1) { was = mean; step++; } else fixed = step == STEPS.length - 1;
  };
  function size() {
    const [most, soft] = STEPS[step], k = Math.min(devicePixelRatio || 1, innerWidth < 800 ? most : most * .75), w = Math.max(2, Math.round(canvas.clientWidth * k)), h = Math.max(2, Math.round(canvas.clientHeight * k)); if (w == W && h == H && soft == size.soft) return; size.soft = soft; W = canvas.width = w; H = canvas.height = h;
    for (const b of bufs) gl.deleteRenderbuffer(b); gl.deleteTexture(tex); ms ??= gl.createFramebuffer(); flat ??= gl.createFramebuffer();
    bufs = [gl.SRGB8_ALPHA8, gl.DEPTH_COMPONENT24].map((f, i) => { const r = gl.createRenderbuffer(); gl.bindRenderbuffer(gl.RENDERBUFFER, r); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, soft, f, W, H); gl.bindFramebuffer(gl.FRAMEBUFFER, ms); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, i ? gl.DEPTH_ATTACHMENT : gl.COLOR_ATTACHMENT0, gl.RENDERBUFFER, r); return r; });
    gl.bindTexture(gl.TEXTURE_2D, tex = gl.createTexture()); gl.texStorage2D(gl.TEXTURE_2D, 1, gl.SRGB8_ALPHA8, W, H); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.NEAREST);
    gl.bindFramebuffer(gl.FRAMEBUFFER, flat); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
  }

  let lost = false; canvas.addEventListener('webglcontextlost', () => { lost = true; S = null; canvas.classList.remove('on'); });
  let S = null, name = '', px = 0, py = 0, mx = 0, my = 0, clock = 0, last = 0, drew = -1, seen = true, drop = 0, asked = 0;
  function draw(now) {
    const dt = Math.min(.05, (now - last) / 1000 || 0); if (last && !still) pace(now - last); last = now; clock += still ? 0 : dt; size(); px += (mx - px) * Math.min(1, dt * 4); py += (my - py) * Math.min(1, dt * 4);
    const t = clock, thin = W / H < 1.05, P = (thin ? TALL : WIDE)[name], scrolled = Math.min(1, scrollY / innerHeight);
    // The camera leans with your hand, and looks at one spot while it does.
    let R = turn(S.rot, [1, 0, 0]), U = turn(S.rot, [0, 1, 0]), F = turn(S.rot, [0, 0, 1]); F = norm(add(add(F, R, Math.tan(P.yaw)), U, Math.tan(P.pitch))); R = norm(cross(U, F)); U = cross(F, R);
    const spot = add(S.eye, F, 5); let eye = add(add(S.eye, R, px * .55 + .12 * Math.sin(t * .4)), U, -py * .3 + .08 * Math.sin(t * .53) - scrolled * 1.1 - drop * Math.abs(drop) * 9);
    F = norm(add(add(spot, U, -scrolled * .5 - Math.max(0, drop) * 14), eye, -1)); R = norm(cross(U, F)); U = cross(F, R);
    const f = thin ? (W / H) / Math.tan(P.wide * Math.PI / 360) : 1 / Math.tan(S.fov * Math.PI / 360), a = f * H / W, n = .05, r = 400, A = (r + n) / (r - n), B = -2 * r * n / (r - n), o = [-dot(R, eye), -dot(U, eye), -dot(F, eye)];
    const VP = new Float32Array([...[0, 1, 2].flatMap(i => [R[i] * a, U[i] * f, F[i] * A, F[i]]), o[0] * a, o[1] * f, o[2] * A + B, o[2]]);
    gl.bindFramebuffer(gl.FRAMEBUFFER, ms); gl.viewport(0, 0, W, H); gl.clearColor(0, 0, 0, 1); gl.depthMask(true); gl.enable(gl.DEPTH_TEST); gl.depthFunc(gl.LEQUAL); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT); gl.frontFace(gl.CW);
    for (const { p, u } of [holes, solid]) { gl.useProgram(p); gl.uniformMatrix4fv(u.VP, false, VP); gl.uniform3fv(u.eye, eye); gl.uniform3f(u.fog, S.fog[0], S.fog[1], S.fog[2]); gl.uniform2f(u.range, S.fog[3], S.fog[4]); gl.uniform1i(u.map, 0); } gl.activeTexture(gl.TEXTURE0); let used = solid;
    const tick = Math.floor(t * 8), fresh = tick != drew; drew = tick;
    for (const d of S.draws) {
      // The ape and the monster hang in the air, each at its own pace.
      const ape = d.who == 'ape', foe = d.who == 'foe', c = ape ? Math.cos(.09 * Math.sin(t * 1.3)) : foe ? Math.cos(.06 * Math.sin(t * 2.6)) : 1, s = ape ? Math.sin(.09 * Math.sin(t * 1.3)) : foe ? Math.sin(.06 * Math.sin(t * 2.6)) : 0, m = d.mid;
      const X = R.map((v, i) => v * c + U[i] * s), Y = U.map((v, i) => v * c - R[i] * s), move = ape ? [px * .12, .07 * Math.sin(t * 1.7) - py * .08] : foe ? [0, .06 * Math.sin(t * 2.1 + 1)] : [0, 0];
      let M = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1];
      if (ape || foe) { for (let k = 0; k < 3; k++) for (let i = 0; i < 3; i++) M[k * 4 + i] = X[i] * R[k] + Y[i] * U[k] + F[i] * F[k]; for (let i = 0; i < 3; i++) M[12 + i] = m[i] + R[i] * move[0] + U[i] * move[1] - (M[i] * m[0] + M[4 + i] * m[1] + M[8 + i] * m[2]); }
      gl.bindVertexArray(d.vao);
      if (d.who == 'scrap') { const co = Math.cos(t * 1.9), si = Math.sin(t * 1.9); for (const [from, many, x, , z] of d.one) for (let i = from * 6; i < (from + many) * 6; i += 6) { const e = d.rest[i] - x, g = d.rest[i + 2] - z; d.v[i] = x + e * co + g * si; d.v[i + 2] = z + g * co - e * si; } gl.bindBuffer(gl.ARRAY_BUFFER, d.vbo); gl.bufferSubData(gl.ARRAY_BUFFER, 0, d.v); }
      if (foe && fresh) {
        for (let q = 0; q < d.n; q += 4) { const uu = (d.rest[q * 6 + 3] + d.rest[q * 6 + 15]) / 2, vv = (d.rest[q * 6 + 4] + d.rest[q * 6 + 16]) / 2, cell = Math.floor(uu * 16) + 16 * Math.floor((1 - vv) * 8); let to = cell; for (let k = 0; k < (cell > 56 ? tick % 4 : (tick >> 1) % 2); k++) to = NEXT[to] ?? to; for (let i = 0; i < 4; i++) { { d.v[(q + i) * 6 + 3] = d.rest[(q + i) * 6 + 3] + (to % 16 - cell % 16) / 16; d.v[(q + i) * 6 + 4] = d.rest[(q + i) * 6 + 4] - ((to >> 4) - (cell >> 4)) / 8; } } }
        gl.bindBuffer(gl.ARRAY_BUFFER, d.vbo); gl.bufferSubData(gl.ARRAY_BUFFER, 0, d.v);
      }
      const want = d.cut ? holes : solid, u = want.u; if (want != used) gl.useProgram((used = want).p);
      gl.uniformMatrix4fv(u.M, false, M); gl.uniform2f(u.scroll, d.scroll[0] * (S.time + t) % 1, d.scroll[1] * (S.time + t) % 1); gl.uniform1f(u.behind, d.behind); if (d.cut) gl.uniform1f(u.cut, d.cut); gl.uniform1f(u.fogAmount, d.fog); gl.bindTexture(gl.TEXTURE_2D, d.pic);
      d.cull ? gl.enable(gl.CULL_FACE) : gl.disable(gl.CULL_FACE); gl.cullFace(d.cull == 1 ? gl.FRONT : gl.BACK); gl.depthMask(d.z > 0); d.cut ? gl.enable(gl.SAMPLE_ALPHA_TO_COVERAGE) : gl.disable(gl.SAMPLE_ALPHA_TO_COVERAGE);
      gl.drawElements(gl.TRIANGLES, d.i, gl.UNSIGNED_INT, 0);
    }
    gl.disable(gl.SAMPLE_ALPHA_TO_COVERAGE); gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE); gl.bindFramebuffer(gl.READ_FRAMEBUFFER, ms); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, flat); gl.blitFramebuffer(0, 0, W, H, 0, 0, W, H, gl.COLOR_BUFFER_BIT, gl.NEAREST);
    gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.bindTexture(gl.TEXTURE_2D, tex); gl.useProgram(copy.p); gl.uniform1i(copy.u.map, 0); gl.bindVertexArray(none); gl.drawArrays(gl.TRIANGLES, 0, 3);
  }
  // Sixty times a second is plenty, also on a screen that could do twice that.
  const loop = now => { if (!S || !seen || document.hidden) last = 0; else if (now - last > 11) draw(now); if (!still) requestAnimationFrame(loop); }, once = () => { if (still && S) draw(performance.now()); };
  new IntersectionObserver(e => { seen = e[0].isIntersecting; }).observe(canvas); requestAnimationFrame(loop); addEventListener('resize', once);
  addEventListener('pointermove', e => { mx = e.clientX / innerWidth * 2 - 1; my = e.clientY / innerHeight * 2 - 1; }, { passive: true });

  /// Falls out of this place and into another one. "shut" closes the picture while nobody should look.
  async function go(to, shut) {
    const me = ++asked; const next = load(to); if (S && !still) { shut?.(true); for (let t0 = performance.now(), k = 0; k < 1; await new Promise(requestAnimationFrame)) drop = k = Math.min(1, (performance.now() - t0) / 420); }
    try { const got = await next; if (me != asked) return; S = got; name = to; canvas.classList.add('on'); once(); } finally { if (me == asked) { shut?.(false); if (!still) for (let t0 = performance.now(), k = 0; k < 1 && me == asked; await new Promise(requestAnimationFrame)) { k = Math.min(1, (performance.now() - t0) / 600); drop = -(1 - k) * (1 - k) * .35; } drop = 0; } }
  }
  return { go };
}
