// Title screen preview: one of the title's real tanks (MeshDump's scene mode) in its room, from the title
// camera, with the surface code of the game's own shaders (title_shader.py). See README.md.
//
//   node tools/RoomPreview/title.js <folder> <tank number> <out.png>
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const [dir, tank, out] = process.argv.slice(2);
const look = JSON.parse(fs.readFileSync(path.join(dir, `scene-${tank}.json`)));
const room = fs.readFileSync(path.join(__dirname, '../../Assets/Shaders/RoomBackdrop.hlsl'), 'utf8');
const frag = fs.readFileSync(path.join(dir, 'title.glsl'), 'utf8');
const scene = fs.readFileSync(path.join(dir, `scene-${tank}.bin`)).toString('base64');
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const page = await browser.newPage();
  page.on('console', m => { if (!/Driver Message/.test(m.text())) console.log('page:', m.text()); });
  await page.setContent('<canvas id="c" width="1920" height="1080"></canvas>');
  const png = await page.evaluate(draw, { room, frag, scene, look });
  fs.writeFileSync(out, Buffer.from(png.split(',')[1], 'base64'));
  await browser.close();
})();

// Runs in the page: draws the scene and returns it as a PNG data URL.
function draw({ room, frag, scene, look }) {
  const canvas = document.getElementById('c'), gl = canvas.getContext('webgl2', { preserveDrawingBuffer: true, antialias: true });
  const lin = c => c.map(v => v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4));
  const mix = (a, b, t) => a.map((v, i) => v + (b[i] - v) * t);
  const norm = v => { const l = Math.hypot(...v); return v.map(x => x / l); }, dot = (a, b) => a.reduce((s, x, i) => s + x * b[i], 0);
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];

  // The camera, as OrbitCamera places it (Unity: left-handed, y up), 60 degrees high.
  const rad = Math.PI / 180, yaw = look.yaw * rad, pitch = look.pitch * rad, tanHalf = Math.tan(30 * rad), aspect = canvas.width / canvas.height;
  const f = [Math.sin(yaw) * Math.cos(pitch), -Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)];
  const right = norm(cross([0, 1, 0], f)), up = cross(f, right);
  const eye = [0, look.targetY, 0].map((t, i) => t + (-f[i] + right[i] * look.shift[0] + up[i] * look.shift[1]) * look.dist);
  const near = 0.5, far = 400, k = (far + near) / (far - near);
  const row = (v, s) => [v[0] * s, v[1] * s, v[2] * s, -dot(v, eye) * s];
  const rows = [row(right, 1 / (tanHalf * aspect)), row(up, 1 / tanHalf), row(f, k), row(f, 1)];
  rows[2][3] -= 2 * far * near / (far - near);
  const columns = r => [0, 1, 2, 3].flatMap(c => r.map(x => x[c]));
  // The lamp's shadow, over the tank and the table.
  const L = norm([0.304, 0.848, -0.434]), lr = norm(cross([0, 1, 0], L)), lu = cross(L, lr), size = 26;
  const light = [[...lr.map(x => x / size), 0], [...lu.map(x => x / size), 0], [...L.map(x => -x / 40), 0], [0, 0, 0, 1]];

  function prog(vs, fs) {
    const p = gl.createProgram();
    for (const [type, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
      const s = gl.createShader(type);
      gl.shaderSource(s, src); gl.compileShader(s);
      if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s));
      gl.attachShader(p, s);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p));
    return p;
  }
  const u = (p, n) => gl.getUniformLocation(p, n);

  const bin = Uint8Array.from(atob(scene), ch => ch.charCodeAt(0)).buffer, [nv, ni] = new Int32Array(bin, 0, 2);
  const verts = new Float32Array(bin, 8, nv * 18), idx = new Uint32Array(bin, 8 + nv * 72, ni);
  // Solid things first, then the water, then the glass (they are see-through).
  const solid = [], water = [], glass = [];
  for (let t = 0; t < ni; t += 3) { const kind = verts[idx[t] * 18 + 17], to = kind === 2 ? water : kind === 3 ? glass : solid; to.push(idx[t], idx[t + 1], idx[t + 2]); }
  const vao = gl.createVertexArray(); gl.bindVertexArray(vao);
  gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, verts, gl.STATIC_DRAW);
  gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array([...[solid, water, glass]].flat()), gl.STATIC_DRAW);
  [[0, 3, 0], [1, 3, 12], [2, 4, 24], [3, 4, 40], [4, 3, 56], [5, 1, 68]].forEach(([l, s, o]) => { gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, s, gl.FLOAT, false, 72, o); });
  const vs = `#version 300 es
precision highp float;
layout(location=0) in vec3 p; layout(location=1) in vec3 n; layout(location=2) in vec4 c; layout(location=3) in vec4 e; layout(location=4) in vec3 o; layout(location=5) in float k;
uniform mat4 VP; out highp vec3 i_positionWS, i_normalWS, i_positionOS; out highp vec4 i_extra, i_color; out highp float i_kind;
void main() { i_positionWS = p; i_normalWS = n; i_positionOS = o; i_extra = e; i_color = c; i_kind = k; gl_Position = VP * vec4(p, 1.0); }`;
  const main = prog(vs, frag), depth = prog(vs, '#version 300 es\nprecision highp float; out vec4 o; void main() { o = vec4(1.0); }');
  const S = 4096, tx = gl.createTexture();
  gl.activeTexture(gl.TEXTURE2); gl.bindTexture(gl.TEXTURE_2D, tx); gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, S, S);
  for (const q of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, q, gl.NEAREST);
  gl.bindFramebuffer(gl.FRAMEBUFFER, gl.createFramebuffer()); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, tx, 0);
  gl.enable(gl.DEPTH_TEST); gl.viewport(0, 0, S, S); gl.clear(gl.DEPTH_BUFFER_BIT);
  gl.useProgram(depth); gl.uniformMatrix4fv(u(depth, 'VP'), false, columns(light));
  gl.drawElements(gl.TRIANGLES, solid.length, gl.UNSIGNED_INT, 0);
  gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.viewport(0, 0, canvas.width, canvas.height); gl.clearColor(0, 0, 0, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);

  // The room, as the Backdrop shader draws it.
  const back = look.back.map(v => v / 255), top = lin(mix(back, [0.78, 0.75, 0.68], 0.45)), mid = lin(mix(back, [0.42, 0.42, 0.4], 0.25)), low = lin(back.map(v => v * 0.35));
  const sky = prog('#version 300 es\nin vec2 pos; out vec2 ndc; void main() { ndc = pos; gl_Position = vec4(pos, 0.9999, 1.0); }', `#version 300 es
precision highp float;
#define ROOM_GLSL 1
#define float2 vec2
#define float3 vec3
#define float4 vec4
#define lerp mix
uniform float _Kind, _Season, _Holiday, _Daylight, _Lamps, _Busy, _RoomTime, _FrogSimple, tanHalf, aspect;
uniform vec4 _Sky, _Ground, _Trees, _Wall, _Accent; uniform vec3 eye, right, up, fwd, top, horizon, bottom;
${room}
in vec2 ndc; out vec4 o;
void main() {
  vec3 d = normalize(fwd + ndc.x * tanHalf * aspect * right + ndc.y * tanHalf * up);
  vec3 plain = d.y > 0.0 ? mix(horizon, top, smoothstep(0.0, 0.8, d.y)) : mix(horizon, bottom, smoothstep(0.0, 0.5, -d.y));
  vec3 c = RoomColour(eye, d) * 0.42;
  c = mix(vec3(dot(c, vec3(0.3, 0.55, 0.15))), c, 0.8);
  vec3 mood = plain / max(dot(plain, vec3(0.333)), 0.02);
  c = mix(c, c * mix(vec3(1.0), mood, 0.5), 0.3) * exp2(0.45);
  c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0);
  o = vec4(pow(c, vec3(1.0 / 2.2)), 1.0);
}`);
  gl.useProgram(sky);
  for (const [n, v] of Object.entries({ eye, right, up, fwd: f, top, horizon: mid, bottom: low })) gl.uniform3fv(u(sky, n), v);
  for (const [n, v] of Object.entries({ _Kind: look.kind, _Season: look.season, _Holiday: look.holiday, _Daylight: look.daylight, _Lamps: look.lamps, _Busy: look.busy, _RoomTime: 37, _FrogSimple: 0, tanHalf, aspect })) gl.uniform1f(u(sky, n), v);
  for (const [n, v] of Object.entries({ _Sky: look.sky, _Ground: look.ground, _Trees: look.trees, _Wall: look.wall, _Accent: look.accent })) gl.uniform4fv(u(sky, n), [...lin(v), 1]);
  const quad = gl.createVertexArray(); gl.bindVertexArray(quad); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
  const at = gl.getAttribLocation(sky, 'pos'); gl.enableVertexAttribArray(at); gl.vertexAttribPointer(at, 2, gl.FLOAT, false, 0, 0);
  gl.depthMask(false); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4); gl.depthMask(true);

  // The tank, the table and the furniture.
  gl.bindVertexArray(vao); gl.useProgram(main);
  const block = frag.match(/uniform U (\w+);/)[1] + '.', night = 0;
  gl.uniformMatrix4fv(u(main, 'VP'), false, columns(rows));
  gl.uniformMatrix4fv(u(main, block + 'lightVP'), true, columns(light));
  gl.uniform4f(u(main, block + '_BaseColor'), 1, 1, 1, 1); gl.uniform4f(u(main, block + 'cam'), ...eye, 1);
  gl.uniform4f(u(main, block + 'ambSky'), ...top, 1); gl.uniform4f(u(main, block + 'ambMid'), ...mid, 1); gl.uniform4f(u(main, block + 'ambLow'), ...low, 1);
  gl.uniform1f(u(main, block + '_FrogNight'), night); gl.uniform1f(u(main, block + '_Wear'), 0); gl.uniform1f(u(main, block + 'dim'), 1);
  gl.uniform1i(u(main, 'SPIRV_Cross_CombinedshadowMapshadowS'), 2); gl.uniform1i(u(main, 'SPIRV_Cross_Combined_Picturesampler_Picture'), 1);
  gl.drawElements(gl.TRIANGLES, solid.length, gl.UNSIGNED_INT, 0);
  gl.enable(gl.BLEND); gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA); gl.depthMask(false);
  gl.drawElements(gl.TRIANGLES, water.length, gl.UNSIGNED_INT, solid.length * 4);
  gl.drawElements(gl.TRIANGLES, glass.length, gl.UNSIGNED_INT, (solid.length + water.length) * 4);
  if (gl.getError()) console.log('WebGL error');
  return canvas.toDataURL('image/png');
}
