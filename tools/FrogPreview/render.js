// Draws what FrogPreview wrote down, with the game's own frog shaders (see README.md): node render.js <folder> <scene.json> <out.png>
const fs = require('fs'), { chromium } = require('playwright');
const [dir, sceneFile, out] = process.argv.slice(2), sc = JSON.parse(fs.readFileSync(sceneFile));
const read = (n, e) => fs.readFileSync(dir + '/' + n, e);
(async () => {
  const br = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] }), pg = await br.newPage();
  pg.on('console', m => { if (!/Driver Message/.test(m.text())) console.log(m.text()); }); pg.on('pageerror', e => console.log(e.message));
  await pg.setContent('<canvas id=c></canvas>');
  const url = await pg.evaluate(({ sc, bin, draws, vs, fs }) => {
    const k = sc.fine || 2, W = sc.w * k, H = sc.h * k, c = document.getElementById('c'); c.width = W; c.height = H;
    const gl = c.getContext('webgl2', { antialias: true, preserveDrawingBuffer: true });
    const dot = (a, b) => a.reduce((s, x, i) => s + x * b[i], 0), cr = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], nz = a => { const l = Math.hypot(...a); return a.map(x => x / l); };
    const mul = (a, b) => { const r = Array(16).fill(0); for (let i = 0; i < 4; i++) for (let j = 0; j < 4; j++) for (let q = 0; q < 4; q++) r[j * 4 + i] += a[q * 4 + i] * b[j * 4 + q]; return r; };
    // Unity's axes: X right, Y up, Z ahead (left-handed).
    const look = (e, t, up = [0, 1, 0]) => { const z = nz(t.map((x, i) => x - e[i])), x = nz(cr(up, z)), y = cr(z, x); return [x[0], y[0], z[0], 0, x[1], y[1], z[1], 0, x[2], y[2], z[2], 0, -dot(x, e), -dot(y, e), -dot(z, e), 1]; };
    const n = 0.03, f = 40, t = 1 / Math.tan(sc.fov * Math.PI / 360), P = [t * H / W, 0, 0, 0, 0, t, 0, 0, 0, 0, (f + n) / (f - n), 1, 0, 0, -2 * f * n / (f - n), 0];
    const flat = R => [1 / R, 0, 0, 0, 0, 1 / R, 0, 0, 0, 0, 1 / 3, 0, 0, 0, 0, 1];
    const L = nz(sc.sun || [0.45, 0.8, 0.5]), R = sc.range || 0.9, at = sc.at, VP = mul(P, look(sc.eye, at));
    const LV = mul(flat(R), look(at.map((x, i) => x + L[i] * 0.01), at)), SV = mul(flat(R), look([at[0], 0.01, at[2]], [at[0], 0, at[2]], [0, 0, 1]));
    const sh = (ty, s) => { const o = gl.createShader(ty); gl.shaderSource(o, s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) console.log(gl.getShaderInfoLog(o)); return o; };
    const prog = (v, g) => { const o = gl.createProgram(); gl.attachShader(o, sh(gl.VERTEX_SHADER, v)); gl.attachShader(o, sh(gl.FRAGMENT_SHADER, g)); gl.linkProgram(o); if (!gl.getProgramParameter(o, gl.LINK_STATUS)) console.log(gl.getProgramInfoLog(o)); return o; };
    vs = vs.replace(/_entryPointOutput_/g, 'i_');
    const main = prog(vs, fs), depth = prog(vs, '#version 300 es\nprecision highp float;out vec4 o;void main(){o=vec4(1.);}');
    const mesh = (v, ix) => { const a = gl.createVertexArray(); gl.bindVertexArray(a); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, v, gl.STATIC_DRAW); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, ix, gl.STATIC_DRAW);
      [[0, 3, 0], [1, 3, 12], [2, 4, 24]].forEach(([l, s, o]) => { gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, s, gl.FLOAT, false, 40, o); }); return { a, n: ix.length }; };
    const b = Uint8Array.from(atob(bin), x => x.charCodeAt(0)).buffer, lib = []; let o = 4;
    for (let m = new Int32Array(b, 0, 1)[0]; m > 0; m--) { const [nv, ni] = new Int32Array(b, o, 2); o += 8; lib.push(mesh(new Float32Array(b, o, nv * 10), new Uint32Array(b, o + nv * 40, ni))); o += nv * 40 + ni * 4; }
    const ground = mesh(new Float32Array([-9, -9, 9, -9, -9, 9, 9, 9].reduce((a, x, i, s) => i % 2 ? a : a.concat([x, 0, s[i + 1], 0, 1, 0, 1, 0, 0, 0]), [])), new Uint32Array([0, 2, 1, 1, 2, 3]));
    const blk = src => src.match(/uniform U (\w+);/)[1] + '.', U = (p, name) => { p.u = p.u || {}; if (!(name in p.u)) p.u[name] = gl.getUniformLocation(p, blk(p === main || p === depth ? vs : fs) + name) || gl.getUniformLocation(p, blk(fs) + name); return p.u[name]; };
    const blkV = blk(vs), blkF = blk(fs);
    const set = (p, name, v) => [blkV, blkF].forEach((q, i) => { if (i && blkV === blkF) return; const l = gl.getUniformLocation(p, q + name); if (!l) return; v.length === 16 ? gl.uniformMatrix4fv(l, false, v) : v.length === 4 ? gl.uniform4f(l, ...v) : gl.uniform1f(l, v[0]); });
    const flip = m => [0, 4, 8, 12, 1, 5, 9, 13, 2, 6, 10, 14, 3, 7, 11, 15].map(i => m[i]);
    const mats = /layout\(row_major\) uniform|row_major/.test(vs) ? flip : (x => x);
    gl.enable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.frontFace(gl.CW);
    const all = (p, vp, floor) => { gl.useProgram(p); set(p, 'VP', flip(vp)); set(p, 'cam', [...sc.eye, 1]); set(p, 'sun', [...L, 0]); set(p, 'lightVP', flip(LV)); set(p, 'skyVP', flip(SV)); set(p, 'backdrop', [1]);
      for (const d of draws) { set(p, 'M', flip(d.at)); set(p, 'what', [{ FrogSkin: 1, FrogEye: 2 }[d.material] || 0]); for (const q in d.numbers) set(p, q, d.numbers[q]); gl.bindVertexArray(lib[d.mesh].a); gl.drawElements(gl.TRIANGLES, lib[d.mesh].n, gl.UNSIGNED_INT, 0); }
      if (floor) { gl.disable(gl.CULL_FACE); set(p, 'M', flip([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1])); set(p, 'what', [3]); gl.bindVertexArray(ground.a); gl.drawElements(gl.TRIANGLES, 6, gl.UNSIGNED_INT, 0); gl.enable(gl.CULL_FACE); } };
    const map = (unit, S, vp) => { const tx = gl.createTexture(); gl.activeTexture(gl.TEXTURE0 + unit); gl.bindTexture(gl.TEXTURE_2D, tx); gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, S, S); for (const q of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, q, gl.NEAREST);
      const fb = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, fb); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, tx, 0); gl.viewport(0, 0, S, S); gl.clear(gl.DEPTH_BUFFER_BIT); all(depth, vp, false); };
    map(5, 3072, LV); map(6, 1024, SV);
    gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.viewport(0, 0, W, H); gl.clearColor(0.42, 0.46, 0.42, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT); gl.useProgram(main);
    gl.uniform1i(gl.getUniformLocation(main, 'SPIRV_Cross_CombinedshadowMapshadowS'), 5); gl.uniform1i(gl.getUniformLocation(main, 'SPIRV_Cross_CombinedskyMapskyS'), 6);
    all(main, VP, true); if (gl.getError()) console.log('WebGL error');
    return c.toDataURL('image/png');
  }, { sc, bin: read('meshes.bin').toString('base64'), draws: JSON.parse(read('draws.json')), vs: read('vert.glsl', 'utf8'), fs: read('frag.glsl', 'utf8') });
  fs.writeFileSync(out, Buffer.from(url.split(',')[1], 'base64')); await br.close();
  require('child_process').execFileSync('python3', ['-c', 'import sys;from PIL import Image;i=Image.open(sys.argv[1]).convert("RGB");i.resize((int(sys.argv[2]),int(sys.argv[3])),3).save(sys.argv[1])', out, sc.w, sc.h].map(String));
})();
