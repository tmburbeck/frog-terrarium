// Paints one back wall picture: runs common.glsl + <scene>.glsl in headless Chromium, tile by tile.
//   node paint.js <scene> <width> <height> <samples per pixel, squared> <out.raw> [x,y,w,h]
// The last part paints only that window of the picture (from the bottom left), for a quick look at a detail.
// Writes 16-bit red, green, blue (light, square-rooted) and depth for every pixel, top row first; finish.py makes the picture.
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [scene, w, h, spp, out, part] = process.argv.slice(2);
const W = +w, H = +h, src = fs.readFileSync(path.join(__dirname, 'common.glsl'), 'utf8') + fs.readFileSync(path.join(__dirname, scene + '.glsl'), 'utf8');
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const page = await browser.newPage();
  page.on('console', m => { if (!/Driver Message/.test(m.text())) console.log(m.text()); });
  await page.setContent('<canvas id=c></canvas>');
  const T = 128;
  await page.evaluate(({ src, W, H, spp, T }) => {
    const c = document.getElementById('c'); c.width = c.height = T;
    const gl = c.getContext('webgl2'); gl.getExtension('EXT_color_buffer_float'); window.gl = gl;
    const sh = (t, s) => { const o = gl.createShader(t); gl.shaderSource(o, s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) console.log(gl.getShaderInfoLog(o)); return o; };
    const p = gl.createProgram();
    gl.attachShader(p, sh(gl.VERTEX_SHADER, '#version 300 es\nin vec2 a; void main() { gl_Position = vec4(a, 0.0, 1.0); }'));
    gl.attachShader(p, sh(gl.FRAGMENT_SHADER, `#version 300 es
precision highp float; precision highp int; uniform vec2 at, size; out vec4 o;
${src}
void main() {
  vec4 s = vec4(0.0); const int N = ${spp};
  for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) {
    vec2 q = (at + gl_FragCoord.xy - 0.5 + (vec2(i, j) + 0.5) / float(N)) / size * vec2(WIDE, 5.0);
    vec4 v = Paint(q); v.rgb = min(max(v.rgb, 0.0), 6.0); v.rgb = v.rgb / (1.0 + v.rgb * 0.15); s += v;
  }
  o = s / float(N * N);
}`));
    gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) console.log(gl.getProgramInfoLog(p)); gl.useProgram(p); window.prog = p;
    const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t); gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA32F, T, T);
    gl.bindFramebuffer(gl.FRAMEBUFFER, gl.createFramebuffer()); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0);
    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    const a = gl.getAttribLocation(p, 'a'); gl.enableVertexAttribArray(a); gl.vertexAttribPointer(a, 2, gl.FLOAT, false, 0, 0);
    gl.viewport(0, 0, T, T); gl.uniform2f(gl.getUniformLocation(p, 'size'), W, H);
  }, { src, W, H, spp: +spp, T });
  const [px, py, pw, ph] = part ? part.split(',').map(Number) : [0, 0, W, H], buf = Buffer.alloc(pw * ph * 8);
  for (let y = 0; y < ph; y += T) for (let x = 0; x < pw; x += T) {
    const b64 = await page.evaluate(({ x, y, T }) => {
      gl.uniform2f(gl.getUniformLocation(prog, 'at'), x, y); gl.drawArrays(gl.TRIANGLES, 0, 3);
      const f = new Float32Array(T * T * 4); gl.readPixels(0, 0, T, T, gl.RGBA, gl.FLOAT, f);
      const u = new Uint16Array(f.length); for (let i = 0; i < f.length; i++) u[i] = Math.min(65535, Math.max(0, (i % 4 === 3 ? f[i] : Math.sqrt(f[i] / 6)) * 65535));
      const b = new Uint8Array(u.buffer); let s = ''; for (let i = 0; i < b.length; i += 8192) s += String.fromCharCode(...b.subarray(i, i + 8192)); return btoa(s);
    }, { x: x + px, y: y + py, T });
    const t = Buffer.from(b64, 'base64');
    for (let j = 0; j < T && y + j < ph; j++) t.copy(buf, ((ph - 1 - y - j) * pw + x) * 8, j * T * 8, (j * T + Math.min(T, pw - x)) * 8);
  }
  fs.writeFileSync(out, buf);
  await browser.close();
})();
