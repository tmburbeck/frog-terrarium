// Title screen preview: the room, the furniture (RoomProps), the basic table and a stand-in planted
// tank from MeshDump's scene mode, seen from the title camera, written as a picture and a depth
// picture (for the depth of field blur done in tools/UiPreview/compose.py).
//
//   dotnet run --project tools/RoomPreview/MeshDump -- /tmp/roomprev scene
//   dotnet run --project tools/RoomPreview/MeshDump -- /tmp/roomprev
//   node tools/RoomPreview/title.js /tmp/roomprev out yaw pitch dist tx ty tz shiftX shiftY [hour]
const fs = require('fs');
const path = require('path');
const { chromium } = require('playwright');

const [dataDir, outBase, yaw, pitch, dist, tx, ty, tz, sx, sy, hour] = process.argv.slice(2);
const sc = { kind: 0, style: 0, month: 12, day: 11, hour: +(hour || 17.5), yaw: +yaw, pitch: +pitch, dist: +dist, target: [+tx, +ty, +tz], shift: [+sx, +sy] };
const hlsl = fs.readFileSync(path.join(__dirname, '../../Assets/Shaders/RoomBackdrop.hlsl'), 'utf8');

// The same sums as RoomLooks.For (C#), for the preview only.
function roomLook(kind, month, day, hour) {
  const smooth = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
  const season = (month === 12 || month <= 2) ? 0 : month <= 5 ? 1 : month <= 8 ? 2 : 3;
  const holiday = (month === 12 || (month === 1 && day <= 6)) ? 1 : (month === 10 && day >= 15) ? 2 : 0;
  const shift = season === 0 ? 1 : season === 2 ? -1 : 0;
  const light = Math.min(smooth(5.5 + shift, 7.5 + shift, hour), 1 - smooth(17 - shift, 19.5 - shift, hour));
  const mix = (a, b, t) => a.map((v, i) => v + (b[i] - v) * t);
  const dayC = season === 0 ? [0.72, 0.8, 0.88] : [0.55, 0.74, 0.95];
  const duskAmt = light > 0 && light < 1 ? Math.sin(light * Math.PI) * 0.8 : 0;
  const sky = mix(mix([0.03, 0.05, 0.12], dayC, light), [0.95, 0.55, 0.32], duskAmt);
  const grounds = [[0.86, 0.89, 0.93], [0.45, 0.66, 0.32], [0.3, 0.55, 0.22], [0.5, 0.42, 0.22]];
  const trees = [[0.36, 0.3, 0.27], [0.92, 0.7, 0.78], [0.18, 0.42, 0.16], [0.86, 0.45, 0.14]];
  const dim = 0.12 + 0.88 * light;
  const open = smooth(8.5, 9.5, hour) * (1 - smooth(17.5, 18.5, hour));
  const awake = smooth(6.5, 8, hour) * (1 - smooth(22.5, 23.5, hour));
  return {
    season, holiday, daylight: light, lamps: 0.3 + 0.7 * (1 - light), sky,
    ground: grounds[season].map(v => v * dim), trees: trees[season].map(v => v * dim),
    busy: (kind === 0 || kind === 5 || kind === 6) ? 0.35 * awake : 0.15 + 0.85 * open,
  };
}

// Wall colours per room kind, the same as RoomLooks.WallColour (C#).
const wallColours = [[0.8, 0.72, 0.6], [0.8, 0.86, 0.83], [0.86, 0.82, 0.62], [0.88, 0.9, 0.92], [0.62, 0.22, 0.2], [0.55, 0.38, 0.24], [0.62, 0.8, 0.84], [0.9, 0.86, 0.8]];

// Style backdrop colours and accent (palette colour 4) from TankLooks.
const styles = [
  { back: [31, 41, 36], accent: [80, 78, 74] }, { back: [14, 38, 22], accent: [200, 60, 50] },
  { back: [92, 70, 50], accent: [120, 130, 70] }, { back: [40, 54, 66], accent: [60, 90, 120] },
  { back: [28, 16, 14], accent: [120, 170, 40] }, { back: [10, 14, 34], accent: [120, 90, 170] },
];


const wall = fs.readFileSync(path.join(dataDir, 'backwall-0.bin')).toString('base64');
const scene = fs.readFileSync(path.join(dataDir, 'scene.bin')).toString('base64');
(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const page = await browser.newPage();
  page.on('console', m => console.log('page:', m.text()));
  await page.setContent('<canvas id="c" width="1920" height="1080"></canvas>');
  const look = roomLook(sc.kind, sc.month, sc.day, sc.hour);
  for (const depthPass of [false, true]) {
    const png = await page.evaluate(draw, { hlsl, wall, scene, sc: { ...sc, wallColour: wallColours[sc.kind] }, look, style: styles[0], depthPass });
    fs.writeFileSync(outBase + (depthPass ? '-depth.png' : '.png'), Buffer.from(png.split(',')[1], 'base64'));
  }
  await browser.close();
})();

// Runs in the page: draws one scene and returns it as a PNG data URL.
function draw({ hlsl, wall, scene, sc, look, style, depthPass }) {
  const canvas = document.getElementById('c');
  const gl = canvas.getContext('webgl2', { preserveDrawingBuffer: true, antialias: true });
  const lin = c => c.map(v => { v /= 255; return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); });
  const linF = c => c.map(v => v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4));

  const common = `#version 300 es
precision highp float;
#define ROOM_GLSL 1
#define float2 vec2
#define float3 vec3
#define float4 vec4
#define lerp mix
uniform float _Kind, _Season, _Holiday, _Daylight, _Lamps, _Busy, _RoomTime, _FrogSimple;
uniform vec4 _Sky, _Ground, _Trees, _Wall, _Accent;
uniform vec3 eye, right, up, fwd;
uniform float tanHalf, aspect;
vec3 Tonemap(vec3 c) {
  c *= exp2(0.45);
  c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0);
  return pow(c, vec3(1.0 / 2.2));
}
`;
  const skyVs = `#version 300 es
in vec2 pos; out vec2 ndc;
void main() { ndc = pos; gl_Position = vec4(pos, 0.9999, 1.0); }`;
  const skyFs = common + hlsl + `
in vec2 ndc; out vec4 o;
uniform vec3 top, horizon, bottom; uniform float depthPass;
void main() {
  vec3 d = normalize(fwd + ndc.x * tanHalf * aspect * right + ndc.y * tanHalf * up);
  vec3 plain = d.y > 0.0 ? mix(horizon, top, smoothstep(0.0, 0.8, d.y)) : mix(horizon, bottom, smoothstep(0.0, 0.5, -d.y));
  vec3 room = RoomColour(eye, d) * 0.42;
  if (depthPass > 0.5) { o = vec4(1.0, 1.0, 0.0, 1.0); return; }
  room = mix(vec3(dot(room, vec3(0.3, 0.55, 0.15))), room, 0.8);
  vec3 mood = plain / max(dot(plain, vec3(0.333)), 0.02);
  vec3 c = mix(room, room * mix(vec3(1.0), mood, 0.5), 0.3);
  o = vec4(Tonemap(c), 1.0);
}`;
  const meshVs = `#version 300 es
precision highp float;
in vec3 p; in vec3 n; in vec3 col;
uniform vec3 eye, right, up, fwd; uniform float tanHalf, aspect; uniform vec3 offset;
out vec3 vn; out vec3 vc; out float vd;
void main() {
  vec3 v = p + offset - eye;
  float w = dot(v, fwd), nr = 0.05, fr = 400.0;
  vd = w;
  gl_Position = vec4(dot(v, right) / (tanHalf * aspect), dot(v, up) / tanHalf, w * (fr + nr) / (fr - nr) - 2.0 * fr * nr / (fr - nr), w);
  vn = n; vc = col;
}`;
  const meshFs = common + `
in vec3 vn; in vec3 vc; in float vd; out vec4 o;
uniform float depthPass;
void main() {
  if (depthPass > 0.5) { float d = clamp(vd / 400.0, 0.0, 1.0) * 65535.0; o = vec4(floor(d / 256.0) / 255.0, mod(d, 256.0) / 255.0, 0.0, 1.0); return; }
  if (dot(vn, vn) < 0.01) { o = vec4(Tonemap(vc * 1.2), 1.0); return; }
  vec3 nn = normalize(vn);
  if (!gl_FrontFacing) nn = -nn;
  vec3 lamp = vec3(1.0, 0.94, 0.84) * 1.6 * max(dot(nn, normalize(vec3(0.30, 0.85, -0.43))), 0.0);
  vec3 fill = vec3(0.62, 0.73, 0.92) * 0.32 * max(dot(nn, normalize(vec3(-0.44, 0.47, 0.76))), 0.0);
  vec3 amb = mix(vec3(0.16, 0.12, 0.09), vec3(0.35, 0.36, 0.34), nn.y * 0.5 + 0.5);
  o = vec4(Tonemap(vc * (lamp + fill + amb)), 1.0);
}`;
  function prog(vs, fs) {
    const p = gl.createProgram();
    for (const [type, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
      const s = gl.createShader(type);
      gl.shaderSource(s, src);
      gl.compileShader(s);
      if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s));
      gl.attachShader(p, s);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p));
    return p;
  }
  const sky = prog(skyVs, skyFs), mesh = prog(meshVs, meshFs);

  // Camera, as OrbitCamera places it (Unity: left-handed, y up).
  const rad = Math.PI / 180, yaw = sc.yaw * rad, pitch = sc.pitch * rad;
  const f = [Math.sin(yaw) * Math.cos(pitch), -Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)];
  const target = sc.target || [0, 1.2, 0];
  let eye = target.map((t, i) => t - f[i] * sc.dist);
  const norm = v => { const l = Math.hypot(...v); return v.map(x => x / l); };
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const right = norm(cross([0, 1, 0], f)), up = cross(f, right);
  // Like OrbitCamera.frameShift: slide the camera sideways and up (in units per unit of distance) so the target sits off centre.
  if (sc.shift) eye = eye.map((e, i) => e + (right[i] * sc.shift[0] + up[i] * sc.shift[1]) * sc.dist);
  function setCommon(p) {
    gl.useProgram(p);
    const u = n => gl.getUniformLocation(p, n);
    gl.uniform3fv(u('eye'), eye); gl.uniform3fv(u('right'), right); gl.uniform3fv(u('up'), up); gl.uniform3fv(u('fwd'), f);
    gl.uniform1f(u('tanHalf'), Math.tan(30 * rad)); gl.uniform1f(u('aspect'), canvas.width / canvas.height);
    gl.uniform1f(u('_Kind'), sc.kind); gl.uniform1f(u('_Season'), look.season); gl.uniform1f(u('_Holiday'), look.holiday);
    gl.uniform1f(u('_Daylight'), look.daylight); gl.uniform1f(u('_Lamps'), look.lamps); gl.uniform1f(u('_Busy'), look.busy);
    gl.uniform1f(u('_RoomTime'), 37.0); gl.uniform1f(u('depthPass'), depthPass ? 1 : 0); gl.uniform1f(u('_FrogSimple'), 0);
    gl.uniform4fv(u('_Sky'), [...linF(look.sky), 1]); gl.uniform4fv(u('_Ground'), [...linF(look.ground), 1]);
    gl.uniform4fv(u('_Trees'), [...linF(look.trees), 1]);
    gl.uniform4fv(u('_Wall'), [...linF(sc.wallColour), 1]);
    const acc = style.accent.map((v, i) => v / 255 + ([0.55, 0.5, 0.45][i] - v / 255) * 0.3);
    gl.uniform4fv(u('_Accent'), [...linF(acc), 1]);
  }

  gl.viewport(0, 0, canvas.width, canvas.height);
  gl.clearColor(0, 0, 0, 1);
  gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
  gl.enable(gl.DEPTH_TEST);

  // The sky (room).
  setCommon(sky);
  const back = lin(style.back);
  const topC = back.map((v, i) => v + ([0.78, 0.75, 0.68].map(x => Math.pow(x, 2.2))[i] - v) * 0.45);
  const midC = back.map((v, i) => v + ([0.42, 0.42, 0.4].map(x => Math.pow(x, 2.2))[i] - v) * 0.25);
  gl.uniform3fv(gl.getUniformLocation(sky, 'top'), topC);
  gl.uniform3fv(gl.getUniformLocation(sky, 'horizon'), midC);
  gl.uniform3fv(gl.getUniformLocation(sky, 'bottom'), back.map(v => v * 0.35));
  const quad = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, quad);
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
  const qp = gl.getAttribLocation(sky, 'pos');
  gl.enableVertexAttribArray(qp);
  gl.vertexAttribPointer(qp, 2, gl.FLOAT, false, 0, 0);
  gl.depthMask(false);
  gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
  gl.disableVertexAttribArray(qp);
  gl.depthMask(true);

  // Meshes: interleaved position, normal, colour.
  setCommon(mesh);
  function drawMesh(verts, idx, offset) {
    const vb = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, vb);
    gl.bufferData(gl.ARRAY_BUFFER, verts, gl.STATIC_DRAW);
    const ib = gl.createBuffer();
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ib);
    gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, idx, gl.STATIC_DRAW);
    for (const [name, off] of [['p', 0], ['n', 12], ['col', 24]]) {
      const a = gl.getAttribLocation(mesh, name);
      gl.enableVertexAttribArray(a);
      gl.vertexAttribPointer(a, 3, gl.FLOAT, false, 36, off);
    }
    gl.uniform3fv(gl.getUniformLocation(mesh, 'offset'), offset);
    gl.drawElements(gl.TRIANGLES, idx.length, gl.UNSIGNED_INT, 0);
  }
  function box(c, s, colour) {
    const v = [], ix = [];
    const faces = [[0, 1], [0, -1], [1, 1], [1, -1], [2, 1], [2, -1]];
    for (const [ax, sg] of faces) {
      const a = (ax + 1) % 3, b = (ax + 2) % 3, base = v.length / 9;
      for (const [i, j] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) {
        const p = [0, 0, 0], n = [0, 0, 0];
        p[ax] = c[ax] + sg * s[ax] / 2; p[a] = c[a] + i * s[a] / 2; p[b] = c[b] + j * s[b] / 2; n[ax] = sg;
        v.push(...p, ...n, ...colour);
      }
      ix.push(base, base + 1, base + 2, base, base + 2, base + 3);
    }
    gl.disable(gl.CULL_FACE);
    drawMesh(new Float32Array(v), new Uint32Array(ix), [0, 0, 0]);
  }
  const gx = 10.03, gz = 6.03;
  {
    const bin = Uint8Array.from(atob(scene), ch => ch.charCodeAt(0));
    const dv = new DataView(bin.buffer);
    const nv = dv.getInt32(0, true), ni = dv.getInt32(4, true);
    const fl = new Float32Array(bin.buffer.slice(8, 8 + nv * 36));
    for (let k = 0; k < nv; k++) for (let c = 0; c < 3; c++) fl[k * 9 + 6 + c] = linF([fl[k * 9 + 6 + c]])[0];
    const idx = new Uint32Array(bin.buffer.slice(8 + nv * 36, 8 + nv * 36 + ni * 4));
    gl.disable(gl.CULL_FACE);
    drawMesh(fl, idx, [0, 0, 0]);
  }
  const frame = lin([30, 30, 32]);
  box([0, 0.5, 0], [gx * 2, 1.0, gz * 2], lin([70, 50, 34]));
  for (const k of [-1, 1]) {
    box([0, 0.19, k * gz], [gx * 2 + 0.14, 0.38, 0.14], frame); box([k * gx, 0.19, 0], [0.14, 0.38, gz * 2 + 0.14], frame);
    box([0, 5.12, k * gz], [gx * 2 + 0.14, 0.16, 0.14], frame); box([k * gx, 5.12, 0], [0.14, 0.16, gz * 2 + 0.14], frame);
    for (const j of [-1, 1]) box([k * gx, 2.6, j * gz], [0.14, 5.2, 0.14], frame);
  }
  // The back wall panel.
  const bin = Uint8Array.from(atob(wall), ch => ch.charCodeAt(0));
  const dv = new DataView(bin.buffer);
  const nv = dv.getInt32(0, true), ni = dv.getInt32(4, true);
  const fl = new Float32Array(bin.buffer.slice(8, 8 + nv * 36));
  const idx = new Uint32Array(bin.buffer.slice(8 + nv * 36, 8 + nv * 36 + ni * 4));
  const baseOff = 8 + nv * 36 + ni * 4;
  const baseC = linF([dv.getFloat32(baseOff, true), dv.getFloat32(baseOff + 4, true), dv.getFloat32(baseOff + 8, true)]);
  for (let k = 0; k < nv; k++) for (let c = 0; c < 3; c++) fl[k * 9 + 6 + c] *= baseC[c];
  // Like RoomLooks.BackWallFade: the panel is gone once the camera is behind the back glass.
  if (eye[2] < gz * 0.35 + (gz - 0.2 - gz * 0.35) * 0.5) drawMesh(fl, idx, [0, 0, gz + 0.02]);
  return canvas.toDataURL('image/png');
}
